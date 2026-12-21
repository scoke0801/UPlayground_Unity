using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.Inventory.EditorTools
{
    public sealed partial class UIInventoryPrefabBuilder
    {
        private void BuildFrame(RectTransform root)
        {
            using var so = new SerializedObject(Ensure<ConsoleMenuFrame>(root));
            Ref(so, "_paper", Load<Sprite>(Art + "InventoryPaper.png"));
            Ref(so, "_night", Load<Sprite>(Art + "InventoryNight.png"));
            Ref(so, "_tile", _tile);
            Ref(so, "_inkStroke", _inkStroke);
            Ref(so, "_redStroke", _redStroke);
            Paint(root, Ink).raycastTarget = true;
            var safe = Node(root, "SafeArea");
            Ensure<UISafeAreaFitter>(safe);
            const float header = MenuBodyArt.HeaderHeightRatio;
            const float body = MenuBodyArt.BodyHeightRatio;
            var viewport = Node(safe, "Viewport", 0, header, 1, body);
            Ensure<RectMask2D>(viewport);
            Ref(so, "_landscape", Texture(Node(viewport, "Landscape"), _db.menuLandscape));

            // 1440 기준으로 저작한 지도와 동료 화면을 유지하면서, 크기 복원은 본문 안에서만 일어난다.
            const float extent = 1f / body;
            const float origin = (1f - extent) / 2;
            var host = Node(viewport, "Pages", origin, origin, extent, extent);
            host.localScale = new Vector3(body, body, 1);
            Ref(so, "_pageHost", host);

            var top = Node(safe, "Tabs", 0, 0, 1, header);
            Paint(top, Paper).raycastTarget = true;
            Ref(so, "_previous", StepButton(top, true));
            Ref(so, "_next", StepButton(top, false));
            int count = _db.menuLabels.Length;
            var tabs = new Button[count];
            var icons = new RawImage[count];
            var labels = new TMP_Text[count];
            var accents = new GameObject[count];

            for (int i = 0; i < count; i++)
            {
                float w = .86f / count;
                var tab = Node(top, $"Tab{i}", .07f + w * i, 0, w, 1);
                tabs[i] = HeaderButton(tab);
                var bounds = Node(tab, "Symbol", .09f, .14f, .305f, .65f);
                icons[i] = Texture(Node(bounds, "Icon"), _db.menuIcons, i);
                labels[i] = Text(Node(tab, "Label", .43f, .08f, .51f, .73f), _db.menuLabels[i],
                    44, Ink, TextAlignmentOptions.Left);
                var accent = Node(tab, "Underline", .05f, .76f, .86f, .23f);
                Paint(accent, Color.white, _redStroke);
                accents[i] = accent.gameObject;
                accents[i].SetActive(i == 1);
            }
            Paint(Node(top, "Baseline", 0, .975f, 1, .025f), Line);
            Refs(so, "_tabs", tabs);
            Refs(so, "_icons", icons);
            Refs(so, "_labels", labels);
            Refs(so, "_accents", accents);
            so.FindProperty("_ink").colorValue = Ink;
            so.FindProperty("_selected").colorValue = Red;

            var bottom = Node(safe, "Footer", 0, header + body, 1, 1 - header - body);
            Paint(bottom, Ink).raycastTarget = true;
            Ref(so, "_playTime", Text(Node(bottom, "Time", .021f, 0, .29f, 1), "플레이 시간    --:--:--",
                30, Silver, TextAlignmentOptions.Left));
            Ref(so, "_footer", Text(Node(bottom, "Hints", .32f, 0, .658f, 1), string.Empty,
                32, Paper, TextAlignmentOptions.Right));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private Button StepButton(Transform top, bool previous)
        {
            var area = Node(top, previous ? "Previous" : "Next", previous ? 0 : .93f, 0, .07f, 1);
            var button = HeaderButton(area);
            Text(Node(area, "Step", previous ? .07f : .6f, .08f, .32f, .8f), previous ? "<" : ">", 46, Ink);
            Prompt(Node(area, "Prompt", previous ? .39f : .07f, .16f, .54f, .64f),
                previous ? "MainTabPrevious" : "MainTabNext", previous ? "LT" : "RT", Ink);
            return button;
        }

        private static Button HeaderButton(Transform rect)
        {
            var button = Click(rect, Paint(rect, Color.white), true);
            var colors = ColorBlock.defaultColorBlock;
            // 완전히 투명한 그래픽이 첫 렌더에서 제외돼도 탭 전체를 누를 수 있게 종이색으로 채운다.
            colors.normalColor = Paper;
            colors.highlightedColor = new Color32(248, 235, 213, 255);
            colors.pressedColor = new Color32(238, 206, 183, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
            return button;
        }
    }
}
