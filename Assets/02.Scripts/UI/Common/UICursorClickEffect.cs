using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    /// <summary>
    /// 마우스 커서가 표시된 동안 클릭 위치에 HUD 스킬 슬롯과 같은 번짐 FX를 표시한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class UICursorClickEffect : MonoBehaviour
    {
        private sealed class Bloom
        {
            public Image Image;
            public float StartedAt;
            public float Duration;
            public bool IsPlaying;
        }

        [Header("번짐")]
        [SerializeField, Min(1)] private int _poolSize = 8;
        [SerializeField] private bool _includeSecondaryButtons = true;

        private readonly List<Bloom> _blooms = new();
        private RectTransform _rootRect;
        private Canvas _canvas;
        private int _nextBloomIndex;

        private void Awake()
        {
            _rootRect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            EnsurePool();
        }

        private void LateUpdate()
        {
            // System Canvas에 UI가 나중에 추가되더라도 클릭 FX가 항상 최상단에 남도록 한다.
            transform.SetAsLastSibling();

            Mouse mouse = Mouse.current;
            if (mouse != null && Cursor.visible && WasClickedThisFrame(mouse))
                Play(mouse.position.ReadValue());

            AnimateBlooms();
        }

        private bool WasClickedThisFrame(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                return true;

            return _includeSecondaryButtons
                   && (mouse.rightButton.wasPressedThisFrame
                       || mouse.middleButton.wasPressedThisFrame);
        }

        private void Play(Vector2 screenPosition)
        {
            // 그림·크기·시간은 스킬 슬롯과 같은 테마 값을 쓴다.
            UIVisualThemeSO theme = UIVisualThemeProvider.Current;
            if (theme == null || theme.PaintBloom == null)
                return;

            Camera eventCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rootRect,
                    screenPosition,
                    eventCamera,
                    out Vector2 localPosition))
            {
                return;
            }

            EnsurePool();
            Bloom bloom = _blooms[_nextBloomIndex];
            _nextBloomIndex = (_nextBloomIndex + 1) % _blooms.Count;

            bloom.Image.sprite = theme.PaintBloom;
            bloom.Image.rectTransform.anchoredPosition = localPosition;
            bloom.Image.rectTransform.sizeDelta = Vector2.one * theme.BloomSize;
            UISkillSlot.ApplyPaintBloom(bloom.Image, 0f);
            bloom.Image.gameObject.SetActive(true);
            bloom.StartedAt = Time.unscaledTime;
            bloom.Duration = Mathf.Max(0.01f, theme.BloomDuration);
            bloom.IsPlaying = true;
        }

        private void AnimateBlooms()
        {
            foreach (Bloom bloom in _blooms)
            {
                if (!bloom.IsPlaying)
                    continue;

                float progress = Mathf.Clamp01((Time.unscaledTime - bloom.StartedAt) / bloom.Duration);
                UISkillSlot.ApplyPaintBloom(bloom.Image, progress);

                if (progress < 1f)
                    continue;

                bloom.IsPlaying = false;
                bloom.Image.gameObject.SetActive(false);
            }
        }

        private void EnsurePool()
        {
            int targetCount = Mathf.Max(1, _poolSize);
            while (_blooms.Count < targetCount)
            {
                var bloomObject = new GameObject(
                    $"CursorClickBloom_{_blooms.Count + 1}",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));

                var bloomRect = (RectTransform)bloomObject.transform;
                bloomRect.SetParent(transform, false);
                bloomRect.anchorMin = new Vector2(0.5f, 0.5f);
                bloomRect.anchorMax = new Vector2(0.5f, 0.5f);
                bloomRect.pivot = new Vector2(0.5f, 0.5f);

                var image = bloomObject.GetComponent<Image>();
                image.raycastTarget = false;
                bloomObject.SetActive(false);

                _blooms.Add(new Bloom { Image = image });
            }
        }
    }
}
