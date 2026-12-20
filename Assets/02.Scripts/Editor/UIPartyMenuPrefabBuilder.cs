using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.Party.EditorTools
{
    /// <summary>
    /// 동료(파티) UI(UI_Scene_PartyMenu) 프리팹 초안을 코드로 생성하고 SerializeField를 자동 연결하는 에디터 툴.
    ///
    /// - 기존 UI_Scene_PartyMenu.prefab / UIPartyMenuEntry.prefab / UIPartyBattleEntry.prefab을 덮어쓴다(자식 재구성).
    /// - 3열(보유 동료 / 출전 파티 / 상세) + 하단 바 구성.
    /// - 배틀 슬롯 4개는 인라인 인스턴스.
    /// - 상세 패널에 캐릭터 속성·패시브 4종을 생성하고 런타임 필드에 연결한다.
    /// - 재실행 가능(idempotent).
    /// </summary>
    public static class UIPartyMenuPrefabBuilder
    {
        private const string MainPrefabPath  = "Assets/03.Prefabs/UI/Scene/Party/UI_Scene_PartyMenu.prefab";
        private const string EntryPrefabPath = "Assets/03.Prefabs/UI/Scene/Party/UIPartyMenuEntry.prefab";
        private const string BattleEntryPrefabPath = "Assets/03.Prefabs/UI/Scene/Party/UIPartyBattleEntry.prefab";

        private static readonly Color Dim       = new Color(0f, 0f, 0f, 0.52f);
        private static readonly Color TextMain  = new Color(0.90f, 0.92f, 0.95f, 1f);
        private static readonly Color TextSub   = new Color(0.62f, 0.68f, 0.74f, 1f);
        private static readonly Color Gold      = new Color(0.95f, 0.78f, 0.35f, 1f);
        private static readonly Color Accent    = new Color32(171, 47, 31, 255);
        private static readonly Color Danger    = new Color32(164, 37, 26, 255);

        private static readonly Color Ink = new Color32(36, 35, 49, 255);
        private static readonly Color Muted = new Color32(87, 86, 99, 255);

        public static void Build()
        {
            if (!System.IO.File.Exists(MainPrefabPath))
            {
                EditorUtility.DisplayDialog("동료 UI 빌더",
                    $"대상 프리팹을 찾을 수 없습니다:\n{MainPrefabPath}", "확인");
                return;
            }

            var entryPrefab = BuildMenuEntryPrefab();
            BuildBattleEntryPrefab();

            var root = PrefabUtility.LoadPrefabContents(MainPrefabPath);
            try
            {
                var menu = root.GetComponent<UI_Scene_PartyMenu>();
                if (menu == null)
                {
                    Debug.LogError("[PartyBuilder] 루트에 UI_Scene_PartyMenu 컴포넌트가 없습니다. 중단.");
                    return;
                }

                ClearChildren(root.transform);

                var dim = NewUI("Dim", root.transform);
                Stretch(dim);
                AddImage(dim, Dim);

                // 윈도우는 전체 화면을 채운다.
                var window = NewUI("Window", root.transform);
                Stretch(window);
                MenuBodyArt.Paper(AddImage(window, Color.white));

                var contentRoot = NewUI("Content", window.transform);
                StretchInset(contentRoot, 12, 12, 12, 12);
                AddVLG(contentRoot, spacing: 10, pad: 12).childForceExpandHeight = false;

                // 헤더
                var header = NewUI("Header", contentRoot.transform);
                SetHeight(header, 72);
                var title = NewUI("Title", header.transform);
                StretchInset(title, 20, 0, 180, 0);
                AddText(title, "동료", 50, Ink, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
                var btnClose = MakeButton("BtnClose", header.transform, "닫기", out _);
                AnchorTopRight(Rt(btnClose.gameObject), 156, 65);

                // 본문
                var body = NewUI("Body", contentRoot.transform);
                AddFlexible(body, 1);
                var bodyLayout = AddHLG(body, spacing: 14, pad: 0);
                bodyLayout.childForceExpandHeight = true;
                bodyLayout.childAlignment = TextAnchor.UpperLeft;

                // ===== 좌: 보유 동료 =====
                var left = NewUI("RosterPanel", body.transform);
                SetWidth(left, 470);
                AddVLG(left, spacing: 8, pad: 10).childForceExpandHeight = false;
                var rosterCount = BuildHeading(left.transform, "RosterHeader", "보유 동료", "0");
                var rosterScroll = NewUI("RosterScroll", left.transform);
                AddFlexible(rosterScroll, 1);
                var rosterContent = BuildVerticalScroll(rosterScroll);

                // ===== 중: 출전 파티 =====
                var center = NewUI("BattlePanel", body.transform);
                SetWidth(center, 0);
                AddFlexibleW(center, 1f);
                AddVLG(center, spacing: 10, pad: 10).childForceExpandHeight = false;
                var battleCount = BuildHeading(center.transform, "BattleHeader", "출전 파티", "0 / 4");

                // 카드 영역을 상/하 스페이서로 감싸 세로 중앙에 배치(해상도 독립적).
                var battleBlankTop = NewUI("BattleBlankTop", center.transform);
                AddFlexible(battleBlankTop, 1f);

                var cardsRow = NewUI("Cards", center.transform);
                SetHeight(cardsRow, 580);       // 최소 높이 보장
                AddFlexible(cardsRow, 1f);       // 남는 세로 공간을 카드가 함께 채움
                var cardsLayout = AddHLG(cardsRow, spacing: 14, pad: 0);
                cardsLayout.childForceExpandWidth = true;
                cardsLayout.childAlignment = TextAnchor.UpperLeft;
                var battleEntries = new UIPartyBattleEntry[4];
                for (int i = 0; i < 4; i++)
                    battleEntries[i] = BuildBattleCard(cardsRow.transform, $"BattleCard{i + 1}", i, addFlexibleWidth: true);

                // 출전 파티 속성 구성 요약
                var elementSummary = AddText(NewUI("ElementSummary", center.transform),
                    "속성 없음", 18, Muted, TextAlignmentOptions.Left);
                SetHeight(elementSummary.gameObject, 50);

                var battleBlank = NewUI("BattleBlank", center.transform);
                AddFlexible(battleBlank, 1f);

                // ===== 상세 =====
            BuildDetailPanel(body.transform, out var detailComp);

                // ── 하단 바 ──
                var bottom = NewUI("BottomBar", contentRoot.transform);
                SetHeight(bottom, 108);
                AddImage(bottom, new Color32(253, 251, 246, 224)).raycastTarget = false;
                AddHLG(bottom, spacing: 12, pad: 8);
                var cpText = BuildStatBox(bottom.transform, "파티 전투력", "0", Accent, 300);
                var memText = BuildStatBox(bottom.transform, "편성 상태", "저장됨", Ink, 300);
                var spacer = NewUI("Spacer", bottom.transform);
                AddFlexibleW(spacer, 1f);
                var btnAuto  = MakeButton("AutoButton",   bottom.transform, "자동 편성", out _);    SetWidth(btnAuto.gameObject, 270);
                var btnTree = MakeButton("SkillTreeButton", bottom.transform, "스킬 트리", out _);
                SetWidth(btnTree.gameObject, 330);
                var btnSave  = MakeButton("SaveButton",   bottom.transform, "저장",     out _, primary: true);   SetWidth(btnSave.gameObject, 290);
                var btnDisB  = MakeButton("DisbandBattle",bottom.transform, "출전 해제", out _);    SetWidth(btnDisB.gameObject, 270);
                var btnDisP  = MakeButton("DisbandParty", bottom.transform, "파티 해제", out _); SetWidth(btnDisP.gameObject, 270);
                btnSave.transform.SetAsLastSibling();

                // ── 필드 연결 ──
                var so = new SerializedObject(menu);
                SetRef(so, "_sceneContent",          window.GetComponent<RectTransform>()); // Scene 열기/닫기 슬라이드 대상
                SetRef(so, "_content",               rosterContent.transform);
                SetRef(so, "_partyMenuEntryPrefab",  entryPrefab);
                SetArray(so, "_partyBattleEntries",  battleEntries);
                SetRef(so, "_skillTreeButton",       btnTree);
                SetRef(so, "_saveButton",            btnSave);
                SetRef(so, "_autoOrganizationButton",btnAuto);
                SetRef(so, "_disbandBattleButton",   btnDisB);
                SetRef(so, "_disbandPartyButton",    btnDisP);
                SetRef(so, "_closeButton",           btnClose);
                SetRef(so, "_partyCombatPowerText",  cpText);
                SetRef(so, "_rosterCountText",       rosterCount);
                SetRef(so, "_battlePartyCountText",  battleCount);
                SetRef(so, "_battleMemberCountText", memText);
                SetRef(so, "_partyWeightSummaryText", elementSummary);
                SetRef(so, "_detailPanel",           detailComp);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, MainPrefabPath);
                Debug.Log("[PartyBuilder] UI_Scene_PartyMenu 프리팹 초안 생성 완료.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ──────────────────────────────────────────────────────────
        #region 목록 엔트리 서브 프리팹

        private static UIPartyMenuEntry BuildMenuEntryPrefab()
        {
            var go = NewUI("UIPartyMenuEntry", null);
            SetHeight(go, 116);
            var img = AddImage(go, Color.white);
            MenuBodyArt.Card(img);
            img.raycastTarget = true;
            var entry = go.AddComponent<UIPartyMenuEntry>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            AddHLG(go, spacing: 8, pad: 6);

            var iconGo = NewUI("Icon", go.transform);
            SetWidth(iconGo, 92);
            var icon = AddImage(iconGo, Color.white);
            icon.preserveAspect = true;

            var col = NewUI("Col", go.transform);
            AddFlexibleW(col, 1f);
            AddVLG(col, spacing: 4, pad: 2).childAlignment = TextAnchor.MiddleLeft;
            var name = AddText(NewUI("Name", col.transform), "이름", 20, Ink, TextAlignmentOptions.Left);
            var level = AddText(NewUI("Level", col.transform), "Lv. 1", 15, Muted, TextAlignmentOptions.Left);

            var orderRoot = NewUI("OrderBadge", go.transform);
            SetWidth(orderRoot, 78);
            var stamp = NewUI("Ink", orderRoot.transform);
            Rt(stamp).sizeDelta = new Vector2(66, 56);
            MenuBodyArt.Brush(AddImage(stamp, Color.white), false);
            var orderText = AddText(NewUI("Text", stamp.transform), "1", 18, Color.white, TextAlignmentOptions.Center);
            Stretch(orderText.gameObject);
            orderRoot.SetActive(false);

            var selected = AddSelection(go.transform);

            var dimmed = NewUI("Dimmed", go.transform);
            Stretch(dimmed);
            var dimImg = AddImage(dimmed, new Color(0f, 0f, 0f, 0.42f));
            dimImg.raycastTarget = false;
            dimmed.AddComponent<LayoutElement>().ignoreLayout = true;
            dimmed.SetActive(false);

            var so = new SerializedObject(entry);
            SetRef(so, "_characterIcon",     icon);
            SetRef(so, "_characterNameText", name);
            SetRef(so, "_characterLevelText",level);
            SetRef(so, "_dimmedImage",       dimmed);
            SetRef(so, "_button",            btn);
            SetRef(so, "_partyOrderRoot",    orderRoot);
            SetRef(so, "_partyOrderText",    orderText);
            SetRef(so, "_selectedImage",     selected);
            so.ApplyModifiedPropertiesWithoutUndo();

            var asset = PrefabUtility.SaveAsPrefabAsset(go, EntryPrefabPath);
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<UIPartyMenuEntry>();
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 배틀 카드 (인라인)

        private static UIPartyBattleEntry BuildBattleEntryPrefab()
        {
            var entry = BuildBattleCard(null, "UIPartyBattleEntry", 0, addFlexibleWidth: false);
            var asset = PrefabUtility.SaveAsPrefabAsset(entry.gameObject, BattleEntryPrefabPath);
            UnityEngine.Object.DestroyImmediate(entry.gameObject);
            return asset.GetComponent<UIPartyBattleEntry>();
        }

        private static UIPartyBattleEntry BuildBattleCard(Transform parent, string cardName, int index, bool addFlexibleWidth)
        {
            var card = NewUI(cardName, parent);
            SetWidth(card, 190);
            if (addFlexibleWidth)
                AddFlexibleW(card, 1f);
            var img = AddImage(card, Color.white);
            MenuBodyArt.Card(img);
            img.raycastTarget = true;
            var entry = card.AddComponent<UIPartyBattleEntry>();
            var btn = card.AddComponent<Button>();
            var colors = btn.colors;
            colors.disabledColor = Color.white;
            btn.colors = colors;
            btn.targetGraphic = img;

            // ── 편성된 캐릭터 내용 (미편성 슬롯에서는 숨김) ──
            var content = NewUI("Content", card.transform);
            Stretch(content);
            AddVLG(content, spacing: 6, pad: 10).childForceExpandHeight = false;

            var portrait = NewUI("Portrait", content.transform);
            AddFlexible(portrait, 1);
            var portraitImageGo = NewUI("Image", portrait.transform);
            StretchInset(portraitImageGo, 8, 6, 8, 6);
            var portImg = AddImage(portraitImageGo, Color.white);
            portImg.preserveAspect = true;

            var name = AddText(NewUI("Name", content.transform), "이름", 23, Ink, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            SetHeight(name.gameObject, 50);
            var level = AddText(NewUI("Level", content.transform), "Lv. 1", 17, Muted, TextAlignmentOptions.Center);
            SetHeight(level.gameObject, 40);

            var hpText = AddText(NewUI("HpText", content.transform), "체력  -", 18, Ink, TextAlignmentOptions.Center);
            SetHeight(hpText.gameObject, 44);
            var dead = NewUI("DeadText", content.transform);
            SetHeight(dead, 44);
            AddText(dead, "전투 불능", 18, Danger, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
            dead.SetActive(false);

            // 오버레이들 (content 하위 — 미편성 시 캐릭터 내용과 함께 숨김)
            var orderRoot = NewUI("OrderBadge", content.transform);
            AnchorTopLeft(Rt(orderRoot), 66, 56);
            MenuBodyArt.Brush(AddImage(orderRoot, Color.white), false);
            orderRoot.AddComponent<LayoutElement>().ignoreLayout = true;
            var active = NewUI("Active", orderRoot.transform);
            Stretch(active);
            MenuBodyArt.Brush(AddImage(active, Color.white), true);
            active.SetActive(false);
            var orderText = AddText(NewUI("Text", orderRoot.transform), "1", 18, Color.white, TextAlignmentOptions.Center);
            Stretch(orderText.gameObject);

            var selected = AddSelection(content.transform);

            // ── 빈 슬롯 플레이스홀더 (미편성 슬롯에서만 표시) ──
            var empty = NewUI("Empty", card.transform);
            Stretch(empty);
            empty.AddComponent<LayoutElement>().ignoreLayout = true;
            AddImage(empty, new Color32(253, 251, 246, 161)).raycastTarget = false;
            var emptyLabelGo = NewUI("Label", empty.transform);
            Stretch(emptyLabelGo);
            var emptyLabel = AddText(emptyLabelGo, "빈자리", 22,
                Muted, TextAlignmentOptions.Center);
            emptyLabel.raycastTarget = false;
            empty.SetActive(false); // 기본은 비활성(런타임 Unbind에서 켬)

            var so = new SerializedObject(entry);
            SetRef(so, "_characterIcon",      portImg);
            SetRef(so, "_characterNameText",  name);
            SetRef(so, "_characterLevelText", level);
            SetRef(so, "_partyOrderRoot",     orderRoot);
            SetRef(so, "_activeBadge",        active);
            SetRef(so, "_partyOrderText",     orderText);
            SetRef(so, "_selectedImage",      selected);
            SetRef(so, "_slotButton",         btn);
            SetRef(so, "_hpText",             hpText);
            SetRef(so, "_deadText",           dead);
            SetRef(so, "_contentRoot",        content);
            SetRef(so, "_emptyRoot",          empty);
            so.ApplyModifiedPropertiesWithoutUndo();

            return entry;
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 상세 패널

        private static void BuildDetailPanel(Transform parent, out UIPartyDetailPanel comp)
        {
            var detail = NewUI("DetailPanel", parent);
            MenuBodyArt.Detail(AddImage(detail, Color.white));
            SetWidth(detail, 744);
            comp = detail.AddComponent<UIPartyDetailPanel>();

            // 전신은 출전 카드에만 둔다. 짧은 요약과 능력치, 특성은 같은 수묵 배경을 공유한다.
            var inspectorScroll = NewUI("InspectorScroll", detail.transform);
            StretchInset(inspectorScroll, 38, 26, 38, 26);
            var inspector = BuildVerticalScroll(inspectorScroll);
            var layout = inspector.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.padding = new RectOffset();

            var identity = NewUI("Identity", inspector.transform);
            SetHeight(identity, 134);
            AddHLG(identity, spacing: 20, pad: 0);
            var portraitGo = NewUI("Portrait", identity.transform);
            SetWidth(portraitGo, 134);
            var portrait = AddImage(portraitGo, Color.white);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            var summary = NewUI("Summary", identity.transform);
            AddFlexibleW(summary, 1f);
            AddVLG(summary, spacing: 2, pad: 0).childAlignment = TextAnchor.MiddleLeft;
            var name = AddText(NewUI("Name", summary.transform), "이름", 52, TextMain, TextAlignmentOptions.Left);
            name.fontStyle = FontStyles.Bold;
            SetHeight(name.gameObject, 66);
            var stars = AddText(NewUI("Stars", summary.transform), "★★★★★", 19, Gold, TextAlignmentOptions.Left);
            SetHeight(stars.gameObject, 44);
            var level = AddText(NewUI("Level", identity.transform), "Lv.1 / 40", 20, TextMain, TextAlignmentOptions.Right);
            SetWidth(level.gameObject, 196);

            MenuBodyArt.Divider(inspector.transform, "InfoRule");
            var info = NewUI("Info", inspector.transform);
            AddVLG(info, spacing: 2, pad: 0);
            var expText = BuildStatRow(info.transform, "경험치", "0 / 0");
            var weaponVal = BuildStatRow(info.transform, "무기", "-");
            var cpVal = BuildStatRow(info.transform, "전투력", "0");
            cpVal.color = Gold;
            var hpVal = BuildStatRow(info.transform, "체력", "0 / 0");

            MenuBodyArt.Divider(inspector.transform, "StatsRule");
            var statBox = NewUI("Stats", inspector.transform);
            AddVLG(statBox, spacing: 2, pad: 0);
            var atk = BuildStatRow(statBox.transform, "공격력", "0");
            var def = BuildStatRow(statBox.transform, "방어력", "0");
            var hp = BuildStatRow(statBox.transform, "최대 체력", "0");
            var crit = BuildStatRow(statBox.transform, "치명타 확률", "0%");
            var critDmg = BuildStatRow(statBox.transform, "치명타 피해", "0%");
            var atkSpd = BuildStatRow(statBox.transform, "공격 속도", "-");

            MenuBodyArt.Divider(inspector.transform, "TraitsRule");
            var traits = NewUI("Traits", inspector.transform);
            AddVLG(traits, spacing: 2, pad: 0);
            var role = BuildStatRow(traits.transform, "역할", "-");
            var elementText = BuildStatRow(traits.transform, "속성", "-");
            var elementDescription = AddText(NewUI("Description", traits.transform),
                "", 16, TextSub, TextAlignmentOptions.Right);
            SetHeight(elementDescription.gameObject, 42);

            var passives = NewUI("Passives", inspector.transform);
            AddVLG(passives, spacing: 6, pad: 0);
            MenuBodyArt.Divider(passives.transform, "PassivesRule");
            var passiveGrid = NewUI("Skills", passives.transform).AddComponent<GridLayoutGroup>();
            passiveGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            passiveGrid.constraintCount = 2;
            passiveGrid.cellSize = new Vector2(324, 60);
            passiveGrid.spacing = new Vector2(20, 4);
            var passiveNames = new TextMeshProUGUI[4];
            var passiveIcons = new Image[4];
            for (int i = 0; i < passiveNames.Length; i++)
            {
                var slot = NewUI($"Passive{i + 1}", passiveGrid.transform);
                AddHLG(slot, spacing: 10, pad: 0);
                var iconGo = NewUI("Icon", slot.transform);
                SetWidth(iconGo, 54);
                var icon = AddImage(iconGo, Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                passiveIcons[i] = icon;
                var label = AddText(NewUI("Label", slot.transform), "", 17, Gold, TextAlignmentOptions.Left);
                AddFlexibleW(label.gameObject, 1f);
                passiveNames[i] = label;
            }
            passives.SetActive(false);

            var so = new SerializedObject(comp);
            SetRef(so, "_root",            detail);
            SetRef(so, "_portrait",        portrait);
            SetRef(so, "_nameText",        name);
            SetRef(so, "_starsText",       stars);
            SetRef(so, "_levelText",       level);
            SetRef(so, "_expText",         expText);
            SetRef(so, "_weaponNameText",  weaponVal);
            SetRef(so, "_combatPowerText", cpVal);
            SetRef(so, "_hpText",          hpVal);
            SetRef(so, "_statAttackText",   atk);
            SetRef(so, "_statDefenseText",  def);
            SetRef(so, "_statHealthText",   hp);
            SetRef(so, "_statCritRateText", crit);
            SetRef(so, "_statCritDmgText",  critDmg);
            SetRef(so, "_statAtkSpeedText", atkSpd);
            SetRef(so, "_roleText", role);
            SetRef(so, "_elementText",            elementText);
            SetRef(so, "_elementDescriptionText", elementDescription);
            SetRef(so, "_passiveGroup", passives);
            SetArray(so, "_passiveNames", passiveNames);
            SetArray(so, "_passiveIcons", passiveIcons);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI BuildHeading(Transform parent, string name, string title, string initialCount)
        {
            var row = NewUI(name, parent);
            SetHeight(row, 68);
            AddHLG(row, spacing: 8, pad: 0);
            var ink = NewUI("Heading", row.transform);
            SetWidth(ink, 298);
            var brush = AddImage(ink, Color.white);
            MenuBodyArt.Brush(brush, false);
            brush.raycastTarget = false;
            var label = AddText(NewUI("Label", ink.transform), title, 21, TextMain, TextAlignmentOptions.Center);
            Stretch(label.gameObject);
            var count = AddText(NewUI("Count", row.transform), initialCount, 20, Muted, TextAlignmentOptions.Right);
            AddFlexibleW(count.gameObject, 1f);
            return count;
        }

        private static GameObject AddSelection(Transform parent)
        {
            var selected = NewUI("Selected", parent);
            selected.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = Rt(selected);
            rect.anchorMin = new Vector2(.025f, 0);
            rect.anchorMax = new Vector2(.975f, 0);
            rect.sizeDelta = new Vector2(0, 12);
            rect.anchoredPosition = Vector2.zero;
            var line = AddImage(selected, Color.white);
            MenuBodyArt.Brush(line, true);
            line.raycastTarget = false;
            selected.SetActive(false);
            return selected;
        }

        #endregion

        // ──────────────────────────────────────────────────────────
        #region 공용 헬퍼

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

        private static void StretchInset(GameObject go, float left, float top, float right, float bottom)
        {
            var rt = Rt(go);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void AnchorTopRight(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(-6, -6);
        }

        private static void AnchorTopLeft(RectTransform rt, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(6, -6);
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
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));
            t.raycastTarget = false;
            t.fontSize = t.fontSizeMax = size < 30 ? size * 1.65f : size;
            t.fontSizeMin = Mathf.Min(24f, t.fontSizeMax);
            t.enableAutoSizing = true;
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, string label, out TextMeshProUGUI labelText, bool primary = false)
        {
            var go = NewUI(name, parent);
            var img = AddImage(go, Color.white);
            MenuBodyArt.Brush(img, primary);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var lblGo = NewUI("Label", go.transform);
            Stretch(lblGo);
            labelText = AddText(lblGo, label, 22, TextMain, TextAlignmentOptions.Center);
            labelText.raycastTarget = false;
            return btn;
        }

        /// <summary> "라벨 ... 값" 한 줄. 값 TMP 반환. </summary>
        private static TextMeshProUGUI BuildStatRow(Transform parent, string label, string value)
        {
            var row = NewUI(label + "Row", parent);
            SetHeight(row, 50);
            AddHLG(row, spacing: 6, pad: 0);
            var lbl = AddText(NewUI("Label", row.transform), label, 19, TextSub, TextAlignmentOptions.Left);
            AddFlexibleW(lbl.gameObject, 1f);
            var val = AddText(NewUI("Value", row.transform), value, 19, TextMain, TextAlignmentOptions.Right);
            SetWidth(val.gameObject, 354);
            return val;
        }

        /// <summary> 하단바용 "라벨 / 값" 세로 박스. 값 TMP 반환. </summary>
        private static TextMeshProUGUI BuildStatBox(Transform parent, string label, string value, Color valueColor, float width)
        {
            var box = NewUI(label + "Box", parent);
            SetWidth(box, width);
            AddVLG(box, spacing: 2, pad: 4);
            AddText(NewUI("Label", box.transform), label, 15, Muted, TextAlignmentOptions.Left);
            var val = AddText(NewUI("Value", box.transform), value, 26, valueColor, TextAlignmentOptions.Left);
            return val;
        }

        private static GameObject BuildVerticalScroll(GameObject scrollGo)
        {
            AddImage(scrollGo, Color.clear);
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false; scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            var viewport = NewUI("Viewport", scrollGo.transform);
            Stretch(viewport);
            scrollRect.scrollSensitivity = 36f;
            viewport.AddComponent<RectMask2D>();

            var content = NewUI("Content", viewport.transform);
            var crt = Rt(content);
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1f); crt.anchoredPosition = Vector2.zero; crt.sizeDelta = Vector2.zero;
            AddVLG(content, spacing: 4, pad: 6).childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = Rt(viewport);
            scrollRect.content = crt;
            return content;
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
            if (p == null) { Debug.LogWarning($"[PartyBuilder] 프로퍼티 없음: {propName}"); return; }
            p.objectReferenceValue = value;
        }

        private static void SetArray(SerializedObject so, string propName, UnityEngine.Object[] values)
        {
            var p = so.FindProperty(propName);
            if (p == null) { Debug.LogWarning($"[PartyBuilder] 배열 프로퍼티 없음: {propName}"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        #endregion
    }
}
