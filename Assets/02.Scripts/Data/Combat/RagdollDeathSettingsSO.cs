using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Data.Combat
{
    /// <summary>사망 직전 자세를 유지하는 관절 강도를 조절한다.</summary>
    [CreateAssetMenu(fileName = "RagdollDeathSettings", menuName = "UPlayGround/전투/렉돌 사망")]
    public sealed class RagdollDeathSettingsSO : ScriptableObject
    {
        [Header("피격과 사망 충격")]
        [Min(0.01f)] public float fullPowerForce;
        [Range(0f, 1f)] public float criticalBonus;
        public Vector2 hitStrengthRange;
        [Tooltip("최대 위력에서 전신에 더할 속도(m/s). 부위별 회전 충격은 유지한다.")]
        [Min(0f)] public float maxLaunchSpeed;

        /// <summary>모션 속도와 실제 반응에 쓰이는 힘 중 큰 값을 사용한다.</summary>
        public float ResolvePower(float? motionPower, AttackReactionType reaction, float knockback,
            float airborne, float pull, bool critical)
        {
            float force = reaction switch
            {
                AttackReactionType.Airborne => airborne,
                AttackReactionType.KnockBack => knockback,
                AttackReactionType.Pull => pull,
                _ => 0f
            };
            float power = Mathf.Max(motionPower ?? 0f, force / Mathf.Max(fullPowerForce, 0.01f));
            return Mathf.Clamp01(power + (critical ? criticalBonus : 0f));
        }

        [Tooltip("전신 물리 전환 후에도 남기는 회전 스프링 비율. 0이면 감쇠만 남긴다.")]
        [Range(0f, 1f)] public float deadMuscleWeight;

        [Tooltip("사망한 Humanoid 척추의 관절별 최대 회전각(도). 0이면 프리팹 제한을 유지한다.")]
        [Range(0f, 90f)] public float spineLimitDegrees;

        [Header("Humanoid 사망 후 잔동작")]
        [Tooltip("물리 전환 후 초기 낙하와 반동을 유지할 시간(초).")]
        [Min(0f)] public float settleDelaySeconds;
        [Tooltip("골반과 척추 모두 이 속도(m/s) 아래일 때만 감쇠를 높인다.")]
        [Min(0f)] public float settleSpeed;
        [Tooltip("몸통이 느려진 상태에서 최종 감쇠까지 걸리는 누적 시간(초).")]
        [Min(0.01f)] public float settleRampSeconds;
        [Tooltip("사지의 잔회전을 줄일 최종 각감쇠. 기본 각감쇠 이하면 추가 감쇠를 끈다.")]
        [Min(0f)] public float settledAngularDamping;

        [Header("시체 조기 정지")]
        [Tooltip("모든 본이 이 속도(m/s) 아래로 유지되면 시체를 정지시킨다. 0이면 프리팹의 정지 시간만 쓴다.")]
        [Min(0f)] public float restSpeed;
        [Tooltip("정지로 판정하기까지 저속이 이어져야 하는 시간(초).")]
        [Min(0f)] public float restHoldSeconds;
    }
}
