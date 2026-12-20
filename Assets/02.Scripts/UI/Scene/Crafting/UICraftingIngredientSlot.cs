using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 제작 UI — 재료 슬롯 1개
    /// UI_Crafting의 재료 리스트에서 Instantiate해 사용한다.
    /// </summary>
    public class UICraftingIngredientSlot : MonoBehaviour
    {
        [SerializeField] private Image            _imgIcon;
        [SerializeField] private TextMeshProUGUI  _txtName;
        [SerializeField] private TextMeshProUGUI  _txtCount;   // "보유/필요"
        [SerializeField] private Color _sufficient = new Color32(140, 229, 184, 255);
        [SerializeField] private Color _insufficient = new Color32(255, 154, 133, 255);

        private int _ingredientItemID;

        /// <summary>
        /// 슬롯 데이터 설정.
        /// quantity : 현재 UI에서 선택된 제작 수량 (재료 필요 수량에 곱해진다)
        /// </summary>
        public void Init(int ingredientItemID, int requiredPerCraft, int quantity = 1, bool? isAvailable = null)
        {
            _ingredientItemID = ingredientItemID;

            var itemData = Svc.Item.GetItemData(ingredientItemID);
            int needed   = requiredPerCraft * quantity;
            int have     = UISvc.Inventory.GetItemCount(ingredientItemID);

            // 아이콘 / 이름
            if (itemData != null)
            {
                _imgIcon.sprite  = itemData.icon;
                _imgIcon.color   = Color.white;
                _imgIcon.enabled = itemData.icon != null;
                _txtName.text    = itemData.itemName;
            }
            else
            {
                _imgIcon.enabled = false;
                _txtName.text    = "알 수 없는 재료";
                Debug.LogWarning($"[Crafting] 재료 데이터를 찾을 수 없습니다: itemId={ingredientItemID}", this);
            }

            ApplyCountState(have, needed, isAvailable);
        }

        /// <summary>
        /// 인벤토리 변동 후 수량만 갱신할 때 사용
        /// </summary>
        public void RefreshCount(int requiredPerCraft, int quantity = 1, bool? isAvailable = null)
        {
            int needed = requiredPerCraft * quantity;
            int have   = UISvc.Inventory.GetItemCount(_ingredientItemID);

            ApplyCountState(have, needed, isAvailable);
        }

        private void ApplyCountState(int have, int needed, bool? isAvailable = null)
        {
            bool sufficient = isAvailable ?? have >= needed;
            _txtCount.text = have < needed
                ? $"{have:N0} / {needed:N0}    {needed - have:N0}개 부족"
                : $"{have:N0} / {needed:N0}";
            _txtCount.color = sufficient ? _sufficient : _insufficient;
        }
    }
}
