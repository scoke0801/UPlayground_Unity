using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.InputDefine;

namespace UPlayGround.UI.Inventory.EditorTools
{
    public sealed partial class UIInventoryPrefabBuilder
    {
        private void BuildDetail(SerializedObject so, Transform panel)
        {
            Paint(panel, Ink).raycastTarget = true;
            Texture(Node(panel, "Night"), _night).color = new Color32(159, 192, 255, 186);
            var close = Node(panel, "Close", .79f, .013f, .183f, .066f);
            Ref(so, "_btnClose", Click(close, Paint(close, Color.white, _inkStroke)));
            Text(Node(close, "Label"), "닫기", 34, Paper);
            var empty = Node(panel, "EmptyDetail", .08f, .399f, .84f, .202f);
            Text(Node(empty, "Hint", 0, .39f, 1, .58f), "선택한 물품이 없습니다", 39, Silver);
            Ref(so, "_detailEmpty", empty.gameObject);
            var detail = Node(panel, "Selected", .061f, 0, .878f, 1);
            Ref(so, "_selectedItemPrefab", detail.gameObject);
            Ref(so, "_selectedRarityText", Text(Node(detail, "Rarity", 0, .017f, .23f, .062f),
                "", 36, Gold, TextAlignmentOptions.Left, true));
            Ref(so, "_selectedItemTypeText", Text(Node(detail, "Type", .232f, .017f, .49f, .062f),
                "", 35, Silver, TextAlignmentOptions.Left));

            Ref(so, "_selectedItemImage", Icon(Node(detail, "Icon", .21f, .091f, .58f, .204f)));
            Ref(so, "_selectedItemNameText", Text(Node(detail, "Name", 0, .313f, 1, .071f), "", 52, Paper,
                TextAlignmentOptions.Center, true));
            Ref(so, "_selectedItemCountText", Text(Node(detail, "Count", .02f, .386f, .46f, .049f), "", 34, Silver));
            Ref(so, "_selectedWeightText", Text(Node(detail, "Weight", .52f, .386f, .46f, .049f), "", 34, Silver));
            Paint(Node(detail, "Rule", 0, .447f, 1, .0016f), new Color32(241, 216, 172, 116));

            var area = Node(detail, "ReadingArea", 0, .467f, 1, .338f);
            Ref(so, "_readingArea", area);
            var scroll = Scroll(Node(area, "Description", 0, 0, .965f, 1));
            AddScrollBar(scroll, Node(area, "Scrollbar", .986f, 0, .009f, 1), Gold);
            var focus = Ensure<UIInventoryDetailScroll>(scroll.transform);
            focus.transition = Selectable.Transition.None;
            Ref(so, "_detailFocus", focus);
            Ref(so, "_detailScroll", scroll);
            Stack(scroll.content, 23);
            var stats = Node(scroll.content, "Effects");
            Stack(stats, 12);
            Ref(so, "_statPanel", stats.gameObject);
            Ref(so, "_statTemplate", Paragraph(Node(stats, "Effect"), "", 36, Gold, true));
            var compare = Node(scroll.content, "Comparison");
            Stack(compare, 10);
            Ref(so, "_comparisonPanel", compare.gameObject);
            Ref(so, "_comparisonItemNameText", Paragraph(Node(compare, "Current"), "", 34, Silver, true));
            Ref(so, "_comparisonStatsText", Paragraph(Node(compare, "Changes"), "", 34, Paper));
            Ref(so, "_selectedItemDescText", Paragraph(Node(scroll.content, "Description"), "", 35, Paper));

            BuildQuickSlots(so, Node(detail, "QuickSlots", 0, .701f, 1, .113f));
            Ref(so, "_feedback", Text(Node(panel, "Feedback", .032f, .818f, .936f, .059f), "", 33, Gold));
            Ref(so, "_useButton", Action(Node(detail, "Use", -.02f, .879f, .599f, .105f),
                "사용", Color.white, Paper, _redStroke, 41));
            Ref(so, "_equipButton", Action(Node(detail, "Equip", -.02f, .879f, .599f, .105f),
                "장착", Color.white, Paper, _redStroke, 41));
            Ref(so, "_dropButton", Action(Node(detail, "Drop", .628f, .892f, .372f, .082f),
                "버리기", Color.white, Paper, _inkStroke, 34));
            detail.gameObject.SetActive(false);
        }

        private void BuildQuickSlots(SerializedObject so, Transform row)
        {
            Ref(so, "_quickSlotRegistrationRoot", row.gameObject);
            Text(Node(row, "Title", 0, 0, 1, .34f), "퀵슬롯 등록", 31, Silver, TextAlignmentOptions.Left);
            string[] actions = { PlayerAction.QuickSlot_Up, PlayerAction.QuickSlot_Right,
                PlayerAction.QuickSlot_Down, PlayerAction.QuickSlot_Left };
            var buttons = new UICommonButton[actions.Length];
            var icons = new Image[actions.Length];
            var marks = new GameObject[actions.Length];
            for (int i = 0; i < actions.Length; i++)
            {
                var slot = Node(row, $"Slot{i}", i * .253f, .39f, .235f, .59f);
                // 방향키의 빨간 방향 표시가 유지되도록 흰 글리프를 짙은 바탕에 놓는다.
                buttons[i] = Action(slot, "", Color.white, Paper, _inkStroke);
                Prompt(Node(slot, "Prompt", .025f, .063f, .672f, .874f), actions[i], "", Color.white, true);
                icons[i] = Icon(Node(slot, "Item", .68f, .102f, .308f, .796f));
                var mark = Node(slot, "Assigned", -.005f, .843f, 1.01f, .19f);
                Paint(mark, Color.white, _redStroke);
                marks[i] = mark.gameObject;
                marks[i].SetActive(false);
            }
            Refs(so, "_quickSlotButtons", buttons);
            Refs(so, "_quickIcons", icons);
            Refs(so, "_quickMarks", marks);
        }

        private void BuildDropConfirm(SerializedObject so, Transform parent)
        {
            var veil = Node(parent, "ConfirmDrop");
            Paint(veil, new Color32(12, 16, 28, 202)).raycastTarget = true;
            var box = Node(veil, "Question", .307f, .292f, .386f, .416f);
            Paint(box, Color.white, _tile);
            Ref(so, "_dropQuestion", Text(Node(box, "Item", .052f, .135f, .896f, .195f), "", 46, Ink,
                TextAlignmentOptions.Center, true));
            Text(Node(box, "Warning", .05f, .34f, .9f, .144f), "버린 물품은 되찾을 수 없습니다.", 35, Red);
            Ref(so, "_dropCancel", Action(Node(box, "Cancel", .071f, .593f, .407f, .247f),
                "취소", Color.white, Paper, _inkStroke));
            Ref(so, "_dropAccept", Action(Node(box, "Confirm", .522f, .593f, .407f, .247f),
                "버리기", Color.white, Paper, _redStroke));
            Ref(so, "_dropConfirm", veil.gameObject);
            veil.gameObject.SetActive(false);
        }
    }
}
