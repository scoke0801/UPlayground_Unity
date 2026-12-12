using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.Event;
using UPlayGround.Manager;

namespace UPlayGround.Components
{
    /// <summary>
    /// 연속 직선 돌진. 조준 이벤트가 회차마다 경로를 고정해 예고하고, 이동 이벤트가 그 경로를 구간 안에 통과한다.
    /// 경로를 확보하지 못한 회차부터는 이동·판정을 열지 않는다(남은 회차 취소).
    /// </summary>
    public partial class EnemyCombat
    {
        private const float LinearRushFacingSharpness = 14f;
        private const float LinearRushGroundProbeStep = 1f;
        private const float LinearRushArrivalTolerance = 0.05f;
        private const float MinimumTimelineSpeed = 0.1f;

        private LinearRushAimEvent _linearRushAim;
        private LinearRushMoveEvent _linearRushMove;
        private bool _hasLinearRushPath;
        private Vector3 _linearRushStart;
        private Vector3 _linearRushDirection;
        private float _linearRushLength;
        private GameObject _linearRushTelegraph;
        private GroundTelegraphZoneView _linearRushTelegraphView;
        private bool _isLinearRushSequenceCancelled;
        private int _cancelledLinearRushPhaseMask;

        /// <summary>회차 조준을 시작한다. 첫 회차(히트 페이즈 0)는 이전 시퀀스 상태를 지운다.</summary>
        public void BeginLinearRushAim(LinearRushAimEvent aimEvent)
        {
            if (aimEvent == null) return;
            if (aimEvent.hitPhaseIndex == 0)
                ResetLinearRush();

            DestroyLinearRushTelegraph();
            _linearRushAim = aimEvent;
            _hasLinearRushPath = false;
            if (_isLinearRushSequenceCancelled)
                MarkLinearRushPhaseCancelled(aimEvent.hitPhaseIndex);

            UpdateLinearRush();
        }

        /// <summary>조준 구간이 끝나면 아직 고정하지 못한 경로를 확정하고 예고를 거둔다.</summary>
        public void EndLinearRushAim(LinearRushAimEvent aimEvent)
        {
            if (aimEvent == null || _linearRushAim != aimEvent) return;
            if (!_hasLinearRushPath && !_isLinearRushSequenceCancelled)
                LockLinearRushPath(aimEvent);

            _linearRushAim = null;
            DestroyLinearRushTelegraph();
        }

        public void BeginLinearRushMove(LinearRushMoveEvent moveEvent)
        {
            if (moveEvent == null) return;
            _linearRushMove = moveEvent;
        }

        public void EndLinearRushMove(LinearRushMoveEvent moveEvent)
        {
            if (moveEvent == null || _linearRushMove != moveEvent) return;
            _linearRushMove = null;
            _hasLinearRushPath = false;
        }

        /// <summary>고정한 경로를 통과하는 중이면 true. 이동 컨트롤러는 이 동안 캐릭터 몸통에 막히지 않는다.</summary>
        public bool IsLinearRushMoving =>
            _linearRushMove != null && _hasLinearRushPath
            && !IsLinearRushPhaseCancelled(_linearRushMove.hitPhaseIndex);

        /// <summary>경로를 확보하지 못해 취소된 회차의 판정은 열지 않는다.</summary>
        public bool IsLinearRushPhaseCancelled(int hitPhaseIndex) =>
            hitPhaseIndex >= 0 && hitPhaseIndex < 32
            && (_cancelledLinearRushPhaseMask & (1 << hitPhaseIndex)) != 0;

        /// <summary>조준 대기 중 경로 고정 시점을 판단하고 예고 채움을 갱신한다. 공격 상태가 매 프레임 호출한다.</summary>
        public void UpdateLinearRush()
        {
            if (_linearRushAim == null) return;

            float remaining = GetRemainingSeconds(_linearRushAim.GlobalEndTime);
            if (!_hasLinearRushPath && !_isLinearRushSequenceCancelled
                && remaining <= _linearRushAim.lockLeadTime)
                LockLinearRushPath(_linearRushAim);

            if (_linearRushTelegraphView != null)
                _linearRushTelegraphView.SetRemainingTime(remaining);
        }

        /// <summary>이동 구간이면 남은 경로를 남은 구간 시간 안에 통과하는 수평 속도를 돌려준다.</summary>
        public bool TryGetLinearRushVelocity(Vector3 position, float deltaTime, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (_linearRushMove == null) return false;
            if (!_hasLinearRushPath || IsLinearRushPhaseCancelled(_linearRushMove.hitPhaseIndex))
                return true;

            float traveled = Vector3.Dot(position - _linearRushStart, _linearRushDirection);
            float remainingDistance = _linearRushLength - traveled;
            if (remainingDistance <= LinearRushArrivalTolerance)
                return true;

            float remainingTime = Mathf.Max(GetRemainingSeconds(_linearRushMove.GlobalEndTime), deltaTime);
            velocity = _linearRushDirection * (remainingDistance / remainingTime);
            return true;
        }

        /// <summary>조준·이동 중 바라볼 수평 방향. 경로 고정 전에는 대상을 향한다.</summary>
        public bool TryGetLinearRushFacing(Vector3 position, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (_hasLinearRushPath && (_linearRushAim != null || _linearRushMove != null))
            {
                direction = _linearRushDirection;
                return true;
            }

            if (_linearRushAim == null || _isLinearRushSequenceCancelled
                || _detection == null || !_detection.HasTarget)
                return false;

            direction = _detection.CurrentTarget.position - position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return false;
            direction.Normalize();
            return true;
        }

        /// <summary>바라볼 방향으로 회전값을 보간한다. 해당 구간이 아니면 false.</summary>
        public bool TryEvaluateLinearRushRotation(
            Quaternion current, Vector3 position, float deltaTime, out Quaternion rotation)
        {
            rotation = current;
            if (!TryGetLinearRushFacing(position, out Vector3 direction)) return false;

            rotation = Quaternion.Slerp(
                current,
                Quaternion.LookRotation(direction),
                1f - Mathf.Exp(-LinearRushFacingSharpness * deltaTime)).normalized;
            return true;
        }

        /// <summary>상태 종료·중단 시 예고와 경로, 취소 기록을 모두 지운다.</summary>
        public void ResetLinearRush()
        {
            DestroyLinearRushTelegraph();
            _linearRushAim = null;
            _linearRushMove = null;
            _hasLinearRushPath = false;
            _isLinearRushSequenceCancelled = false;
            _cancelledLinearRushPhaseMask = 0;
        }

        private void LockLinearRushPath(LinearRushAimEvent aimEvent)
        {
            LinearRushPathSettings settings = aimEvent.path;
            if (settings == null || !TryResolveLinearRushPath(settings, out Vector3 direction, out float length))
            {
                _isLinearRushSequenceCancelled = true;
                MarkLinearRushPhaseCancelled(aimEvent.hitPhaseIndex);
                return;
            }

            _linearRushStart = transform.position;
            _linearRushDirection = direction;
            _linearRushLength = length;
            _hasLinearRushPath = true;
            ShowLinearRushTelegraph(settings, GetRemainingSeconds(aimEvent.GlobalEndTime));
        }

        private bool TryResolveLinearRushPath(
            LinearRushPathSettings settings, out Vector3 direction, out float length)
        {
            Vector3 origin = transform.position;
            Vector3 aim = transform.forward;
            float desired = settings.maxDistance;
            if (_detection != null && _detection.HasTarget)
            {
                Vector3 toTarget = _detection.CurrentTarget.position - origin;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    aim = toTarget;
                    desired = toTarget.magnitude + settings.overshootDistance;
                }
            }

            aim.y = 0f;
            aim.Normalize();
            desired = Mathf.Clamp(desired, settings.minDistance, settings.maxDistance);

            direction = aim;
            if (TryMeasureLinearRushLength(origin, aim, desired, settings, out length))
                return true;

            float[] angles = settings.alternateAngles;
            for (int i = 0; angles != null && i < angles.Length; i++)
            {
                Vector3 candidate = Quaternion.AngleAxis(angles[i], Vector3.up) * aim;
                if (!TryMeasureLinearRushLength(origin, candidate, desired, settings, out length))
                    continue;
                direction = candidate;
                return true;
            }

            length = 0f;
            return false;
        }

        /// <summary>벽·낭떠러지·전투 영역 경계 앞에서 경로를 줄인다. 최소 거리를 넘으면 true.</summary>
        private bool TryMeasureLinearRushLength(
            Vector3 origin, Vector3 direction, float desired, LinearRushPathSettings settings, out float length)
        {
            float radius = settings.width * 0.5f;
            Vector3 castOrigin = origin + Vector3.up * (settings.probeClearance + radius);
            length = desired;
            if (Physics.SphereCast(castOrigin, radius, direction, out RaycastHit wallHit, desired,
                    settings.obstacleLayers, QueryTriggerInteraction.Ignore))
                length = Mathf.Max(0f, wallHit.distance - radius);

            length = Mathf.Min(length, MeasureGroundedLength(origin, direction, length, settings));
            length = ClampToTerritory(origin, direction, length);
            return length >= settings.minDistance;
        }

        private static float MeasureGroundedLength(
            Vector3 origin, Vector3 direction, float length, LinearRushPathSettings settings)
        {
            float probeTop = settings.probeClearance + settings.maxDropHeight;
            float probeLength = probeTop + settings.maxDropHeight;
            for (float distance = LinearRushGroundProbeStep; distance <= length; distance += LinearRushGroundProbeStep)
            {
                Vector3 probe = origin + direction * distance + Vector3.up * probeTop;
                bool grounded = Physics.Raycast(probe, Vector3.down, out RaycastHit groundHit, probeLength,
                    settings.obstacleLayers, QueryTriggerInteraction.Ignore);
                if (!grounded || groundHit.point.y < origin.y - settings.maxDropHeight)
                    return Mathf.Max(0f, distance - LinearRushGroundProbeStep);
            }

            return length;
        }

        /// <summary>돌진 끝이 전투 영역 밖으로 나가 귀환 상태로 빠지지 않게 경로를 경계 안으로 줄인다.</summary>
        private float ClampToTerritory(Vector3 origin, Vector3 direction, float length)
        {
            EnemyCombatMovementSettings movement = _aiContext?.BehaviorData?.combatMovement;
            if (movement == null || movement.territoryRadius <= 0f || _detection == null)
                return length;

            float radius = movement.territoryRadius - movement.boundaryMargin;
            if (radius <= 0f) return length;

            Vector3 anchor = _detection.AggroAnchorPosition;
            var offset = new Vector2(origin.x - anchor.x, origin.z - anchor.z);
            var planar = new Vector2(direction.x, direction.z);
            float b = Vector2.Dot(offset, planar);
            float c = offset.sqrMagnitude - radius * radius;
            float discriminant = b * b - c;
            if (discriminant < 0f) return 0f;

            float exitDistance = -b + Mathf.Sqrt(discriminant);
            return Mathf.Clamp(exitDistance, 0f, length);
        }

        private void ShowLinearRushTelegraph(LinearRushPathSettings settings, float durationSeconds)
        {
            if (string.IsNullOrWhiteSpace(settings.telegraphFXKey)) return;

            Vector3 center = _linearRushStart + _linearRushDirection * (_linearRushLength * 0.5f);
            GameObject instance = ActorSvc.Objects.ShowFX(
                settings.telegraphFXKey, center, Quaternion.LookRotation(_linearRushDirection), null, 0f);
            if (instance == null) return;

            instance.transform.localScale = new Vector3(
                settings.width / settings.telegraphBaseWidth,
                1f,
                _linearRushLength / settings.telegraphBaseLength);
            _linearRushTelegraph = instance;
            if (instance.TryGetComponent(out _linearRushTelegraphView))
                _linearRushTelegraphView.Begin(durationSeconds);
        }

        private void DestroyLinearRushTelegraph()
        {
            if (_linearRushTelegraph != null)
                Destroy(_linearRushTelegraph);
            _linearRushTelegraph = null;
            _linearRushTelegraphView = null;
        }

        private void MarkLinearRushPhaseCancelled(int hitPhaseIndex)
        {
            if (hitPhaseIndex >= 0 && hitPhaseIndex < 32)
                _cancelledLinearRushPhaseMask |= 1 << hitPhaseIndex;
        }

        /// <summary>모션 타임라인 기준 남은 시간(초). 히트스톱·감속에도 예고와 이동이 실제 재생과 맞는다.</summary>
        private float GetRemainingSeconds(float globalEndTime)
        {
            var animator = _ownerActor != null ? _ownerActor.Animator : null;
            if (animator == null) return 0f;
            return Mathf.Max(0f, globalEndTime - animator.CurrentMotionSetTime)
                   / Mathf.Max(MinimumTimelineSpeed, animator.MotionTimelineSpeed);
        }
    }
}
