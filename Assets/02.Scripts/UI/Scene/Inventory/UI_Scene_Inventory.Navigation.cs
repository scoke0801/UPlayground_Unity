using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    public partial class UI_Scene_Inventory
    {
        private Selectable CurrentTab => _tabGroup.GetTab(Mathf.Max(0, _tabGroup.SelectedIndex)).Button;
        private Selectable CurrentItemOrTab => _selectedIndex >= 0 ? _uiSlots[_selectedIndex].Selectable : CurrentTab;

        private static void SetFocusTarget(Selectable target)
        {
            var system = EventSystem.current;
            if (system != null && !system.alreadySelecting && UIFocusNavigation.IsNavigable(target))
                system.SetSelectedGameObject(target.gameObject);
        }

        private static void Connect(Selectable target, Selectable left, Selectable right,
            Selectable up, Selectable down)
        {
            target.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = left,
                selectOnRight = right,
                selectOnUp = up,
                selectOnDown = down,
            };
        }

        private Selectable PrimaryAction => _useButton.gameObject.activeSelf ? _useButton.Button :
            _equipButton.gameObject.activeSelf ? _equipButton.Button : null;

        internal void FocusItemActions()
        {
            if (HasMenuOverlay || _selectedIndex < 0) return;
            // 물품에서 바로 확인을 두 번 눌러도 버리기에 진입하지 않는다.
            SetFocusTarget(PrimaryAction ?? (_quickSlotRegistrationRoot.activeSelf
                ? _quickSlotButtons[0].Button : _detailFocus));
        }

        private void RebuildItemNavigation()
        {
            if (!IsVisible || _tabGroup == null || _tabGroup.SelectedIndex < 0) return;
            int columns = Mathf.Max(1, _itemGrid.constraintCount);
            Selectable current = CurrentItemOrTab;
            Selectable category = CurrentTab;
            Selectable sort = _sortButton.Button;
            Selectable close = _btnClose;
            Selectable detail = _selectedIndex >= 0 ? _detailFocus : close;
            Selectable primary = PrimaryAction;
            Selectable drop = _dropButton.gameObject.activeSelf ? _dropButton.Button : null;
            Selectable quick = _quickSlotRegistrationRoot.activeSelf ? _quickSlotButtons[0].Button : null;
            Selectable action = primary ?? quick ?? detail;
            Selectable gear = _equipmentSlots[0].Button;
            Selectable member = null;
            int count = 0;
            while (count < _partyEntries.Count && _partyEntries[count].gameObject.activeSelf)
            {
                var entry = _partyEntries[count++];
                if (entry.Type == _selectedCharacter || member == null) member = entry.Button;
            }

            for (int i = 0; i < count; i++)
                Connect(_partyEntries[i].Button,
                    i > 0 ? _partyEntries[i - 1].Button : null,
                    i + 1 < count ? _partyEntries[i + 1].Button : category,
                    null, _equipmentSlots[Mathf.Min(i, 3)].Button);

            const int gearColumns = 4;
            for (int i = 0; i < _equipmentSlots.Length; i++)
                Connect(_equipmentSlots[i].Button,
                    i % gearColumns > 0 ? _equipmentSlots[i - 1].Button : null,
                    i % gearColumns < gearColumns - 1 ? _equipmentSlots[i + 1].Button : current,
                    i < gearColumns ? member ?? category : _equipmentSlots[i - gearColumns].Button,
                    i + gearColumns < _equipmentSlots.Length ? _equipmentSlots[i + gearColumns].Button : null);

            for (int i = 0; i < _tabGroup.TabCount; i++)
                Connect(_tabGroup.GetTab(i).Button,
                    i > 0 ? _tabGroup.GetTab(i - 1).Button : member ?? gear,
                    i + 1 < _tabGroup.TabCount ? _tabGroup.GetTab(i + 1).Button : detail,
                    sort, _selectedIndex >= 0 ? current : gear);

            for (int i = 0; i < _visibleItemCount; i++)
            {
                int col = i % columns;
                int nextRow = (i / columns + 1) * columns;
                Connect(_uiSlots[i].Selectable,
                    col > 0 ? _uiSlots[i - 1].Selectable : i < columns && member != null ? member : _equipmentSlots[3].Button,
                    col < columns - 1 && i + 1 < _visibleItemCount ? _uiSlots[i + 1].Selectable : detail,
                    i >= columns ? _uiSlots[i - columns].Selectable : category,
                    nextRow < _visibleItemCount ? _uiSlots[Mathf.Min(i + columns, _visibleItemCount - 1)].Selectable : action);
            }

            Connect(sort, member ?? category, close, null, category);
            Connect(close, sort, null, null, _selectedIndex >= 0 ? detail : category);
            Connect(_detailFocus, current, null, close, quick ?? primary ?? drop ?? current);
            if (quick != null)
            {
                for (int i = 0; i < _quickSlotButtons.Length; i++)
                    Connect(_quickSlotButtons[i].Button, i > 0 ? _quickSlotButtons[i - 1].Button : current,
                        i + 1 < _quickSlotButtons.Length ? _quickSlotButtons[i + 1].Button : null,
                        detail, i < 2 ? primary ?? drop : drop ?? primary);
            }
            if (primary != null) Connect(primary, current, drop, quick ?? detail, null);
            if (drop != null) Connect(drop, primary ?? current, null, quick ?? detail, null);
            Connect(_dropCancel.Button, null, _dropAccept.Button, null, null);
            Connect(_dropAccept.Button, _dropCancel.Button, null, null, null);
            SetDefaultFocus(current);
        }
    }
}
