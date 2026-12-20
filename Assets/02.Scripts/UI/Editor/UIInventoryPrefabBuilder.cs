using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.UI.InputPrompt;
using Object = UnityEngine.Object;

namespace UPlayGround.UI.Inventory.EditorTools
{
    /// <summary>기존 루트와 GUID를 보존하고, 공통 탭과 가방의 모든 참조를 프리팹에 굽는다.</summary>
    public sealed partial class UIInventoryPrefabBuilder
    {
        private const string Scene = "Assets/03.Prefabs/UI/Scene/";
        private const string Bag = Scene + "Inventory/";
        private const string Art = "Assets/04.Images/UI/";
        private static readonly Color Ink = new Color32(32, 35, 49, 255);
        private static readonly Color Grey = new Color32(78, 82, 96, 255);
        private static readonly Color Red = new Color32(174, 51, 40, 255);
        private static readonly Color Paper = new Color32(253, 251, 246, 255);
        private static readonly Color Gold = new Color32(255, 217, 144, 255);
        private static readonly Color Silver = new Color32(202, 211, 225, 255);
        private static readonly Color Line = new Color32(55, 59, 73, 70);

        private readonly UIPrefabDatabase _db = Load<UIPrefabDatabase>("Assets/10.Datas/Path/UIPrefabDatabase.asset");
        private readonly TMP_FontAsset _font = Load<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));
        private readonly Texture2D _paper = Load<Texture2D>(Art + "InventoryPaper.png");
        private readonly Texture2D _night = Load<Texture2D>(Art + "InventoryNight.png");
        private readonly Texture2D _symbols = Load<Texture2D>(Art + "BagSlotSymbols.png");
        private readonly Sprite[] _frames = AssetDatabase.LoadAllAssetsAtPath(Art + "BagInkFrames.png").OfType<Sprite>().ToArray();
        private Sprite _redStroke, _inkStroke, _tile;
        private UIInventorySlot _item;
        private UIPartyEquipSelectorEntry _member;

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"가방에 필요한 파일이 없습니다. {path}");

        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("가방은 편집 모드에서만 생성할 수 있습니다.");
            new UIInventoryPrefabBuilder().Rebuild();
        }

        // 공통 탭과 슬롯을 재생성하지 않고 본문만 갱신할 때 사용한다.
        public static void BuildPageOnly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("가방은 편집 모드에서만 생성할 수 있습니다.");
            var builder = new UIInventoryPrefabBuilder
            {
                _item = Load<GameObject>(Bag + "UIInventorySlot.prefab").GetComponent<UIInventorySlot>(),
                _member = Load<GameObject>(Bag + "UIPartyEquipSelectorEntry.prefab").GetComponent<UIPartyEquipSelectorEntry>()
            };
            Save(Bag + "UI_Scene_Inventory.prefab", builder.BuildPage);
        }

        private UIInventoryPrefabBuilder()
        {
            _redStroke = _frames.Single(s => s.name == "RedStroke");
            _inkStroke = _frames.Single(s => s.name == "InkStroke");
            _tile = _frames.Single(s => s.name == "IvoryTile");
        }

        private void Rebuild()
        {
            if (_db.menuIcons == null || _db.menuLabels.Length != 8)
                throw new InvalidOperationException("메뉴 그림과 탭 이름 여덟 개가 필요합니다.");

            GameObject frame = Save(Scene + "ConsoleMenuFrame.prefab", BuildFrame);
            _item = Save(Bag + "UIInventorySlot.prefab", BuildItem).GetComponent<UIInventorySlot>();
            _member = Save(Bag + "UIPartyEquipSelectorEntry.prefab", BuildMember).GetComponent<UIPartyEquipSelectorEntry>();
            Save(Bag + "UI_Scene_Inventory.prefab", BuildPage);

            if (_db.menuFrame != frame)
            {
                Undo.RecordObject(_db, "콘솔 메뉴 프레임 연결");
                _db.menuFrame = frame;
                EditorUtility.SetDirty(_db);
                AssetDatabase.SaveAssetIfDirty(_db);
            }
        }

        private static GameObject Save(string path, Action<RectTransform> author)
        {
            bool existing = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = existing ? PrefabUtility.LoadPrefabContents(path) :
                new GameObject(System.IO.Path.GetFileNameWithoutExtension(path), typeof(RectTransform));
            try
            {
                var rect = (RectTransform)root.transform;
                for (int i = rect.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(rect.GetChild(i).gameObject);
                // 기존 인벤토리의 클릭 애니메이션이 페이지의 크기를 직접 덮어썼다.
                if (root.TryGetComponent<Animator>(out var animator)) Object.DestroyImmediate(animator);
                if (root.TryGetComponent<Selectable>(out var oldControl) && oldControl.GetType() == typeof(Selectable))
                    Object.DestroyImmediate(oldControl);
                if (root.TryGetComponent<Image>(out var oldImage)) Object.DestroyImmediate(oldImage);
                if (root.TryGetComponent<Canvas>(out var canvas)) canvas.overrideSorting = false;
                root.layer = LayerMask.NameToLayer("UI");
                Place(rect, 0, 0, 1, 1);
                author(rect);
                return PrefabUtility.SaveAsPrefabAsset(root, path) ??
                    throw new InvalidOperationException($"프리팹 저장 실패 {path}");
            }
            finally
            {
                if (existing) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        private static T Ensure<T>(Transform target) where T : Component =>
            target.TryGetComponent<T>(out var component) ? component : target.gameObject.AddComponent<T>();

        // 왼쪽 위 기준 비율로 배치한다. 아이콘은 원본 종횡비를 유지한다.
        private static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = new Vector2(x, 1 - y - h);
            rect.anchorMax = new Vector2(x + w, 1 - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static RectTransform Node(Transform parent, string name, float x = 0, float y = 0, float w = 1, float h = 1)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            Place(rect, x, y, w, h);
            return rect;
        }

        private static Image Paint(Transform rect, Color color, Sprite sprite = null)
        {
            var image = Ensure<Image>(rect);
            image.raycastTarget = false;
            image.color = color;
            image.sprite = sprite;
            if (sprite != null && sprite.border.sqrMagnitude > 0) image.type = Image.Type.Sliced;
            return image;
        }

        private static Image Icon(Transform rect, Sprite sprite = null)
        {
            Image image = Paint(rect, Color.white, sprite);
            image.enabled = sprite != null;
            image.preserveAspect = true;
            return image;
        }

        private static RawImage Texture(Transform rect, Texture2D texture, int index = -1)
        {
            var raw = Ensure<RawImage>(rect);
            raw.raycastTarget = false;
            raw.texture = texture;
            if (index >= 0)
            {
                raw.uvRect = new Rect(index % 4 * .25f, index < 4 ? .5f : 0f, .25f, .5f);
                var aspect = Ensure<AspectRatioFitter>(rect);
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = 1;
            }
            return raw;
        }

        private TextMeshProUGUI Text(Transform rect, string value, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
        {
            var text = Ensure<TextMeshProUGUI>(rect);
            text.font = _font;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(23, size * .74f);
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.text = value;
            return text;
        }

        private TextMeshProUGUI Paragraph(Transform rect, string value, float size, Color color, bool bold = false)
        {
            var label = Text(rect, value, size, color, TextAlignmentOptions.TopLeft, bold);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.enableAutoSizing = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.lineSpacing = 6f;
            return label;
        }

        private static Button Click(Transform rect, Image image, bool pointerOnly = false)
        {
            image.raycastTarget = true;
            image.canvasRenderer.cullTransparentMesh = false;
            var button = Ensure<Button>(rect);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color32(247, 218, 192, 255);
            colors.selectedColor = new Color32(251, 223, 197, 255);
            colors.pressedColor = new Color32(224, 167, 146, 255);
            colors.fadeDuration = .09f;
            button.colors = colors;
            button.navigation = new Navigation { mode = pointerOnly ? Navigation.Mode.None : Navigation.Mode.Explicit };
            return button;
        }

        private static void Ref(SerializedObject so, string name, Object obj)
        {
            if (obj == null) throw new InvalidOperationException($"연결할 대상 없음 {name}");
            so.FindProperty(name).objectReferenceValue = obj;
        }

        private static void Refs(SerializedObject so, string name, Object[] values)
        {
            var array = so.FindProperty(name);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private UICommonButton Action(Transform root, string value, Color color, Color labelColor,
            Sprite sprite = null, float fontSize = 37)
        {
            var bg = Paint(root, color, sprite);
            var button = Click(root, bg);
            var label = Text(Node(root, "Label", .07f, 0, .86f, 1), value, fontSize, labelColor,
                TextAlignmentOptions.Center, true);
            var common = Ensure<UICommonButton>(root);
            using var so = new SerializedObject(common);
            Ref(so, "_button", button);
            Ref(so, "_buttonText", label);
            Ref(so, "_background", bg);
            so.FindProperty("_tintBackground").boolValue = false;
            so.FindProperty("_animateScale").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return common;
        }

        private void Prompt(Transform root, string action, string fallback, Color color, bool player = false)
        {
            var icon = Icon(Node(root, "Glyph"));
            icon.color = color;
            var label = Text(Node(root, "Key"), fallback, 34, color, TextAlignmentOptions.Center, true);
            using var so = new SerializedObject(Ensure<UIInputPromptIcon>(root));
            MenuBodyArt.BindPrompt(so, icon, label, action, player);
            if (player)
            {
                // 퀵슬롯은 패드에서 숄더와 방향키를 함께 표시하고 키보드에서는 단일 키만 표시한다.
                var parts = Node(root, "Combo");
                var layout = Ensure<HorizontalLayoutGroup>(parts);
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = true;
                layout.spacing = 13;
                var template = Node(parts, "KeyPart");
                var part = Ensure<UIInputPromptGlyphItem>(template);
                using var item = new SerializedObject(part);
                var glyph = Icon(Node(template, "Symbol"));
                glyph.color = color;
                Ref(item, "_icon", glyph);
                Ref(item, "_label", Text(Node(template, "Text"), "", 27, color));
                Ref(item, "_separator", Text(Node(template, "Plus", -.336f, .13f, .328f, .74f), "+", 24, color).gameObject);
                item.ApplyModifiedPropertiesWithoutUndo();
                Ref(so, "_comboItemTemplate", part);
                Ref(so, "_comboContainer", parts);
                template.gameObject.SetActive(false);
                parts.gameObject.SetActive(false);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private Image Meter(Transform rect, Color fillColor)
        {
            Paint(rect, Line);
            // 스프라이트가 없는 Image는 fillAmount가 0이어도 직사각형 전체가 그려진다.
            var fill = Paint(Node(rect, "Fill"), fillColor, _tile);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0;
            return fill;
        }

        private static ScrollRect Scroll(RectTransform rect)
        {
            Paint(rect, Color.clear).raycastTarget = true;
            var view = Node(rect, "Viewport");
            Ensure<RectMask2D>(view);
            var content = Node(view, "Rows", 0, 0, 1, 0);
            content.pivot = new Vector2(.5f, 1);
            Ensure<ContentSizeFitter>(content).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = Ensure<ScrollRect>(rect);
            scroll.horizontal = false;
            scroll.viewport = view;
            scroll.content = content;
            scroll.scrollSensitivity = 56f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return scroll;
        }

        private static VerticalLayoutGroup Stack(Transform rect, float spacing)
        {
            var group = Ensure<VerticalLayoutGroup>(rect);
            group.childForceExpandHeight = false;
            group.childControlWidth = group.childControlHeight = group.childForceExpandWidth = true;
            group.spacing = spacing;
            return group;
        }
    }
}
