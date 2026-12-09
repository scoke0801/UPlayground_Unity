using UnityEngine;
using UPlayGround.Data.Path;

namespace UPlayGround.Data.Actor
{
    /// <summary>낙하 피해·추락 복귀·활공 경고의 수치를 소유한다.</summary>
    [CreateAssetMenu(fileName = "PlayerFallSettings", menuName = "UPlayGround/이동/낙하")]
    public sealed class PlayerFallSettingsSO : ScriptableObject
    {
        [Header("높이 피해 (낙하 시작 최고점 - 착지점, m)")]
        [Tooltip("이 높이까지는 피해가 없다. 2단 점프 최고 높이(약 2.7m)보다 충분히 커야 한다.")]
        [Min(0f)] public float safeHeight = 8f;
        [Tooltip("이 높이 이상은 치명 낙하로 보고 안전 지점으로 되돌린다.")]
        [Min(0f)] public float lethalHeight = 22f;
        [Tooltip("안전 높이를 막 넘었을 때의 피해 (최대 체력 비율).")]
        [Range(0f, 1f)] public float minDamageRatio = 0.1f;
        [Tooltip("치명 높이 직전의 피해 (최대 체력 비율).")]
        [Range(0f, 1f)] public float maxDamageRatio = 0.5f;

        [Header("복귀 페널티 (최대 체력 비율)")]
        [Tooltip("치명 낙하 복귀 시 피해. maxDamageRatio보다 작으면 더 높이 떨어지는 편이 이득이 된다.")]
        [Range(0f, 1f)] public float fatalReturnDamageRatio = 0.5f;
        [Tooltip("추락 구역·월드 밖에서 복귀할 때의 피해.")]
        [Range(0f, 1f)] public float voidReturnDamageRatio = 0.25f;

        [Header("추락 감지")]
        [Tooltip("착지하지 못하고 이만큼 떨어지면 구역 저작이 없어도 추락으로 처리한다. 아래가 수면이면 제외한다.")]
        [Min(1f)] public float voidDropHeight = 80f;
        [Tooltip("한 물리 스텝에 이보다 크게 이동하면 순간이동으로 보고 낙하 기록을 버린다.")]
        [Min(0.5f)] public float teleportStepDistance = 5f;

        [Header("안전 지점 기록")]
        [Min(0.02f)] public float safeRecordInterval = 0.2f;
        [Tooltip("사방 이 거리 안에 바닥이 있어야 안전 지점으로 기록한다(m). 절벽 끝으로 복귀하지 않게 한다.")]
        [Min(0f)] public float edgeMargin = 0.6f;
        [Tooltip("여유 거리에서 허용하는 바닥 높이 차(m).")]
        [Min(0.01f)] public float edgeMaxStep = 0.8f;

        [Header("복귀 연출 (초)")]
        [Min(0.01f)] public float coverSeconds = 0.25f;
        [Min(0f)] public float holdSeconds = 0.2f;
        [Min(0.01f)] public float revealSeconds = 0.35f;

        [Header("착지 피드백")]
        public CameraShakeIdType damageShakeKey = CameraShakeIdType.PlayerHeavyHit;

        [Header("활공 경고")]
        [Tooltip("활공 중 스태미나가 이 비율 이하이고 아래가 위험 높이면 경고한다.")]
        [Range(0f, 1f)] public float glideWarningStaminaRatio = 0.3f;

        private void OnValidate()
        {
            lethalHeight = Mathf.Max(lethalHeight, safeHeight + 0.1f);
            maxDamageRatio = Mathf.Max(maxDamageRatio, minDamageRatio);
            fatalReturnDamageRatio = Mathf.Max(fatalReturnDamageRatio, maxDamageRatio);
        }
    }
}
