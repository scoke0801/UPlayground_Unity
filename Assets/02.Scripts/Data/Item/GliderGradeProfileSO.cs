using UnityEngine;

namespace UPlayGround.Data.Item
{
    /// <summary>
    /// 행글라이더 한 등급의 비행 성능. 도약·접촉·자세·가속도는 모델의 PlayerGlidingSettingsSO가 맡고,
    /// 장비마다 달라지는 속도·가능 기능·스태미나 비용만 여기에 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "GliderGradeProfile", menuName = "UPlayGround/이동/행글라이더 등급")]
    public sealed class GliderGradeProfileSO : ScriptableObject
    {
        [Header("속도")]
        [Min(0f)] public float cruiseSpeed = 10f;
        [Min(0.01f)] public float turnSpeed = 110f;

        [Header("고도")]
        [Min(0f), Tooltip("입력이 없을 때 가라앉는 속도(m/s). 0이면 고도를 유지한다.")]
        public float idleSinkSpeed;
        [Min(0.01f), Tooltip("S 또는 패드 아래 입력의 최대 하강 속도(m/s). 가라앉는 속도 이상이어야 한다.")]
        public float descentSpeed = 1.6f;
        [Min(0.01f), Tooltip("목표 수직 속도로 수렴하는 시간(초). 작을수록 빠르게 반응한다.")]
        public float verticalBlendTime = 0.22f;
        public bool canClimb = true;
        [Min(0f), Tooltip("W 또는 패드 위 입력의 최대 상승 속도(m/s). canClimb일 때만 쓴다.")]
        public float climbSpeed = 4f;

        [Header("가속")]
        public bool canBoost = true;
        [Min(0f), Tooltip("가속 속도(m/s). canBoost일 때만 쓰며 순항 속도 이상이어야 한다.")]
        public float boostSpeed = 18f;

        [Header("스태미나")]
        [Min(0.01f)] public float cruiseStaminaPerSecond = 5f;
        [Min(0f), Tooltip("canBoost일 때만 쓴다.")]
        public float boostStaminaPerSecond = 15f;
        public bool canAirRelaunch = true;
        [Min(0f), Tooltip("공중 재도약 1회 비용. canAirRelaunch일 때만 쓴다.")]
        public float airRelaunchStaminaCost = 20f;

        /// <summary>잘못된 수치를 조용히 보정하지 않고 비행 시작 전에 거부한다.</summary>
        public bool HasValidValues => cruiseSpeed >= 0f && turnSpeed > 0f
            && idleSinkSpeed >= 0f && descentSpeed > 0f && descentSpeed >= idleSinkSpeed
            && verticalBlendTime > 0f && cruiseStaminaPerSecond > 0f
            && (!canClimb || climbSpeed > 0f)
            && (!canBoost || (boostSpeed >= cruiseSpeed && boostStaminaPerSecond > 0f))
            && (!canAirRelaunch || airRelaunchStaminaCost > 0f);
    }
}
