using UnityEngine;

namespace UPlayGround.Data.UI
{
    /// <summary>화면 밖 적의 표시 범위와 위협 등급별 그림, 색상, 크기, 맥동을 설정한다.</summary>
    [CreateAssetMenu(fileName = "OffscreenThreatConfig", menuName = "UPlayGround/UI/Offscreen Threat Config")]
    public class OffscreenThreatConfigSO : ScriptableObject
    {
        [Header("표시 범위")]
        [Tooltip("이 거리(m)를 초과한 적은 인디케이터를 표시하지 않는다. 0 이하면 거리 제한 없음.")]
        public float maxDistance = 40f;

        [Tooltip("화면 중앙 기준 가상 원형 테두리의 반경(마커 컨테이너 로컬 단위). 마커는 이 원 위에 배치된다.")]
        public float ringRadius = 300f;

        [Tooltip("마커 화살표 스프라이트의 기본 향하는 방향 보정각(도). 스프라이트가 오른쪽(+X)을 향하면 0, 위(+Y)를 향하면 -90.")]
        public float markerForwardAngleOffset = 0f;

        [Header("등급: 일반 공격")]
        public Sprite attackImminentSprite;

        [Tooltip("일반 공격 그림에 곱할 색상. 흰색이면 원본 색상을 유지한다.")]
        public Color attackImminentColor = Color.white;

        [Tooltip("일반 공격 마커 크기 배율")]
        public float attackImminentScale = 1.2f;

        [Header("등급: 강한 공격")]
        public Sprite strongAttackSprite;

        [Tooltip("강한 공격 그림에 곱할 색상. 흰색이면 원본 색상을 유지한다.")]
        public Color strongAttackColor = Color.white;

        [Tooltip("강한 공격 마커 크기 배율")]
        public float strongAttackScale = 1.35f;

        [Tooltip("공격 중 마커 펄스 속도(회/초)")]
        public float pulseSpeed = 3f;

        [Tooltip("펄스의 최소 크기와 최대 크기 차이 (0.2 = 기준 크기의 ±10%)")]
        [Range(0f, 1f)]
        public float pulseAmount = 0.2f;

        [Header("등급: 인식만 (보조 표시)")]
        [Tooltip("공격 상태가 아니어도 플레이어를 인식한 적을 약하게 표시할지 여부")]
        public bool showDetectedOnly = true;

        public Sprite detectedSprite;

        [Tooltip("인식만 한 적의 그림에 곱할 색상과 불투명도")]
        public Color detectedColor = new Color(1f, 1f, 1f, 0.7f);

        [Tooltip("인식만 한 적의 마커 크기 배율")]
        public float detectedScale = 0.85f;
    }
}
