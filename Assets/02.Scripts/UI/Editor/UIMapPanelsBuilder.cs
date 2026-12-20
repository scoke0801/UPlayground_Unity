using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.Map.EditorTools
{
    /// <summary>
    /// 지도 좌표계와 기존 버튼 참조를 보존하고 지도 패널을 배치한다.
    /// </summary>
    public static class UIMapPanelsBuilder
    {
        private const string MainPrefabPath = "Assets/03.Prefabs/UI/Scene/Map/UI_Scene_Map.prefab";

        private static readonly Color PanelBg  = new Color(0.06f, 0.09f, 0.13f, 0.92f);
        private static readonly Color TextMain = new Color(0.90f, 0.92f, 0.95f, 1f);
        private static readonly Color TextSub  = new Color(0.62f, 0.68f, 0.74f, 1f);
        private static readonly Color Gold     = new Color(0.90f, 0.78f, 0.45f, 1f);
        private static readonly Color Accent   = new Color(0.35f, 0.80f, 0.90f, 1f);

        private static Sprite Checkmark => AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/ExternalAssets/UI/Layer Lab/GUI Pro-FantasyRPG/ResourcesData/Sprites/Component/Icon_PictoIcons/128/function_icon_check.png");

        public static void Build()
        {
            if (!System.IO.File.Exists(MainPrefabPath))
            {
                EditorUtility.DisplayDialog("맵 UI 빌더",
                    $"대상 프리팹을 찾을 수 없습니다:\n{MainPrefabPath}", "확인");
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(MainPrefabPath);
            try
            {
                var map = root.GetComponent<UI_Scene_Map>();
                if (map == null)
                {
                    Debug.LogError("[MapBuilder] 루트에 UI_Scene_Map 컴포넌트가 없습니다. 중단.");
                    return;
                }

                var so = new SerializedObject(map);

                // ── 지도 전용 가상 커서 ──
                // 오른쪽 스틱으로 MapViewport 안의 마커를 직접 가리킨다.
                // 일반 버튼/필터는 기존 UINavigation을 유지하므로 커서는 뷰포트 안에만 둔다.
                var viewport = root.transform.Find("MapViewport") as RectTransform;
                if (viewport != null)
                {
                    var oldCursor = viewport.Find("VirtualCursor");
                    if (oldCursor != null)
                        UnityEngine.Object.DestroyImmediate(oldCursor.gameObject);

                    var cursorGo = NewUI("VirtualCursor", viewport);
                    var cursorRt = Rt(cursorGo);
                    SetAnchored(
                        cursorRt,
                        new Vector2(0.5f, 0.5f),
                        new Vector2(0.5f, 0.5f),
                        new Vector2(0.5f, 0.5f),
                        new Vector2(32f, 32f),
                        Vector2.zero);
                    var cursorImage = AddImage(cursorGo, Gold);
                    MenuBodyArt.Card(cursorImage);
                    cursorImage.color = Gold;
                    cursorImage.raycastTarget = false;
                    var outline = cursorGo.AddComponent<Outline>();
                    outline.effectColor = new Color(0.02f, 0.04f, 0.06f, 0.95f);
                    outline.effectDistance = new Vector2(3f, -3f);
                    cursorGo.SetActive(false);

                    var virtualCursor = root.GetComponent<UIVirtualCursorController>();
                    if (virtualCursor == null)
                        virtualCursor = root.AddComponent<UIVirtualCursorController>();
                    virtualCursor.Configure(cursorRt, viewport, root.GetComponent<Canvas>());
                    SetRef(so, "_virtualCursor", virtualCursor);
                }
                else
                {
                    Debug.LogWarning("[MapBuilder] MapViewport를 찾지 못해 가상 커서를 생성하지 않았습니다.");
                }

                // UI_Scene_Map은 전체 화면 맵 스캐폴드 위에 코너 패널을 얹는 구조라 슬라이드시킬 단일 창이 없다.
                // 따라서 UI_SceneBase._sceneContent는 의도적으로 비워 두고 루트 CanvasGroup 페이드만 사용한다.

                MenuBodyArt.Paper(root.transform.Find("BackgroundImage").GetComponent<Image>());
                ArrangeTools(root.transform.Find("Buttons").gameObject);

                var chip = root.transform.Find("MapTitleChip");
                if (chip != null) UnityEngine.Object.DestroyImmediate(chip.gameObject);
                var header = GetOrReplace(root, "MapHeaderPanel");
                var topLeft = new Vector2(0f, 1f);
                SetAnchored(Rt(header), topLeft, topLeft, topLeft,
                    new Vector2(400, 56), new Vector2(16, -14));
                MenuBodyArt.Brush(AddImage(header, PanelBg), false);
                var headerRegion = AddText(NewUI("Region", header.transform), "지도", 23, TextMain, TextAlignmentOptions.Center);
                Stretch(headerRegion.gameObject);
                headerRegion.margin = new Vector4(20, 0, 20, 0);
                headerRegion.enableAutoSizing = true;
                headerRegion.fontSizeMin = 16;
                headerRegion.fontSizeMax = 32;
                SetRef(so, "_headerRegionText", headerRegion);

                // ── 범례/필터 패널(우상단, 콘텐츠 맞춤 컴팩트 높이) ──
                var legend = GetOrReplace(root, "MapLegendPanel");
                SetAnchored(Rt(legend), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                            new Vector2(428, 0), new Vector2(-28, -24));
                MenuBodyArt.Detail(AddImage(legend, PanelBg));
                AddVLG(legend, spacing: 4, pad: 12).childForceExpandHeight = false;
                // 세로축은 자식 콘텐츠 합에 맞춤(시안처럼 상단 우측에 컴팩트하게)
                FitPreferredHeight(legend);

                var heading = AddText(NewUI("Title", legend.transform), "지도에 표시", 22, Gold, TextAlignmentOptions.Left);
                SetHeight(heading.gameObject, 40);
                heading.fontStyle = FontStyles.Bold;

                var tPlayer = MakeLegendRow(legend.transform, "내 위치",            Accent);
                var tQuest  = MakeLegendRow(legend.transform, "임무 목표",          Gold);
                var tEnemy  = MakeLegendRow(legend.transform, "적",                  new Color(0.85f, 0.30f, 0.30f));
                var tNpc    = MakeLegendRow(legend.transform, "주민 / 상인 / 채집",     new Color(0.55f, 0.80f, 0.45f));
                var tStatic = MakeLegendRow(legend.transform, "차원문 / 거점 / 던전",     new Color(0.55f, 0.75f, 0.95f));

                var clearBtn = MakeButton("ClearAllButton", legend.transform, "전체 해제", out _);
                SetHeight(clearBtn.gameObject, 60);

                SetRef(so, "_togglePlayer", tPlayer);
                SetRef(so, "_toggleQuest",  tQuest);
                SetRef(so, "_toggleEnemy",  tEnemy);
                SetRef(so, "_toggleNpc",    tNpc);
                SetRef(so, "_toggleStatic", tStatic);
                SetRef(so, "_clearAllButton", clearBtn);

                // ── 지역 정보 패널(좌하단) ──
                var region = GetOrReplace(root, "MapRegionPanel");
                SetAnchored(Rt(region), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                            new Vector2(430, 288), new Vector2(28, 28));
                MenuBodyArt.Detail(AddImage(region, PanelBg));
                AddVLG(region, spacing: 6, pad: 12).childForceExpandHeight = false;
                var regionName = AddText(NewUI("Name", region.transform), "지역명", 24, TextMain, TextAlignmentOptions.Left);
                SetHeight(regionName.gameObject, 48);
                var regionLevel = AddText(NewUI("Level", region.transform), "권장 레벨  Lv. 1 ~ 1", 18, Gold, TextAlignmentOptions.Left);
                SetHeight(regionLevel.gameObject, 36);
                var regionDesc = AddText(NewUI("Desc", region.transform), "지역 설명", 16, TextSub, TextAlignmentOptions.TopLeft);
                regionDesc.overflowMode = TextOverflowModes.Ellipsis;
                AddFlexible(regionDesc.gameObject, 1);
                var regionInfoBtn = MakeButton("RegionInfoButton", region.transform, "지역 정보", out _, primary: true);
                SetHeight(regionInfoBtn.gameObject, 64);

                SetRef(so, "_regionNameText",  regionName);
                SetRef(so, "_regionLevelText", regionLevel);
                SetRef(so, "_regionDescText",  regionDesc);
                SetRef(so, "_regionInfoButton", regionInfoBtn);

                // ── 세로 줌 슬라이더 제거 ──
                // 시안에는 우측 세로 슬라이더가 없다. 줌은 스캐폴드 "Buttons"(확대/축소/내 위치)
                // 버튼 바 + 우하단 % 표기로 처리한다. 이전 빌드가 만든 슬라이더가 있으면 정리한다.
                var oldSlider = root.transform.Find("MapZoomSlider");
                if (oldSlider != null) UnityEngine.Object.DestroyImmediate(oldSlider.gameObject);
                SetRef(so, "_zoomSlider", null);

                // ── 줌 % (우하단 코너, 확대/축소 버튼 바 아래). 라벨+값 세로 스택 ──
                var zpct = GetOrReplace(root, "MapZoomPercent");
                SetAnchored(Rt(zpct), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                            new Vector2(148, 80), new Vector2(-28, 28));
                MenuBodyArt.Brush(AddImage(zpct, PanelBg), false);
                AddVLG(zpct, spacing: 0, pad: 4).childForceExpandHeight = true;
                var zoomLabel = AddText(NewUI("Label", zpct.transform), "배율", 15, TextSub, TextAlignmentOptions.Center);
                SetHeight(zoomLabel.gameObject, 26);
                var zoomText = AddText(NewUI("Text", zpct.transform), "200%", 22, TextMain, TextAlignmentOptions.Center);
                SetRef(so, "_zoomText", zoomText);

                // ── 지역 선택 패널(좌측, 타이틀 칩 아래). 런타임에 DB 지역으로 채워짐 ──
                var regionSel = GetOrReplace(root, "MapRegionSelectorPanel");
                SetAnchored(Rt(regionSel), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                            new Vector2(240, 0), new Vector2(20, -76));
                MenuBodyArt.Detail(AddImage(regionSel, PanelBg));
                AddVLG(regionSel, spacing: 4, pad: 10).childForceExpandHeight = false;
                Rt(regionSel).anchorMin = Vector2.zero;
                Rt(regionSel).offsetMin = new Vector2(20f, 330f);

                var regionSelTitle = AddText(NewUI("Title", regionSel.transform), "지역 이동", 18, Gold, TextAlignmentOptions.Left);
                SetHeight(regionSelTitle.gameObject, 26);

                var regionViewport = NewUI("Viewport", regionSel.transform);
                regionViewport.AddComponent<RectMask2D>();
                AddFlexible(regionViewport, 1f);
                var regionScroll = regionViewport.AddComponent<ScrollRect>();
                regionScroll.horizontal = false;
                regionScroll.viewport = Rt(regionViewport);
                regionScroll.scrollSensitivity = 40;
                var regionContent = NewUI("Content", regionViewport.transform);
                regionScroll.content = Rt(regionContent);
                SetAnchored(regionScroll.content, topLeft, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
                FitPreferredHeight(regionContent);
                AddVLG(regionContent, spacing: 4, pad: 0).childForceExpandHeight = false;
                var regionTemplate = MakeButton("RegionButtonTemplate", regionContent.transform, "지역", out _);
                SetHeight(regionTemplate.gameObject, 54);
                regionTemplate.gameObject.SetActive(false);   // 복제용 템플릿

                SetRef(so, "_regionSelectorPanel", regionSel);
                SetRef(so, "_regionListContent",    Rt(regionContent));
                SetRef(so, "_regionButtonTemplate", regionTemplate);

                // ── 이동 확인 팝업(중앙 오버레이, 기본 숨김) ──
                var confirm = GetOrReplace(root, "MapConfirmPanel");
                Stretch(confirm);
                AddImage(confirm, new Color(0f, 0f, 0f, 0.6f));   // 딤 + 하위 클릭 차단

                var confirmBox = NewUI("Box", confirm.transform);
                SetAnchored(Rt(confirmBox), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                            new Vector2(520, 220), Vector2.zero);
                MenuBodyArt.Detail(AddImage(confirmBox, PanelBg));

                var confirmMsg = AddText(NewUI("Message", confirmBox.transform), "이동하시겠습니까?", 22, TextMain, TextAlignmentOptions.Center);
                SetAnchored(Rt(confirmMsg.gameObject), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                            new Vector2(-40, 90), new Vector2(0, -30));

                var confirmBtnRow = NewUI("Buttons", confirmBox.transform);
                SetAnchored(Rt(confirmBtnRow), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(440, 60), new Vector2(0, 30));
                AddHLG(confirmBtnRow, spacing: 20, pad: 0).childForceExpandWidth = true;
                var yesBtn = MakeButton("YesButton", confirmBtnRow.transform, "확인", out _, primary: true);
                var noBtn  = MakeButton("NoButton",  confirmBtnRow.transform, "취소", out _);

                SetRef(so, "_confirmPanel",       confirm);
                SetRef(so, "_confirmMessageText", confirmMsg);
                SetRef(so, "_confirmYesButton",   yesBtn);
                SetRef(so, "_confirmNoButton",    noBtn);
                confirm.SetActive(false);

                // ── 지역 상세 정보 팝업(중앙 오버레이, 기본 숨김) ──
                var detail = GetOrReplace(root, "MapRegionDetailPanel");
                Stretch(detail);
                AddImage(detail, new Color(0f, 0f, 0f, 0.6f));   // 딤 + 하위 클릭 차단

                var detailBox = NewUI("Box", detail.transform);
                SetAnchored(Rt(detailBox), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                            new Vector2(560, 440), Vector2.zero);
                MenuBodyArt.Detail(AddImage(detailBox, PanelBg));

                var detailTitle = AddText(NewUI("Title", detailBox.transform), "지역 정보", 26, Gold, TextAlignmentOptions.Center);
                SetAnchored(Rt(detailTitle.gameObject), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                            new Vector2(-40, 44), new Vector2(0, -24));

                var detailBody = AddText(NewUI("Body", detailBox.transform), "", 18, TextMain, TextAlignmentOptions.TopLeft);
                var detailBodyRt = Rt(detailBody.gameObject);
                detailBodyRt.anchorMin = new Vector2(0f, 0f); detailBodyRt.anchorMax = new Vector2(1f, 1f);
                detailBodyRt.offsetMin = new Vector2(24, 80); detailBodyRt.offsetMax = new Vector2(-24, -80);

                var detailClose = MakeButton("CloseButton", detailBox.transform, "닫기", out _);
                SetAnchored(Rt(detailClose.gameObject), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(220, 52), new Vector2(0, 24));

                SetRef(so, "_regionDetailPanel",       detail);
                SetRef(so, "_regionDetailTitle",       detailTitle);
                SetRef(so, "_regionDetailBody",        detailBody);
                SetRef(so, "_regionDetailCloseButton", detailClose);
                detail.SetActive(false);

                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
                Debug.Log("[MapBuilder] UI_Scene_Map 패널 추가 완료 (코어 스캐폴드 보존).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ──────────────────────────────────────────────────────────
        #region 위젯 헬퍼

        private static void ArrangeTools(GameObject bar)
        {
            Vector2 corner = new Vector2(1f, 0f);
            SetAnchored(Rt(bar), corner, corner, corner, new Vector2(600, 80), new Vector2(-188, 28));
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            if (layout == null) layout = AddHLG(bar, 6, 0);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;
            string[] names = { "ZoomOutButton", "ZoomInButton", "FindMeButton", "CloseButton" };
            foreach (string key in names)
            {
                var button = bar.transform.Find(key).GetComponent<Button>();
                button.transform.SetAsLastSibling();
                SetWidth(button.gameObject, 142);
                MenuBodyArt.Brush(button.image, key == "FindMeButton");
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                label.font = MenuFont;
                label.fontSize = 29;
                label.color = TextMain;
                label.text = label.text.Trim();
                label.alignment = TextAlignmentOptions.Center;
                Stretch(label.gameObject);
            }
        }

        private static TMP_FontAsset MenuFont => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));

        private static Toggle MakeLegendRow(Transform parent, string label, Color iconColor)
        {
            var row = NewUI(label + "Row", parent);
            SetHeight(row, 56);
            AddHLG(row, spacing: 8, pad: 4);

            var icon = NewUI("Icon", row.transform);
            SetWidth(icon, 14);
            var stripe = AddImage(icon, iconColor);
            MenuBodyArt.Card(stripe);
            stripe.color = iconColor;
            stripe.raycastTarget = false;

            var lbl = AddText(NewUI("Label", row.transform), label, 18, TextMain, TextAlignmentOptions.Left);
            AddFlexibleW(lbl.gameObject, 1f);

            // 관련 색상은 왼쪽에 두고 체크의 모양으로 켜짐과 꺼짐을 구분한다.
            var toggleGo = NewUI("Toggle", row.transform);
            SetWidth(toggleGo, 48);
            var bg = AddImage(toggleGo, Color.white);
            MenuBodyArt.Card(bg);
            bg.color = new Color32(60, 67, 92, 255);
            AddImage(row, Color.clear);
            var toggle = row.AddComponent<Toggle>();
            var check = NewUI("Checkmark", toggleGo.transform);
            Stretch(check);
            var checkImg = AddImage(check, Gold);
            checkImg.sprite = Checkmark;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;
            toggle.targetGraphic = bg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            return toggle;
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 공용 헬퍼

        private static GameObject GetOrReplace(GameObject root, string name)
        {
            var existing = root.transform.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            return NewUI(name, root.transform);
        }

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
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchored(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.sizeDelta = size; rt.anchoredPosition = pos;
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
            t.text = text; t.fontSize = size * 1.45f; t.color = color; t.alignment = align;
            t.enableAutoSizing = true; t.fontSizeMin = size; t.fontSizeMax = size * 1.45f;
            t.font = MenuFont;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, string label, out TextMeshProUGUI labelText, bool primary = false)
        {
            var go = NewUI(name, parent);
            var img = AddImage(go, Color.white);
            MenuBodyArt.Brush(img, primary);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var lblGo = NewUI("Label", go.transform);
            Stretch(lblGo);
            labelText = AddText(lblGo, label, 20, TextMain, TextAlignmentOptions.Center);
            labelText.raycastTarget = false;
            return btn;
        }

        private static VerticalLayoutGroup AddVLG(GameObject go, float spacing, int pad)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        private static HorizontalLayoutGroup AddHLG(GameObject go, float spacing, int pad)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.padding = new RectOffset(pad, pad, pad, pad);
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = false; h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleCenter;
            return h;
        }

        private static void SetHeight(GameObject go, float hgt)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = hgt; le.flexibleHeight = 0;
        }

        /// <summary> 세로축을 자식 콘텐츠 합(preferred)에 맞춘다. VLG와 함께 쓴다. </summary>
        private static void FitPreferredHeight(GameObject go)
        {
            var fitter = go.GetComponent<ContentSizeFitter>() ?? go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static void SetWidth(GameObject go, float w)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = w; le.flexibleWidth = 0;
        }

        private static void AddFlexible(GameObject go, float flexH)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.flexibleHeight = flexH;
        }

        private static void AddFlexibleW(GameObject go, float flexW)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.flexibleWidth = flexW;
        }

        private static void SetRef(SerializedObject so, string propName, UnityEngine.Object value)
        {
            var p = so.FindProperty(propName);
            if (p == null) { Debug.LogWarning($"[MapBuilder] 프로퍼티 없음: {propName}"); return; }
            p.objectReferenceValue = value;
        }

        #endregion
    }
}
