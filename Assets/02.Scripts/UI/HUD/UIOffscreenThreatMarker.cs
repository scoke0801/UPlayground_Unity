using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.UI;

namespace UPlayGround.UI
{
    /// <summary>화면 밖 적의 인식 및 공격 상태를 구분한다.</summary>
    public enum OffscreenThreatLevel
    {
        Detected,
        Attack,
        StrongAttack
    }

    /// <summary>화면 밖 적 한 명의 방향과 위협 등급을 표시하는 재사용 마커다.</summary>
    public class UIOffscreenThreatMarker : MonoBehaviour
    {
        [SerializeField] private Image _arrow;

        private RectTransform _rect;
        private float _pulseTimer;

        public RectTransform Rect => _rect != null ? _rect : (_rect = (RectTransform)transform);

        /// <summary>표시할 프레임에 방향과 등급별 그림, 크기, 맥동을 함께 갱신한다.</summary>
        public void Apply(Vector2 anchoredPos, float angleDeg, OffscreenThreatLevel level, OffscreenThreatConfigSO config)
        {
            var (sprite, color, scale) = level switch
            {
                OffscreenThreatLevel.StrongAttack => (config.strongAttackSprite, config.strongAttackColor, config.strongAttackScale),
                OffscreenThreatLevel.Attack => (config.attackImminentSprite, config.attackImminentColor, config.attackImminentScale),
                _ => (config.detectedSprite, config.detectedColor, config.detectedScale)
            };

            Rect.anchoredPosition = anchoredPos;
            if (_arrow != null)
            {
                _arrow.overrideSprite = sprite;
                _arrow.color = color;
                _arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            // 풀에서 꺼낸 첫 프레임부터 현재 등급의 크기를 사용하고 히트스톱 중에도 맥동한다.
            if (level != OffscreenThreatLevel.Detected && config.pulseAmount > 0f && config.pulseSpeed > 0f)
            {
                scale *= 1f + Mathf.Sin(_pulseTimer * Mathf.PI * 2f) * config.pulseAmount * 0.5f;
                _pulseTimer += Time.unscaledDeltaTime * config.pulseSpeed;
            }
            else
            {
                _pulseTimer = 0f;
            }

            Rect.localScale = Vector3.one * scale;
        }

        /// <summary>숨긴 마커를 재사용할 때 이전 공격의 맥동을 이어받지 않도록 한다.</summary>
        public void SetActiveMarker(bool active)
        {
            if (gameObject.activeSelf == active)
                return;

            if (!active)
                _pulseTimer = 0f;
            gameObject.SetActive(active);
        }
    }
}
