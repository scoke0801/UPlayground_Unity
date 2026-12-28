using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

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
        private Image _leftKey, _rightKey;
        private bool _compactPair;

        private HudGoldTrim _cap;
        private TMP_Text _capText;
        private float _capHeight, _capWidth;

        internal void StyleHud(float height, float maxWidth)
        {
            _capHeight = height;
            _capWidth = maxWidth;
            // 기술 전환과 구조 안내는 이미 꾸민 키를 복제할 수 있다.
            var existing = transform.Find("HudKey");
            if (existing)
            {
                _cap = existing.GetComponent<HudGoldTrim>();
                _capText = existing.GetComponentInChildren<TMP_Text>(true);
            }
            else
            {
                _cap = HudGoldTrim.Create(transform, HudGoldTrim.Shape.Key, Vector2.one * height, Vector2.zero);
                _cap.name = "HudKey";
                _capText = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                _capText.transform.SetParent(_cap.transform, false);
                _capText.raycastTarget = false;
                _capText.alignment = TextAlignmentOptions.Midline;
                _capText.color = HudGoldTrim.Ivory;
                _capText.textWrappingMode = TextWrappingModes.NoWrap;
                _capText.enableAutoSizing = true;
                _capText.fontSizeMin = 6;
            }
            _capText.fontSizeMax = height * .72f;
            Refresh();
        }

        private void DrawHudKey(in InputGlyphResult result)
        {
            if (_iconImage) _iconImage.enabled = false;
            if (_fallbackLabel) _fallbackLabel.enabled = false;
            if (_comboContainer) _comboContainer.gameObject.SetActive(false);
            bool single = result.Count == 1 || (_showModifierOnly && result.Count == 2);
            string path = single ? result.Primary.ControlPath : null;
            var shape = HudGoldTrim.Shape.Key;
            if (string.Equals(path, "<Mouse>/leftButton", System.StringComparison.OrdinalIgnoreCase))
                shape = HudGoldTrim.Shape.LeftMouse;
            if (string.Equals(path, "<Mouse>/rightButton", System.StringComparison.OrdinalIgnoreCase))
                shape = HudGoldTrim.Shape.RightMouse;
            _cap.gameObject.SetActive(true);
            _cap.SetKeyShape(shape);
            bool keyboard = shape == HudGoldTrim.Shape.Key;
            _capText.enabled = keyboard;
            float width = _capHeight * .74f;
            if (keyboard)
            {
                string label = single ? result.Primary.Text : result.GetDisplayText("+");
                _capText.text = label;
                width = Mathf.Clamp(_capText.GetPreferredValues(label).x + _capHeight * .38f, _capHeight, _capWidth);
                _capText.rectTransform.sizeDelta = new Vector2(width - 6, _capHeight - 2);
            }
            _cap.rectTransform.sizeDelta = new Vector2(width, _capHeight);
        }

        internal void EnableCompactPair()
        {
            _compactPair = true;
            Refresh();
        }

        private Image AddKey(float offset)
        {
            var key = new GameObject("Key", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            key.transform.SetParent(transform, false);
            key.rectTransform.anchoredPosition = Vector2.right * offset;
            key.rectTransform.sizeDelta = Vector2.one * 34;
            key.preserveAspect = true;
            key.raycastTarget = false;
            return key;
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
            if (_leftKey) _leftKey.enabled = _rightKey.enabled = false;
            if (_cap && _cap.gameObject.activeSelf && (!visible || device != ActiveInputDevice.KeyboardMouse || !result.IsValid))
                _cap.gameObject.SetActive(false);
            SetVisible(visible);
            if (!visible)
                return;

            if (_cap && result.IsValid && device == ActiveInputDevice.KeyboardMouse)
            {
                DrawHudKey(result);
                return;
            }

            bool canRenderCombo = result.Count > 1 && _comboContainer != null && _comboItemTemplate != null;
            if (_showModifierOnly && result.Count == 2)
                RenderSingle(result.Primary);
            else if (_compactPair && result.Count == 2 && result.Parts[0].HasSprite && result.Parts[1].HasSprite)
            {
                if (!_leftKey)
                {
                    _leftKey = AddKey(-21);
                    _rightKey = AddKey(21);
                }
                if (_iconImage) _iconImage.enabled = false;
                if (_comboContainer) _comboContainer.gameObject.SetActive(false);
                if (_fallbackLabel) _fallbackLabel.enabled = false;
                _leftKey.sprite = result.Parts[0].Sprite;
                _rightKey.sprite = result.Parts[1].Sprite;
                _leftKey.enabled = _rightKey.enabled = true;
            }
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
