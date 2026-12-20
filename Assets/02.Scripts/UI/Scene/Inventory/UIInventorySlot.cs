using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;

namespace UPlayGround.UI
{
    /// <summary>포커스가 상세 행동으로 넘어가도 선택한 물품은 계속 표시한다.</summary>
    public sealed class UIInventorySlot : MonoBehaviour, ISelectHandler, ISubmitHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IUIFocusPresentation
    {
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _txtCount;
        [SerializeField] private TextMeshProUGUI _txtEnhance;
        [SerializeField] private Image _imgItem;
        [SerializeField] private Image _imgRarity;
        [SerializeField] private GameObject _selection;
        [SerializeField] private GameObject _hover;
        [SerializeField] private GameObject _equippedBadge;
        [SerializeField] private Image _equippedPortrait;
        [SerializeField] private TextMeshProUGUI _equippedBadgeText;
        [SerializeField] private GameObject _cooldownRoot;
        [SerializeField] private Image _cooldownFill;
        [SerializeField] private TextMeshProUGUI _cooldownText;

        private ItemSO _itemData;
        private int _itemCount;
        private int _enhanceLevel;
        private UI_Scene_Inventory _parent;
        public int SlotKey { get; private set; } = -1;
        public Selectable Selectable => _button;
        public bool SuppressGlobalFocusIndicator => true;
        public RectTransform GlobalFocusIndicatorTarget => null;

        public void Bind(UI_Scene_Inventory inventory, ItemInstance item)
        {
            _parent = inventory;
            _itemData = item.data;
            _itemCount = item.count;
            _enhanceLevel = item.enhancementLevel;
            SlotKey = item.inventorySlotKey;
            gameObject.SetActive(true);
            _hover.SetActive(false);
            _name.text = _itemData.itemName;
            _imgRarity.color = _itemData.itemRarity.ToColor();
            _imgItem.sprite = _itemData.icon;
            _imgItem.enabled = _itemData.icon != null;
            _txtCount.transform.parent.gameObject.SetActive(_itemCount > 1);
            _txtCount.text = _itemCount > 1 ? _itemCount.ToString("N0") : string.Empty;
            _txtEnhance.transform.parent.gameObject.SetActive(_enhanceLevel > 0);
            _txtEnhance.text = _enhanceLevel > 0 ? $"+{_enhanceLevel}" : string.Empty;
            RefreshStatus();
        }

        public void SetSelected(bool selected) => _selection.SetActive(selected);

        // 메뉴에서 게임 시간이 멈추므로 물품을 갱신할 때만 남은 시간을 읽는다.
        public void RefreshStatus()
        {
            var inventory = UISvc.Inventory;
            float remaining = 0f;
            float duration = 0f;
            bool cooling = _itemData is ConsumableSO && inventory != null &&
                inventory.TryGetConsumableCooldown(_itemData.itemId, out remaining, out duration);
            _cooldownRoot.SetActive(cooling);
            if (cooling)
            {
                _cooldownFill.fillAmount = duration > 0 ? Mathf.Clamp01(remaining / duration) : 0f;
                _cooldownText.text = $"{remaining:0.0}초";
            }

            var actors = _itemData is EquipmentSO ? inventory?.GetEquippingCharacters(SlotKey) : null;
            bool worn = _itemData is EquipmentSO && inventory?.IsInventorySlotEquipped(SlotKey) == true;
            _equippedBadge.SetActive(worn);
            if (!worn) return;
            _equippedPortrait.sprite = actors != null && actors.Count > 0
                ? UISvc.Party?.PartyMemberDataSO?.GetHeadSprite(actors[0]) : null;
            _equippedPortrait.enabled = _equippedPortrait.sprite != null;
            _equippedBadgeText.text = actors?.Count > 1 ? $"+{actors.Count - 1}" :
                _equippedPortrait.enabled ? string.Empty : "착용";
        }

        public void OnPointerEnter(PointerEventData eventData) => _hover.SetActive(true);
        public void OnPointerExit(PointerEventData eventData) => _hover.SetActive(false);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                OnSelect(eventData);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_itemData != null && _button.IsInteractable())
                _parent?.SelectSlot(_itemData, _itemCount, SlotKey);
        }

        public void OnSubmit(BaseEventData eventData) => _parent?.FocusItemActions();
    }
}
