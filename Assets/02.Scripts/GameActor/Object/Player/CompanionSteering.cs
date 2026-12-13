using UnityEngine;
using UPlayGround.Data.Party;

namespace UPlayGround
{
    // 벽을 만난 순간의 우회 방향을 유지한다. 정면에 몸 폭만큼 길이 열려야 대형으로 돌아간다.
    public struct CompanionSteering
    {
        private float _side;
        public bool Sliding => _side != 0;

        // 다음 보폭이 아군의 몸을 가로지를 때 접선 방향으로 걷는다.
        // 이미 겹쳤다면 바깥쪽으로 빠져나가는 동작을 허용한다.
        public static Vector3 Avoid(Vector3 origin, Vector3 step, Vector3 other, float clearance)
        {
            Vector3 toward = other - origin;
            if (Mathf.Abs(toward.y) > clearance) return step;
            toward.y = 0;
            float forward = Vector3.Dot(toward, step);
            if (forward <= 0) return step;
            var nearest = step * Mathf.Min(1, forward / step.sqrMagnitude);
            if ((toward - nearest).sqrMagnitude >= clearance * clearance) return step;
            var right = Vector3.Cross(Vector3.up, toward.normalized);
            return right * (Vector3.Dot(right, step) < 0 ? -step.magnitude : step.magnitude);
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

        /// <summary>마지막 보폭에서 다른 사람이 길을 점유하면 현재 위치를 도착점으로 인정한다.</summary>
        public static bool CanFinishStride(Vector3 origin, Vector3 step, Vector3 other, float clearance)
        {
            Vector3 next = origin + step;
            return (next - other).sqrMagnitude >= clearance * clearance ||
                (next - other).sqrMagnitude > (origin - other).sqrMagnitude;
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
            if (Blocked(origin, along, length, rules, out _)) return false;
            return Land(origin, along * length, rules, out landing);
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
