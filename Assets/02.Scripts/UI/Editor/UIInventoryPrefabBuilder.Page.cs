using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.InputDefine;

namespace UPlayGround.UI.Inventory.EditorTools
{
    public sealed partial class UIInventoryPrefabBuilder
    {
        private void BuildPage(RectTransform root)
        {
            using var so = new SerializedObject(Ensure<UI_Scene_Inventory>(root));
            Ref(so, "_itemPanelPrefab", _item);
            Ref(so, "_partyEntryPrefab", _member);
            var window = Node(root, "Window");
            Ensure<UISafeAreaFitter>(window);
            Ref(so, "_sceneContent", window);
            so.FindProperty("_openDuration").floatValue = _db.menuTransition;
            so.FindProperty("_closeDuration").floatValue = _db.menuTransition;
            so.FindProperty("_slideOffset").vector2Value = new Vector2(0, -24);
            var body = Node(window, "Body");
            Ref(so, "_body", Ensure<CanvasGroup>(body));
            Texture(Node(body, "Paper"), _paper).raycastTarget = true;
            BuildCharacter(so, Node(body, "Character", .018f, .025f, .236f, .95f));
            Paint(Node(body, "Divider", .269f, .041f, .00085f, .918f), Line);
            BuildBag(so, Node(body, "Bag", .286f, .025f, .403f, .95f));
            BuildDetail(so, Node(body, "Detail", .705f, 0, .295f, 1));
            BuildDropConfirm(so, window);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void BuildCharacter(SerializedObject so, RectTransform column)
        {
            var members = Node(column, "Party", 0, 0, 1, .129f);
            var group = Ensure<HorizontalLayoutGroup>(members);
            group.spacing = 11f;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = true;
            group.childAlignment = TextAnchor.MiddleLeft;
            Ref(so, "_partySelectorContainer", members);

            var art = Node(column, "Portrait", -.045f, .129f, .535f, .515f);
            Ref(so, "_selectedCharacterPortrait", Icon(Node(art, "Character")));
            var info = Node(column, "Stats", .471f, .157f, .529f, .45f);
            Ref(so, "_selectedCharacterNameText", Text(Node(info, "Name", 0, 0, .635f, .133f), "", 56,
                Ink, TextAlignmentOptions.Left, true));
            Ref(so, "_selectedCharacterLevelText", Text(Node(info, "Level", .64f, .012f, .36f, .121f), "",
                35, Red, TextAlignmentOptions.Right, true));
            Ref(so, "_selectedCharacterExpFill", Meter(Node(info, "Progress", 0, .155f, 1, .013f), Red));
            Ref(so, "_selectedCharacterExpText", Text(Node(info, "Experience", 0, .17f, 1, .092f), "",
                30, Grey, TextAlignmentOptions.Right));
            CharacterStat(so, info, "Hp", "체력", .302f);
            CharacterStat(so, info, "Attack", "공격력", .439f);
            CharacterStat(so, info, "Defense", "방어력", .576f);
            CharacterStat(so, info, "Crit", "치명타", .713f);
            CharacterStat(so, info, "CombatPower", "전투력", .85f, true);

            Paint(Node(column, "EquipmentTitle", -.01f, .633f, .594f, .083f), Color.white, _inkStroke);
            Text(Node(column, "EquipmentLabel", .043f, .631f, .45f, .082f), "장착 장비", 36, Paper,
                TextAlignmentOptions.Left, true);
            var slots = Node(column, "Equipment", 0, .723f, 1, .277f);
            EquipPosition[] positions = { EquipPosition.RightHand, EquipPosition.LeftHand, EquipPosition.Head,
                EquipPosition.Chest, EquipPosition.Pants, EquipPosition.Shoes, EquipPosition.Gloves, EquipPosition.Glider };
            var gear = new UIEquipmentSlot[positions.Length];
            for (int i = 0; i < gear.Length; i++) gear[i] = Gear(slots, positions[i], i);
            Refs(so, "_equipmentSlots", gear);
        }

        private void CharacterStat(SerializedObject so, Transform info, string id, string name, float y, bool large = false)
        {
            Paint(Node(info, id + "Rule", 0, y, 1, .003f), Line);
            Text(Node(info, id + "Caption", 0, y + .005f, .358f, .126f), name, 32,
                large ? Red : Grey, TextAlignmentOptions.Left, large);
            Ref(so, "_selectedCharacter" + id + "Text", Text(Node(info, id, .36f, y + .005f, .64f, .126f),
                "", large ? 41 : 35, large ? Red : Ink, TextAlignmentOptions.Right, true));
        }

        private void BuildBag(SerializedObject so, Transform column)
        {
            Text(Node(column, "Title", .008f, 0, .18f, .097f), "가방", 68, Ink, TextAlignmentOptions.Left, true);
            Ref(so, "_txtItemCount", Text(Node(column, "Capacity", .19f, .012f, .454f, .088f), "",
                35, Grey, TextAlignmentOptions.Left));
            var sortRoot = Node(column, "Sort", .661f, .008f, .341f, .088f);
            Ref(so, "_sortButton", Action(sortRoot, "", Color.white, Paper, _inkStroke, 34));
            Ref(so, "_sortModeText", sortRoot.Find("Label").GetComponent<TextMeshProUGUI>());

            var strip = Node(column, "Category", 0, .111f, 1, .08f);
            Prompt(Node(strip, "Previous", 0, .09f, .073f, .75f), UIAction.SubTabPrevious, "LB", Ink);
            Prompt(Node(strip, "Next", .927f, .09f, .073f, .75f), UIAction.SubTabNext, "RB", Ink);
            string[] titles = { "전체", "소비", "장비", "재료", "임무", "중요" };
            var tabs = new UITabButton[titles.Length];
            float width = .84f / titles.Length;
            for (int i = 0; i < titles.Length; i++)
            {
                var node = Node(strip, $"Type{i}", .08f + width * i, 0, width, 1);
                var bg = Paint(node, new Color32(250, 249, 253, 9));
                var button = Click(node, bg);
                var label = Text(Node(node, "Text", .01f, 0, .98f, .8f), titles[i], 37, Ink, TextAlignmentOptions.Center, true);
                var indicator = Node(node, "Underline", .064f, .745f, .872f, .224f);
                Paint(indicator, Color.white, _redStroke);
                indicator.gameObject.SetActive(i == 0);
                var tab = Ensure<UITabButton>(node);
                tab.Configure(button, bg, label, Color.clear, Color.clear, Ink, Red);
                using var data = new SerializedObject(tab);
                data.FindProperty("_tintLabel").boolValue = false;
                data.FindProperty("_tintBackground").boolValue = false;
                Ref(data, "_selectedIndicator", indicator.gameObject);
                data.ApplyModifiedPropertiesWithoutUndo();
                tabs[i] = tab;
            }
            var group = Ensure<UITabGroup>(strip);
            group.SetTabs(tabs);
            Ref(so, "_tabGroup", group);
            Paint(Node(column, "Rule", 0, .2f, 1, .002f), Line);

            var items = Scroll(Node(column, "Items", 0, .22f, .986f, .663f));
            AddScrollBar(items, Node(column, "ScrollBar", .991f, .224f, .006f, .654f), Red);
            var grid = Ensure<GridLayoutGroup>(items.content);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.spacing = new Vector2(19, 22);
            grid.padding = new RectOffset(11, 11, 11, 11);
            grid.cellSize = new Vector2(211, 240);
            Ref(so, "_itemScrollRect", items);
            Ref(so, "_content", items.content);
            Ref(so, "_itemGrid", grid);

            var empty = Node(column, "Empty", .03f, .35f, .94f, .3f);
            var view = Ensure<UIEmptyStateView>(empty);
            view.Configure(Text(Node(empty, "Title", 0, .15f, 1, .3f), "", 46, Ink, TextAlignmentOptions.Center, true),
                Text(Node(empty, "Hint", 0, .45f, 1, .25f), "", 33, Grey));
            Ref(so, "_emptyState", view);
            empty.gameObject.SetActive(false);

            var totals = Node(column, "Summary", 0, .909f, 1, .091f);
            Paint(totals, new Color32(255, 254, 249, 229));
            Paint(Node(totals, "Rule", 0, 0, 1, .024f), Line);
            var gold = AssetDatabase.LoadAllAssetsAtPath(Art + "BagItems.png").OfType<Sprite>().Single(s => s.name == "Gold");
            Icon(Node(totals, "Coins", .012f, .115f, .087f, .77f), gold);
            Text(Node(totals, "GoldLabel", .108f, 0, .12f, 1), "골드", 34, Grey, TextAlignmentOptions.Left);
            Ref(so, "_txtGold", Text(Node(totals, "Gold", .226f, 0, .217f, 1), "", 38, Ink,
                TextAlignmentOptions.Right, true));
            Text(Node(totals, "WeightLabel", .495f, .03f, .125f, .76f), "무게", 34, Grey, TextAlignmentOptions.Left);
            Ref(so, "_txtWeight", Text(Node(totals, "Weight", .621f, .03f, .354f, .76f), "", 35, Ink,
                TextAlignmentOptions.Right, true));
            Ref(so, "_imgWeightFill", Meter(Node(totals, "Meter", .495f, .779f, .48f, .055f), Red));
        }

        private static void AddScrollBar(ScrollRect scroll, RectTransform track, Color color)
        {
            var bar = Ensure<Scrollbar>(track);
            var handle = Node(track, "Thumb");
            Paint(handle, color).raycastTarget = true;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }
    }
}
