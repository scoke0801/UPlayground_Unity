using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;

namespace UPlayGround.UI
{
    /// <summary>
    /// 인벤토리 화면의 캐릭터 장비 슬롯 하나(주/보조 무기 + 방어구 5부위 + 파티 행글라이더).
    /// 착용한 물품이나 빈 부위의 그림을 표시하고, 누르면 가방에 선택한 부위를 알린다.
    /// </summary>
    public class UIEquipmentSlot : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private GameObject _emptyOverlay;      // 빈 슬롯 표시
        [SerializeField] private TextMeshProUGUI _slotLabel;    // "주무기", "머리" 등
        [SerializeField] private EquipPosition _slot = EquipPosition.None;

        [SerializeField] private Button _button;
        public Button Button => _button;
        private Action<EquipPosition> _onClick;

        private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke(_slot));

        public EquipPosition Slot => _slot;

        public void SetSlot(EquipPosition slot) => _slot = slot;

        public void SetClickHandler(Action<EquipPosition> onClick) => _onClick = onClick;

        public void SetLabel(string text)
        {
            if (_slotLabel != null)
                _slotLabel.text = text;
        }

        public void SetItem(ItemSO item)
        {
            bool has = item != null;
            if (_icon != null)
            {
                _icon.sprite  = item != null ? item.icon : null;
                _icon.enabled = has && item.icon != null;
            }
            if (_emptyOverlay != null)
                _emptyOverlay.SetActive(!has);
        }

    }
}
