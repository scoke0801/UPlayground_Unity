using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI.Inventory.EditorTools
{
    public sealed partial class UIInventoryPrefabBuilder
    {
        private void BuildItem(RectTransform root)
        {
            using var so = new SerializedObject(Ensure<UIInventorySlot>(root));
            Ref(so, "_button", Click(root, Paint(root, new Color32(90, 55, 38, 22), _tile)));
            var selected = Node(root, "Selection", -.035f, -.03f, 1.07f, 1.06f);
            Paint(selected, Red, _tile);
            Ref(so, "_selection", selected.gameObject);
            selected.gameObject.SetActive(false);
            Paint(Node(root, "Paper"), new Color32(253, 254, 255, 255), _tile);
            var hover = Node(root, "Hover");
            Paint(hover, new Color32(254, 198, 121, 74), _tile);
            Ref(so, "_hover", hover.gameObject);
            hover.gameObject.SetActive(false);
            Ref(so, "_imgRarity", Paint(Node(root, "Grade", .25f, .033f, .5f, .033f), Grey));
            Ref(so, "_imgItem", Icon(Node(root, "Icon", .09f, .08f, .82f, .63f)));
            var shade = Node(root, "Cooldown", .08f, .075f, .84f, .642f);
            var fill = Paint(Node(shade, "Fill"), new Color32(27, 33, 50, 196), _tile);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            Ref(so, "_cooldownRoot", shade.gameObject);
            Ref(so, "_cooldownFill", fill);
            Ref(so, "_cooldownText", Text(Node(shade, "Seconds"), "", 34, Paper));
            shade.gameObject.SetActive(false);

            var badge = Node(root, "Equipped", -.025f, -.015f, .4f, .37f);
            Paint(badge, Ink, _tile);
            Ref(so, "_equippedBadge", badge.gameObject);
            Ref(so, "_equippedPortrait", Icon(Node(badge, "Head", .06f, .03f, .87f, .9f)));
            Ref(so, "_equippedBadgeText", Text(Node(badge, "More", .03f, .48f, .94f, .5f), "", 27, Gold,
                TextAlignmentOptions.Right, true));
            badge.gameObject.SetActive(false);

            Ref(so, "_txtCount", Badge(root, "Count", .49f, .535f, .5f, Ink, Paper));
            Ref(so, "_txtEnhance", Badge(root, "Enhancement", .55f, .02f, .45f, Red, Paper));
            Ref(so, "_name", Text(Node(root, "Name", .04f, .715f, .92f, .24f), "", 34, Ink,
                TextAlignmentOptions.Center, true));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private TextMeshProUGUI Badge(Transform parent, string name, float x, float y, float w, Color bg, Color fg)
        {
            var wrapper = Node(parent, name, x, y, w, .198f);
            Paint(wrapper, bg, _tile);
            var label = Text(Node(wrapper, "Value", .06f, 0, .88f, 1), "", 32, fg, TextAlignmentOptions.Center, true);
            wrapper.gameObject.SetActive(false);
            return label;
        }

        private void BuildMember(RectTransform root)
        {
            using var so = new SerializedObject(Ensure<UIPartyEquipSelectorEntry>(root));
            Ref(so, "_button", Click(root, Paint(root, new Color32(255, 255, 255, 214), _tile)));
            var size = Ensure<LayoutElement>(root);
            size.preferredWidth = 165;
            size.minWidth = 100;
            Ref(so, "_portrait", Icon(Node(root, "Portrait", .06f, .017f, .88f, .54f)));
            Ref(so, "_nameText", Text(Node(root, "Name", .06f, .55f, .88f, .306f), "", 30, Ink,
                TextAlignmentOptions.Center, true));
            var active = Node(root, "Active", .045f, .06f, .102f, .28f);
            Paint(active, Red, _tile);
            Ref(so, "_activeBadge", active.gameObject);
            var selected = Node(root, "Selection", -.02f, .84f, 1.04f, .2f);
            Paint(selected, Color.white, _redStroke);
            Ref(so, "_selectedHighlight", selected.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private UIEquipmentSlot Gear(Transform parent, EquipPosition position, int i)
        {
            var rect = Node(parent, position.ToString(), i % 4 * .252f, i / 4 * .512f, .238f, .478f);
            var button = Click(rect, Paint(rect, Color.white, _tile));
            var slot = Ensure<UIEquipmentSlot>(rect);
            slot.SetSlot(position);
            using var so = new SerializedObject(slot);
            var symbol = Node(rect, "Empty", .14f, .09f, .72f, .56f);
            Texture(Node(symbol, "Icon"), _symbols, i).color = new Color(1, 1, 1, .68f);
            Ref(so, "_button", button);
            Ref(so, "_emptyOverlay", symbol.gameObject);
            Ref(so, "_icon", Icon(Node(rect, "Item", .1f, .075f, .8f, .6f)));
            Ref(so, "_slotLabel", Text(Node(rect, "Label", .026f, .66f, .948f, .298f),
                position.ToDisplayString(), 31, Grey, TextAlignmentOptions.Center, true));
            so.ApplyModifiedPropertiesWithoutUndo();
            return slot;
        }
    }
}
