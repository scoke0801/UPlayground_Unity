using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using UPlayGround.InputDefine;
using UPlayGround.Data.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 이미지와 설명 텍스트를 페이지 단위로 보여주는 가이드 팝업.
    /// UIManager.ShowUI(UIKeyType.GuidePopup)로 표시한 뒤 Setup(data)를 호출한다.
    /// </summary>
    public class UI_Popup_Guide : UI_PopupBase
    {
        public const string UIKey = "GuidePopup";

        [Header("표시")]
        [SerializeField] private Image _guideImage;
        [SerializeField] private RawImage _guideVideoImage;
        [SerializeField] private VideoPlayer _videoPlayer;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _bodyText;
        [SerializeField] private TextMeshProUGUI _pageText;

        [Header("버튼")]
        [SerializeField] private Button _previousButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _closeButton;

        [Header("동작")]
        [SerializeField] private bool _pauseGameWhileOpen = true;
        [SerializeField] private bool _closeOnLastNext = true;

        private readonly List<GuidePopupPage> _pages = new();
        private int _pageIndex;
        private RenderTexture _videoTexture;
        private bool _pausedByThisPopup;
        private readonly List<UIGuideHintLine> _controls = new();
        private RectTransform _actions;

        protected override bool BlocksLowerInput => true;

        protected override void Awake()
        {
            // 이 팝업은 Canvas_Popup 전체를 덮는 UI다. 프리팹 빌드 시 독립 Canvas의
            // 구동값이 직렬화되더라도 런타임에서는 항상 정상 크기로 복구한다.
            if (transform is RectTransform rectTransform)
            {
                rectTransform.localScale = Vector3.one;
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }

            base.Awake();
            MenuSheet.Apply(this, _nextButton);
            _actions = MakeRow("Actions");
            var footer = MakeRow("Controls");
            MenuSheet.Place(footer, .1f, .002f, .9f, .074f);
            AddFooter(footer, UIAction.Submit, "선택");
            AddFooter(footer, UIAction.Cancel, "뒤로");
            LayoutPage(false);

            if (_previousButton != null) _previousButton.onClick.AddListener(ShowPreviousPage);
            if (_nextButton != null) _nextButton.onClick.AddListener(ShowNextPageOrClose);
            if (_closeButton != null) _closeButton.onClick.AddListener(ClosePopup);
        }

        protected override void OnShow()
        {
            // UI_PopupBase.OnShow가 Dim 페이드 인 + Panel 스케일 팝인 트윈을 재생한다.
            base.OnShow();

            _pausedByThisPopup = false;
            if (_pauseGameWhileOpen && Svc.GameTime != null && !Svc.GameTime.IsPaused)
            {
                Svc.GameTime?.SetPause(true);
                _pausedByThisPopup = true;
            }

            Refresh();
            SelectDefaultButton();
        }

        protected override void OnHide()
        {
            StopVideo();

            if (_pausedByThisPopup)
            {
                Svc.GameTime?.SetPause(false);
                _pausedByThisPopup = false;
            }

            _pages.Clear();
            base.OnHide();
        }

        public override bool PerformBackFunction()
        {
            ClosePopup();
            return true;
        }

        public void Setup(GuidePopupDataSO data, int startPageIndex = 0)
        {
            Setup(data != null ? data.Pages : null, startPageIndex);
        }

        public void Setup(IReadOnlyList<GuidePopupPage> pages, int startPageIndex = 0)
        {
            _pages.Clear();

            if (pages != null)
            {
                for (int i = 0; i < pages.Count; i++)
                {
                    if (pages[i] != null)
                        _pages.Add(pages[i]);
                }
            }

            _pageIndex = Mathf.Clamp(startPageIndex, 0, Mathf.Max(0, _pages.Count - 1));
            Refresh();
        }

        private RectTransform MakeRow(string id)
        {
            var row = new GameObject(id, typeof(RectTransform), typeof(HorizontalLayoutGroup))
                .GetComponent<HorizontalLayoutGroup>();
            row.transform.SetParent(_panel, false);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.spacing = 38;
            return (RectTransform)row.transform;
        }

        private void AddFooter(RectTransform row, string action, string label)
        {
            var line = UIGuideHintLine.Create(row, UIVisualThemeProvider.Current?.InputGlyphs);
            line.SetControl(new GuideControl { map = InputMapNames.UI, action = action, label = label },
                _bodyText.font, MenuSheet.Frame ? MenuSheet.Frame.PaperColor : Color.white, 38);
        }

        private void ShowControls(GuidePopupPage page)
        {
            int count = page?.Controls?.Count ?? 0;
            for (int i = 0; i < count; ++i)
            {
                if (i == _controls.Count)
                    _controls.Add(UIGuideHintLine.Create(_actions, UIVisualThemeProvider.Current?.InputGlyphs));
                _controls[i].SetControl(page.Controls[i], _bodyText.font, _bodyText.color, 52);
            }
            for (int i = count; i < _controls.Count; ++i) _controls[i].gameObject.SetActive(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_actions) FitPage();
        }

        private void FitPage()
        {
            var canvas = ((RectTransform)transform).rect;
            if (canvas.width <= 0 || canvas.height <= 0) return;
            float scale = Mathf.Min(1, Mathf.Min(canvas.width * .89f / 1740, canvas.height * .91f / 960));
            _panel.sizeDelta = new Vector2(1740, 960) * scale;
        }

        private void LayoutPage(bool media)
        {
            if (!_panel || !_guideImage) return;
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(.5f, .5f);
            _panel.anchoredPosition = Vector2.zero;
            FitPage();
            _panel.Find("GuideIcon").gameObject.SetActive(false);
            if (_panel.Find("PagePaper") is RectTransform paper)
                MenuSheet.Place(paper, 0, .058f, 1, 1.02f);
            var frame = (RectTransform)_guideImage.transform.parent;
            frame.gameObject.SetActive(media);
            MenuSheet.Place(frame, .078f, .332f, .482f, .744f);
            MenuSheet.Place(_guideImage.rectTransform, 0, 0, 1, 1);
            if (_guideVideoImage)
                MenuSheet.Place(_guideVideoImage.rectTransform, 0, 0, 1, 1);

            float left = media ? .526f : .158f;
            float right = media ? .924f : .849f;
            MenuSheet.Place(_titleText.rectTransform, .079f, .785f, .85f, .879f);
            MenuSheet.Place((RectTransform)_panel.Find("Divider"), .076f, .776f, .924f, .779f);
            bool hasControls = _pageIndex < _pages.Count && _pages[_pageIndex].Controls?.Count > 0;
            MenuSheet.Place(_bodyText.rectTransform, left, hasControls ? .461f : .336f, right, .707f);
            MenuSheet.Place(_actions, left, .369f, right, .449f);
            _titleText.alignment = TextAlignmentOptions.MidlineLeft;
            _bodyText.alignment = TextAlignmentOptions.TopLeft;
            _bodyText.lineSpacing = 15;
            _titleText.enableAutoSizing = _bodyText.enableAutoSizing = true;
            _titleText.fontSizeMax = 48;
            _bodyText.fontSizeMax = 35;
            _bodyText.fontSizeMin = 18;
            MenuSheet.Place((RectTransform)_closeButton.transform, .884f, .806f, .925f, .879f);
            MenuSheet.Place((RectTransform)_previousButton.transform, .309f, .208f, .444f, .297f);
            MenuSheet.Place(_pageText.rectTransform, .45f, .208f, .55f, .297f);
            float nextX = _pages.Count > 1 ? .556f : .4325f;
            MenuSheet.Place((RectTransform)_nextButton.transform, nextX, .208f, nextX + .135f, .297f);
        }

        private void ShowPreviousPage()
        {
            if (_pageIndex <= 0)
                return;

            _pageIndex--;
            Refresh();
        }

        private void ShowNextPageOrClose()
        {
            if (_pages.Count == 0)
            {
                ClosePopup();
                return;
            }

            if (_pageIndex < _pages.Count - 1)
            {
                _pageIndex++;
                Refresh();
                return;
            }

            if (_closeOnLastNext)
                ClosePopup();
        }

        private void ClosePopup()
        {
            // HideUI → UI_PopupBase.Hide가 클로즈 트윈(Dim 페이드 아웃 + Panel 축소) 후 실제로 숨긴다.
            UISvc.UI?.HideUI(UIKey);
        }

        private void Refresh()
        {
            StopVideo();

            bool hasPage = _pages.Count > 0;
            GuidePopupPage page = hasPage ? _pages[_pageIndex] : null;
            bool showVideo = page != null && page.MediaType == GuidePopupMediaType.Video && page.Video != null;

            if (_guideImage != null)
            {
                _guideImage.sprite = !showVideo ? page?.Image : null;
                _guideImage.enabled = !showVideo && page?.Image != null;
                _guideImage.preserveAspect = true;
            }

            if (_guideVideoImage != null)
                _guideVideoImage.enabled = showVideo;

            // 글 안내 직후에도 영상의 부모를 먼저 활성화해야 재생할 수 있다.
            LayoutPage(showVideo || page?.Image != null);
            ShowControls(page);
            if (showVideo && IsVisible)
                PlayVideo(page);

            if (_titleText != null)
                _titleText.text = hasPage ? page.Title : string.Empty;

            if (_bodyText != null)
                _bodyText.text = hasPage ? page.Body : string.Empty;

            if (_pageText != null)
                _pageText.text = _pages.Count > 1 ? $"{_pageIndex + 1}/{_pages.Count}" : string.Empty;

            if (_previousButton != null)
            {
                _previousButton.gameObject.SetActive(_pages.Count > 1);
                _previousButton.interactable = _pageIndex > 0;
            }

            if (_nextButton != null)
            {
                var label = _nextButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                    label.text = hasPage && _pageIndex >= _pages.Count - 1 && _closeOnLastNext ? "닫기" : "다음";
                _nextButton.interactable = !hasPage || _pageIndex < _pages.Count - 1 || _closeOnLastNext;
            }

            SelectDefaultButton();
        }

        private void PlayVideo(GuidePopupPage page)
        {
            if (_videoPlayer == null || _guideVideoImage == null || page?.Video == null)
                return;

            if (_videoTexture == null)
                _videoTexture = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);

            var previous = RenderTexture.active;
            RenderTexture.active = _videoTexture;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = previous;
            _videoPlayer.playOnAwake = false;
            _videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _videoTexture;
            _videoPlayer.clip = page.Video;
            _videoPlayer.isLooping = page.LoopVideo;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

            _guideVideoImage.texture = _videoTexture;
            _videoPlayer.errorReceived += OnVideoError;
            _videoPlayer.Play();
        }

        private void OnVideoError(VideoPlayer player, string message)
        {
            if (!IsVisible || _pageIndex >= _pages.Count || player.clip != _pages[_pageIndex].Video) return;
            Debug.LogWarning($"[가이드] 영상 오류로 글 안내를 표시합니다. {message}", this);
            StopVideo();
            _guideVideoImage.enabled = false;
            LayoutPage(false);
        }

        private void StopVideo()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.errorReceived -= OnVideoError;
                _videoPlayer.Stop();
                _videoPlayer.targetTexture = null;
                _videoPlayer.clip = null;
            }

            if (_guideVideoImage != null)
                _guideVideoImage.texture = null;
        }

        private void SelectDefaultButton()
        {
            if (!IsVisible || EventSystem.current == null)
                return;

            var target = UIFocusNavigation.FirstNavigable(_nextButton, _closeButton);
            SetDefaultFocus(target);
            if (target && (!_previousButton || !_previousButton.interactable ||
                EventSystem.current.currentSelectedGameObject != _previousButton.gameObject))
                target.Select();
        }

        protected override void OnDispose()
        {
            base.OnDispose();
            StopVideo();

            if (_videoTexture != null)
            {
                _videoTexture.Release();
                Destroy(_videoTexture);
                _videoTexture = null;
            }
        }
    }

    /// <summary>공용 한지의 낙관 부분에만 바로 왼쪽의 종잇결을 이어 그린다.</summary>
    internal sealed class GuidePaper : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            if (!sprite) return;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var box = GetPixelAdjustedRect();
            for (int y = 0; y < 4; ++y)
            for (int x = 0; x < 4; ++x)
            {
                float u = x switch { 0 => .915f, 1 => .928f, 2 => .968f, _ => .981f };
                float v = y switch { 0 => .115f, 1 => .14f, 2 => .304f, _ => .345f };
                Color tint = color;
                if (x == 0 || y == 0 || x == 3 || y == 3) tint.a = 0;
                int i = mesh.currentVertCount;
                mesh.AddVert(box.min + new Vector2(u * box.width, v * box.height), tint,
                    new Vector2(Mathf.Lerp(uv.x, uv.z, u - .071f), Mathf.Lerp(uv.y, uv.w, v)));
                if (x == 0 || y == 0) continue;
                mesh.AddTriangle(i - 5, i - 1, i);
                mesh.AddTriangle(i - 5, i, i - 4);
            }
        }
    }
}
