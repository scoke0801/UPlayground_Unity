using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using Shape = UPlayGround.UI.HudGoldTrim.Shape;

namespace UPlayGround.UI.InputPrompt
{
    public enum DevicePromptFilter
    {
        Any,
        GamepadOnly,
        KeyboardMouseOnly,
    }

    /// <summary>장치 필터가 현재 활성 입력 장치에 해당하는지 판정한다.</summary>
    public static class DevicePromptFilterExtensions
    {
        public static bool Matches(this DevicePromptFilter filter, ActiveInputDevice device)
        {
            return filter switch
            {
                DevicePromptFilter.GamepadOnly => device == ActiveInputDevice.Gamepad,
                DevicePromptFilter.KeyboardMouseOnly => device == ActiveInputDevice.KeyboardMouse,
                _ => true,
            };
        }
    }

    /// <summary>
    /// 한 액션의 입력 키를 키캡 글리프(또는 폴백 텍스트)로 표시하는 위젯.
    ///
    /// - 단일 키(대부분): 인스펙터의 Image(+선택적 폴백 Label)에 그린다. 무설정 동작.
    /// - 콤보(복합 바인딩, 예: Dodge = L1+R1): 콤보 컨테이너/템플릿이 지정돼 있으면 파트별로
    ///   "L1 + R1"처럼 여러 글리프를 그린다. 미지정 시 전체 조합을 폴백 텍스트로 표시한다.
    ///
    /// 활성 디바이스(키보드+마우스 ↔ 게임패드) 또는 게임패드 브랜드 전환 시
    /// IInputService.OnActiveDeviceChanged를 받아 자동으로 글리프를 교체한다. (요구사항 1·2 + Phase 3)
    /// </summary>
    public class UIInputPromptIcon : MonoBehaviour
    {
        [Header("표시할 액션")]
        [SerializeField] private string _mapName = InputMapNames.PlayerAction;
        [SerializeField] private string _actionName = PlayerAction.Interact;

        [Header("데이터")]
        [SerializeField] private InputGlyphDataSO _glyphData;

        [Header("단일 키 렌더 타깃")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _fallbackLabel; // 스프라이트 미등록 시 표시(선택)

        [Header("콤보(복합 바인딩) 렌더 — 선택")]
        [Tooltip("파트 항목이 배치될 컨테이너(HorizontalLayoutGroup 권장)")]
        [SerializeField] private Transform _comboContainer;
        [Tooltip("파트 1개를 표시하는 템플릿. 비활성 자식으로 두면 복제해 사용한다.")]
        [SerializeField] private UIInputPromptGlyphItem _comboItemTemplate;

        [Header("표시 조건")]
        [Tooltip("활성 장치에 이 액션의 바인딩이 없으면 표시 루트를 숨긴다.")]
        [SerializeField] private bool _hideWhenUnbound = true;
        [SerializeField] private DevicePromptFilter _deviceFilter = DevicePromptFilter.Any;
        [Tooltip("비워 두면 렌더 타깃만 숨긴다. 자기 오브젝트가 아닌 별도 자식을 권장한다.")]
        [SerializeField] private GameObject _visibilityRoot;

        // OnDisable에서 안전하게 구독 해제하기 위해 캐시. (Instance getter는 null이면 새로 생성하므로 직접 호출 금지)
        private IInputService _inputManager;
        private string _sharedModifier;
        private bool _showModifierOnly;
        private RectTransform _keys;
        internal float HudWidth { get; private set; }
        private float _capHeight, _capWidth;
        private readonly List<(HudGoldTrim cap, TMP_Text label)> _caps = new();

        internal void StyleHud(float height, float maxWidth)
        {
            _capHeight = height;
            _capWidth = maxWidth;
            if (!_keys)
            {
                // 기술 전환 안내는 이미 키가 생성된 슬롯을 복제할 수 있다.
                _keys = transform.Find("HudKeys") as RectTransform;
                if (!_keys)
                {
                    _keys = new GameObject("HudKeys", typeof(RectTransform)).GetComponent<RectTransform>();
                    _keys.SetParent(transform, false);
                }
                foreach (Transform child in _keys)
                    _caps.Add((child.GetComponent<HudGoldTrim>(), child.GetComponentInChildren<TMP_Text>(true)));
                _keys.gameObject.SetActive(false);
            }
            Refresh();
        }

        private void AddCap(bool separator)
        {
            var cap = HudGoldTrim.Create(_keys, separator ? Shape.Plus : Shape.Key, Vector2.zero, Vector2.zero);
            TMP_Text label = null;
            if (!separator)
            {
                label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                label.transform.SetParent(cap.transform, false);
                label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = HudGoldTrim.Ivory;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 6;
            }
            _caps.Add((cap, label));
        }

        private static (Shape shape, string label) Describe(in GlyphPart part, GamepadBrand brand)
        {
            bool ps = brand == GamepadBrand.PlayStation;
            bool ns = brand == GamepadBrand.Switch;
            string path = part.ControlPath?.ToLowerInvariant();
            if (path != null && !path.StartsWith("<gamepad>/", System.StringComparison.Ordinal)
                && InputGlyphResolver.IsGamepadPath(path))
            {
                int slash = path.IndexOf('/');
                if (slash > 0) path = "<gamepad>" + path.Substring(slash);
            }
            return path switch
            {
                "<keyboard>/uparrow" => (Shape.ArrowUp, null),
                "<keyboard>/rightarrow" => (Shape.ArrowRight, null),
                "<keyboard>/downarrow" => (Shape.ArrowDown, null),
                "<keyboard>/leftarrow" => (Shape.ArrowLeft, null),
                "<keyboard>/escape" => (Shape.Key, "Esc"),
                "<keyboard>/ctrl" or "<keyboard>/leftctrl" or "<keyboard>/rightctrl" => (Shape.Key, "Ctrl"),
                "<mouse>/leftbutton" => (Shape.LeftMouse, null),
                "<mouse>/rightbutton" => (Shape.RightMouse, null),
                "<mouse>/middlebutton" or "<mouse>/presswheel" => (Shape.WheelPress, null),
                "<mouse>/scroll/up" or "<mouse>/scrollup" => (Shape.WheelUp, null),
                "<mouse>/scroll/down" or "<mouse>/scrolldown" => (Shape.WheelDown, null),
                "<mouse>/scroll" or "<mouse>/scroll/y" => (Shape.WheelScroll, null),
                "<mouse>/delta" or "<mouse>/position" => (Shape.MouseMove, null),
                "<mouse>/backbutton" => (Shape.MouseBack, null),
                "<mouse>/forwardbutton" => (Shape.MouseForward, null),
                "<gamepad>/dpad" => (Shape.Dpad, null),
                "<gamepad>/start" or "<gamepad>/startbutton" => (Shape.Key, ps ? "Options" : ns ? "+" : "Menu"),
                "<gamepad>/select" or "<gamepad>/selectbutton" => (Shape.Key, ps ? "Share" : ns ? "-" : "View"),
                "<gamepad>/touchpadbutton" => (Shape.Key, "Pad"),
                "<gamepad>/lefttrigger" => (Shape.Trigger, ps ? "L2" : ns ? "ZL" : "LT"),
                "<gamepad>/righttrigger" => (Shape.Trigger, ps ? "R2" : ns ? "ZR" : "RT"),
                "<gamepad>/leftshoulder" => (Shape.Shoulder, ps ? "L1" : ns ? "L" : "LB"),
                "<gamepad>/rightshoulder" => (Shape.Shoulder, ps ? "R1" : ns ? "R" : "RB"),
                "<gamepad>/buttonwest" => ps ? (Shape.Square, null) : (Shape.Button, ns ? "Y" : "X"),
                "<gamepad>/buttonnorth" => ps ? (Shape.Triangle, null) : (Shape.Button, ns ? "X" : "Y"),
                "<gamepad>/buttoneast" => ps ? (Shape.Circle, null) : (Shape.Button, ns ? "A" : "B"),
                "<gamepad>/buttonsouth" => ps ? (Shape.Cross, null) : (Shape.Button, ns ? "B" : "A"),
                "<gamepad>/dpad/up" => (Shape.Up, null),
                "<gamepad>/dpad/right" => (Shape.Right, null),
                "<gamepad>/dpad/down" => (Shape.Down, null),
                "<gamepad>/dpad/left" => (Shape.Left, null),
                "<gamepad>/leftstickpress" or "<gamepad>/leftstickbutton" or "<gamepad>/l3" => (Shape.StickPress, "L3"),
                "<gamepad>/rightstickpress" or "<gamepad>/rightstickbutton" or "<gamepad>/r3" => (Shape.StickPress, "R3"),
                "<gamepad>/leftstick" => (Shape.StickMove, "L"),
                "<gamepad>/rightstick" => (Shape.StickMove, "R"),
                "<gamepad>/leftstick/up" => (Shape.StickUp, "L"),
                "<gamepad>/leftstick/right" => (Shape.StickRight, "L"),
                "<gamepad>/leftstick/down" => (Shape.StickDown, "L"),
                "<gamepad>/leftstick/left" => (Shape.StickLeft, "L"),
                "<gamepad>/rightstick/up" => (Shape.StickUp, "R"),
                "<gamepad>/rightstick/right" => (Shape.StickRight, "R"),
                "<gamepad>/rightstick/down" => (Shape.StickDown, "R"),
                "<gamepad>/rightstick/left" => (Shape.StickLeft, "R"),
                "<gamepad>/leftstick/x" => (Shape.StickX, "L"),
                "<gamepad>/leftstick/y" => (Shape.StickY, "L"),
                "<gamepad>/rightstick/x" => (Shape.StickX, "R"),
                "<gamepad>/rightstick/y" => (Shape.StickY, "R"),
                _ => (Shape.Key, part.Text)
            };
        }

        private void DrawHudKey(in InputGlyphResult result, GamepadBrand brand)
        {
            if (_iconImage) _iconImage.enabled = false;
            if (_fallbackLabel) _fallbackLabel.enabled = false;
            if (_comboContainer) _comboContainer.gameObject.SetActive(false);
            _keys.gameObject.SetActive(true);
            int count = _showModifierOnly && result.Count == 2 ? 1 : result.Count;
            int length = count * 2 - 1;
            while (_caps.Count < length) AddCap(_caps.Count % 2 != 0);
            float gap = _capHeight * .12f;
            float width = 0;
            for (int i = 0; i < _caps.Count; i++)
            {
                var (cap, label) = _caps[i];
                cap.gameObject.SetActive(i < length);
                if (i >= length) continue;
                float h = _capHeight;
                float w;
                if (!label)
                {
                    w = h *= .34f;
                }
                else
                {
                    var (shape, text) = Describe(result.Parts[i / 2], brand);
                    cap.SetKeyShape(shape);
                    label.enabled = text != null;
                    w = shape switch
                    {
                        Shape.LeftMouse or Shape.RightMouse or >= Shape.WheelPress and <= Shape.MouseForward => h * .74f,
                        Shape.Trigger or Shape.Shoulder => h * 1.34f,
                        _ => h
                    };
                    if (text != null)
                    {
                        label.text = text;
                        label.fontSizeMax = label.fontSize = h * (shape switch
                        {
                            Shape.StickPress => .52f,
                            >= Shape.StickMove and <= Shape.StickY => .48f,
                            _ => .72f
                        });
                        if (shape == Shape.Key)
                            w = Mathf.Clamp(label.GetPreferredValues(text).x + h * .38f, h, _capWidth);
                        label.rectTransform.sizeDelta = new Vector2(w - 6, h - 2);
                    }
                }
                cap.rectTransform.sizeDelta = new Vector2(w, h);
                cap.rectTransform.anchoredPosition = Vector2.right * (width + w * .5f);
                width += w + gap;
            }
            width -= gap;
            // 조합 전체를 함께 축소해 양쪽 키의 높이와 간격을 유지한다.
            _keys.sizeDelta = Vector2.zero;
            float scale = Mathf.Min(1, _capWidth / width);
            _keys.localScale = Vector3.one * scale;
            HudWidth = width * scale;
            _keys.anchoredPosition = Vector2.left * (HudWidth * .5f);
        }
        private readonly List<UIInputPromptGlyphItem> _comboPool = new();
        public bool IsVisible { get; private set; }

        private void Awake()
        {
            // 템플릿 자신은 표시되지 않도록 비활성화(복제본만 켠다).
            // 단, 프리팹 에셋이 할당된 경우 에셋을 건드리지 않도록 씬 인스턴스일 때만 처리.
            if (_comboItemTemplate != null && _comboItemTemplate.gameObject.scene.IsValid())
                _comboItemTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _inputManager = Svc.Input;
            if (_inputManager != null)
            {
                _inputManager.OnActiveDeviceChanged += OnDeviceChanged;
                _inputManager.OnBindingsChanged += Refresh;
                _inputManager.OnBindingStructureChanged += Refresh;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (_inputManager != null)
            {
                _inputManager.OnActiveDeviceChanged -= OnDeviceChanged;
                _inputManager.OnBindingsChanged -= Refresh;
                _inputManager.OnBindingStructureChanged -= Refresh;
                _inputManager = null;
            }
        }

        private void OnDeviceChanged(ActiveInputDevice device) => Refresh();

        /// <summary>
        /// 표시할 액션을 런타임에 바꾸고 즉시 갱신한다.
        /// </summary>
        public void SetAction(string mapName, string actionName) => SetAction(mapName, actionName, null);

        public void SetAction(string mapName, string actionName, string sharedModifier)
        {
            _sharedModifier = sharedModifier;
            _mapName = mapName;
            _actionName = actionName;
            Refresh();
        }

        public void SetDisplayCondition(
            DevicePromptFilter deviceFilter,
            bool hideWhenUnbound = true)
        {
            _deviceFilter = deviceFilter;
            _hideWhenUnbound = hideWhenUnbound;
            Refresh();
        }

        internal void SetModifierOnly(bool modifierOnly)
        {
            _showModifierOnly = modifierOnly;
            Refresh();
        }

        public void Refresh()
        {
            if (_inputManager == null)
                _inputManager = Svc.Input;

            if (_inputManager == null)
                return;

            var device = _inputManager.ActiveDevice;
            var brand = _inputManager.GamepadBrand;
            var result = InputGlyphResolver.ResolveAction(
                _inputManager.GetAction(_mapName, _actionName), device, brand, _glyphData, _actionName,
                _sharedModifier == null ? null : _inputManager.GetAction(_mapName, _sharedModifier));
            bool matchesDevice = _deviceFilter.Matches(device);
            bool visible = matchesDevice && (result.IsValid || !_hideWhenUnbound);
            if (_keys && (!visible || !result.IsValid)) _keys.gameObject.SetActive(false);
            SetVisible(visible);
            if (!visible)
                return;

            if (_keys && result.IsValid)
            {
                DrawHudKey(result, brand);
                return;
            }

            bool canRenderCombo = result.Count > 1 && _comboContainer != null && _comboItemTemplate != null;
            if (_showModifierOnly && result.Count == 2)
                RenderSingle(result.Primary);
            else if (canRenderCombo)
                RenderCombo(result.Parts);
            else if (result.Count > 1 && _fallbackLabel != null)
                RenderComboFallback(result);
            else
                RenderSingle(result.Count > 0 ? result.Primary : GlyphPart.TextOnly(_actionName));
        }

        private void SetVisible(bool visible)
        {
            IsVisible = visible;

            // 자기 오브젝트를 끄면 장치 변경 이벤트를 받지 못해 다시 나타날 수 없다.
            if (_visibilityRoot != null && _visibilityRoot != gameObject)
            {
                _visibilityRoot.SetActive(visible);
                return;
            }

            if (!visible)
            {
                if (_iconImage != null) _iconImage.enabled = false;
                if (_fallbackLabel != null) _fallbackLabel.enabled = false;
                if (_comboContainer != null) _comboContainer.gameObject.SetActive(false);
            }
        }

        private void RenderSingle(in GlyphPart part)
        {
            if (_comboContainer != null)
                _comboContainer.gameObject.SetActive(false);

            bool hasSprite = part.HasSprite;

            if (_iconImage != null)
            {
                _iconImage.enabled = hasSprite;
                if (hasSprite)
                    _iconImage.sprite = part.Sprite;
            }

            if (_fallbackLabel != null)
            {
                _fallbackLabel.enabled = !hasSprite;
                if (!hasSprite)
                    _fallbackLabel.text = part.Text;
            }
        }

        private void RenderCombo(IReadOnlyList<GlyphPart> parts)
        {
            // 단일 렌더 타깃은 끄고 콤보 컨테이너를 켠다.
            if (_iconImage != null) _iconImage.enabled = false;
            if (_fallbackLabel != null) _fallbackLabel.enabled = false;
            _comboContainer.gameObject.SetActive(true);

            EnsurePool(parts.Count);

            for (int i = 0; i < _comboPool.Count; i++)
            {
                if (i < parts.Count)
                {
                    _comboPool[i].gameObject.SetActive(true);
                    _comboPool[i].Set(parts[i], showSeparator: i > 0);
                }
                else
                {
                    _comboPool[i].gameObject.SetActive(false);
                }
            }
        }

        private void RenderComboFallback(in InputGlyphResult result)
        {
            if (_comboContainer != null)
                _comboContainer.gameObject.SetActive(false);
            if (_iconImage != null)
                _iconImage.enabled = false;

            _fallbackLabel.enabled = true;
            _fallbackLabel.text = result.GetDisplayText(" + ");
        }

        private void EnsurePool(int count)
        {
            while (_comboPool.Count < count)
            {
                var item = Instantiate(_comboItemTemplate, _comboContainer);
                _comboPool.Add(item);
            }
        }
    }
}
