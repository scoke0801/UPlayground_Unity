using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 임무 상세에서 물품의 그림과 이름, 수량을 한 줄에 표시한다.
    /// 골드/경험치는 별도 고정 필드로 표시하고, 이 슬롯은 아이템 보상 목록에만 쓴다.
    /// </summary>
    public class UIQuestRewardSlot : MonoBehaviour
    {
        [SerializeField] private Image           _imgIcon;
        [SerializeField] private TextMeshProUGUI _txtName;
        [SerializeField] private TextMeshProUGUI _txtCount;

        public void Init(int itemId, int count)
        {
            var itemData = Svc.Item != null ? Svc.Item.GetItemData(itemId) : null;
            if (itemData != null && itemData.icon != null)
            {
                _imgIcon.sprite  = itemData.icon;
                _imgIcon.enabled = true;
            }
            else
            {
                _imgIcon.enabled = false;
            }

            _txtName.text = itemData != null ? itemData.itemName : "물품";
            _txtCount.text = $"{count:N0}개";
        }
    }
}
