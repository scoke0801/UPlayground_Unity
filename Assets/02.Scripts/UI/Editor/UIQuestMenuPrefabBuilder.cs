using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.Quest.EditorTools
{
    /// <summary>
    /// 퀘스트 UI(UI_Scene_QuestMenu) 프리팹을 코드로 생성하고 SerializeField를 자동 연결하는 에디터 툴.
    ///
    /// - 기존 UI_Scene_QuestMenu.prefab의 루트/스크립트(guid)는 유지한 채 자식 계층만 재구성.
    /// - 퀘스트/목표/보상 슬롯 서브 프리팹도 함께 생성해 참조를 연결.
    /// - 목록과 우측 상세는 가방의 원화와 공통 입력 안내를 사용한다.
    /// </summary>
    public static class UIQuestMenuPrefabBuilder
    {
        private const string MainPrefabPath   = "Assets/03.Prefabs/UI/Scene/Quest/UI_Scene_QuestMenu.prefab";
        private const string QuestSlotPath    = "Assets/03.Prefabs/UI/Scene/Quest/UIQuestSlot.prefab";
        private const string ObjectiveSlotPath = "Assets/03.Prefabs/UI/Scene/Quest/UIQuestObjectiveSlot.prefab";
        private const string RewardSlotPath   = "Assets/03.Prefabs/UI/Scene/Quest/UIQuestRewardSlot.prefab";

        private static readonly Color Ink = new Color32(32, 35, 49, 255);
        private static readonly Color Red = new Color32(174, 51, 40, 255);
        private static readonly Color Gold = new Color32(255, 217, 144, 255);
        private static readonly Color BtnBg     = new Color(0.28f, 0.28f, 0.31f, 1f);
        private static readonly Color AccentBtn = new Color(0.70f, 0.21f, 0.14f, 1f);
        private static readonly Color DangerBtn = new Color(0.45f, 0.18f, 0.18f, 1f);
        private static readonly Color TextMain  = new Color(0.90f, 0.92f, 0.95f, 1f);
        private static readonly Color TextSub   = new Color(0.79f, 0.83f, 0.89f, 1f);
        private static readonly Color Accent    = new Color(0.95f, 0.60f, 0.20f, 1f);
        private static readonly Color Green     = new Color(0.35f, 0.85f, 0.45f, 1f);


        public static void Build()
        {
            if (!System.IO.File.Exists(MainPrefabPath))
            {
                EditorUtility.DisplayDialog("퀘스트 UI 빌더",
                    $"대상 프리팹을 찾을 수 없습니다:\n{MainPrefabPath}", "확인");
                return;
            }

            var questSlot = BuildQuestSlotPrefab();
            var objSlot   = BuildObjectiveSlotPrefab();
            var rewardSlot = BuildRewardSlotPrefab();

            var root = PrefabUtility.LoadPrefabContents(MainPrefabPath);
            try
            {
                var menu = root.GetComponent<UI_Scene_QuestMenu>();
                if (menu == null)
                {
                    Debug.LogError("[QuestBuilder] 루트에 UI_Scene_QuestMenu 컴포넌트가 없습니다. 중단.");
                    return;
                }

                ClearChildren(root.transform);

                var window = NewUI("Window", root.transform);
                Stretch(window);
                MenuBodyArt.Paper(AddImage(window, Color.white));
                var body = NewUI("Body", window.transform);
                Stretch(body);
                AddHLG(body, spacing: 0, pad: 0);

                var left = NewUI("LeftPanel", body.transform);
                AddFlexibleW(left, 52f);
                AddVLG(left, spacing: 14, pad: 26);
                var header = NewUI("Header", left.transform);
                SetHeight(header, 84);
                AddHLG(header, spacing: 10, pad: 0);
                var title = AddText(NewUI("Title", header.transform), "임무", 42, Ink, TextAlignmentOptions.Left);
                title.fontStyle = FontStyles.Bold;
                AddFlexibleW(title.gameObject, 1f);
                var btnClose = MakeButton("BtnClose", header.transform, "닫기", out _);
                SetWidth(btnClose.gameObject, 160);

                var tabs = NewUI("Tabs", left.transform);
                SetHeight(tabs, 68);
                var tabLayout = AddHLG(tabs, spacing: 4, pad: 0);
                tabLayout.childForceExpandWidth = true;
                tabLayout.padding = new RectOffset(110, 110, 0, 0);
                var tabAvail = MakeTab("TabAvailable", tabs.transform, "수락 가능", out var cntAvail);
                var tabActive = MakeTab("TabActive",   tabs.transform, "진행 중",  out var cntActive);
                var tabDone  = MakeTab("TabCompleted", tabs.transform, "완료",     out var cntDone);
                var tabFail  = MakeTab("TabFailed",    tabs.transform, "실패",     out var cntFail);
                MenuBodyArt.SubTabKeys(tabs.transform, 46);

                // 탭 그룹(단일 선택 관리) — 배치 순서는 UI_Scene_QuestMenu.TabOrder와 반드시 일치
                var tabGroup = tabs.AddComponent<UITabGroup>();
                tabGroup.SetTabs(new[] { tabAvail, tabActive, tabDone, tabFail });

                var scroll = NewUI("QuestScroll", left.transform);
                AddFlexible(scroll, 1);
                var listContent = BuildVerticalScroll(scroll);

                var empty = NewUI("EmptyState", scroll.transform);
                Stretch(empty);
                var emptyLayout = AddVLG(empty, spacing: 12, pad: 24);
                emptyLayout.childAlignment = TextAnchor.MiddleCenter;
                var emptyView = empty.AddComponent<UIEmptyStateView>();
                emptyView.Configure(
                    AddText(NewUI("Title", empty.transform), "", 28, Ink, TextAlignmentOptions.Center),
                    AddText(NewUI("Hint", empty.transform), "", 22, Ink, TextAlignmentOptions.Center));
                empty.SetActive(false);

                // ===== 우측 =====
                var right = NewUI("RightColumn", body.transform);
                AddFlexibleW(right, 48f);
                MenuBodyArt.Detail(AddImage(right, Color.white));
                AddVLG(right, spacing: 12, pad: 26).childForceExpandHeight = false;

                // 상세 패널
                var detail = NewUI("DetailPanel", right.transform);
                var detailGroup = detail.AddComponent<CanvasGroup>();
                AddFlexible(detail, 1);
                var detailScroll = BuildVerticalScroll(detail);
                var detailRect = detail.GetComponent<ScrollRect>();
                detailRect.viewport.offsetMax = new Vector2(-28, 0);
                var track = NewUI("ScrollBar", detail.transform);
                Stretch(track);
                Rt(track).anchorMin = new Vector2(1, 0);
                Rt(track).sizeDelta = new Vector2(24, 0);
                AddImage(track, Color.clear);
                var handle = NewUI("Handle", track.transform);
                Stretch(handle);
                Rt(handle).sizeDelta = new Vector2(-18, 0);
                var bar = track.AddComponent<Scrollbar>();
                bar.targetGraphic = AddImage(handle, Gold);
                bar.handleRect = Rt(handle);
                bar.direction = Scrollbar.Direction.BottomToTop;
                detailRect.verticalScrollbar = bar;
                detailRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                detailScroll.GetComponent<VerticalLayoutGroup>().spacing = 24;

                // 제목 + 상태 배지
                var titleRow = NewUI("TitleRow", detailScroll.transform);
                SetHeight(titleRow, 76);
                AddHLG(titleRow, spacing: 10, pad: 0);
                var txtTitle = AddText(NewUI("QuestTitle", titleRow.transform), "임무", 30, TextMain, TextAlignmentOptions.Left);
                txtTitle.fontStyle = FontStyles.Bold;
                AddFlexibleW(txtTitle.gameObject, 1f);
                var badgeGo = NewUI("StatusBadge", titleRow.transform);
                SetWidth(badgeGo, 150);
                var txtBadge = AddText(NewUI("Value", badgeGo.transform), "진행 중", 20, Accent, TextAlignmentOptions.Right);
                Stretch(txtBadge.gameObject);
                MenuBodyArt.Divider(detailScroll.transform, "TitleRule");

                var txtDesc = AddText(NewUI("Description", detailScroll.transform), "퀘스트 설명", 20, TextSub, TextAlignmentOptions.TopLeft);
                txtDesc.enableAutoSizing = false;
                txtDesc.fontSize = 35;
                txtDesc.lineSpacing = 12;

                MenuBodyArt.Divider(detailScroll.transform, "ObjectiveRule");
                AddText(NewUI("ObjectiveTitle", detailScroll.transform), "목표", 24, Gold, TextAlignmentOptions.Left);
                var objContent = NewUI("ObjectiveBox", detailScroll.transform);
                AddVLG(objContent, spacing: 12, pad: 0).childForceExpandHeight = false;

                var rewards = NewUI("Rewards", detailScroll.transform);
                AddVLG(rewards, spacing: 18, pad: 0);
                MenuBodyArt.Divider(rewards.transform, "RewardRule");
                AddText(NewUI("RewardTitle", rewards.transform), "보상", 24, Gold, TextAlignmentOptions.Left);

                var rewardRow = NewUI("RewardRow", rewards.transform);
                SetHeight(rewardRow, 96);
                AddHLG(rewardRow, spacing: 10, pad: 0).childAlignment = TextAnchor.MiddleLeft;
                var txtGold = BuildRewardStatBox("GoldBox", rewardRow.transform, "골드", "0");
                var txtExp  = BuildRewardStatBox("ExpBox",  rewardRow.transform, "경험치", "0");
                // 물품은 개수만큼 아래로 늘려 수량이 아이콘을 가리거나 오른쪽에서 잘리지 않게 한다.
                var rewardItemContent = NewUI("RewardItems", rewards.transform);
                AddVLG(rewardItemContent, spacing: 6, pad: 0);
                rewardItemContent.SetActive(false);

                // 하단 버튼
                var buttons = NewUI("Buttons", right.transform);
                SetHeight(buttons, 100);
                AddHLG(buttons, spacing: 8, pad: 0);
                var btnTrack = MakeButton("BtnTrack", buttons.transform, "추적", out var txtTrack, AccentBtn);
                AddFlexibleW(btnTrack.gameObject, 1f);
                var btnComplete = MakeButton("BtnComplete", buttons.transform, "완료", out _, BtnBg);
                AddFlexibleW(btnComplete.gameObject, 1f);
                var btnAbandon = MakeButton("BtnAbandon", buttons.transform, "포기", out _, DangerBtn);
                AddFlexibleW(btnAbandon.gameObject, 1f);

                var confirm = NewUI("AbandonConfirm", root.transform);
                Stretch(confirm);
                AddImage(confirm, new Color(0, 0, 0, .72f));
                var panel = NewUI("Panel", confirm.transform);
                Center(Rt(panel), 740, 310);
                MenuBodyArt.Night(AddImage(panel, Color.white));
                AddVLG(panel, 24, 40);
                var question = AddText(NewUI("Question", panel.transform), "", 28, TextMain, TextAlignmentOptions.Center);
                SetHeight(question.gameObject, 136);
                var choices = NewUI("Choices", panel.transform);
                SetHeight(choices, 70);
                AddHLG(choices, 16, 0);
                AddFlexibleW(MakeButton("Cancel", choices.transform, "취소", out _).gameObject, 1f);
                AddFlexibleW(MakeButton("Accept", choices.transform, "임무 포기", out _, AccentBtn).gameObject, 1f);
                confirm.SetActive(false);

                // ── 필드 연결 ──
                var so = new SerializedObject(menu);
                SetRef(so, "_sceneContent",  window.GetComponent<RectTransform>()); // Scene 열기/닫기 슬라이드 대상
                SetRef(so, "_emptyState", emptyView);
                SetRef(so, "_tabGroup",      tabGroup);
                SetRef(so, "_txtCountAvailable", cntAvail);
                SetRef(so, "_txtCountActive",    cntActive);
                SetRef(so, "_txtCountCompleted", cntDone);
                SetRef(so, "_txtCountFailed",    cntFail);
                SetRef(so, "_questListContent", listContent.transform);
                SetRef(so, "_questSlotPrefab",  questSlot);
                SetRef(so, "_detailPanel",     detail);
                SetRef(so, "_detailPanelGroup", detailGroup);
                SetRef(so, "_txtQuestTitle",   txtTitle);
                SetRef(so, "_txtStatusBadge",  txtBadge);
                SetRef(so, "_txtQuestDesc",    txtDesc);
                SetRef(so, "_objectiveContent",    objContent.transform);
                SetRef(so, "_objectiveSlotPrefab", objSlot);
                SetRef(so, "_rewards",         rewards);
                SetRef(so, "_rewardTotals",    rewardRow);
                SetRef(so, "_txtRewardGold",   txtGold);
                SetRef(so, "_txtRewardExp",    txtExp);
                SetRef(so, "_rewardItemContent",    rewardItemContent.transform);
                SetRef(so, "_rewardItemSlotPrefab", rewardSlot);
                SetRef(so, "_btnTrack",     btnTrack);
                SetRef(so, "_txtTrackButton", txtTrack);
                SetRef(so, "_btnComplete",  btnComplete);
                SetRef(so, "_btnAbandon",   btnAbandon);
                SetRef(so, "_btnClose",     btnClose);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
                Debug.Log("[QuestBuilder] UI_Scene_QuestMenu 프리팹 생성 완료.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(MainPrefabPath);
        }

        // ──────────────────────────────────────────────────────────
        #region 슬롯 서브 프리팹

        private static UIQuestSlot BuildQuestSlotPrefab()
        {
            var go = NewUI("UIQuestSlot", null);
            SetHeight(go, 132);
            MenuBodyArt.Card(AddImage(go, Color.white));
            go.AddComponent<Button>().transition = Selectable.Transition.None;
            var slot = go.AddComponent<UIQuestSlot>();
            AddHLG(go, spacing: 10, pad: 8);

            var iconGo = NewUI("Icon", go.transform);
            SetWidth(iconGo, 9);
            var icon = AddImage(iconGo, new Color(0.45f, 0.70f, 0.95f, 1f));

            var textCol = NewUI("TextCol", go.transform);
            AddFlexibleW(textCol, 1f);
            AddVLG(textCol, spacing: 2, pad: 2).childForceExpandHeight = false;
            var name = AddText(NewUI("Name", textCol.transform), "임무 이름", 24, Ink, TextAlignmentOptions.Left);
            SetHeight(name.gameObject, 52);
            var summary = AddText(NewUI("Summary", textCol.transform), "짧은 부제", 19, Ink, TextAlignmentOptions.Left);
            SetHeight(summary.gameObject, 42);

            var trackGo = NewUI("TrackIndicator", go.transform);
            SetWidth(trackGo, 178);
            var brush = NewUI("Brush", trackGo.transform);
            Stretch(brush);
            Rt(brush).anchorMin = new Vector2(0, .20f);
            Rt(brush).anchorMax = new Vector2(1, .80f);
            MenuBodyArt.Brush(AddImage(brush, Color.white), false);
            var tracking = NewUI("Tracking", trackGo.transform);
            Stretch(tracking);
            AddText(tracking, "추적 중", 17, Gold, TextAlignmentOptions.Center);
            trackGo.SetActive(false);

            var overlay = NewUI("SelectOverlay", go.transform);
            Stretch(overlay);
            var ov = AddImage(overlay, new Color(0.7f, 0.2f, 0.14f, 0.08f));
            ov.raycastTarget = false;
            overlay.AddComponent<LayoutElement>().ignoreLayout = true;
            var stripe = NewUI("Selection", overlay.transform);
            Stretch(stripe);
            Rt(stripe).anchorMax = new Vector2(0, 1);
            Rt(stripe).sizeDelta = new Vector2(7, 0);
            AddImage(stripe, Red).raycastTarget = false;
            overlay.transform.SetAsFirstSibling();
            overlay.SetActive(false);

            var so = new SerializedObject(slot);
            SetRef(so, "_imgIcon",        icon);
            so.FindProperty("_colorNormal").colorValue = Ink;
            so.FindProperty("_colorMain").colorValue = Red;
            so.FindProperty("_colorSub").colorValue = new Color32(90, 111, 149, 255);
            so.FindProperty("_colorCompleted").colorValue = new Color32(25, 99, 74, 255);
            so.FindProperty("_colorFailed").colorValue = Red;
            SetRef(so, "_txtName",        name);
            SetRef(so, "_txtSummary",     summary);
            SetRef(so, "_trackIndicator", trackGo);
            SetRef(so, "_selectOverlay",  overlay);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, QuestSlotPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UIQuestSlot>();
        }

        private static UIQuestObjectiveSlot BuildObjectiveSlotPrefab()
        {
            var go = NewUI("UIQuestObjectiveSlot", null);
            go.AddComponent<LayoutElement>().minHeight = 48;
            var slot = go.AddComponent<UIQuestObjectiveSlot>();
            AddHLG(go, spacing: 8, pad: 4);

            var checkGo = NewUI("Check", go.transform);
            SetWidth(checkGo, 6);
            var check = AddImage(checkGo, Green);

            var desc = AddText(NewUI("Description", go.transform), "목표 설명", 20, TextMain, TextAlignmentOptions.Left);
            AddFlexibleW(desc.gameObject, 1f);
            desc.enableAutoSizing = false;
            desc.fontSize = 33;

            var progress = AddText(NewUI("Progress", go.transform), "0 / 0", 20, Green, TextAlignmentOptions.Right);
            SetWidth(progress.gameObject, 190);

            var so = new SerializedObject(slot);
            SetRef(so, "_imgCheck",       check);
            SetRef(so, "_txtDescription", desc);
            SetRef(so, "_txtProgress",    progress);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, ObjectiveSlotPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UIQuestObjectiveSlot>();
        }

        private static UIQuestRewardSlot BuildRewardSlotPrefab()
        {
            var go = NewUI("UIQuestRewardSlot", null);
            SetHeight(go, 78);
            AddHLG(go, spacing: 16, pad: 4);
            var slot = go.AddComponent<UIQuestRewardSlot>();

            var iconGo = NewUI("Icon", go.transform);
            SetWidth(iconGo, 70);
            var icon = AddImage(iconGo, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var itemName = AddText(NewUI("Name", go.transform), "", 20, TextMain, TextAlignmentOptions.Left);
            AddFlexibleW(itemName.gameObject, 1f);
            var count = AddText(NewUI("Count", go.transform), "", 20, Gold, TextAlignmentOptions.Right);
            SetWidth(count.gameObject, 244);

            var so = new SerializedObject(slot);
            SetRef(so, "_imgIcon",  icon);
            SetRef(so, "_txtName",  itemName);
            SetRef(so, "_txtCount", count);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, RewardSlotPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UIQuestRewardSlot>();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region UI 빌드 헬퍼

        private static RectTransform Rt(GameObject go) => go.GetComponent<RectTransform>();

        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(GameObject go)
        {
            var rt = Rt(go);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Center(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Vector2.zero;
        }

        private static void AnchorTopRight(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(-8, -8);
        }

        private static Image AddImage(GameObject go, Color color)
        {
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static TextMeshProUGUI AddText(GameObject go, string text, float size, Color color, TextAlignmentOptions align)
        {
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));
            t.fontSizeMax = size < 40 ? size * 1.65f : 56f;
            t.fontSizeMin = Mathf.Min(26f, t.fontSizeMax);
            t.enableAutoSizing = true;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, string label, out TextMeshProUGUI labelText, Color? bg = null)
        {
            var go = NewUI(name, parent);
            var img = AddImage(go, Color.white);
            MenuBodyArt.Brush(img, bg == AccentBtn);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var lblGo = NewUI("Label", go.transform);
            Stretch(lblGo);
            labelText = AddText(lblGo, label, 22, TextMain, TextAlignmentOptions.Center);
            if (bg == DangerBtn) labelText.color = new Color32(255, 177, 151, 255);
            labelText.raycastTarget = false;
            return btn;
        }

        /// <summary> 라벨 + 우상단 카운트 배지 + UITabButton(선택 하이라이트)을 가진 탭 버튼. </summary>
        private static UITabButton MakeTab(string name, Transform parent, string label, out TextMeshProUGUI countText)
        {
            var btn = MakeButton(name, parent, label, out var labelText, BtnBg);
            var badge = NewUI("Count", btn.transform);
            AnchorTopRight(Rt(badge), 32, 32);
            labelText.rectTransform.offsetMax = new Vector2(-31, 0);
            countText = AddText(badge, "0", 16, Red, TextAlignmentOptions.Center);
            countText.raycastTarget = false;

            btn.image.color = Color.clear;
            countText.color = Ink;
            labelText.color = Ink;
            var tab = btn.gameObject.AddComponent<UITabButton>();
            tab.Configure(
                btn,
                btn.targetGraphic as Image,
                labelText,
                normalBg:     Color.clear,
                selectedBg:   new Color(1f, 1f, 1f, .18f),
                normalText:   Ink,
                selectedText: Red);
            var line = NewUI("Selected", btn.transform);
            Stretch(line);
            Rt(line).anchorMin = new Vector2(.12f, 0);
            Rt(line).anchorMax = new Vector2(.88f, 0);
            Rt(line).sizeDelta = new Vector2(0, 10);
            MenuBodyArt.Brush(AddImage(line, Color.white), true);
            line.SetActive(false);
            // 공통 팝업 색이 종이 위의 탭 글자를 덮지 않도록 밑줄만 전환한다.
            var style = new SerializedObject(tab);
            style.FindProperty("_tintBackground").boolValue = false;
            style.FindProperty("_tintLabel").boolValue = false;
            SetRef(style, "_selectedIndicator", line);
            style.ApplyModifiedPropertiesWithoutUndo();
            return tab;
        }

        /// <summary> 골드/경험치용 라벨+값 박스. 값 TMP를 반환. </summary>
        private static TextMeshProUGUI BuildRewardStatBox(string name, Transform parent, string label, string value)
        {
            var box = NewUI(name, parent);
            SetWidth(box, 186);
            AddVLG(box, spacing: 4, pad: 0);
            AddText(NewUI("Label", box.transform), label, 18, TextSub, TextAlignmentOptions.Left);
            var val = AddText(NewUI("Value", box.transform), value, 25, TextMain, TextAlignmentOptions.Left);
            return val;
        }

        private static VerticalLayoutGroup AddVLG(GameObject go, float spacing, int pad)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        private static HorizontalLayoutGroup AddHLG(GameObject go, float spacing, int pad)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(pad, pad, pad, pad);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleCenter;
            return h;
        }

        private static void SetHeight(GameObject go, float hgt)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = hgt;
            le.flexibleHeight = 0;
        }

        private static void SetWidth(GameObject go, float w)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = w;
            le.flexibleWidth = 0;
        }

        private static void AddFlexible(GameObject go, float flexH)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 0;
            le.flexibleHeight = flexH;
        }

        private static void AddFlexibleW(GameObject go, float flexW)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = flexW;
        }

        private static GameObject BuildVerticalScroll(GameObject scrollGo)
        {
            AddImage(scrollGo, Color.clear);
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 42f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            var viewport = NewUI("Viewport", scrollGo.transform);
            Stretch(viewport);
            viewport.AddComponent<RectMask2D>();

            var content = NewUI("Content", viewport.transform);
            var crt = Rt(content);
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = Vector2.zero;
            AddVLG(content, spacing: 10, pad: 6).childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = Rt(viewport);
            scrollRect.content = crt;
            return content;
        }

        private static void SetRef(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var p = so.FindProperty(propName);
            if (p == null)
            {
                Debug.LogWarning($"[QuestBuilder] 직렬화 프로퍼티를 찾을 수 없음: {propName}");
                return;
            }
            p.objectReferenceValue = value;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        #endregion
    }
}
