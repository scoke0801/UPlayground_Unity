using UnityEngine;

namespace UPlayGround.Data.Combat
{
    /// <summary>사망 직전 자세를 유지하는 관절 강도를 조절한다.</summary>
    [CreateAssetMenu(fileName = "RagdollDeathSettings", menuName = "UPlayGround/전투/렉돌 사망")]
    public sealed class RagdollDeathSettingsSO : ScriptableObject
    {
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
    }
}
