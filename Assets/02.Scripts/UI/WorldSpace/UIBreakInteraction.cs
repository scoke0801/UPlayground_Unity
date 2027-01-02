using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.InputDefine;
using UPlayGround.UI.InputPrompt;
using UPlayGround;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 선택한 노출 대상의 남은 시간과 입력 그림을 표시하고 화면 밖에서는 방향을 가리킨다.
    /// </summary>
    public class UIBreakInteraction : MonoBehaviour, IActorBreakInteractionView
    {
        [Header("Anchor")]
        [Tooltip("Center 소켓 기준(소켓 없으면 루트 기준) 월드 오프셋.")]
        [SerializeField] private Vector3 _worldOffset = Vector3.zero;

        [Header("Pulse (선택)")]
        [Tooltip("주목도를 위한 스케일 펄스 진폭. 0이면 펄스 없음.")]
        [SerializeField] private float _pulseAmplitude = 0.12f;
        [Tooltip("스케일 펄스 주파수(Hz).")]
        [SerializeField] private float _pulseFrequency = 2.5f;

        private Transform     _target;
        private Transform     _socket;
        private Camera        _mainCamera;
        private RectTransform _rect;
        private RectTransform _parentCanvasRect;
        private CanvasGroup   _canvasGroup;
        private Vector3       _baseScale = Vector3.one;
        private bool          _isInitialized;
        private UIWorldSpaceHudLayer _owner;

        [SerializeField] private Sprite _ringSprite;
        private Image _ring, _emblem, _effect;
        private RectTransform _badge;
        private float _callRemaining;
        private RectTransform _arrow;
        private UIInputPromptIcon _button;
        private MonsterBreakGauge _gauge;
        private ActiveInputDevice _device;
        private float _start;
        private bool _call;
        private Sprite _breaker;
        private static readonly Color Jade = new Color32(98, 255, 226, 255);
        private static readonly Color Amber = new Color32(255, 200, 101, 255);

        /// <summary>부를 동료의 얼굴, 협공으로 일어날 효과, 남은 시간을 함께 보여 준다.</summary>
        internal void SetCallPortrait(Sprite face, Sprite effect, float remaining)
        {
            if (!_call) SetPrompt(true);
            _emblem.enabled = true;
            _emblem.sprite = face;
            _callRemaining = remaining;
            _effect.sprite = effect;
            if (_badge.gameObject.activeSelf != (bool)effect) _badge.gameObject.SetActive(effect);
        }

        private void SetPrompt(bool call)
        {
            _call = call;
            _device = Svc.Input?.ActiveDevice ?? ActiveInputDevice.KeyboardMouse;
            _button.SetAction(InputMapNames.PlayerAction, !call ? PlayerAction.Interact :
                _device == ActiveInputDevice.Gamepad ? PlayerAction.SuperJump : PlayerAction.BreakLink);
            _emblem.color = call ? Color.white : new Color32(255, 224, 163, 255);
            _emblem.rectTransform.sizeDelta = Vector2.one * (call ? 101 : 73);
            _emblem.rectTransform.anchoredPosition = Vector2.up * (call ? 3 : 6);
            _ring.color = call ? Jade : Amber;
            if (!call) _badge.gameObject.SetActive(false);
        }

        internal static Image MakeImage(Transform parent, string label, float width, float height)
        {
            var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _baseScale = _rect.localScale;
            _canvasGroup.blocksRaycasts = false;
            var theme = UIVisualThemeProvider.Current;
            _breaker = theme?.BreakIcon;
            var ink = MakeImage(transform, "Ink", 166, 166);
            ink.sprite = _ringSprite;
            ink.color = new Color(.12f, .1f, .08f, .92f);
            HudGoldTrim.Create(transform, HudGoldTrim.Shape.Track, Vector2.one * 124, Vector2.zero);
            _emblem = MakeImage(transform, "Emblem", 100, 100);
            _ring = MakeImage(transform, "Remaining", 128, 128);
            _ring.sprite = theme && theme.RevivalRing ? theme.RevivalRing : _ringSprite;
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = false;
            HudGoldTrim.Create(transform, HudGoldTrim.Shape.Ring, Vector2.one * 128, Vector2.zero);
            HudGoldTrim.Create(transform, HudGoldTrim.Shape.Knot, Vector2.one * 26, Vector2.up * 63);
            var key = new GameObject("Action", typeof(RectTransform)).GetComponent<RectTransform>();
            key.SetParent(transform, false);
            key.anchoredPosition = Vector2.down * 62;
            _button = key.gameObject.AddComponent<UIInputPromptIcon>();
            _button.StyleHud(52, 104);
            _arrow = HudGoldTrim.Create(transform, HudGoldTrim.Shape.Marker, Vector2.one * 34, Vector2.zero).rectTransform;
            // 아래쪽 입력 그림과 겹치지 않도록 얼굴의 오른쪽 위에 붙인다.
            var back = MakeImage(transform, "Effect", 70, 70);
            back.sprite = _ringSprite;
            back.color = new Color(.12f, .1f, .08f, .95f);
            _badge = back.rectTransform;
            _badge.anchoredPosition = new Vector2(52, 42);
            _effect = MakeImage(_badge, "Icon", 44, 44);
            HudGoldTrim.Create(_badge, HudGoldTrim.Shape.Ring, Vector2.one * 54, Vector2.zero);
            _badge.gameObject.SetActive(false);
        }

        public void Init(
            GameActor actor,
            Camera camera,
            RectTransform parentCanvasRect,
            UIWorldSpaceHudLayer owner)
        {
            _owner = owner;
            _start = Time.unscaledTime;
            _gauge = (actor as MonsterActor)?.BreakGauge;
            SetPrompt(false);
            _emblem.sprite = _breaker;
            _emblem.enabled = _breaker;
            _target = actor != null ? actor.transform : null;
            _socket = actor != null ? actor.GetSocket(ActorSocketType.Center) : null;

            _mainCamera       = camera;
            _parentCanvasRect = parentCanvasRect;

            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_rect != null) _rect.localScale = _baseScale;

            _isInitialized = true;
        }

        public bool ManagedLateTick(float deltaTime, float unscaledTime)
        {
            if (!_isInitialized) return false;

            // 타겟 소멸 시 자가 정리 (UIActorHpBar / UIDangerRing 패턴)
            if (_target == null)
            {
                Release();
                return false;
            }

            _ring.fillAmount = _call ? _callRemaining : _gauge != null ? _gauge.ExposureRemaining : 0f;
            if (_call && Svc.Input != null && _device != Svc.Input.ActiveDevice) SetPrompt(true);
            UpdatePosition();
            UpdatePulse(unscaledTime);
            return true;
        }

        private void UpdatePosition()
        {
            if (_mainCamera == null || _parentCanvasRect == null) return;

            Vector3 worldPos = (_socket != null ? _socket.position : _target.position) + _worldOffset;
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);

            Vector2 center = new Vector2(Screen.width, Screen.height) * .5f;
            Vector2 delta = (Vector2)screenPos - center;
            if (screenPos.z < 0f) delta = -delta;
            if (screenPos.z < 0f && delta.sqrMagnitude < .01f) delta = Vector2.down;
            float scale = _parentCanvasRect.lossyScale.x;
            float margin = 114f * scale;
            float ratio = Mathf.Max(Mathf.Abs(delta.x) / Mathf.Max(1, center.x - margin),
                Mathf.Abs(delta.y) / Mathf.Max(1, center.y - margin));
            bool outside = ratio > 1 || screenPos.z < 0f;
            // 두 안내가 동시에 떠도 대상 몸통을 비운다. 화면 가장자리에서는 두 칸을 함께 안쪽으로 민다.
            Vector2 anchor = center + (outside ? delta / Mathf.Max(.0001f, ratio) : delta);
            float offset = 148f * scale;
            float inset = Mathf.Min(center.x, margin + offset);
            anchor.x = Mathf.Clamp(anchor.x, inset, Screen.width - inset);
            anchor.x += _call ? -offset : offset;
            anchor.y = Mathf.Clamp(anchor.y + 68f * scale, margin, Screen.height - margin);
            _rect.position = anchor;
            _arrow.gameObject.SetActive(outside);
            if (outside)
            {
                _arrow.anchoredPosition = delta.normalized * 98;
                _arrow.right = delta;
            }
        }

        private void UpdatePulse(float unscaledTime)
        {
            if (UISvc.Settings?.Data?.reduceHudMotion == true)
            {
                _rect.localScale = _baseScale;
                return;
            }
            float entry = Mathf.Clamp01(1 - (unscaledTime - _start) / .2f);

            // 히트스톱/일시정지(Time.timeScale)와 무관하게 항상 눈에 띄도록 unscaledTime 사용.
            float s = 1f + Mathf.Sin(unscaledTime * _pulseFrequency * Mathf.PI * 2f) * _pulseAmplitude;
            _rect.localScale = _baseScale * (s + .16f * entry * entry);
        }

        public void Release()
        {
            if (!_isInitialized)
                return;

            _isInitialized = false;
            _target = null;
            _socket = null;
            _owner?.ReturnBreakInteractionToPool(this);
            _owner = null;
        }
    }
}
