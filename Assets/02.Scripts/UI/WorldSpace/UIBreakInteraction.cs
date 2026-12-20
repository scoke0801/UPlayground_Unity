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
        [SerializeField] private InputGlyphDataSO _glyphData;
        private Image _ring, _button, _portrait, _arrow;
        private MonsterBreakGauge _gauge;
        private ActiveInputDevice _device;
        private GamepadBrand _brand;
        private bool _resolved;
        private float _start;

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
            _ring = MakeImage(transform, "Remaining", 100, 100);
            _ring.sprite = _ringSprite;
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.color = new Color(.4f, .95f, 1f);
            _button = MakeImage(transform, "Action", 64, 64);
            _portrait = MakeImage(transform, "Partner", 128, 96);
            _portrait.rectTransform.anchoredPosition = Vector2.left * 108;
            _arrow = MakeImage(transform, "Direction", 0, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                var line = MakeImage(_arrow.transform, "Edge", 20, 6).rectTransform;
                line.anchoredPosition = Vector2.up * (side * 6);
                line.localRotation = Quaternion.Euler(0, 0, -side * 40);
            }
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
            _resolved = false;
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

            _ring.fillAmount = _gauge != null ? _gauge.ExposureRemaining : 0f;
            var partner = _gauge != null ? _gauge.LinkPartner : null;
            _portrait.sprite = partner != null
                ? UISvc.Party?.GetCharacterDefinition(partner.CharacterType)?.ultimateFaceSprite : null;
            _portrait.enabled = _portrait.sprite != null;
            var input = Svc.Input;
            if (input != null && (!_resolved || _device != input.ActiveDevice || _brand != input.GamepadBrand))
            {
                _device = input.ActiveDevice;
                _brand = input.GamepadBrand;
                var result = InputGlyphResolver.Resolve(InputMapNames.PlayerAction, PlayerAction.Interact,
                    _device, _brand, _glyphData);
                _button.sprite = result.Parts[0].Sprite;
                _resolved = result.IsValid;
                _button.enabled = _button.sprite != null;
            }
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
            float margin = 90f * _parentCanvasRect.lossyScale.x;
            float ratio = Mathf.Max(Mathf.Abs(delta.x) / Mathf.Max(1, center.x - margin),
                Mathf.Abs(delta.y) / Mathf.Max(1, center.y - margin));
            bool outside = ratio > 1 || screenPos.z < 0f;
            _rect.position = center + (outside ? delta / Mathf.Max(.0001f, ratio) : delta);
            _portrait.rectTransform.anchoredPosition = Vector2.right * (delta.x < 0 ? 108 : -108);
            _arrow.gameObject.SetActive(outside);
            if (outside)
            {
                _arrow.rectTransform.anchoredPosition = delta.normalized * 66;
                _arrow.transform.right = delta;
            }
        }

        private void UpdatePulse(float unscaledTime)
        {
            float entry = Mathf.Clamp01(1 - (unscaledTime - _start) / .2f);

            // 히트스톱/일시정지(Time.timeScale)와 무관하게 항상 눈에 띄도록 unscaledTime 사용.
            float s = 1f + Mathf.Sin(unscaledTime * _pulseFrequency * Mathf.PI * 2f) * _pulseAmplitude;
            _rect.localScale = _baseScale * (s + .4f * entry * entry);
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
