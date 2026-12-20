using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.Crafting.EditorTools
{
    /// <summary>
    /// 제작 UI(UI_Scene_CraftMenu) 프리팹을 코드로 생성하고 모든 SerializeField를 자동 연결하는 에디터 툴.
    ///
    /// - 기존 UI_Scene_CraftMenu.prefab의 루트/스크립트(guid)는 유지한 채, 자식 계층만 재구성한다.
    /// - 레시피 슬롯 / 재료 슬롯 서브 프리팹도 함께 생성해 참조를 연결한다.
    /// - 가방과 같은 종이·붓결·입력 아이콘을 연결한다.
    /// </summary>
    public static class UICraftMenuPrefabBuilder
    {
        private const string MainPrefabPath       = "Assets/03.Prefabs/UI/Scene/Craft/UI_Scene_CraftMenu.prefab";
        private const string RecipeSlotPrefabPath = "Assets/03.Prefabs/UI/Scene/Craft/UICraftingRecipeSlot.prefab";
        private const string IngrSlotPrefabPath   = "Assets/03.Prefabs/UI/Scene/Craft/UICraftingIngredientSlot.prefab";

        private static readonly Color Ink = new Color32(32, 35, 49, 255);
        private static readonly Color Red = new Color32(174, 51, 40, 255);
        private static readonly Color Gold = new Color32(255, 217, 144, 255);
        private static readonly Color BtnBg      = new Color(0.28f, 0.28f, 0.31f, 1f);
        private static readonly Color AccentBtn  = new Color(0.70f, 0.21f, 0.14f, 1f);
        private static readonly Color TextMain   = new Color(0.90f, 0.92f, 0.95f, 1f);
        private static readonly Color TextSub    = new Color(0.79f, 0.83f, 0.89f, 1f);
        private static readonly Color Green      = new Color32(25, 99, 74, 255);


        public static void Build()
        {
            if (!System.IO.File.Exists(MainPrefabPath))
            {
                EditorUtility.DisplayDialog("제작 UI 빌더",
                    $"대상 프리팹을 찾을 수 없습니다:\n{MainPrefabPath}", "확인");
                return;
            }

            // 1) 서브 프리팹(슬롯) 먼저 생성
            var recipeSlot = BuildRecipeSlotPrefab();
            var ingrSlot   = BuildIngredientSlotPrefab();

            // 2) 메인 프리팹 로드 → 자식 재구성
            var root = PrefabUtility.LoadPrefabContents(MainPrefabPath);
            try
            {
                var menu = root.GetComponent<UI_Scene_CraftMenu>();
                if (menu == null)
                {
                    Debug.LogError("[CraftBuilder] 루트에 UI_Scene_CraftMenu 컴포넌트가 없습니다. 중단.");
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
                var title = AddText(NewUI("Title", header.transform), "제작", 42, Ink, TextAlignmentOptions.Left);
                title.fontStyle = FontStyles.Bold;
                AddFlexibleW(title.gameObject, 1f);
                var btnClose = MakeButton("BtnClose", header.transform, "닫기", out _);
                SetWidth(btnClose.gameObject, 160);

                var tabs = NewUI("Tabs", left.transform);
                SetHeight(tabs, 68);
                var tabLayout = AddHLG(tabs, spacing: 4, pad: 0);
                tabLayout.childForceExpandWidth = true;
                tabLayout.padding = new RectOffset(110, 110, 0, 0);
                var tabAll        = MakeTab("TabAll",        tabs.transform, "전체");
                var tabConsumable = MakeTab("TabConsumable", tabs.transform, "소비");
                var tabEquipment  = MakeTab("TabEquipment",  tabs.transform, "장비");
                var tabMaterial   = MakeTab("TabMaterial",   tabs.transform, "재료");
                var tabSpecial    = MakeTab("TabSpecial",    tabs.transform, "특수");
                MenuBodyArt.SubTabKeys(tabs.transform, 46);

                // 탭 그룹(단일 선택 관리) — 배치 순서는 UI_Scene_CraftMenu.TabCategories와 반드시 일치
                var tabGroup = tabs.AddComponent<UITabGroup>();
                tabGroup.SetTabs(new[] { tabAll, tabConsumable, tabEquipment, tabMaterial, tabSpecial });

                // 레시피 스크롤
                var recipeScroll = NewUI("RecipeScroll", left.transform);
                AddFlexible(recipeScroll, flexH: 1);
                var recipeContent = BuildVerticalScroll(recipeScroll, out _);

                var empty = NewUI("EmptyState", recipeScroll.transform);
                Stretch(empty);
                var emptyLayout = AddVLG(empty, spacing: 12, pad: 24);
                emptyLayout.childAlignment = TextAnchor.MiddleCenter;
                var emptyView = empty.AddComponent<UIEmptyStateView>();
                emptyView.Configure(
                    AddText(NewUI("Title", empty.transform), "", 28, Ink, TextAlignmentOptions.Center),
                    AddText(NewUI("Hint", empty.transform), "", 22, Ink, TextAlignmentOptions.Center));
                empty.SetActive(false);

                // ================= 우측 =================
                var right = NewUI("RightColumn", body.transform);
                AddFlexibleW(right, 48f);
                MenuBodyArt.Detail(AddImage(right, Color.white));
                var rightV = AddVLG(right, spacing: 12, pad: 26);
                rightV.childForceExpandHeight = false;

                // 상세 패널(선택 전 비활성)
                var detail = NewUI("DetailPanel", right.transform);
                AddFlexible(detail, flexH: 1);
                var detailScroll = BuildVerticalScroll(detail, out _);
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
                detailScroll.GetComponent<VerticalLayoutGroup>().spacing = 22;

                // 결과 행: 아이콘 + (이름/배지)
                var resultRow = NewUI("ResultRow", detailScroll.transform);
                SetHeight(resultRow, 168);
                AddHLG(resultRow, spacing: 12, pad: 0);
                var resultIconGo = NewUI("ResultIcon", resultRow.transform);
                SetWidth(resultIconGo, 168);
                var resultIconImageGo = NewUI("ResultIconImage", resultIconGo.transform);
                InsetStretch(Rt(resultIconImageGo), 8);
                var imgResultIcon = AddImage(resultIconImageGo, Color.white);
                imgResultIcon.preserveAspect = true;
                var nameCol = NewUI("NameCol", resultRow.transform);
                AddFlexibleW(nameCol, 1f);
                AddVLG(nameCol, spacing: 4, pad: 4);
                var txtResultName   = AddText(NewUI("ResultName", nameCol.transform), "결과 아이템", 35, TextMain, TextAlignmentOptions.Left);
                SetHeight(txtResultName.gameObject, 68);
                var txtCategoryBadge = AddText(NewUI("CategoryBadge", nameCol.transform), "장비", 22, Gold, TextAlignmentOptions.Left);
                SetHeight(txtCategoryBadge.gameObject, 52);
                MenuBodyArt.Divider(detailScroll.transform, "ResultRule");

                var txtDescription = AddText(NewUI("Description", detailScroll.transform), "아이템 설명", 20, TextSub, TextAlignmentOptions.TopLeft);
                txtDescription.enableAutoSizing = false;
                txtDescription.fontSize = 35;

                MenuBodyArt.Divider(detailScroll.transform, "IngredientRule");
                AddText(NewUI("IngredientTitle", detailScroll.transform), "필요 재료    (보유 / 필요)", 22, Gold, TextAlignmentOptions.Left);

                // 재료 컨테이너
                var ingrContent = NewUI("IngredientBox", detailScroll.transform);

                var ingrVlg = AddVLG(ingrContent, spacing: 4, pad: 8);
                ingrVlg.childForceExpandHeight = false;
                ingrVlg.childAlignment = TextAnchor.UpperCenter;

                // 비용 / 시간
                var costRow = NewUI("CostRow", detailScroll.transform);
                SetHeight(costRow, 40);
                AddHLG(costRow, spacing: 20, pad: 0);
                var txtCost     = AddText(NewUI("Cost", costRow.transform), "비용 0 G", 22, TextMain, TextAlignmentOptions.Left);
                AddFlexibleW(txtCost.gameObject, 1f);
                var txtCastTime = AddText(NewUI("CastTime", costRow.transform), "제작 시간 0.0초", 22, TextMain, TextAlignmentOptions.Right);
                AddFlexibleW(txtCastTime.gameObject, 1f);

                // 하단 조작 패널
                var bottom = NewUI("BottomPanel", right.transform);
                SetHeight(bottom, 192);
                var bottomV = AddVLG(bottom, spacing: 8, pad: 12);
                bottomV.childForceExpandHeight = false;

                // 수량 + 제작 행
                var qtyRow = NewUI("QtyRow", bottom.transform);
                SetHeight(qtyRow, 96);
                AddHLG(qtyRow, spacing: 8, pad: 0);
                var qtyLabel = AddText(NewUI("QtyLabel", qtyRow.transform), "제작 수량", 22, TextSub, TextAlignmentOptions.Center);
                SetWidth(qtyLabel.gameObject, 170);
                var btnMinus = MakeButton("BtnMinus", qtyRow.transform, "-", out _);
                SetWidth(btnMinus.gameObject, 104);
                var txtQtyGo = NewUI("QtyValue", qtyRow.transform);
                SetWidth(txtQtyGo, 90);
                var txtQty = AddText(NewUI("Value", txtQtyGo.transform), "1", 26, TextMain, TextAlignmentOptions.Center);
                Stretch(txtQty.gameObject);
                var btnPlus = MakeButton("BtnPlus", qtyRow.transform, "+", out _);
                SetWidth(btnPlus.gameObject, 104);
                var btnMax = MakeButton("BtnMax", qtyRow.transform, "최대", out _);
                SetWidth(btnMax.gameObject, 156);
                var btnCraft = MakeButton("BtnCraft", qtyRow.transform, "제작", out var txtCraftButton, AccentBtn);
                AddFlexibleW(btnCraft.gameObject, 1f);

                // 진행 바 행
                var progRow = NewUI("ProgressRow", bottom.transform);
                AddFlexible(progRow, flexH: 1);
                AddHLG(progRow, spacing: 20, pad: 0);
                var barBgGo = NewUI("BarBg", progRow.transform);
                AddFlexibleW(barBgGo, 1);
                MenuBodyArt.Brush(AddImage(barBgGo, Color.white), false);
                var barFillGo = NewUI("BarFill", barBgGo.transform);
                Stretch(barFillGo);
                var imgProgressBar = AddImage(barFillGo, Color.white);
                MenuBodyArt.Brush(imgProgressBar, true);
                imgProgressBar.type = Image.Type.Filled;
                imgProgressBar.fillMethod = Image.FillMethod.Horizontal;
                imgProgressBar.fillAmount = 0f;
                var percentGo = NewUI("PercentText", barBgGo.transform);
                Stretch(percentGo);
                var txtProgressPercent = AddText(percentGo, "0%", 20, TextMain, TextAlignmentOptions.Center);
                txtProgressPercent.raycastTarget = false;
                barBgGo.SetActive(false);
                var statusGo = NewUI("StatusText", progRow.transform);
                SetWidth(statusGo, 410);
                var txtCraftStatus = AddText(statusGo, "", 19, Gold, TextAlignmentOptions.Right);

                // 3) 필드 자동 연결
                var so = new SerializedObject(menu);
                SetRef(so, "_sceneContent", window.GetComponent<RectTransform>()); // Scene 열기/닫기 슬라이드 대상
                SetRef(so, "_recipeListContent", recipeContent.transform);
                SetRef(so, "_recipeSlotPrefab",  recipeSlot);
                SetRef(so, "_tabGroup",      tabGroup);
                SetRef(so, "_detailPanel",       detail);
                SetRef(so, "_imgResultIcon",     imgResultIcon);
                SetRef(so, "_txtResultName",     txtResultName);
                SetRef(so, "_txtCategoryBadge",  txtCategoryBadge);
                SetRef(so, "_txtDescription",    txtDescription);
                SetRef(so, "_ingredientContent", ingrContent.transform);
                SetRef(so, "_ingredientSlotPrefab", ingrSlot);
                SetRef(so, "_txtCost",     txtCost);
                SetRef(so, "_txtCastTime", txtCastTime);
                SetRef(so, "_btnCraft",        btnCraft);
                SetRef(so, "_txtCraftButton",  txtCraftButton);
                SetRef(so, "_btnQtyMinus",     btnMinus);
                SetRef(so, "_btnQtyPlus",      btnPlus);
                SetRef(so, "_btnQtyMax",       btnMax);
                SetRef(so, "_txtQty",          txtQty);
                SetRef(so, "_progressRoot",    barBgGo);
                SetRef(so, "_imgProgressBar",  imgProgressBar);
                SetRef(so, "_txtProgressPercent", txtProgressPercent);
                SetRef(so, "_txtCraftStatus",  txtCraftStatus);
                SetRef(so, "_btnClose",        btnClose);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
                Debug.Log("[CraftBuilder] UI_Scene_CraftMenu 프리팹 생성 완료.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(MainPrefabPath);
        }

        // ──────────────────────────────────────────────────────────
        #region 슬롯 서브 프리팹

        private static UICraftingRecipeSlot BuildRecipeSlotPrefab()
        {
            var go = NewUI("UICraftingRecipeSlot", null);
            SetHeight(go, 132);
            MenuBodyArt.Card(AddImage(go, Color.white));
            go.AddComponent<Button>().transition = Selectable.Transition.None;
            var slot = go.AddComponent<UICraftingRecipeSlot>();
            AddHLG(go, spacing: 8, pad: 8);

            var iconGo = NewUI("Icon", go.transform);
            SetWidth(iconGo, 76);
            var img = AddImage(iconGo, new Color(1, 1, 1, 1));
            img.preserveAspect = true;

            var name = AddText(NewUI("Name", go.transform), "레시피", 24, Ink, TextAlignmentOptions.Left);
            AddFlexibleW(name.gameObject, 1f);

            var status = AddText(NewUI("Status", go.transform), "제작 가능", 18, Green, TextAlignmentOptions.Right);
            SetWidth(status.gameObject, 210);

            var dotGo = NewUI("CraftableDot", go.transform);
            SetWidth(dotGo, 5);
            var dot = AddImage(dotGo, Green);

            var overlay = NewUI("SelectOverlay", go.transform);
            Stretch(overlay);
            var overlayImg = AddImage(overlay, new Color(0.7f, 0.2f, 0.14f, 0.08f));
            overlayImg.raycastTarget = false;
            overlay.AddComponent<LayoutElement>().ignoreLayout = true; // HLG 레이아웃에서 제외(오버레이)
            var stripe = NewUI("Selection", overlay.transform);
            Stretch(stripe);
            Rt(stripe).anchorMax = new Vector2(0, 1);
            Rt(stripe).sizeDelta = new Vector2(7, 0);
            AddImage(stripe, Red).raycastTarget = false;
            overlay.transform.SetAsFirstSibling();
            overlay.SetActive(false);

            var so = new SerializedObject(slot);
            SetRef(so, "_imgResultIcon", img);
            SetRef(so, "_txtRecipeName", name);
            SetRef(so, "_imgCraftable",  dot);
            SetColor(so, "_colorCraftable", Green);
            SetColor(so, "_colorStatusFail", Red);
            SetRef(so, "_txtStatus",     status);
            SetRef(so, "_selectOverlay", overlay);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, RecipeSlotPrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UICraftingRecipeSlot>();
        }

        private static UICraftingIngredientSlot BuildIngredientSlotPrefab()
        {
            var go = NewUI("UICraftingIngredientSlot", null);
            SetHeight(go, 82);
            var slot = go.AddComponent<UICraftingIngredientSlot>();
            AddHLG(go, spacing: 8, pad: 6);

            var iconGo = NewUI("Icon", go.transform);
            SetWidth(iconGo, 70);
            var img = AddImage(iconGo, new Color(1, 1, 1, 1));
            img.preserveAspect = true;

            var name = AddText(NewUI("Name", go.transform), "재료", 20, TextMain, TextAlignmentOptions.Left);
            AddFlexibleW(name.gameObject, 1f);

            var count = AddText(NewUI("Count", go.transform), "", 20, TextMain, TextAlignmentOptions.Right);
            SetWidth(count.gameObject, 474);

            var so = new SerializedObject(slot);
            SetRef(so, "_imgIcon",    img);
            SetRef(so, "_txtName",    name);
            SetRef(so, "_txtCount",   count);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, IngrSlotPrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UICraftingIngredientSlot>();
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

        private static void InsetStretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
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
            labelText.raycastTarget = false;
            return btn;
        }

        /// <summary> 선택 하이라이트(UITabButton)를 가진 카테고리 탭 버튼. </summary>
        private static UITabButton MakeTab(string name, Transform parent, string label)
        {
            var btn = MakeButton(name, parent, label, out var lbl, BtnBg);

            btn.image.color = Color.clear;
            lbl.color = Ink;
            var tab = btn.gameObject.AddComponent<UITabButton>();
            tab.Configure(
                btn,
                btn.targetGraphic as Image,
                lbl,
                normalBg:     Color.clear,
                selectedBg:   Color.white,
                normalText:   Ink,
                selectedText: TextMain);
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
            h.childForceExpandWidth = false;   // 폭은 flexibleWidth 비율/고정폭으로 제어
            h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleCenter;
            return h;
        }

        private static void SetHeight(GameObject go, float h)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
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

        /// <summary> ScrollRect + Viewport(Mask) + Content(VLG+Fitter) 구성. Content Transform 반환. </summary>
        private static GameObject BuildVerticalScroll(GameObject scrollGo, out ScrollRect scrollRect)
        {
            AddImage(scrollGo, Color.clear);
            scrollRect = scrollGo.AddComponent<ScrollRect>();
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
            crt.sizeDelta = new Vector2(0, 0);
            var cv = AddVLG(content, spacing: 10, pad: 6);
            cv.childForceExpandHeight = false;
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = Rt(viewport);
            scrollRect.content = crt;
            return content;
        }

        private static void SetRef(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var p = so.FindProperty(propName);
            if (p == null)
            {
                Debug.LogWarning($"[CraftBuilder] 직렬화 프로퍼티를 찾을 수 없음: {propName}");
                return;
            }
            p.objectReferenceValue = value;
        }

        private static void SetColor(SerializedObject so, string propName, Color value)
        {
            var p = so.FindProperty(propName);
            if (p == null)
            {
                Debug.LogWarning($"[CraftBuilder] 직렬화 프로퍼티를 찾을 수 없음: {propName}");
                return;
            }

            p.colorValue = value;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        #endregion
    }
}
