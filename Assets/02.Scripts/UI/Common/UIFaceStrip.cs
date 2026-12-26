using System.Threading;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>전투 시계와 분리된 얼굴 패널 한 개를 소유 토큰으로 교체한다.</summary>
    [DisallowMultipleComponent]
    public sealed class UIFaceStrip : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _background;
        [SerializeField, Range(0f, 1f)] private float _backgroundOpacity = 0.55f;
        [SerializeField] private Image _face;
        [SerializeField] private Image _flash;

        private UltimateBand _band;
        private Vector2 _soloMin, _soloMax;
        private bool _chain;
        private static long _nextToken;
        public static bool JointVisible { get; private set; }

        private void PrepareChain(in FaceStripRequest request)
        {
            _chain = true;
            JointVisible = request.ChainCount > 1;
            _soloMin = _panel.anchorMin;
            _soloMax = _panel.anchorMax;
            _panel.anchorMin = Vector2.zero;
            _panel.anchorMax = Vector2.one;
            _background.enabled = false;
            _face.enabled = !request.Finale && request.Face != null;
            if (!_band)
            {
                _band = new GameObject("UltimateBand", typeof(RectTransform), typeof(UltimateBand))
                    .GetComponent<UltimateBand>();
                _band.transform.SetParent(_panel, false);
                _band.transform.SetAsFirstSibling();
                _band.raycastTarget = false;
            }
            bool small = request.ChainCount > 1 && !request.Finale;
            _band.enabled = true;
            _band.Finale = request.Finale;
            _band.color = request.Finale ? new Color32(138, 90, 18, 200) : request.Accent;
            _band.SetVerticesDirty();
            var band = _band.rectTransform;
            band.anchorMin = request.Finale ? new Vector2(0, .742f) : small ? new Vector2(-.1f, .34f) : new Vector2(-.1f, .22f);
            band.anchorMax = request.Finale ? new Vector2(1, .855f) : small ? new Vector2(.38f, .46f) : new Vector2(1.1f, .78f);
            band.sizeDelta = band.anchoredPosition = Vector2.zero;
            band.localRotation = Quaternion.Euler(0, 0, small || request.Finale ? 0 : 7);
            var face = _face.rectTransform;
            face.pivot = new Vector2(0, .5f);
            face.anchorMin = small ? new Vector2(.01f, .34f) : new Vector2(-.02f, -.06f);
            face.anchorMax = small ? new Vector2(.99f, .68f) : new Vector2(.98f, 1.06f);
        }

        private void ApplyChain(in FaceStripRequest request, float elapsed, float entered)
        {
            float open = 1 - Mathf.Pow(1 - entered, 3);
            _band.rectTransform.localScale = new Vector3(1, open, 1);
            if (request.Finale)
            {
                _group.alpha = open;
                _caption.rectTransform.localScale = _band.rectTransform.localScale;
                float flash = Mathf.Clamp01(1 - elapsed / Mathf.Max(.001f, request.FlashDuration));
                _flash.color = new Color(1, .95f, .8f, .42f * flash * flash);
                return;
            }

            _group.alpha = 1;
            float t = elapsed / Mathf.Max(.001f, request.PortraitDuration);
            float enter = Mathf.Clamp01(t / .18f);
            float slide = -.45f * Mathf.Pow(1 - enter, 4) + .03f * Mathf.Clamp01((t - .18f) / .82f);
            var face = _face.rectTransform;
            float width = request.Face == null ? 0 :
                Mathf.Min(face.rect.width, face.rect.height * request.Face.rect.width / request.Face.rect.height);
            face.anchoredPosition = Vector2.right * (slide * width);
            _face.color = new Color(1, 1, 1, 1 - Mathf.Pow(1 - enter, 3));
            float text = Mathf.Clamp01((elapsed - request.FaceDelay) / Mathf.Max(.001f, request.CaptionEntry));
            _caption.alpha = 1 - Mathf.Pow(1 - text, 3);
            _caption.rectTransform.anchoredPosition = Vector2.right * (_panel.rect.height * .05f * (1 - _caption.alpha));
        }
        private long _token;
        private Tween _timer;
        private bool _isDisposed;

        public bool IsVisible => _token != 0;

        private TMPro.TextMeshProUGUI _caption;
        public static bool Visible { get; private set; }

        private void ShowCaption(in FaceStripRequest request)
        {
            if (!_caption)
            {
                _caption = new GameObject("UltimateCaption", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
                    .GetComponent<TMPro.TextMeshProUGUI>();
                _caption.transform.SetParent(_panel, false);
                _caption.raycastTarget = false;
                _caption.alignment = TMPro.TextAlignmentOptions.MidlineRight;
                _caption.fontStyle = TMPro.FontStyles.Bold;
                _caption.fontSize = 44;
                _caption.enableAutoSizing = true;
                _caption.fontSizeMin = 24;
                _caption.fontSizeMax = 44;
                _caption.outlineColor = new Color32(10, 14, 25, 225);
                _caption.outlineWidth = .18f;
            }
            var rect = _caption.rectTransform;
            rect.SetAsLastSibling();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = rect.sizeDelta = Vector2.zero;
            _caption.alpha = 1;
            bool small = request.ChainCount > 1;
            float height = Mathf.Max(1, _panel.rect.height);
            _caption.alignment = request.Finale ? TMPro.TextAlignmentOptions.Center
                : !_chain ? TMPro.TextAlignmentOptions.MidlineRight
                : small ? TMPro.TextAlignmentOptions.MidlineLeft : TMPro.TextAlignmentOptions.MidlineRight;
            rect.anchorMin = request.Finale ? _band.rectTransform.anchorMin
                : !_chain ? new Vector2(.56f, 0) : small ? new Vector2(.17f, .34f) : new Vector2(.42f, .32f);
            rect.anchorMax = request.Finale ? _band.rectTransform.anchorMax
                : !_chain ? new Vector2(.99f, 1) : small ? new Vector2(.49f, .46f) : new Vector2(.93f, .68f);
            float size = !_chain ? 32 : height * (request.Finale ? .053f : small ? .028f : .048f);
            _caption.fontSizeMin = size * .45f;
            _caption.fontSizeMax = _caption.fontSize = size;
            _caption.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            string line = string.IsNullOrWhiteSpace(request.Line) ? string.Empty : request.Line;
            string separator = line.Length > 0 ? "\n" : string.Empty;
            _caption.text = request.Finale ? $"{request.ChainCount}연쇄 오의"
                : small ? $"{line}{separator}<size=80%><color=#FFD97A>{request.ChainCount}연쇄</color></size>"
                : line;
        }

        /// <summary>연쇄 중에는 모션 이벤트가 같은 시전의 컷인을 덮지 않도록 한다.</summary>
        public long Show(FaceStripRequest request)
        {
            if (_chain && request.ChainCount == 0) return 0;
            HideCurrent();
            bool hasCaption = request.ChainCount > 1 || !string.IsNullOrWhiteSpace(request.Line);
            if (_isDisposed || !isActiveAndEnabled || (request.Face == null && !hasCaption)
                || _panel == null || _group == null || _background == null
                || _face == null || _flash == null)
                return 0;

            float duration = request.InDuration + request.HoldDuration + request.OutDuration;
            if (duration <= 0f || float.IsNaN(duration) || float.IsInfinity(duration))
                return 0;

            if (request.ChainCount > 0) PrepareChain(request);
            long token = Interlocked.Increment(ref _nextToken);
            _token = token;
            Visible = true;
            ShowCaption(request);
            _face.sprite = request.Face;
            Color backgroundColor = request.Accent;
            backgroundColor.a *= Mathf.Clamp01(_backgroundOpacity);
            _background.color = backgroundColor;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            ApplyFrame(request, 0f);
            float elapsed = 0f;
            _timer = DOTween.To(() => elapsed, value =>
                {
                    elapsed = value;
                    if (_token == token)
                        ApplyFrame(request, value);
                }, duration, duration)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .OnComplete(() => Hide(token));
            return token;
        }

        /// <summary>현재 표시를 소유한 토큰의 요청만 즉시 닫는다.</summary>
        public void Hide(long token)
        {
            if (token != 0 && token == _token)
                HideCurrent();
        }

        /// <summary>일시정지와 씬 전환에서 현재 표시를 즉시 정리한다.</summary>
        public void HideCurrent()
        {
            if (_chain)
            {
                _chain = JointVisible = false;
                _band.enabled = false;
                _panel.anchorMin = _soloMin;
                _panel.anchorMax = _soloMax;
                _face.enabled = _background.enabled = true;
                var face = _face.rectTransform;
                face.pivot = new Vector2(.5f, .5f);
                face.anchorMin = new Vector2(-.15f, -.15f);
                face.anchorMax = new Vector2(1.15f, 1.15f);
                face.anchoredPosition = Vector2.zero;
            }
            if (_token != 0) Visible = false;
            _token = 0;
            _timer?.Kill(false);
            _timer = null;
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.interactable = false;
                _group.blocksRaycasts = false;
            }
            if (_face != null)
            {
                _face.sprite = null;
                _face.color = new Color(1f, 1f, 1f, 0f);
                _face.rectTransform.localScale = Vector3.one;
            }
            if (_flash != null)
                _flash.color = Color.clear;
            if (_panel != null)
                _panel.anchoredPosition = Vector2.zero;
        }

        /// <summary>종료 후 재표시를 거부하고 남은 트윈을 해제한다.</summary>
        public void Dispose()
        {
            _isDisposed = true;
            HideCurrent();
        }

        private void Awake()
        {
            if (_panel)
            {
                _panel.anchorMin = new Vector2(0, .68f);
                _panel.anchorMax = new Vector2(.22f, .86f);
            }
            HideCurrent();
        }
        private void OnDisable() => HideCurrent();
        private void OnDestroy() => Dispose();

        private void ApplyFrame(FaceStripRequest request, float elapsed)
        {
            float entered = request.InDuration > 0f
                ? Mathf.Clamp01(elapsed / request.InDuration) : 1f;
            if (_chain)
            {
                ApplyChain(request, elapsed, entered);
                return;
            }
            float holdEnd = request.InDuration + request.HoldDuration;
            float exited = elapsed >= holdEnd
                ? (request.OutDuration > 0f
                    ? Mathf.Clamp01((elapsed - holdEnd) / request.OutDuration) : 1f)
                : 0f;
            float entryEase = 1f - Mathf.Pow(1f - entered, 3f);
            _group.alpha = entered * (1f - exited);
            _panel.anchoredPosition = new Vector2(
                -_panel.rect.width * (1f - entryEase + exited), 0f);
            float faceDuration = request.InDuration - request.FaceDelay;
            float faceAlpha = elapsed < request.FaceDelay ? 0f
                : (faceDuration > 0f ? Mathf.Clamp01((elapsed - request.FaceDelay) / faceDuration) : 1f);
            _face.color = new Color(1f, 1f, 1f, faceAlpha);
            float holdProgress = request.HoldDuration > 0f
                ? Mathf.Clamp01((elapsed - request.InDuration) / request.HoldDuration) : 0f;
            _face.rectTransform.localScale = Vector3.one
                * (1f + request.BreathScale * Mathf.Sin(holdProgress * Mathf.PI));
            float flashStart = holdEnd - request.FlashDuration;
            float flashAlpha = elapsed >= flashStart && request.FlashDuration > 0f
                ? 1f - Mathf.Clamp01((elapsed - flashStart) / request.FlashDuration) : 0f;
            _flash.color = new Color(request.Accent.r, request.Accent.g, request.Accent.b,
                flashAlpha * request.Accent.a);
        }
    }

    // 웹 컷인의 양 끝 투명도와 가는 테두리를 한 메시로 그린다.
    internal sealed class UltimateBand : Graphic
    {
        public bool Finale;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            if (Finale)
            {
                Quad(0, .25f, 0, 1, Color.clear, color);
                Quad(.25f, .75f, 0, 1, color, color);
                Quad(.75f, 1, 0, 1, color, Color.clear);
                return;
            }
            Color navy = new Color32(11, 23, 48, 224);
            Quad(0, .6f, 0, 1, color, navy);
            Quad(.6f, 1, 0, 1, navy, new Color(navy.r, navy.g, navy.b, 0));
            Color edge = new Color32(253, 246, 230, 204);
            float border = Mathf.Min(.05f, 4 / Mathf.Max(1, r.height));
            Quad(0, 1, 0, border, edge, edge);
            Quad(0, 1, 1 - border, 1, edge, edge);

            void Quad(float left, float right, float bottom, float top, Color a, Color b)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(Rect.NormalizedToPoint(r, new Vector2(left, bottom)), a, Vector2.zero);
                mesh.AddVert(Rect.NormalizedToPoint(r, new Vector2(left, top)), a, Vector2.zero);
                mesh.AddVert(Rect.NormalizedToPoint(r, new Vector2(right, top)), b, Vector2.zero);
                mesh.AddVert(Rect.NormalizedToPoint(r, new Vector2(right, bottom)), b, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
