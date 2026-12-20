using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Manager;

namespace UPlayGround.UI.EditorTools
{
    /// <summary>몬스터 도감 Scene UI와 메뉴 진입 버튼을 생성하고 DB에 등록한다.</summary>
    public static class UIMonsterCodexPrefabBuilder
    {
        private const string RootFolder = "Assets/03.Prefabs/UI/Scene/Codex";
        private const string MainPath = RootFolder + "/UI_Scene_MonsterCodex.prefab";
        private const string SlotPath = RootFolder + "/UIMonsterCodexSlot.prefab";
        private static readonly Color Ink = new Color32(37,35,51,255);
        private static readonly Color Red = new Color32(167,48,32,255);
        private static readonly Color Text = new(0.9f, 0.92f, 0.95f, 1f);

        public static void Build()
        {
            EnsureFolder(RootFolder);
            UIMonsterCodexSlot slotPrefab = BuildSlot();
            GameObject mainPrefab = BuildMain(slotPrefab);
            RegisterUI(mainPrefab);
            Debug.Log("[MonsterCodexUIBuilder] 도감 UI, 메뉴 버튼, UI DB 등록 완료");
        }

        [InitializeOnLoadMethod]
        private static void RepairBrokenLayoutAfterScriptReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    EditorApplication.isCompiling)
                {
                    return;
                }

                if (!File.Exists(MainPath) || NeedsCodexLayoutRepair())
                {
                    EnsureFolder(RootFolder);
                    UIMonsterCodexSlot slotPrefab = BuildSlot();
                    GameObject mainPrefab = BuildMain(slotPrefab);
                    RegisterUI(mainPrefab);
                    Debug.Log("[MonsterCodexUIBuilder] 잘못 생성된 도감 화면 레이아웃을 자동 복구했습니다.");
                }
            };
        }

        private static UIMonsterCodexSlot BuildSlot()
        {
            GameObject root = NewUI("UIMonsterCodexSlot", null);
            Image background = root.AddComponent<Image>();
            MenuBodyArt.Card(background);
            Button slotButton = root.AddComponent<Button>();
            slotButton.targetGraphic = background;
            root.AddComponent<LayoutElement>().preferredHeight = 144f;
            HorizontalLayoutGroup row = root.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(10, 10, 8, 8);
            row.spacing = 10f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;
            UIMonsterCodexSlot slot = root.AddComponent<UIMonsterCodexSlot>();

            Image portrait = NewUI("Portrait", root.transform).AddComponent<Image>();
            portrait.gameObject.AddComponent<LayoutElement>().preferredWidth = 124f;
            portrait.preserveAspect = true;

            GameObject labels = NewUI("Labels", root.transform);
            labels.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup labelsLayout = labels.AddComponent<VerticalLayoutGroup>();
            labelsLayout.spacing = 5f;
            labelsLayout.childControlWidth = true;
            labelsLayout.childControlHeight = true;
            labelsLayout.childForceExpandWidth = true;
            labelsLayout.childForceExpandHeight = false;
            TextMeshProUGUI name = AddText(NewUI("Name", labels.transform), "???", 22);
            TextMeshProUGUI progress = AddText(NewUI("Progress", labels.transform), "0%", 17);

            Image progressBg = NewUI("ProgressBar", labels.transform).AddComponent<Image>();
            name.color = Ink;
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            progress.color = Red;
            progressBg.color = new Color(0f, 0f, 0f, 0.14f);
            progressBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 8f;
            Image fill = NewUI("Fill", progressBg.transform).AddComponent<Image>();
            Stretch(fill.rectTransform);
            MenuBodyArt.Card(fill);
            fill.color = Red;
            fill.fillAmount = 0;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;

            GameObject selection = NewUI("Selection", root.transform);
            Stretch(selection.GetComponent<RectTransform>());
            selection.AddComponent<LayoutElement>().ignoreLayout = true;
            Image selectionImage = selection.AddComponent<Image>();
            MenuBodyArt.Brush(selectionImage, true);
            selectionImage.rectTransform.anchorMax = new Vector2(1f, 0f);
            selectionImage.rectTransform.offsetMax = new Vector2(0f, 9f);
            selectionImage.raycastTarget = false;

            SerializedObject serialized = new(slot);
            Set(serialized, "_portrait", portrait);
            Set(serialized, "_name", name);
            Set(serialized, "_progressFill", fill);
            Set(serialized, "_progressLabel", progress);
            Set(serialized, "_selection", selection);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, SlotPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<UIMonsterCodexSlot>();
        }

        private static GameObject BuildMain(UIMonsterCodexSlot slotPrefab)
        {
            GameObject root = NewUI("UI_Scene_MonsterCodex", null);
            Stretch(root.GetComponent<RectTransform>());
            UI_Scene_MonsterCodex menu = root.AddComponent<UI_Scene_MonsterCodex>();
            root.AddComponent<CanvasGroup>();
            root.AddComponent<GraphicRaycaster>();

            Image dim = NewUI("Dim", root.transform).AddComponent<Image>();
            Stretch(dim.rectTransform);
            MenuBodyArt.Paper(dim);

            GameObject window = NewUI("Window", root.transform);
            Stretch(window.GetComponent<RectTransform>());
            var night = NewUI("Night", window.transform).AddComponent<Image>();
            Stretch(night.rectTransform);
            night.rectTransform.anchorMin = new Vector2(0.68f, 0f);
            MenuBodyArt.Detail(night);

            GameObject header = NewUI("Header", window.transform);
            SetTopRect(header.GetComponent<RectTransform>(), 18f, 18f, 18f, 64f);
            HorizontalLayoutGroup headerLayout = header.AddComponent<HorizontalLayoutGroup>();
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = true;
            TextMeshProUGUI title = AddText(NewUI("Title", header.transform), "몬스터 도감", 34);
            title.color = Ink;
            title.fontStyle = FontStyles.Bold;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Button close = MakeButton("Close", header.transform, "닫기");
            close.gameObject.AddComponent<LayoutElement>().preferredWidth = 156f;

            GameObject filters = NewUI("Filters", window.transform);
            SetTopRect(filters.GetComponent<RectTransform>(), 18f, 18f, 92f, 64f);
            HorizontalLayoutGroup filterLayout = filters.AddComponent<HorizontalLayoutGroup>();
            filterLayout.spacing = 10f;
            filterLayout.childControlWidth = true;
            filterLayout.childControlHeight = true;
            filterLayout.childForceExpandWidth = false;
            filterLayout.childForceExpandHeight = true;
            TMP_Dropdown grade = MakeDropdown("GradeFilter", filters.transform, System.Enum.GetValues(typeof(MonsterActorGrade)).Length);
            TMP_Dropdown element = MakeDropdown("ElementFilter", filters.transform, System.Enum.GetValues(typeof(CombatElement)).Length);

            GameObject body = NewUI("Body", window.transform);
            RectTransform bodyRect = body.GetComponent<RectTransform>();
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = bodyRect.offsetMax = Vector2.zero;
            GameObject left = NewUI("ListPanel", body.transform);
            RectTransform leftRect = (RectTransform)left.transform;
            leftRect.anchorMin = Vector2.zero;
            leftRect.anchorMax = new Vector2(.32f, 1f);
            leftRect.offsetMin = new Vector2(20f, 16f);
            leftRect.offsetMax = new Vector2(-4f, -168f);
            ((RectTransform)filters.transform).anchorMax = new Vector2(.32f, 1f);
            filterLayout.childForceExpandWidth = true;
            filters.transform.SetAsLastSibling();
            header.transform.SetAsLastSibling();

            var empty = NewUI("Empty", left.transform);
            Stretch((RectTransform)empty.transform);
            var emptyState = empty.AddComponent<UIEmptyStateView>();
            var emptyTitle = AddText(NewUI("Title", empty.transform), "", 23);
            var emptyHint = AddText(NewUI("Hint", empty.transform), "", 19);
            SetTopRect(emptyTitle.rectTransform, 12, 12, 20, 56);
            SetTopRect(emptyHint.rectTransform, 12, 12, 80, 108);
            emptyTitle.color = Ink;
            emptyHint.color = Red;
            emptyState.Configure(emptyTitle, emptyHint);
            empty.SetActive(false);
            GameObject scrollObject = NewUI("Scroll", left.transform);
            Stretch(scrollObject.GetComponent<RectTransform>(), 10f);
            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scrollObject.AddComponent<Image>().color = Color.clear;
            scrollObject.AddComponent<RectMask2D>();
            GameObject content = NewUI("Content", scrollObject.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup listLayout = content.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 7f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            scroll.vertical = true;
            scroll.horizontal = false;

            scroll.viewport = (RectTransform)scrollObject.transform;
            scroll.scrollSensitivity = 36f;

            var detail = NewUI("DetailPanel", body.transform);
            Stretch((RectTransform)detail.transform);
            CanvasGroup detailGroup = detail.AddComponent<CanvasGroup>();
            // 목록과 기록을 같은 폭으로 두고, 날개와 무기까지 포함한 초상과 이름의 중심을 맞춘다.
            Image portrait = NewUI("Portrait", detail.transform).AddComponent<Image>();
            Stretch(portrait.rectTransform);
            // 본문 위아래 띠의 높이가 달라 화면 중앙을 본문의 아래 기준 좌표로 환산한다.
            const float centerY = 1f - (.5f - MenuBodyArt.HeaderHeightRatio) / MenuBodyArt.BodyHeightRatio;
            const float halfHeight = .36f;
            portrait.rectTransform.anchorMin = new Vector2(.32f, centerY - halfHeight);
            portrait.rectTransform.anchorMax = new Vector2(.68f, centerY + halfHeight);
            portrait.preserveAspect = true;
            portrait.enabled = false;
            portrait.raycastTarget = false;
            var name = AddText(NewUI("Name", detail.transform), "미발견", 32);
            name.color = Ink;
            name.alignment = TextAlignmentOptions.Center;
            name.fontStyle = FontStyles.Bold;
            name.enableAutoSizing = true;
            name.fontSizeMin = 18;
            name.fontSizeMax = 44;
            Stretch(name.rectTransform);
            name.rectTransform.anchorMin = new Vector2(.32f, .075f);
            name.rectTransform.anchorMax = new Vector2(.68f, centerY - halfHeight);

            var notes = NewUI("Notes", detail.transform);
            var notesRect = (RectTransform)notes.transform;
            Stretch(notesRect, 26);
            notesRect.anchorMin = new Vector2(0.68f, 0f);
            notesRect.offsetMax = new Vector2(-26f, -96f);
            var notesScroll = notes.AddComponent<ScrollRect>();
            notesScroll.viewport = notesRect;
            notesScroll.horizontal = false;
            notesScroll.scrollSensitivity = 36f;
            notes.AddComponent<RectMask2D>();
            var surface = notes.AddComponent<Image>();
            surface.color = Color.clear;
            notes.AddComponent<UIInventoryDetailScroll>().targetGraphic = surface;
            var lines = NewUI("Lines", notes.transform);
            var linesRect = (RectTransform)lines.transform;
            linesRect.anchorMin = new Vector2(0, 1);
            linesRect.anchorMax = Vector2.one;
            linesRect.pivot = new Vector2(0.5f, 1);
            linesRect.sizeDelta = Vector2.zero;
            notesScroll.content = linesRect;
            var layout = lines.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 20;
            lines.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var progressLabel = AddText(NewUI("Progress", lines.transform), "기록 0%", 28);
            progressLabel.fontStyle = FontStyles.Bold;
            var elementLabel = AddText(NewUI("Element", lines.transform), "속성 미확인", 21);
            MenuBodyArt.Divider(lines.transform, "Rule");
            var bonuses = AddText(NewUI("Bonuses", lines.transform), "", 22);
            bonuses.color = new Color32(252, 213, 143, 255);
            var description = AddText(NewUI("Description", lines.transform), "아직 만난 적이 없습니다.", 21);
            description.lineSpacing = 12f;

            SerializedObject serialized = new(menu);
            Set(serialized, "_emptyState", emptyState);
            Set(serialized, "_sceneContent", window.GetComponent<RectTransform>());
            Set(serialized, "_gradeFilter", grade);
            Set(serialized, "_elementFilter", element);
            Set(serialized, "_listContent", content.transform);
            Set(serialized, "_slotPrefab", slotPrefab);
            Set(serialized, "_detailGroup", detailGroup);
            Set(serialized, "_portrait", portrait);
            Set(serialized, "_name", name);
            Set(serialized, "_description", description);
            Set(serialized, "_element", elementLabel);
            Set(serialized, "_progress", progressLabel);
            Set(serialized, "_bonuses", bonuses);
            Set(serialized, "_closeButton", close);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, MainPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void RegisterUI(GameObject prefab)
        {
            string[] guids = AssetDatabase.FindAssets("t:UIPrefabDatabase");
            if (guids.Length == 0)
            {
                Debug.LogWarning("[MonsterCodexUIBuilder] UIPrefabDatabase를 찾지 못했습니다.");
                return;
            }

            UIPrefabDatabase database = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(
                AssetDatabase.GUIDToAssetPath(guids[0]));
            if (database.HasKey(UIKeyType.MonsterCodex.ToKey())) return;

            database.AddPrefab(
                UIKeyType.MonsterCodex.ToKey(),
                prefab,
                CanvasLayer.Scene,
                "몬스터 도감");
            AssetDatabase.SaveAssetIfDirty(database);
        }

        private static bool NeedsCodexLayoutRepair()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MainPath);
            try
            {
                UI_Scene_MonsterCodex codex = root.GetComponent<UI_Scene_MonsterCodex>();
                if (codex == null)
                    return true;

                HorizontalOrVerticalLayoutGroup[] groups =
                    root.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>(true);
                if (groups.Length == 0)
                    return true;

                foreach (HorizontalOrVerticalLayoutGroup group in groups)
                {
                    if (!group.childControlWidth || !group.childControlHeight)
                        return true;
                }

                UIMonsterCodexSlot slot =
                    AssetDatabase.LoadAssetAtPath<UIMonsterCodexSlot>(SlotPath);
                Transform window = root.transform.Find("Window");
                Transform body = window != null ? window.Find("Body") : null;
                RectTransform bodyRect = body as RectTransform;
                return window == null ||
                       window.GetComponent<VerticalLayoutGroup>() != null ||
                       bodyRect == null ||
                       body.Find("DetailPanel/Notes/Lines") == null ||
                       root.GetComponent<GraphicRaycaster>() == null ||
                       slot == null ||
                       slot.GetComponent<Button>() == null;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject NewUI(string name, Transform parent)
        {
            GameObject go = new(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static TextMeshProUGUI AddText(GameObject go, string value, float size)
        {
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));
            text.raycastTarget = false;
            text.text = value;
            text.fontSize = size * 1.45f;
            text.color = Text;
            text.alignment = TextAlignmentOptions.Left;
            return text;
        }

        private static Button MakeButton(string name, Transform parent, string label)
        {
            GameObject go = NewUI(name, parent);
            Image image = go.AddComponent<Image>();
            MenuBodyArt.Brush(image, false);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            TextMeshProUGUI text = AddText(NewUI("Label", go.transform), label, 20);
            text.alignment = TextAlignmentOptions.Center;
            Stretch(text.rectTransform);
            return button;
        }

        private static TMP_Dropdown MakeDropdown(string name, Transform parent, int optionCount)
        {
            GameObject go = NewUI(name, parent);
            var backdrop = go.AddComponent<Image>();
            MenuBodyArt.Brush(backdrop, false);
            LayoutElement dropdownLayout = go.AddComponent<LayoutElement>();
            dropdownLayout.preferredWidth = 260f;
            dropdownLayout.preferredHeight = 64f;
            TMP_Dropdown dropdown = go.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = backdrop;
            TextMeshProUGUI caption = AddText(NewUI("Label", go.transform), "전체", 19);
            Stretch(caption.rectTransform, 6f);
            caption.alignment = TextAlignmentOptions.Center;
            dropdown.captionText = caption;

            GameObject template = NewUI("Template", go.transform);
            RectTransform templateRect = template.GetComponent<RectTransform>();
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = Vector2.zero;
            const float rowHeight = 68;
            // 첫 줄은 전체 보기다. 목록이 안전 영역보다 길어질 때만 스크롤한다.
            templateRect.sizeDelta = new Vector2(0f, rowHeight * Mathf.Min(optionCount + 1, 10));
            MenuBodyArt.Detail(template.AddComponent<Image>());
            ScrollRect scroll = template.AddComponent<ScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = rowHeight;

            GameObject viewport = NewUI("Viewport", template.transform);
            Stretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();
            GameObject content = NewUI("Content", viewport.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            // TMP가 옵션을 복제하며 직접 높이와 위치를 지정한다.
            contentRect.sizeDelta = new Vector2(0, rowHeight);
            GameObject item = NewUI("Item", content.transform);
            var itemRect = (RectTransform)item.transform;
            itemRect.anchorMin = new Vector2(0, 0.5f);
            itemRect.anchorMax = new Vector2(1, 0.5f);
            itemRect.sizeDelta = new Vector2(0, rowHeight);
            Image itemImage = item.AddComponent<Image>();
            MenuBodyArt.Brush(itemImage, false);
            Toggle toggle = item.AddComponent<Toggle>();
            toggle.targetGraphic = itemImage;
            var colors = toggle.colors;
            colors.normalColor = Color.clear;
            colors.highlightedColor = colors.selectedColor = Color.white;
            toggle.colors = colors;
            var chosen = NewUI("Selected", item.transform).AddComponent<Image>();
            Stretch(chosen.rectTransform);
            MenuBodyArt.Brush(chosen, true);
            chosen.raycastTarget = false;
            toggle.graphic = chosen;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            TextMeshProUGUI itemLabel = AddText(NewUI("Item Label", item.transform), "옵션", 22);
            Stretch(itemLabel.rectTransform, 6f);
            itemLabel.alignment = TextAlignmentOptions.Center;

            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            dropdown.template = templateRect;
            dropdown.itemText = itemLabel;
            template.SetActive(false);
            return dropdown;
        }

        private static void Set(SerializedObject serialized, string name, Object value)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property != null) property.objectReferenceValue = value;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Center(RectTransform rect, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetTopRect(
            RectTransform rect,
            float left,
            float right,
            float top,
            float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            string[] parts = path.Split('/');
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
