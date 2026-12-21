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

        [SerializeField] private float _jointHeight = 0.17f;
        [SerializeField] private Material _jointPortrait;
        private readonly Image[] _slots = new Image[4];
        private Vector2 _soloMin, _soloMax;
        private bool _joint;
        private static long _nextToken;
        public static bool JointVisible { get; private set; }

        private void PrepareJoint(FaceStripRequest request)
        {
            _joint = JointVisible = true;
            _soloMin = _panel.anchorMin;
            _soloMax = _panel.anchorMax;
            _face.enabled = false;
            _background.enabled = false;
            _flash.enabled = false;
            // 칸을 기울인 여백만 겹친다. 참여자가 적을 때도 초상의 종횡비를 유지한다.
            var parent = (RectTransform)_panel.parent;
            float aspect = parent && parent.rect.height > 0 ? parent.rect.width / parent.rect.height : 16f / 9f;
            const float stride = .832f;
            float units = 1f + stride * (request.FaceCount - 1);
            float height = Mathf.Min(_jointHeight, .82f * aspect / (units * 2.45f));
            float halfWidth = units * height * 2.45f / aspect * .5f;
            _panel.anchorMin = new Vector2(.5f - halfWidth, .957f - height);
            _panel.anchorMax = new Vector2(.5f + halfWidth, .957f);
            for (int i = 0; i < request.FaceCount; i++)
            {
                if (!_slots[i])
                {
                    var image = _slots[i] = Instantiate(_face, _panel);
                    image.name = "Joint" + i;
                    image.enabled = true;
                    image.raycastTarget = false;
                    image.preserveAspect = false;
                    image.material = _jointPortrait;
                    image.rectTransform.sizeDelta = Vector2.zero;
                }
                var slot = _slots[i];
                slot.gameObject.SetActive(true);
                slot.sprite = i switch { 0 => request.Face, 1 => request.Second, 2 => request.Third, _ => request.Fourth };
                slot.rectTransform.anchorMin = new Vector2(i * stride / units, 0f);
                slot.rectTransform.anchorMax = new Vector2((i * stride + 1f) / units, 1f);
            }
        }
        private long _token;
        private Tween _timer;
        private bool _isDisposed;

        public bool IsVisible => _token != 0;

        /// <summary>이전 표시를 즉시 정리하고 새 표시의 소유 토큰을 반환한다.</summary>
        public long Show(FaceStripRequest request)
        {
            if (_joint && request.FaceCount == 1) return 0;
            HideCurrent();
            if (_isDisposed || !isActiveAndEnabled || request.Face == null
                || _panel == null || _group == null || _background == null
                || _face == null || _flash == null)
                return 0;

            float duration = request.InDuration + request.HoldDuration + request.OutDuration;
            if (duration <= 0f || float.IsNaN(duration) || float.IsInfinity(duration))
                return 0;

            if (request.FaceCount > 1)
            {
                PrepareJoint(request);
                duration += request.LastEntryDelay;
            }
            long token = Interlocked.Increment(ref _nextToken);
            _token = token;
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
            if (_joint)
            {
                _joint = JointVisible = false;
                _panel.anchorMin = _soloMin;
                _panel.anchorMax = _soloMax;
                _face.enabled = true;
                _background.enabled = true;
                _flash.enabled = true;
                for (int i = 0; i < _slots.Length && _slots[i]; i++)
                {
                    _slots[i].sprite = null;
                    _slots[i].gameObject.SetActive(false);
                }
            }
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

        private void Awake() => HideCurrent();
        private void OnDisable() => HideCurrent();
        private void OnDestroy() => Dispose();

        private void ApplyFrame(FaceStripRequest request, float elapsed)
        {
            float entered = request.InDuration > 0f
                ? Mathf.Clamp01(elapsed / request.InDuration) : 1f;
            float holdEnd = request.InDuration + request.HoldDuration
                + (request.FaceCount > 1 ? request.LastEntryDelay : 0f);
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
            // 합동 컷인은 한 패널 안에서 초상을 교체해 별도 타이머나 입력 잠금을 만들지 않는다.
            if (_joint)
            {
                _group.alpha = 1f - exited;
                _panel.anchoredPosition = Vector2.up * (_panel.rect.height * .24f * exited * exited);
                float glint = request.FlashDuration > 0f
                    ? Mathf.Clamp01((elapsed - holdEnd + request.FlashDuration) / request.FlashDuration) : 0f;
                for (int i = 0; i < request.FaceCount; i++)
                {
                    float t = i < request.SettledFaces ? 1f
                        : Mathf.Clamp01((elapsed - request.EntryDelay(i)) / Mathf.Max(.001f, request.InDuration));
                    // 셰이더의 청색 채널은 금선 밝기다. 기존 얼굴은 고정하고 새 칸만 짧게 밀어 넣는다.
                    _slots[i].color = new Color(1f, 1f, 1f - Mathf.Max(1f - t, glint), t);
                    _slots[i].rectTransform.anchoredPosition = Vector2.right
                        * (_slots[i].rectTransform.rect.width * .16f * Mathf.Pow(1f - t, 3));
                }
            }
            _face.rectTransform.localScale = Vector3.one
                * (1f + request.BreathScale * Mathf.Sin(holdProgress * Mathf.PI));
            float flashStart = holdEnd - request.FlashDuration;
            float flashAlpha = elapsed >= flashStart && request.FlashDuration > 0f
                ? 1f - Mathf.Clamp01((elapsed - flashStart) / request.FlashDuration) : 0f;
            _flash.color = new Color(request.Accent.r, request.Accent.g, request.Accent.b,
                flashAlpha * request.Accent.a);
        }
    }
}
