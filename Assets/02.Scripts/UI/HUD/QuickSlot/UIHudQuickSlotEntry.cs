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
        private const float SlotRadius = 64f;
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

        private UIInputPromptIcon _prompt;
        private RectTransform _badge;
        private int _remainingSeconds;
        private bool _isHealing;
        private Image _hint;
        private float _feedbackUntil;

        internal void PrepareLayout(Vector2 direction, float panelDiameter)
        {
            // 키 안내와 수량도 슬롯과 같은 비율로 키운다.
            const float layoutDiameter = 240f;
            var slot = (RectTransform)transform;
            slot.localScale = Vector3.one * (panelDiameter / layoutDiameter);
            slot.anchoredPosition = direction * (SlotRadius * slot.localScale.x);
            _slotBackground.enabled = false;
            _rarityOutline.enabled = false;
            _stateGroup.blocksRaycasts = false;
            _useButton.navigation = new Navigation { mode = Navigation.Mode.None };
            _iconImage.rectTransform.sizeDelta = Vector2.one * 48f;
            _hint = new GameObject("UseHint", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _hint.rectTransform.SetParent(_iconImage.transform.parent, false);
            _hint.rectTransform.sizeDelta = Vector2.one * 58f;
            _hint.raycastTarget = false;
            _hint.enabled = false;
            _countRoot.GetComponent<Image>().enabled = false;
            _countText.fontSize = 21f;
            _countText.enableAutoSizing = true;
            _countText.fontSizeMax = 21f;
            _countText.fontSizeMin = 13f;
            _countText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            _badge = (RectTransform)_countRoot.transform;
            _badge.sizeDelta = new Vector2(40, 26);
            _emptyMark.GetComponent<TMPro.TMP_Text>().color = new Color(1, 1, 1, .35f);
            var cooldown = _cooldownFill.rectTransform;
            cooldown.localRotation = Quaternion.identity;
            cooldown.anchorMin = cooldown.anchorMax = Vector2.one * .5f;
            cooldown.sizeDelta = _iconImage.rectTransform.sizeDelta;
            cooldown.anchoredPosition = Vector2.zero;
            _cooldownFill.color = new Color(0, 0, 0, .72f);
            _cooldownFill.fillOrigin = (int)Image.Origin360.Top;
            _cooldownText.rectTransform.localRotation = Quaternion.identity;
            _cooldownText.fontSize = 24f;
            _cooldownText.fontStyle = FontStyles.Bold;
            _cooldownText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
            _hint.transform.SetAsLastSibling();

            _prompt = GetComponentInChildren<UIInputPromptIcon>(true);
            _prompt.GetComponent<Image>().enabled = false;
            _prompt.GetComponent<Outline>().enabled = false;
            _prompt.GetComponentInChildren<TMP_Text>(true).fontSizeMax = 19f;
        }

        internal void LayoutPrompt(Vector2 direction, bool shared)
        {
            // 바깥쪽 키 안내와 겹치는 오른쪽·아래쪽 수량만 안쪽으로 옮긴다.
            _badge.anchoredPosition = new Vector2(
                !shared && direction == Vector2.right ? -19 : 19,
                !shared && direction == Vector2.down ? 17 : -17);
            _prompt.gameObject.SetActive(!shared || _slotIndex == 0);
            if (!_prompt.gameObject.activeSelf) return;

            var key = (RectTransform)_prompt.transform;
            key.sizeDelta = shared ? Vector2.one * 58f : new Vector2(62, 36);
            key.anchoredPosition = shared
                ? -direction * SlotRadius
                : direction * 37f;
            _prompt.SetModifierOnly(shared);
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
            // 등록 아이템을 모두 소비해 인벤토리에서 사라지면(item == null 또는 count == 0)
            // 등록만 남아 아이콘·"+" 모두 없는 반쯤 채워진 버그 표시가 된다. 이 경우 빈 슬롯으로 취급한다.
            bool hasItem = item?.data != null && count > 0;
            _isHealing = hasItem && item.data is ConsumableSO { IsHealingEffect: true };

            if (_iconImage != null)
            {
                _iconImage.sprite = hasItem ? item.data.icon : null;
                _iconImage.enabled = _iconImage.sprite != null;
            }

            if (_countText != null)
            {
                _countText.text = hasItem ? count.ToString() : string.Empty;
                _countText.gameObject.SetActive(hasItem);
            }
            if (_countRoot != null)
                _countRoot.SetActive(hasItem && _remainingSeconds == 0);

            if (_emptyMark != null)
                _emptyMark.SetActive(!hasItem);

            _hasUsableCount = hasItem;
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

            if (_cooldownFill != null)
                _cooldownFill.fillAmount = onCooldown && duration > 0f
                    ? Mathf.Clamp01(remaining / duration)
                    : 0f;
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
