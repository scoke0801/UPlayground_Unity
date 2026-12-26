using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>
    /// 맞은 방향으로 튕겼다 돌아오는 감쇠 스프링. 각도는 도, 방향은 월드 수평(x, z)이다.
    /// 해석해로 진행하므로 프레임 길이가 달라도 최대 각과 돌아오는 시간이 같다.
    /// </summary>
    public struct HitRecoilSpring
    {
        private const float SettledDegrees = 0.05f;
        private const float SettledSpeed = 1f;

        public Vector2 Angle { get; private set; }
        public Vector2 Velocity { get; private set; }

        public bool IsSettled => Angle.sqrMagnitude < SettledDegrees * SettledDegrees
                                 && Velocity.sqrMagnitude < SettledSpeed * SettledSpeed;

        /// <summary>정지한 스프링을 peakDegrees까지 튕기는 데 필요한 초기 속도(도/초).</summary>
        public static float SpeedForPeak(float peakDegrees, float stiffness, float damping)
        {
            float zeta = ClampDamping(damping);
            float root = Mathf.Sqrt(1f - zeta * zeta);
            return peakDegrees * stiffness * Mathf.Exp(zeta / root * Mathf.Atan2(root, zeta));
        }

        /// <summary>direction으로 튕긴다. 이미 튕기는 중이면 더하되 maximumDegrees를 넘길 속도는 버린다.</summary>
        public void Kick(Vector2 direction, float peakDegrees, float maximumDegrees, float stiffness, float damping)
        {
            if (direction.sqrMagnitude < 1e-6f || peakDegrees <= 0f) return;
            Velocity = Vector2.ClampMagnitude(
                Velocity + direction.normalized * SpeedForPeak(peakDegrees, stiffness, damping),
                SpeedForPeak(maximumDegrees, stiffness, damping));
        }

        /// <summary>deltaTime만큼 진행한다.</summary>
        public void Step(float deltaTime, float maximumDegrees, float stiffness, float damping)
        {
            if (deltaTime <= 0f || stiffness <= 0f) return;
            float zeta = ClampDamping(damping);
            float omega = stiffness * Mathf.Sqrt(1f - zeta * zeta);
            float decay = Mathf.Exp(-zeta * stiffness * deltaTime);
            float cos = Mathf.Cos(omega * deltaTime);
            float sin = Mathf.Sin(omega * deltaTime);
            Vector2 slope = (Velocity + zeta * stiffness * Angle) / omega;
            Vector2 next = decay * (Angle * cos + slope * sin);
            Velocity = decay * omega * (slope * cos - Angle * sin) - zeta * stiffness * next;
            Angle = Vector2.ClampMagnitude(next, maximumDegrees);
        }

        public void Reset()
        {
            Angle = Vector2.zero;
            Velocity = Vector2.zero;
        }

        // 1 이상이면 진동 해가 성립하지 않는다.
        private static float ClampDamping(float damping) => Mathf.Clamp(damping, 0.05f, 0.95f);
    }
}
