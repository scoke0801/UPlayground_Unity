using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Path;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    /// <summary>본문의 애니메이션과 별도로 메뉴 탭, 전환 버튼, 조작 안내를 표시한다.</summary>
    public sealed class ConsoleMenuFrame : MonoBehaviour
    {
        [SerializeField] private RectTransform _pageHost;
        [SerializeField] private RawImage _landscape;
        [SerializeField] private Sprite _paper, _night, _tile, _inkStroke, _redStroke;

        internal TMP_FontAsset Font => _footer.font;
        internal Color Ink => _ink;
        internal Color Red => _selected;
        internal Color PaperColor => _footer.color;
        internal Sprite Paper => _paper;
        internal Sprite Tile => _tile;
        internal Sprite Stroke(bool primary) => primary ? _redStroke : _inkStroke;
        internal void Detail(Image panel) => ApplyDetail(panel, _night);

        public static void ApplyDetail(Image panel, Sprite night)
        {
            panel.sprite = null;
            panel.type = Image.Type.Simple;
            panel.color = new Color32(32, 35, 49, 255);
            // 펫 화면처럼 기존 패널을 다시 꾸미는 경우에도 수묵 레이어는 하나만 유지한다.
            var rect = panel.transform.Find("InkWash") as RectTransform;
            if (rect == null)
            {
                var layer = new GameObject("InkWash", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                rect = (RectTransform)layer.transform;
                rect.SetParent(panel.transform, false);
            }
            rect.GetComponent<LayoutElement>().ignoreLayout = true;
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var wash = rect.GetComponent<Image>();
            wash.sprite = night;
            wash.type = Image.Type.Simple;
            wash.color = new Color32(159, 192, 255, 186);
            wash.raycastTarget = false;
        }

        public static void ApplyButtonTint(Button button)
        {
            button.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color32(247, 218, 192, 255);
            colors.selectedColor = new Color32(251, 223, 197, 255);
            colors.pressedColor = new Color32(224, 167, 146, 255);
            colors.fadeDuration = .09f;
            button.colors = colors;
        }
        [SerializeField] private Button[] _tabs;
        [SerializeField] private RawImage[] _icons;
        [SerializeField] private TMP_Text[] _labels;
        [SerializeField] private GameObject[] _accents;
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private TMP_Text _footer;
        [SerializeField] private TMP_Text _playTime;
        [SerializeField] private Color _ink;
        [SerializeField] private Color _selected;
        private IInputService _input;
        private CanvasGroup _fadeGroup;

        /// <summary>본문까지 포함한 메뉴 전체의 투명도.</summary>
        internal CanvasGroup FadeGroup
        {
            get
            {
                if (_fadeGroup == null && !TryGetComponent(out _fadeGroup))
                    _fadeGroup = gameObject.AddComponent<CanvasGroup>();
                return _fadeGroup;
            }
        }

        internal void Bind(UIPrefabDatabase data, Action<UIKeyType> navigate, Action<int> step)
        {
            _landscape.texture = data.menuLandscape;
            for (int i = 0; i < UI_Base.MainPageOrder.Length; i++)
            {
                UIKeyType key = UI_Base.MainPageOrder[i];
                _labels[i].text = data.menuLabels[i];
                _icons[i].texture = data.menuIcons;
                _tabs[i].onClick.AddListener(() => navigate(key));
            }
            _previous.onClick.AddListener(() => step(-1));
            _next.onClick.AddListener(() => step(1));
        }

        internal void Present(RectTransform page, UIKeyType key)
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            // 닫기 페이드 도중 다른 페이지로 넘어온 경우를 되돌린다.
            FadeGroup.alpha = 1f;
            // 페이지가 전체 화면 앵커를 복원해도 이 부모 영역 밖의 메뉴에는 닿지 않는다.
            if (page.parent != _pageHost)
            {
                page.SetParent(_pageHost, false);
                // 첫 부착 때만 각 페이지의 개별 보정을 해제해 노치 여백을 두 번 빼지 않는다.
                foreach (var fitter in page.GetComponentsInChildren<UISafeAreaFitter>(true))
                    fitter.UseParentArea();
            }
            page.SetAsLastSibling();
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.offsetMin = page.offsetMax = Vector2.zero;
            page.localScale = Vector3.one;

            for (int i = 0; i < _tabs.Length; i++)
            {
                bool selected = UI_Base.MainPageOrder[i] == key;
                _accents[i].SetActive(selected);
                _labels[i].color = selected ? _selected : _ink;
                _labels[i].fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void OnEnable()
        {
            _playTime.text = $"플레이 시간    {Svc.GameTime?.FormatPlayTime()}";
            _input = Svc.Input;
            if (_input == null) return;
            _input.OnActiveDeviceChanged += Refresh;
            _input.OnBindingsChanged += RefreshBindings;
            RefreshBindings();
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.OnActiveDeviceChanged -= Refresh;
            _input.OnBindingsChanged -= RefreshBindings;
            _input = null;
        }

        private void RefreshBindings() => Refresh(_input.ActiveDevice);

        private void Refresh(ActiveInputDevice device)
        {
            string Hint(string action, string description)
            {
                var glyph = InputGlyphResolver.Resolve(InputMapNames.UI, action, device, _input.GamepadBrand, null);
                return glyph.IsValid ? $"{glyph.GetDisplayText()}  {description}" : string.Empty;
            }

            string choose = device == ActiveInputDevice.Gamepad ? Hint(UIAction.Submit, "선택") : "클릭  선택";
            _footer.text = $"{choose}        {Hint(UIAction.Cancel, "뒤로")}        {Hint(UIAction.MenuPanel, "닫기")}";
        }
    }
}
