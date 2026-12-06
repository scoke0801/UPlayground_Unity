using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;

namespace UPlayGround.Manager
{
    /// <summary>파티 공용 행글라이더 칸. 교대와 무관하게 파티가 하나를 장착한다.</summary>
    public partial class InventoryManager
    {
        private int _partyGliderSlotKey = -1;

        // 새 게임도 불러오기도 거치지 않은 상태(씬 직접 실행)와 행글라이더 도입 전 저장은 한 번 지급받는다.
        private bool _needsFallbackGlider = true;

        public GliderGradeProfileSO EquippedGliderProfile =>
            GetEquipmentDataBySlotKey(_partyGliderSlotKey)?.gliderProfile;

        /// <summary>새 게임 초기화 직후 시작 맵의 행글라이더를 지급·장착한다.</summary>
        public void PrepareNewGameStartingGlider(EquipmentSO glider)
        {
            if (glider != null)
                GrantAndEquipPartyGlider(glider);
        }

        /// <summary>
        /// 행글라이더를 하나도 갖지 않았을 때만 지급한다. 장착은 플레이어에게 맡긴다.
        /// 장착 여부가 아니라 보유 여부로 판단해 해제해 둔 사람에게 두 번 주지 않는다.
        /// </summary>
        public bool TryGrantGliderIfNone(EquipmentSO glider)
        {
            if (!IsGliderEquipment(glider) || OwnsAnyGlider())
                return false;

            AddEquipmentInstances(glider, 1, true);
            return true;
        }

        private bool OwnsAnyGlider()
        {
            foreach (ItemInstance item in _itemPair.Values)
                if (item?.data is EquipmentSO { equipSlot: EquipPosition.Glider })
                    return true;
            return false;
        }

        private static bool IsGliderEquipment(EquipmentSO equipment) =>
            equipment != null && equipment.equipSlot == EquipPosition.Glider && equipment.gliderProfile != null;

        private bool IsPartyGliderSlot(int inventorySlotKey) =>
            inventorySlotKey >= 0 && inventorySlotKey == _partyGliderSlotKey;

        private InventoryActionResult EquipPartyGlider(int inventorySlotKey)
        {
            if (_partyGliderSlotKey == inventorySlotKey)
                return InventoryActionResult.Success;

            _partyGliderSlotKey = inventorySlotKey;
            OnPartyEquipmentChanged?.Invoke();
            return InventoryActionResult.Success;
        }

        private InventoryActionResult UnequipPartyGlider()
        {
            if (_partyGliderSlotKey < 0)
                return InventoryActionResult.Failed;

            _partyGliderSlotKey = -1;
            OnPartyEquipmentChanged?.Invoke();
            return InventoryActionResult.Success;
        }

        private void RestorePartyGlider(int savedSlotKey)
        {
            _partyGliderSlotKey = GetEquipmentDataBySlotKey(savedSlotKey)?.equipSlot == EquipPosition.Glider
                ? savedSlotKey
                : -1;
        }

        /// <summary>
        /// 지급 데이터와 저장 복원이 모두 준비된 뒤 한 번만 지급한다. 준비 전에는 대기 상태를 유지해
        /// 그 사이의 저장이 지급 여부를 확정하지 않게 한다.
        /// </summary>
        private void TryGrantFallbackGlider()
        {
            if (!_needsFallbackGlider || _pendingLoad != null || _startingInventory == null)
                return;

            _needsFallbackGlider = false;
            if (_startingInventory.fallbackGlider != null)
                GrantAndEquipPartyGlider(_startingInventory.fallbackGlider);
        }

        // 획득 알림을 내지 않는다. 지급이 장비 안내나 수집 목표를 건드리면 안 된다.
        private void GrantAndEquipPartyGlider(EquipmentSO glider)
        {
            if (!IsGliderEquipment(glider))
            {
                UnityEngine.Debug.LogError($"[InventoryManager] '{glider.name}'은 행글라이더 장비가 아닙니다.", glider);
                return;
            }

            EquipPartyGlider(AddEquipmentInstance(glider, false));
            RaiseInventoryChanged();
        }
    }
}
