using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    public class UIActorHpBar : MonoBehaviour, IActorHpBarView
    {
        [SerializeField] private Image _fillHpImage;
        [SerializeField] private Image _fillHpDelayImage;
        [SerializeField] private Image _fillPoiseImage;
        [SerializeField] private Image _fillPoiseDelayImage;
        [SerializeField] private Image _fillBreakGaugeImage;
        [SerializeField] private float _delayFillSpeed = 3f;
        [SerializeField] private TextMeshProUGUI _textHp;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private Animator _animator;
        [SerializeField] private Vector3 _worldOffset = new(0f, 1.2f, 0f);
        [SerializeField] private float _displayTime = 5f;
        [SerializeField] private float _hideAnimationDuration = 0.35f;

        private GameActor _actor;
        private EnemyDetection _detection;
        private Transform _headSocket;
        private Camera _mainCamera;
        private RectTransform _parentCanvasRect;
        private UIWorldSpaceHudLayer _owner;
        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private UIVisualThemeSO _theme;
        private Image _hpFrame, _hpTrack, _poiseTrack, _ink;
        private Image _elementFrame, _elementBack, _elementIcon;
        private Image _breakRim;
        private float _breakFlash;
        private float _lastDisplayedTime;
        private float _opacity;
        private bool _isBoss, _isInitialized, _usesBreakGauge;
        private static readonly Color Track = new Color32(17, 21, 32, 235);
        private static readonly Color Gold = new Color32(224, 183, 115, 255);

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            // 기존 애니메이터가 패널 크기와 위치를 덮어쓰므로 전체 표시 전환은 한 그룹에서 처리한다.
            if (_animator != null) _animator.enabled = false;
            if (_textHp != null) _textHp.gameObject.SetActive(false);

            _hpFrame = AddLayer(_rect, "HealthFrame");
            _hpFrame.transform.SetAsFirstSibling();
            _hpTrack = _fillHpImage.transform.parent.gameObject.AddComponent<Image>();
            _poiseTrack = _fillPoiseImage.transform.parent.gameObject.AddComponent<Image>();
            _hpTrack.color = _poiseTrack.color = Track;
            _hpTrack.raycastTarget = _poiseTrack.raycastTarget = false;
            _fillHpImage.color = new Color32(235, 32, 61, 255);
            _fillPoiseImage.color = new Color32(82, 220, 231, 255);
            _fillHpDelayImage.color = _fillPoiseDelayImage.color = new Color32(255, 209, 147, 255);

            _ink = AddLayer(_rect, "NameInk");
            _ink.transform.SetSiblingIndex(_levelText.transform.GetSiblingIndex());
            _levelText.enableAutoSizing = false;
            _levelText.textWrappingMode = TextWrappingModes.NoWrap;
            _levelText.overflowMode = TextOverflowModes.Ellipsis;
            _levelText.color = Color.white;

            // 기존 방패를 속성 문양으로 교체하고 브레이크 누적량은 마름모 테두리로 보인다.
            var panel = (RectTransform)_fillBreakGaugeImage.transform.parent;
            _elementIcon = panel.Find("breakIcon").GetComponent<Image>();
            _elementIcon.preserveAspect = true;
            _elementFrame = AddLayer(panel, "ElementFrame");
            _elementFrame.transform.SetAsFirstSibling();
            _breakRim = AddLayer(panel, "BreakRim");
            _breakRim.transform.SetAsFirstSibling();
            _breakRim.enabled = false;
            _elementBack = AddLayer(panel, "ElementBack");
            _elementIcon.transform.SetAsLastSibling();
            _fillBreakGaugeImage.sprite = _fillHpImage.sprite;
            _fillBreakGaugeImage.color = new Color32(255, 198, 56, 255);
            _breakRim.rectTransform.localRotation = _elementFrame.rectTransform.localRotation = _elementBack.rectTransform.localRotation =
                _fillBreakGaugeImage.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static Image AddLayer(RectTransform parent, string name)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(Image));
            layer.layer = parent.gameObject.layer;
            layer.transform.SetParent(parent, false);
            var image = layer.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        public void Init(GameActor actor, Camera targetCamera, RectTransform parentCanvasRect, UIWorldSpaceHudLayer owner)
        {
            _owner = owner;
            _actor = actor;
            _mainCamera = targetCamera;
            _parentCanvasRect = parentCanvasRect;
            var monster = actor as MonsterActor;
            _detection = monster != null ? monster.Detection : null;
            _isBoss = monster != null && monster.Grade == MonsterActorGrade.Boss;
            _usesBreakGauge = monster != null && monster.BreakGauge != null && monster.BreakGauge.UseBreakGauge;
            _headSocket = _isBoss ? null : actor.GetSocket(ActorSocketType.UI_HpBar);
            _theme = UIVisualThemeProvider.Current;
            Layout(monster != null ? monster.Level : 1, actor.Definition?.displayName);
            RefreshElement(actor.CurrentElement);
            actor.ElementChanged += RefreshElement;
            _fillHpImage.fillAmount = _fillHpDelayImage.fillAmount = 1f;
            _fillPoiseImage.fillAmount = _fillPoiseDelayImage.fillAmount = 1f;
            _poiseTrack.gameObject.SetActive(false);
            _fillBreakGaugeImage.fillAmount = 0f;
            SetBreakGaugeEmptyUiActive(false);
            _lastDisplayedTime = Time.time;
            _opacity = _canvasGroup.alpha = 0f;
            _isInitialized = true;
        }

        private void Layout(int level, string displayName)
        {
            float width = _isBoss ? (_theme?.BossWidth ?? 664f) : (_theme?.EnemyWidth ?? 292f);
            float icon = _isBoss ? 52f : 44f;
            float bar = width - icon - 4f;
            float x = (width - bar) * .5f;
            float h = _isBoss ? 12f : 8f;
            float small = _isBoss ? 5f : 4f;
            float secondary = _isBoss ? bar : bar * .75f;
            float y = -h * .5f - 4f - small * .5f;
            _rect.sizeDelta = new Vector2(width, _isBoss ? 80f : 64f);
            _rect.anchorMin = _rect.anchorMax = new Vector2(.5f, _isBoss ? 1f : .5f);
            _hpFrame.color = _isBoss ? Gold : Track;
            Place(_hpFrame.rectTransform, x, 0, bar + 2, h + 2);
            Place(_hpTrack.rectTransform, x, 0, bar, h);
            Place(_fillHpImage.rectTransform, 0, 0, bar - 2, h - 2);
            Place(_fillHpDelayImage.rectTransform, 0, 0, bar - 2, h - 2);
            Place(_poiseTrack.rectTransform, x - (bar - secondary) * .5f, y, secondary, small + 2);
            Place(_fillPoiseImage.rectTransform, 0, 0, secondary - 2, small);
            Place(_fillPoiseDelayImage.rectTransform, 0, 0, secondary - 2, small);

            _levelText.fontSize = _isBoss ? (_theme?.BodySize ?? 24f) : (_theme?.LabelSize ?? 20f);
            _levelText.alignment = TextAlignmentOptions.Center;
            _levelText.text = string.IsNullOrWhiteSpace(displayName) ? $"Lv.{level}" : $"Lv.{level}  {displayName}";
            float inkPadding = _theme?.NameInkPadding ?? 96f;
            float inkRatio = _isBoss ? (_theme?.BossNameInkRatio ?? .85f) : (_theme?.EnemyNameInkRatio ?? 1f);
            float labelWidth = Mathf.Min(bar - 10, _levelText.preferredWidth + 6);
            float inkWidth = Mathf.Max(labelWidth + inkPadding, bar * inkRatio);
            float labelY = _isBoss ? 26 : 21;
            Place(_levelText.rectTransform, x, labelY, labelWidth, _levelText.fontSize + 10);
            _ink.sprite = _theme?.HudInkHeader;
            _ink.type = Image.Type.Sliced;
            _ink.color = _ink.sprite != null ? new Color(1, 1, 1, _theme.HudInkOpacity) : Track;
            Place(_ink.rectTransform, x, labelY, inkWidth, _levelText.fontSize + 12);

            float left = (icon - width) * .5f;
            float side = icon * .7071f;
            Place((RectTransform)_elementIcon.transform.parent, left, 0, icon, icon);
            Place(_elementFrame.rectTransform, 0, 0, side, side);
            Place(_breakRim.rectTransform, 0, 0, side + 4, side + 4);
            Place(_fillBreakGaugeImage.rectTransform, 0, 0, side, side);
            Place(_elementBack.rectTransform, 0, 0, side - 4, side - 4);
            Place(_elementIcon.rectTransform, 0, 0, icon * .55f, icon * .55f);
        }

        private void RefreshElement(CombatElement element)
        {
            Color tint = UICombatElementDisplay.Color(element);
            _elementBack.color = Color.Lerp(Track, tint, .32f);
            _elementIcon.sprite = _theme?.EnemyElement(element);
            _elementIcon.enabled = _elementIcon.sprite != null;
            _elementIcon.color = Color.Lerp(tint, Color.white, .65f);
        }

        internal bool OccupiesBossRow => _isBoss && _opacity > 0f;

        internal bool ManagedLateTick(float unscaledDeltaTime, int bossRow)
        {
            if (!_isInitialized || _actor == null)
            {
                Release();
                return false;
            }

            bool visible = _actor.isActiveAndEnabled && (_detection != null
                ? _detection.isActiveAndEnabled && _detection.HasTarget
                : Time.time <= _lastDisplayedTime + _displayTime);
            if (!visible && _opacity <= 0) return true;
            float duration = visible ? (_theme?.FocusDuration ?? .1f) : _hideAnimationDuration;
            _opacity = Mathf.MoveTowards(_opacity, visible ? 1f : 0f, unscaledDeltaTime / Mathf.Max(.01f, duration));
            _canvasGroup.alpha = _opacity;
            if (_opacity <= 0) return true;

            if (_isBoss)
            {
                float top = Mathf.Max(_theme?.BossTop ?? 32f, UIFrameRateDisplay.OccupiedTop + 8f);
                _rect.anchoredPosition = new Vector2(0, -top - 40f - bossRow * 84f);
            }
            else
            {
                Vector3 world = _headSocket != null ? _headSocket.position : _actor.transform.position + _worldOffset;
                Vector3 screen = _mainCamera != null ? _mainCamera.WorldToScreenPoint(world) : Vector3.zero;
                if (screen.z <= 0f) _canvasGroup.alpha = 0f;
                else if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_parentCanvasRect, screen, null, out var point))
                    _rect.anchoredPosition = point;
            }

            float step = unscaledDeltaTime * _delayFillSpeed;
            if (_breakFlash > 0f)
            {
                _breakFlash = Mathf.MoveTowards(_breakFlash, 0f, unscaledDeltaTime / (_theme?.BloomDuration ?? .42f));
                _breakRim.color = Color.Lerp(_fillBreakGaugeImage.color, Color.white, _breakFlash * _breakFlash);
            }
            _fillHpDelayImage.fillAmount = Mathf.MoveTowards(_fillHpDelayImage.fillAmount, _fillHpImage.fillAmount, step);
            _fillPoiseDelayImage.fillAmount = Mathf.MoveTowards(_fillPoiseDelayImage.fillAmount, _fillPoiseImage.fillAmount, step);
            return true;
        }

        public void UpdateHealth(float current, float max)
        {
            float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0f;
            _fillHpImage.fillAmount = ratio;
            if (ratio > _fillHpDelayImage.fillAmount)
                _fillHpDelayImage.fillAmount = ratio;
            _lastDisplayedTime = Time.time;
        }

        public void UpdatePoise(float current, float max)
        {
            float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0f;
            _fillPoiseImage.fillAmount = ratio;
            if (!_poiseTrack.gameObject.activeSelf || ratio > _fillPoiseDelayImage.fillAmount)
                _fillPoiseDelayImage.fillAmount = ratio;
            _poiseTrack.gameObject.SetActive(max > 0 && (_isBoss || ratio < 1f));
        }

        public void UpdateBreakGauge(float current, float max)
        {
            _fillBreakGaugeImage.fillAmount = _usesBreakGauge && max > 0 ? 1f - Mathf.Clamp01(current / max) : 0f;
        }

        public void SetBreakGaugeEmptyUiActive(bool active)
        {
            // 노출 타이머가 매 프레임 같은 상태를 보내므로 진입 시에만 강조한다.
            if (active && _breakRim.enabled) return;
            _breakRim.enabled = active;
            _breakRim.color = Color.white;
            _breakFlash = active ? 1f : 0f;
            _elementFrame.color = active ? Track : (_isBoss ? Gold : new Color32(168, 180, 195, 255));
            _elementFrame.rectTransform.sizeDelta = _fillBreakGaugeImage.rectTransform.sizeDelta
                + (active ? Vector2.one * 2f : Vector2.zero);
        }

        private void OnDestroy() => DetachActor();

        private void DetachActor()
        {
            if (_actor != null) _actor.ElementChanged -= RefreshElement;
            _actor = null;
            _headSocket = null;
            _detection = null;
        }

        public void Release()
        {
            if (!_isInitialized) return;
            _isInitialized = false;
            DetachActor();
            _owner?.ReturnHpBarToPool(this);
            _owner = null;
        }
    }
}
