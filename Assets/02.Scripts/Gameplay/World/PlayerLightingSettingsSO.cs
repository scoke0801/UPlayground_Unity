using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>플레이어의 저조도 응답과 피부의 기준 조명.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/월드/플레이어 조명")]
    public sealed class PlayerLightingSettingsSO : ScriptableObject
    {
        [Range(.1f, 1.5f), InspectorName("저조도 시작 휘도")] public float threshold = .78f;
        [Range(.05f, 1f), InspectorName("휘도 전환 폭")] public float softness = .52f;
        [Range(0f, .5f), InspectorName("확산 보조광")] public float fill = .105f;
        [Range(0f, 1f), InspectorName("고유색 보존")] public float preservation = .8f;
        [Range(0f, .25f), InspectorName("따뜻한 반사광")] public float bounce = .07f;
        [Range(0f, 1f), InspectorName("야간 음영 강도")] public float shadow = .92f;
        [Range(0f, .4f), InspectorName("홍채 반사")] public float eye = .16f;
        [Range(0f, .12f), InspectorName("모발 반사")] public float hair = .058f;

        [Header("피부 기준광")]
        [Range(0f, 1f), InspectorName("기준광 비율")] public float skinPreservation;
        [InspectorName("광원을 향하는 월드 방향")] public Vector3 skinDirection = Vector3.up;
        [InspectorName("직접광 (선형 RGB)")] public Vector3 skinDirect = Vector3.one;
        [InspectorName("환경광 (선형 RGB)")] public Vector3 skinAmbient;
    }
}
