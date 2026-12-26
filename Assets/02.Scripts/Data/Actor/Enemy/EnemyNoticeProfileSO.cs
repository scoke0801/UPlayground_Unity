using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Data.Enemy
{
    /// <summary>
    /// 적이 플레이어를 서서히 눈치채는 규칙. 배치 데이터가 이 에셋을 가리키는 몬스터에게만 적용하고,
    /// 없거나 꺼져 있으면 지금처럼 보는 즉시 표적으로 삼는다.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyNoticeProfile", menuName = "UPlayGround/적/Notice Profile")]
    public sealed class EnemyNoticeProfileSO : ScriptableObject
    {
        [Tooltip("끄면 수치를 남겨 둔 채 즉시 감지로 돌아간다. 전후 비교용.")]
        public bool disabled;
        [Tooltip("정예에게도 적용할지 여부. 보스에게는 적용하지 않는다.")]
        public bool includeElite;

        [Header("알아보는 거리 (m)")]
        [Tooltip("선 자세를 알아보는 거리. 표적으로 삼는 거리는 여전히 프리팹의 감지 반경이 한계다.")]
        [Min(0f)] public float standingSight = 15f;
        [Tooltip("몸을 낮춘 자세를 알아보는 거리. 바닥에 비치는 시야의 길이이기도 하다.")]
        [Min(0f)] public float crouchingSight = 7f;

        [Header("발소리가 들리는 거리 (m)")]
        [Min(0f)] public float sprintNoise = 9f;
        [Min(0f)] public float runNoise = 5.5f;
        [Min(0f)] public float walkNoise = 2.8f;
        [Min(0f)] public float crouchNoise = 1.3f;
        [Min(0f)] public float stillNoise = 0.5f;
        [Tooltip("이 속도(m/s)부터 걷기 소리로 본다.")]
        [Min(0f)] public float walkSpeed = 0.4f;
        [Tooltip("이 속도(m/s)부터 달리기 소리로 본다.")]
        [Min(0f)] public float runSpeed = 4.2f;
        [Tooltip("이 속도(m/s)부터 질주 소리로 본다.")]
        [Min(0f)] public float sprintSpeed = 7.5f;

        [Header("낌새가 차는 빠르기 (초당)")]
        [Tooltip("감지 반경 바깥의 먼 모습")]
        [Min(0f)] public float farGain = 0.35f;
        [Tooltip("감지 반경 안에서 본 모습")]
        [Min(0f)] public float sightGain = 0.75f;
        [Min(0f)] public float middleGain = 1.5f;
        [Min(0f)] public float middleDistance = 8f;
        [Min(0f)] public float heardGain = 1.8f;
        [Min(0f)] public float nearGain = 4f;
        [Min(0f)] public float nearDistance = 4f;

        [Header("몸을 낮췄을 때 (초당)")]
        [Min(0f)] public float crouchFarGain = 0.38f;
        [Min(0f)] public float crouchMiddleGain = 0.85f;
        [Min(0f)] public float crouchMiddleDistance = 5f;
        [Min(0f)] public float crouchNearGain = 2.6f;
        [Min(0f)] public float crouchNearDistance = 2.4f;

        [Header("가라앉기와 확신")]
        [Min(0f)] public float decayPerSecond = 0.4f;
        [Tooltip("가려져 있어도 이 거리 안에서는 확신한다.")]
        [Min(0f)] public float closeDistance = 3.2f;
        [Tooltip("표적을 놓친 뒤 남는 낌새")]
        [Range(0f, 0.95f)] public float remainAfterLost = 0.6f;

        [Header("살피기")]
        [Tooltip("이만큼 차면 그쪽을 돌아본다.")]
        [Range(0.05f, 1f)] public float lookAmount = 0.3f;
        [Tooltip("이만큼 차면 살피러 온다.")]
        [Range(0.05f, 1f)] public float approachAmount = 0.55f;
        [Tooltip("돌아본 뒤 걸음을 떼기까지의 시간(초)")]
        [Min(0f)] public float approachDelay = 0.45f;
        [Tooltip("낌새를 챈 곳에서 이만큼 떨어져 멈춘다(m).")]
        [Min(0f)] public float approachStop = 2.2f;
        [Tooltip("제자리에서 이보다 먼 곳까지는 살피러 가지 않는다(m).")]
        [Min(0f)] public float approachLeash = 14f;
        [Tooltip("낌새가 끊긴 뒤에도 살피기를 이어 가는 시간(초)")]
        [Min(0f)] public float searchSeconds = 4f;

        [Header("몸을 낮췄을 때의 표시")]
        [Tooltip("바닥에 시야를 비추는 머티리얼. 비우면 바닥 표시를 하지 않는다.")]
        public Material sightMaterial;
        [Tooltip("머리 위에서 차오르는 표시. 비우면 머리 위 표시를 하지 않는다.")]
        public Sprite markSprite;
        [Min(0f)] public float displayDistance = 20f;

        public bool IsEnabled => !disabled;

        /// <summary>이 등급의 몬스터에게 적용하는지 반환한다.</summary>
        public bool AppliesTo(MonsterActorGrade grade)
            => grade is MonsterActorGrade.Normal or MonsterActorGrade.Weak
               || (includeElite && grade == MonsterActorGrade.Elite);

        /// <summary>자세와 빠르기로 발소리가 들리는 거리를 구한다.</summary>
        public float NoiseRadius(bool crouching, bool fighting, float speed)
        {
            if (fighting) return speed >= sprintSpeed ? sprintNoise : runNoise;
            if (speed < walkSpeed) return stillNoise;
            if (crouching) return crouchNoise;
            if (speed >= sprintSpeed) return sprintNoise;
            return speed >= runSpeed ? runNoise : walkNoise;
        }

        /// <summary>보이거나 들리는 동안 낌새가 차는 초당 양.</summary>
        public float GainPerSecond(float distance, bool crouching, bool heard, float detectionRadius)
        {
            if (crouching)
                return distance < crouchNearDistance ? crouchNearGain
                    : distance < crouchMiddleDistance ? crouchMiddleGain : crouchFarGain;
            if (distance < nearDistance) return nearGain;
            if (heard) return heardGain;
            if (distance < middleDistance) return middleGain;
            return distance <= detectionRadius ? sightGain : farGain;
        }
    }
}
