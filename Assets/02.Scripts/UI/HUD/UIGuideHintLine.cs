using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.UI;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    internal sealed class UIGuideHintLine : MonoBehaviour
    {
        private readonly List<(Image icon, TextMeshProUGUI text)> _parts = new();
        private readonly List<TextMeshProUGUI> _separators = new();
        private InputGlyphDataSO _glyphs;
        private TextMeshProUGUI _label;
        private RectTransform _keys;
        private IInputService _input;
        private FirstTimeGuideEntry _entry;
        private GuideControl _control;
        private float _keySize = 28f;

        // 팝업의 조작 예시도 HUD와 같은 글리프, 장치 전환, 복합 키 구성을 따른다.
        internal void SetControl(GuideControl control, TMP_FontAsset font, Color color, float size)
        {
            _control = control;
            _keySize = size;
            GetComponent<Image>().enabled = false;
            GetComponent<HorizontalLayoutGroup>().padding = new RectOffset();
            _label.font = font;
            _label.color = color;
            _label.fontSize = size * .64f;
            _label.text = control.label;
            if (gameObject.activeSelf) RefreshKeys();
            else gameObject.SetActive(true);
        }

        public static UIGuideHintLine Create(Transform parent, InputGlyphDataSO glyphs)
        {
            var root = new GameObject("GuideHint", typeof(RectTransform), typeof(CanvasGroup),
                typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            root.SetActive(false);
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.19f);
            rect.anchoredPosition = Vector2.zero;
            var canvas = root.GetComponent<CanvasGroup>();
            canvas.interactable = canvas.blocksRaycasts = false;
            var background = root.GetComponent<Image>();
            var theme = UIVisualThemeProvider.Current;
            background.color = theme != null ? theme.Surface : new Color(0.08f, 0.105f, 0.13f, 0.96f);
            background.raycastTarget = false;
            var row = root.GetComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 16, 8, 8);
            ConfigureLayout(row, 8f);
            var fit = root.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var view = root.AddComponent<UIGuideHintLine>();
            view._glyphs = glyphs;
            var keysObject = new GameObject("Keys", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            view._keys = (RectTransform)keysObject.transform;
            view._keys.SetParent(rect, false);
            ConfigureLayout(keysObject.GetComponent<HorizontalLayoutGroup>(), 4f);
            view._label = MakeText(rect, "Label");
            return view;
        }

        public void Set(FirstTimeGuideEntry entry)
        {
            if (ReferenceEquals(entry, _entry)) return;
            _entry = entry;
            if (entry == null)
            {
                gameObject.SetActive(false);
                return;
            }

            _label.text = entry.HintText;
            if (gameObject.activeSelf) RefreshKeys();
            else gameObject.SetActive(true);
        }

        private void OnEnable()
        {
            _input = Svc.Input;
            if (_input != null)
            {
                _input.OnActiveDeviceChanged += OnDeviceChanged;
                _input.OnBindingsChanged += RefreshKeys;
                _input.OnBindingStructureChanged += RefreshKeys;
            }
            RefreshKeys();
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.OnActiveDeviceChanged -= OnDeviceChanged;
            _input.OnBindingsChanged -= RefreshKeys;
            _input.OnBindingStructureChanged -= RefreshKeys;
            _input = null;
        }

        private void OnDeviceChanged(ActiveInputDevice _) => RefreshKeys();

        private void RefreshKeys()
        {
            string action = _entry?.HintInputAction ?? _control.action;
            var glyphs = _input != null && !string.IsNullOrEmpty(action)
                ? InputGlyphResolver.Resolve(_entry?.HintInputMap ?? _control.map, action,
                    _input.ActiveDevice, _input.GamepadBrand, _glyphs)
                : default;
            if (!glyphs.IsValid && _entry != null && _input != null
                && !string.IsNullOrEmpty(_entry.HintFallbackInputAction))
                glyphs = InputGlyphResolver.Resolve(_entry.HintInputMap, _entry.HintFallbackInputAction,
                    _input.ActiveDevice, _input.GamepadBrand, _glyphs);
            int count = glyphs.IsValid ? glyphs.Count : 0;
            _keys.gameObject.SetActive(count > 0);
            _label.enabled = _entry != null || count > 0;
            for (int i = 0; i < count; i++)
            {
                if (i == _parts.Count) AddPart(i);
                var part = _parts[i];
                GlyphPart glyph = glyphs.Parts[i];
                part.icon.gameObject.SetActive(glyph.HasSprite);
                part.icon.sprite = glyph.Sprite;
                if (_entry == null) part.icon.color = _label.color;
                part.text.gameObject.SetActive(!glyph.HasSprite);
                if (!glyph.HasSprite) part.text.text = glyph.Text;
            }
            for (int i = count; i < _parts.Count; i++)
            {
                _parts[i].icon.gameObject.SetActive(false);
                _parts[i].text.gameObject.SetActive(false);
            }
            for (int i = 0; i < _separators.Count; i++)
                _separators[i].gameObject.SetActive(i + 1 < count);
        }

        private void AddPart(int index)
        {
            // 바인딩 구성이 달라져도 키와 구분 기호를 같은 순서로 유지한다.
            if (index > 0)
            {
                var separator = MakeText(_keys, "Plus");
                separator.text = "+";
                separator.color = _label.color;
                _separators.Add(separator);
            }
            var key = new GameObject("Key", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            key.transform.SetParent(_keys, false);
            var icon = key.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var layout = key.GetComponent<LayoutElement>();
            layout.preferredWidth = layout.preferredHeight = _keySize;
            var fallback = MakeText(_keys, "KeyLabel");
            fallback.color = _label.color;
            fallback.fontSize = _label.fontSize;
            _parts.Add((icon, fallback));
        }

        private static void ConfigureLayout(HorizontalLayoutGroup layout, float spacing)
        {
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            var theme = UIVisualThemeProvider.Current;
            text.fontSize = theme != null ? theme.LabelSize : 20f;
            text.color = theme != null ? theme.TextMain : Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
