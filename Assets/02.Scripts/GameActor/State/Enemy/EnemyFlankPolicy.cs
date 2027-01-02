using UnityEngine;

namespace UPlayGround.State
{
    /// <summary>플레이어를 가로지르지 않고 둘레를 따라 측면·후방으로 돌아 들어가는 길을 계산한다.</summary>
    public static class EnemyFlankPolicy
    {
        // 한 번에 겨냥할 각도. 크면 플레이어 쪽으로 질러가고 작으면 제자리에서 맴돈다.
        private const float LookAheadDegrees = 45f;
        // 목표 각도까지 이만큼 남았을 때부터 공격 거리로 좁혀 든다.
        private const float CloseInDegrees = 60f;

        /// <summary>현재 서 있는 쪽에서 가까운 측면을 고른다. 거의 정면이면 fallbackSide를 쓴다.</summary>
        public static Vector3 ResolveGoalDirection(Vector3 targetForward, Vector3 toSelf, float flankAngle, float fallbackSide)
        {
            targetForward.y = 0f;
            toSelf.y = 0f;
            if (targetForward.sqrMagnitude < 0.0001f) targetForward = Vector3.forward;
            float bearing = toSelf.sqrMagnitude < 0.0001f ? 0f : Vector3.SignedAngle(targetForward, toSelf, Vector3.up);
            float side = Mathf.Abs(bearing) < 10f ? Mathf.Sign(fallbackSide) : Mathf.Sign(bearing);
            return Quaternion.Euler(0f, side * Mathf.Clamp(flankAngle, 0f, 180f), 0f) * targetForward.normalized;
        }

        /// <summary>지금 향할 지점과 목표 방향까지 남은 각도를 돌려준다.</summary>
        public static Vector3 ResolveArcPoint(
            Vector3 center, Vector3 selfPosition, Vector3 goalDirection,
            float flankRadius, float attackDistance, out float remainingDegrees)
        {
            Vector3 toSelf = selfPosition - center;
            toSelf.y = 0f;
            if (toSelf.sqrMagnitude < 0.0001f) toSelf = -goalDirection;
            float signed = Vector3.SignedAngle(toSelf, goalDirection, Vector3.up);
            remainingDegrees = Mathf.Abs(signed);
            Vector3 heading = Quaternion.Euler(0f, Mathf.Clamp(signed, -LookAheadDegrees, LookAheadDegrees), 0f) * toSelf.normalized;
            float radius = Mathf.Lerp(attackDistance, Mathf.Max(attackDistance, flankRadius),
                Mathf.Clamp01(remainingDegrees / CloseInDegrees));
            Vector3 point = center + heading * radius;
            point.y = selfPosition.y;
            return point;
        }
    }
}
