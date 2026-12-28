using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.UI.InputPrompt;
using UPlayGround.Data.Item;

namespace UPlayGround.UI
{
    /// <summary>
    /// HUD 소비 아이템 퀵슬롯 한 칸.
    /// 아이템 사용 규칙은 직접 판단하지 않고 <see cref="IUIInventoryService"/>에 위임한다.
    /// </summary>
    public sealed class UIHudQuickSlotEntry : MonoBehaviour
    {
        [SerializeField] private int _slotIndex;
        [SerializeField] private Image _slotBackground;
        [SerializeField] private Outline _rarityOutline;
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _countRoot;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private GameObject _emptyMark;
        [SerializeField] private CanvasGroup _stateGroup;
        [SerializeField] private Button _useButton;
        [SerializeField] private GameObject _cooldownRoot;
        [SerializeField] private Image _cooldownFill;
        [SerializeField] private TextMeshProUGUI _cooldownText;
        [Header("트윈 (DOTween)")]
        [SerializeField] private RectTransform _tweenTarget;
        [SerializeField] private float _usePunch = 0.16f;
        [SerializeField] private float _useDuration = 0.25f;

        public int ItemId => UIQuickSlotAssignments.GetItemId(_slotIndex);

        private Vector3 _baseScale = Vector3.one;
        private Tween _useTween;
        private bool _hasUsableCount;
        internal bool HasItem => _hasUsableCount;

        private UIInputPromptIcon _prompt;
        private RectTransform _badge;
        private int _remainingSeconds;
        private bool _isHealing;
        private Image _hint;
        private Image _rim;
        private Image _progress;
        private RawImage _disc;
        private RawImage _countInk;

        internal void SetInk(Texture2D ink)
        {
            _disc.texture = _countInk.texture = ink;
            _disc.enabled = _countInk.enabled = ink != null;
        }

        internal void SetRing(Sprite ring)
        {
            _rim.sprite = _progress.sprite = ring;
            _rim.enabled = _progress.enabled = ring != null;
        }

        private Image AddRing(string id, float diameter)
        {
            var ring = new GameObject(id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ring.transform.SetParent(transform, false);
            ring.rectTransform.sizeDelta = Vector2.one * diameter;
            ring.raycastTarget = false;
            ring.enabled = false;
            return ring;
        }

        private float _feedbackUntil;

        internal void PrepareLayout(int index)
        {
            var slot = (RectTransform)transform;
            slot.localScale = Vector3.one;
            _disc = new GameObject("Ink", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _disc.transform.SetParent(transform, false);
            _disc.transform.SetAsFirstSibling();
            _disc.rectTransform.sizeDelta = Vector2.one * 96;
            _disc.raycastTarget = false;
            _disc.enabled = false;
            _rim = AddRing("Rim", 94);
            _rim.transform.SetSiblingIndex(1);
            _progress = AddRing("Recovery", 94);
            _progress.transform.SetSiblingIndex(2);
            _progress.type = Image.Type.Filled;
            _progress.fillMethod = Image.FillMethod.Radial360;
            _progress.fillOrigin = (int)Image.Origin360.Top;
            _progress.fillAmount = 0;
            // 소모품 사용 입력과 같은 순서로 위에서 시계 방향으로 배치한다.
            slot.anchorMin = slot.anchorMax = slot.pivot = Vector2.one * .5f;
            slot.anchoredPosition = 80f * (index switch
            {
                0 => Vector2.up,
                1 => Vector2.right,
                2 => Vector2.down,
                _ => Vector2.left
            });
            _slotBackground.enabled = false;
            _rarityOutline.enabled = false;
            _stateGroup.blocksRaycasts = false;
            _useButton.navigation = new Navigation { mode = Navigation.Mode.None };
            _iconImage.rectTransform.sizeDelta = Vector2.one * 84f;
            _iconImage.preserveAspect = true;
            _iconImage.rectTransform.anchoredPosition = Vector2.up * 3;
            _hint = AddRing("UseHint", 108);
            _countRoot.GetComponent<Image>().enabled = false;
            _countText.fontStyle = FontStyles.Bold;
            _countText.color = HudGoldTrim.Ivory;
            _countText.alignment = TextAlignmentOptions.Center;
            _countText.fontSize = 29f;
            _countText.enableAutoSizing = true;
            _countText.fontSizeMax = 29f;
            _countText.fontSizeMin = 13f;
            _countText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            _badge = (RectTransform)_countRoot.transform;
            _badge.sizeDelta = new Vector2(55, 36);
            _countInk = Instantiate(_disc, _badge, false);
            _countInk.name = "CountInk";
            _countInk.transform.SetAsFirstSibling();
            _countInk.rectTransform.sizeDelta = new Vector2(64, 46);
            _emptyMark.SetActive(false);
            var cooldown = _cooldownFill.rectTransform;
            cooldown.localRotation = Quaternion.identity;
            cooldown.anchorMin = cooldown.anchorMax = Vector2.one * .5f;
            cooldown.sizeDelta = _iconImage.rectTransform.sizeDelta;
            cooldown.anchoredPosition = Vector2.zero;
            _cooldownFill.color = new Color(.02f, .06f, .1f, .56f);
            _cooldownFill.fillOrigin = (int)Image.Origin360.Top;
            _cooldownText.rectTransform.localRotation = Quaternion.identity;
            _cooldownText.fontSize = 30f;
            _cooldownText.fontStyle = FontStyles.Bold;
            _cooldownText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            // 회복 권장 표시가 조합키와 수량을 덮지 않도록 테두리 바로 위에 둔다.
            _hint.transform.SetSiblingIndex(3);

            _prompt = GetComponentInChildren<UIInputPromptIcon>(true);
            _prompt.StyleHud(46, 96);
            _prompt.GetComponent<Image>().enabled = false;
            _prompt.GetComponent<Outline>().enabled = false;
        }

        internal void LayoutPrompt(bool gamepad)
        {
            var key = (RectTransform)_prompt.transform;
            // 키보드는 금테 키캡의 실제 크기를 쓰고 패드는 두 그림을 함께 확대한다.
            key.sizeDelta = gamepad ? new Vector2(62, 44) : new Vector2(96, 46);
            key.localScale = gamepad ? Vector3.one * 1.2f : Vector3.one;
            key.anchoredPosition = Vector2.up * (gamepad ? 49f : 56f);
            // 네 칸을 모두 채워도 옆 칸 단축키를 가리지 않도록 수량을 아래에 정렬한다.
            _badge.anchoredPosition = Vector2.down * 40f;
            _prompt.gameObject.SetActive(_hasUsableCount);
            _prompt.EnableCompactPair();
        }

        private void Awake()
        {
            if (_tweenTarget != null)
                _baseScale = _tweenTarget.localScale;

            if (_useButton != null)
                _useButton.onClick.AddListener(TryUse);
        }

        private void OnDestroy()
        {
            KillTween();

            if (_useButton != null)
                _useButton.onClick.RemoveListener(TryUse);
        }

        private void OnDisable()
        {
            _feedbackUntil = 0f;
            KillTween();
        }

        internal void UpdatePresentation(float baseAlpha, bool lowHealth, UIVisualThemeSO theme)
        {
            bool ready = lowHealth && _isHealing && _remainingSeconds == 0;
            bool used = Time.unscaledTime < _feedbackUntil;
            _stateGroup.alpha = used || _remainingSeconds > 0 ? 1f : baseAlpha;
            _hint.enabled = (ready || used) && theme.ModifierRing != null;
            if (!_hint.enabled) return;
            _hint.sprite = theme.ModifierRing;
            Color color = theme.Warning;
            if (used) color.a *= Mathf.Clamp01((_feedbackUntil - Time.unscaledTime) / _useDuration);
            _hint.color = color;
        }

        public void Refresh(IUIInventoryService inventory)
        {
            int itemId = ItemId;
            ItemInstance item = inventory != null && itemId > 0
                ? inventory.GetItem(itemId)
                : null;
            int count = item != null
                ? inventory.GetItemCount(itemId)
                : 0;
            // 등록만 남고 수량이 없는 경우도 빈 슬롯으로 표시한다.
            bool hasItem = item?.data != null && count > 0;
            _isHealing = hasItem && item.data is ConsumableSO { IsHealingEffect: true };

            if (_iconImage != null)
            {
                _iconImage.sprite = hasItem ? item.data.icon : null;
                _iconImage.enabled = _iconImage.sprite != null;
            }

            if (_countText != null)
            {
                if (hasItem) _countText.SetText("{0}", count);
                else _countText.text = string.Empty;
                _countText.gameObject.SetActive(hasItem);
            }
            if (_countRoot != null)
                _countRoot.SetActive(hasItem && _remainingSeconds == 0);

            _hasUsableCount = hasItem;
            if (_prompt) _prompt.gameObject.SetActive(hasItem);
            if (_disc) _disc.color = hasItem ? Color.white : new Color(.42f, .48f, .54f, .8f);
            RefreshCooldown(inventory);
        }

        public void RefreshCooldown(IUIInventoryService inventory)
        {
            int itemId = ItemId;
            float remaining = 0f;
            float duration = 0f;
            bool onCooldown = _hasUsableCount && inventory != null
                && itemId > 0
                && inventory.TryGetConsumableCooldown(
                    itemId, out remaining, out duration);

            float ratio = onCooldown && duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
            if (_cooldownFill) _cooldownFill.fillAmount = ratio;
            if (_progress) _progress.fillAmount = ratio;
            if (_rim) _rim.color = !_hasUsableCount ? new Color(.74f, .74f, .72f, .49f) :
                onCooldown ? new Color(.5f, .64f, .74f, .52f) : new Color(.86f, .87f, .89f);
            // 아이템 세 개와 3초가 동시에 보이지 않게 한다. 마지막 1초도 실제 해제까지 유지한다.
            int seconds = onCooldown ? Mathf.CeilToInt(remaining) : 0;
            if (seconds != _remainingSeconds)
            {
                _remainingSeconds = seconds;
                _cooldownRoot.SetActive(onCooldown);
                _countRoot.SetActive(_hasUsableCount && !onCooldown);
                _iconImage.color = onCooldown ? Color.gray : Color.white;
                if (onCooldown) _cooldownText.SetText("{0}", seconds);
            }
            if (_useButton != null)
                _useButton.interactable = _hasUsableCount && !onCooldown;
        }

        public void TryUse()
        {
            if (UISvc.Party?.ActiveCharacter?.IsAlive() != true) return;
            var inventory = UISvc.Inventory;
            int itemId = ItemId;
            if (inventory == null || itemId <= 0)
                return;

            InventoryActionResult result = inventory.TryUseItem(itemId);
            if (result == InventoryActionResult.Success)
                PlayUseFeedback();

            Refresh(inventory);
        }

        private void PlayUseFeedback()
        {
            _feedbackUntil = Time.unscaledTime + _useDuration;
            if (UISvc.Settings?.Data?.reduceHudMotion == true) return;
            if (_tweenTarget == null || !_tweenTarget.gameObject.activeInHierarchy)
                return;

            _useTween?.Kill(complete: true);
            _tweenTarget.localScale = _baseScale;
            _useTween = _tweenTarget
                .DOPunchScale(Vector3.one * _usePunch, _useDuration, vibrato: 1, elasticity: 0.5f)
                .SetUpdate(true);
        }

        private void KillTween()
        {
            _useTween?.Kill(complete: true);
            _useTween = null;
            if (_tweenTarget != null)
                _tweenTarget.localScale = _baseScale;
        }
    }
}
