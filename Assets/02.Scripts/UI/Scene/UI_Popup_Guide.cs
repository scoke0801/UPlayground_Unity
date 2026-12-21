using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using UPlayGround.Data.Path;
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
            LayoutPage(true);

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

        private void LayoutPage(bool media)
        {
            if (!_panel || !_guideImage) return;
            _panel.sizeDelta = new Vector2(1480, 850);
            _panel.Find("GuideIcon").gameObject.SetActive(false);
            var frame = (RectTransform)_guideImage.transform.parent;
            frame.gameObject.SetActive(media);
            MenuSheet.Place(frame, -.04f, .20f, .47f, .86f);
            if (_guideVideoImage)
            {
                // 동영상은 그림과 같은 영역에서 재생하되 출력 텍스처의 비율을 유지한다.
                var video = _guideVideoImage.rectTransform;
                video.anchorMin = video.anchorMax = video.pivot = new Vector2(.5f, .5f);
                video.anchoredPosition = Vector2.zero;
                float width = frame.rect.width - 48f;
                video.sizeDelta = new Vector2(width, width * 9f / 16f);
            }
            float center = media ? .745f : .5f;
            float halfWidth = media ? .22f : .30f;
            float left = center - halfWidth, right = center + halfWidth;
            if (_panel.Find("PagePaper") is RectTransform paper)
                MenuSheet.Place(paper, left - .065f, .014f, right + .065f, 1.018f);
            // 왼쪽 아래 산 그림이 짙어지는 구간은 비워 둔다.
            MenuSheet.Place(_titleText.rectTransform, left, .728f, right - .035f, .822f);
            MenuSheet.Place((RectTransform)_panel.Find("Divider"), left, .714f, right, .718f);
            MenuSheet.Place(_bodyText.rectTransform, left + .022f, .368f, right, .682f);
            _titleText.alignment = _bodyText.alignment = TextAlignmentOptions.TopLeft;
            _titleText.enableAutoSizing = _bodyText.enableAutoSizing = true;
            _titleText.fontSizeMax = 42;
            _bodyText.fontSizeMax = 30;
            _bodyText.fontSizeMin = 20;
            MenuSheet.Place((RectTransform)_closeButton.transform, right - .025f, .752f, right + .018f, .827f);
            MenuSheet.Place((RectTransform)_previousButton.transform, center - .20f, .208f, center - .064f, .29f);
            MenuSheet.Place(_pageText.rectTransform, center - .06f, .208f, center + .06f, .29f);
            MenuSheet.Place((RectTransform)_nextButton.transform, center + .064f, .208f, center + .2f, .29f);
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

            if (showVideo)
                PlayVideo(page);
            LayoutPage(showVideo || page?.Image != null);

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

            _videoPlayer.playOnAwake = false;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _videoTexture;
            _videoPlayer.clip = page.Video;
            _videoPlayer.isLooping = page.LoopVideo;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

            _guideVideoImage.texture = _videoTexture;
            _videoPlayer.Play();
        }

        private void StopVideo()
        {
            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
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
}
