using UnityEngine;
using UPlayGround.Data.Party;

namespace UPlayGround
{
    /// <summary>도착 경계의 짧은 명령과 한두 프레임의 보행 차단을 걸러낸다.</summary>
    public struct CompanionLocomotion
    {
        private float _pending, _still;
        private bool _moving;
        private bool _advancing;

        /// <summary>경계 안팎을 오가는 목표도 계속 멀어지면 다시 추적한다.</summary>
        public bool CanStep(float distance, float delta, bool urgent, PartyConfigSO.CompanionSettings rules)
        {
            if (distance <= rules.stopDistance)
            {
                _pending = 0;
                return false;
            }
            if (urgent || _advancing || distance >= rules.stopDistance + rules.restartMargin) return true;
            _pending += delta;
            return _pending >= rules.locomotionHold;
        }

        /// <summary>실제 수평 속도에 시작·정지 문턱을 따로 적용한다.</summary>
        public bool UpdateMotion(float speed, float delta, PartyConfigSO.CompanionSettings rules, bool approaching = false)
        {
            _advancing = speed > (_moving ? rules.motionStopSpeed : rules.motionStartSpeed);
            if (_advancing)
            {
                _moving = true;
                _still = _pending = 0;
            }
            else if (_moving && (_still += delta) >= (approaching
                         ? Mathf.Max(rules.locomotionHold, rules.blend) : rules.locomotionHold))
                _moving = false;
            return _moving;
        }
    }

    // 한 걸음의 후보를 모든 동료에 대해 검사한다. 앞사람을 피한 보폭을 뒷사람이 반대로 꺾지 않는다.
    public struct CompanionPassage
    {
        private readonly Vector3 _step, _right, _diagonalRight, _diagonalLeft;
        private bool _frontBlocked, _rightBlocked, _leftBlocked, _diagonalRightBlocked, _diagonalLeftBlocked;

        public CompanionPassage(Vector3 step) : this()
        {
            _step = step;
            _right = Vector3.Cross(Vector3.up, step);
            _diagonalRight = (step + _right).normalized * step.magnitude;
            _diagonalLeft = (step - _right).normalized * step.magnitude;
        }

        public void Include(Vector3 origin, Vector3 other, float gap)
        {
            float range = gap + _step.magnitude;
            if ((other - origin).sqrMagnitude >= range * range) return;
            _frontBlocked |= !CompanionSteering.CanFinishStride(origin, _step, other, gap);
            _rightBlocked |= !CompanionSteering.CanFinishStride(origin, _right, other, gap);
            _leftBlocked |= !CompanionSteering.CanFinishStride(origin, -_right, other, gap);
            _diagonalRightBlocked |= !CompanionSteering.CanFinishStride(origin, _diagonalRight, other, gap);
            _diagonalLeftBlocked |= !CompanionSteering.CanFinishStride(origin, _diagonalLeft, other, gap);
        }

        /// <summary>선호 간격으로 길이 없으면 몸이 통과하는 폭까지 좁힌다.</summary>
        public Vector3 ResolveWithClearance(ref int side, CompanionPassage tight)
        {
            var path = Resolve(ref side);
            if (path != Vector3.zero) return path;
            side = 0;
            path = Resolve(ref side);
            return path != Vector3.zero ? path : tight.Resolve(ref side);
        }

        public Vector3 Resolve(ref int side)
        {
            if (!_frontBlocked)
            {
                side = 0;
                return _step;
            }
            if (side == 0)
            {
                if (!_diagonalRightBlocked) side = 1;
                else if (!_diagonalLeftBlocked) side = -1;
                else if (!_rightBlocked) side = 1;
                else if (!_leftBlocked) side = -1;
            }
            if (side > 0 && !_diagonalRightBlocked) return _diagonalRight;
            if (side < 0 && !_diagonalLeftBlocked) return _diagonalLeft;
            if (side > 0 && !_rightBlocked) return _right;
            if (side < 0 && !_leftBlocked) return -_right;
            return Vector3.zero;
        }
    }

    // 공격 후 대기와 측면 이동은 같은 표적에 대한 연속 판단 사이에 유지한다.
    public struct CompanionFootwork
    {
        // 이동과 BT 중 먼저 실행되는 쪽에서 한 번만 회피 목적지를 지운다.
        public static void FinishDodge(float now, Vector3 position, ref float until, ref Vector3 order)
        {
            if (until <= 0f || now < until) return;
            until = 0f;
            order = position;
        }

        private bool _holding;
        private bool _closing;
        private bool _settled;
        private float _outsideSince;
        private Vector3? _flank;
        public bool FlankChosen { get; private set; }

        /// <summary>접근 도중에는 재출발 여유만큼 사거리 안으로 들어가야 정지한다.</summary>
        public bool HasArrived(float distance, float reach, PartyConfigSO.CompanionSettings rules)
        {
            float inset = Mathf.Min(rules.restartMargin, Mathf.Max(0f, reach - rules.stopDistance));
            // Mono에서 인자로 반올림된 거리와 뺄셈 중간값이 경계에서 달라질 수 있다.
            float arrival = _closing ? reach - inset : reach;
            return distance <= arrival || (_closing && Mathf.Approximately(distance, arrival));
        }

        // 도착 뒤에는 한 틱의 이탈에 재출발하지 않는다.
        public bool Approach(float distance, float reach, float now, PartyConfigSO.CompanionSettings rules)
        {
            if (HasArrived(distance, reach, rules))
            {
                _closing = false;
                _settled = true;
                _outsideSince = float.NegativeInfinity;
                return false;
            }
            if (_settled && distance < reach + rules.stopDistance)
            {
                if (float.IsNegativeInfinity(_outsideSince)) _outsideSince = now;
                if (now - _outsideSince < rules.locomotionHold) return false;
            }
            _settled = false;
            _closing = true;
            return true;
        }

        public bool Hold(float distanceSq, bool recovering, PartyConfigSO.CompanionSettings rules)
        {
            float limit = rules.reach + (_holding ? rules.stopDistance : _closing ? -rules.restartMargin : 0f);
            _holding = recovering && distanceSq <= limit * limit;
            return _holding;
        }

        // 한 번의 공격 준비에는 한 자리만 양보한다. 이동하는 적을 따라 빈자리를 계속 밀지 않는다.
        public void ChooseFlank(Vector3 slot)
        {
            FlankChosen = true;
            _flank = slot;
        }

        public void Settle() => _flank = null;

        public bool ContinueFlank(Vector3 origin, Vector3 target, float reach, float stop, out Vector3 slot)
        {
            slot = _flank.GetValueOrDefault();
            if (!_flank.HasValue) return false;
            var remaining = slot - origin;
            remaining.y = 0f;
            var fromTarget = slot - target;
            fromTarget.y = 0f;
            if (remaining.sqrMagnitude > stop * stop && fromTarget.sqrMagnitude <= reach * reach)
                return true;
            Settle();
            return false;
        }
    }

    // 벽을 만난 순간의 우회 방향을 유지한다. 정면에 몸 폭만큼 길이 열려야 대형으로 돌아간다.
    public struct CompanionSteering
    {
        private float _side;
        public bool Sliding => _side != 0;

        // 일시 정지 중 합류하면 이동 기록이 비어 있을 수 있어 리더의 시선을 기준으로 배치한다.
        public static Vector3 FormationOffset(PartyConfigSO.CompanionSettings rules, int index,
            Vector3 travel, Vector3 facing)
        {
            var forward = Vector3.ProjectOnPlane(travel, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(facing, Vector3.up);
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
            float flank = index < 2 ? (index == 0 ? -1 : 1) : 0;
            float depth = index < 2 ? rules.resumeDistance : rules.departureRange.x;
            return Vector3.Cross(Vector3.up, forward) * flank * rules.spacing - forward * depth;
        }

        // 자동 추격은 위치 교대가 가능한 범위에서 끝낸다. 이미 붙은 적에게만 한 보폭의 여유를 둔다.
        public static float PursuitRange(PartyConfigSO.CompanionSettings rules, bool engaged)
        {
            if (rules.exchangeRange <= 0f) return rules.radius;
            float limit = Mathf.Min(rules.radius, rules.exchangeRange);
            return engaged ? limit : Mathf.Max(0f, limit - Mathf.Min(rules.reach, limit * 0.5f));
        }

        // 복귀 직후 따라붙은 적에게는 대응하되, 교대 범위 밖으로 다시 끌려 나가지 않는다.
        public static bool CanEngage(PartyConfigSO.CompanionSettings rules, float fromLeaderSq,
            float fromSelfSq, bool engaged)
        {
            float limit = PursuitRange(rules, engaged || fromSelfSq <= rules.reach * rules.reach);
            return fromLeaderSq <= limit * limit;
        }

        /// <summary>기존 근접 교전만 유지하고 공격 직후에는 제동 거리까지 재접근을 허용한다.</summary>
        public static bool CanContinueExchange(PartyConfigSO.CompanionSettings rules, float leaderToAllySq,
            float leaderToEnemySq, float allyToEnemySq, bool afterAttack = false)
        {
            float radiusSq = rules.radius * rules.radius;
            float contact = rules.reach + (afterAttack ? Mathf.Max(rules.stopDistance, rules.brakeDistance) : rules.stopDistance);
            return leaderToAllySq < radiusSq && leaderToEnemySq <= radiusSq && allyToEnemySq <= contact * contact;
        }

        // 큰 방향 전환은 이동 갱신에서 먼저 마친다. 마지막 한 프레임만 공격 시작 때 정렬한다.
        public static bool CanFaceThisFrame(Vector3 forward, Vector3 toward, float rotationStep)
        {
            toward.y = 0f;
            return toward.sqrMagnitude > 0.001f && Vector3.Angle(forward, toward) <= rotationStep;
        }

        public static bool ClosesGap(Vector3 origin, Vector3 landing, Vector3 slot)
        {
            origin.y = landing.y = slot.y;
            return (landing - slot).sqrMagnitude < (origin - slot).sqrMagnitude;
        }

        // 근접 위협에서 멀어지는 짧은 후퇴만 뒤로 뛴다. 긴 복귀는 진행 방향을 본다.
        public static bool ShouldBackpedal(Vector3 heading, Vector3 threat, PartyConfigSO.CompanionSettings rules)
        {
            threat.y = 0f;
            float distance = rules.reach + rules.dodgeDistance;
            return threat.sqrMagnitude <= distance * distance && Vector3.Angle(-heading, threat) <= 45f
                && Vector3.Dot(heading, threat) < 0f;
        }

        // 표적을 놓친 뒤에는 리더가 정지 중이어도 재진입선 안쪽까지 복귀한다.
        public static bool NeedsCombatReturn(PartyConfigSO.CompanionSettings rules, float distanceSq,
            bool returning, bool lostTarget)
        {
            float range = PursuitRange(rules, !(returning || lostTarget));
            if (returning) range = Mathf.Max(rules.stopDistance, range - rules.stopDistance);
            return distanceSq > range * range;
        }

        // 첫 판정 전 정면의 적만 한 보폭 이내에서 따라간다. 지나간 적을 뒤돌아 쫓지 않는다.
        public static Vector3 WindupStep(Vector3 forward, Vector3 toward, float reach, float remaining)
        {
            toward.y = 0f;
            if (remaining <= 0f || Vector3.Dot(forward, toward) <= 0f) return Vector3.zero;
            float distance = toward.magnitude;
            if (distance <= reach || distance > reach + remaining) return Vector3.zero;
            return toward * ((distance - reach) / distance);
        }

        /// <summary>플레이어의 진입 경로 안쪽에서 긴 모션을 시작하지 않도록 검사한다.</summary>
        public static bool InApproach(Vector3 player, Vector3 enemy, Vector3 seat, float width)
        {
            Vector3 axis = Vector3.ProjectOnPlane(enemy - player, Vector3.up);
            float progress = Mathf.Clamp01(Vector3.Dot(seat - player, axis) / Mathf.Max(axis.sqrMagnitude, 0.0001f));
            return (seat - (player + axis * progress)).sqrMagnitude < width * width;
        }

        /// <summary>공격 도중 플레이어가 파고들면 최소한의 거리만 옆으로 내준다.</summary>
        public static Vector3 GiveWay(Vector3 origin, Vector3 player, Vector3 forward, float clearance)
        {
            Vector3 separation = origin - player;
            if (separation.sqrMagnitude >= clearance * clearance) return Vector3.zero;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float side = Vector3.Dot(right, separation);
            float length = Mathf.Sqrt(Mathf.Max(0, clearance * clearance - separation.sqrMagnitude + side * side));
            return right * (Mathf.Sign(side) * length - side);
        }

        /// <summary>앞사람이 비울 자리는 열어 두되, 도중에 서로 스치거나 같은 곳에 서는 경로는 피한다.</summary>
        public static bool CanSharePath(Vector3 origin, Vector3 step, Vector3 other, Vector3 otherStep,
            float clearance)
        {
            // 상대 좌표에서 가장 가까워지는 순간과 앞사람이 먼저 멈출 경우를 함께 확인한다.
            if (InApproach(origin, origin + step - otherStep, other, clearance)) return false;
            // 뒷사람이 내가 이미 떠난 자리에서 멈추는 경우에는 앞길을 막지 않는다.
            var stop = other + otherStep;
            return otherStep == Vector3.zero || Vector3.Dot(step, stop - origin) <= 0 ||
                !InApproach(origin, origin + step, stop, clearance);
        }

        /// <summary>예고 전과 충돌이 시작된 뒤에는 탈출 명령을 만들지 않는다.</summary>
        public static bool CanReactToArea(float elapsed, float remaining, PartyConfigSO.CompanionSettings rules)
            => elapsed >= rules.areaReactionDelay && remaining > 0f;

        /// <summary>한 프레임에 몸 반경보다 멀리 이동하면 구간마다 우회 방향을 다시 판단한다.</summary>
        public static int StrideCount(float distance, float bodyRadius) =>
            bodyRadius > 0f ? Mathf.Max(1, Mathf.CeilToInt(distance / bodyRadius)) : 1;

        /// <summary>보폭 전체의 최소 간격을 확인하되 이미 겹친 경우 멀어지는 이동은 허용한다.</summary>
        public static bool CanFinishStride(Vector3 origin, Vector3 step, Vector3 other, float clearance)
        {
            Vector3 toward = other - origin;
            float projection = Vector3.Dot(step, toward);
            if (projection <= 0f) return step.sqrMagnitude > 0f || toward.sqrMagnitude >= clearance * clearance;
            float fraction = Mathf.Min(1f, projection / step.sqrMagnitude);
            return (toward - step * fraction).sqrMagnitude >= clearance * clearance;
        }

        /// <summary>한 보폭의 장애물과 착지 가능 여부를 함께 확인한다.</summary>
        public bool TryStep(Vector3 origin, Vector3 direction, float travel, int rank, bool detour,
            PartyConfigSO.CompanionSettings rules, out Vector3 landing)
        {
            landing = origin;
            float length = Mathf.Min(travel, direction.magnitude);
            if (length <= 0) return false;
            var forward = direction.normalized;
            float probe = Sliding ? Mathf.Min(direction.magnitude, length + rules.bodyRadius * 2) : length;
            if (!Blocked(origin, forward, probe, rules, out var hit))
            {
                _side = 0;
                return Land(origin, forward * length, rules, out landing);
            }
            if (!detour) return false;
            var tangent = Vector3.Cross(hit.normal, Vector3.up).normalized;
            if (tangent.sqrMagnitude < 0.5f) return false;
            if (!Sliding)
            {
                float alignment = Vector3.Dot(forward, tangent);
                _side = Mathf.Abs(alignment) > 0.01f ? Mathf.Sign(alignment) : rank % 2 == 0 ? -1 : 1;
            }
            var along = tangent * _side;
            if (TrySlide(origin, along, length, rules, out landing)) return true;
            // 모서리에서 첫 벽의 접선이 다음 벽을 향하면 열린 반대쪽을 기억한다.
            if (TrySlide(origin, -along, length, rules, out landing))
            {
                _side = -_side;
                return true;
            }
            var outward = Vector3.Cross(Vector3.up, tangent);
            return TrySlide(origin, (along + outward).normalized, length, rules, out landing);
        }

        private static bool TrySlide(Vector3 origin, Vector3 direction, float length,
            PartyConfigSO.CompanionSettings rules, out Vector3 landing)
        {
            landing = origin;
            return !Blocked(origin, direction, length, rules, out _) &&
                Land(origin, direction * length, rules, out landing);
        }

        private static bool Blocked(Vector3 origin, Vector3 heading, float length,
            PartyConfigSO.CompanionSettings rules, out RaycastHit hit) =>
            Physics.SphereCast(origin + Vector3.up, rules.bodyRadius, heading, out hit, length,
                rules.ground, QueryTriggerInteraction.Ignore);

        private static bool Land(Vector3 origin, Vector3 step, PartyConfigSO.CompanionSettings rules,
            out Vector3 landing)
        {
            landing = origin;
            // 머리 위의 지붕이나 울타리를 지면으로 선택하지 않는다.
            if (!Physics.Raycast(origin + step + Vector3.up * rules.stopDistance, Vector3.down,
                    out var floor, rules.stopDistance * 2, rules.ground, QueryTriggerInteraction.Ignore)
                || floor.normal.y < 0.65f || Mathf.Abs(floor.point.y - origin.y) >= rules.stopDistance)
                return false;
            landing = floor.point;
            return landing.x != origin.x || landing.z != origin.z;
        }
    }
}
