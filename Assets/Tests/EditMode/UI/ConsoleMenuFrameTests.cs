using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;
using UPlayGround.InputDefine;
using UPlayGround.UI.InputPrompt;
using Object = UnityEngine.Object;

namespace UPlayGround.UI.Tests
{
    public sealed class ConsoleMenuFrameTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string DatabasePath = "Assets/10.Datas/Path/UIPrefabDatabase.asset";
        private static readonly UIKeyType[] Pages =
        {
            UIKeyType.Map, UIKeyType.Inventory, UIKeyType.Craft, UIKeyType.Quest,
            UIKeyType.Party, UIKeyType.PetMenu, UIKeyType.MonsterCodex, UIKeyType.PauseMenu
        };

        [TestCase("_paper", "InventoryPaper")]
        [TestCase("_night", "InventoryNight")]
        [TestCase("_tile", "IvoryTile")]
        [TestCase("_redStroke", "RedStroke")]
        [TestCase("_inkStroke", "InkStroke")]
        public void 독립_메뉴가_가방과_같은_원화를_참조한다(string field, string expected)
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            using var frame = new SerializedObject(db.menuFrame.GetComponent<ConsoleMenuFrame>());
            var sprite = frame.FindProperty(field).objectReferenceValue as Sprite;
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.name, Is.EqualTo(expected));
            string asset = field == "_paper" || field == "_night" ? expected : "BagInkFrames";
            Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo($"Assets/04.Images/UI/{asset}.png"));
        }

        [Test]
        public void 불러오기_복제행은_공용_원화와_자기_행의_선택_표시를_쓴다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            var session = typeof(ConsoleMenuFrame).Assembly.GetType("UPlayGround.UI.ConsoleMenuSession");
            var data = session.GetField("_data", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = data.GetValue(null);
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/UI/Scene/UI_Scene_SaveSlotMenu.prefab"));
            try
            {
                root.SetActive(false);
                data.SetValue(null, db);
                var menu = root.GetComponent<UI_Scene_SaveSlotMenu>();
                menu.GetType().GetMethod("OnInit", Instance).Invoke(menu, null);
                var panel = root.transform.Find("Panel");
                Assert.That(panel.GetComponent<Image>().sprite.name, Is.EqualTo("InventoryPaper"));
                var template = panel.Find("SlotScroll/Viewport/Content/SlotTemplate");
                var row = Object.Instantiate(template, template.parent);
                Assert.That(row.GetComponent<Image>().sprite.name, Is.EqualTo("IvoryTile"));
                var mark = row.Find("Selection").GetComponent<Image>();
                Assert.That(mark.enabled, Is.False);
                foreach (var action in new[] { "SaveButton", "DeleteButton" })
                {
                    var button = row.Find("ButtonCol/" + action);
                    Assert.That(button.GetComponent<Image>().sprite.name,
                        Is.EqualTo(action == "SaveButton" ? "RedStroke" : "InkStroke"));
                    foreach (var handler in button.GetComponents<ISelectHandler>()) handler.OnSelect(null);
                    Assert.That(mark.enabled, Is.True);
                    Assert.That(template.Find("Selection").GetComponent<Image>().enabled, Is.False);
                    foreach (var handler in button.GetComponents<IDeselectHandler>()) handler.OnDeselect(null);
                    Assert.That(mark.enabled, Is.False);
                }
            }
            finally
            {
                data.SetValue(null, previous);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 일시정지에서_모든_동료의_원화를_표시하고_선택을_해제하면_숨긴다()
        {
            var party = AssetDatabase.LoadAssetAtPath<PartyMemberDataSO>("Assets/10.Datas/Party/PartyMemberData.asset");
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var root = Object.Instantiate(db.GetPrefabEntry(UIKeyType.PauseMenu.ToKey()).prefab);
            try
            {
                var menu = root.GetComponent<UI_Scene_PauseMenu>();
                var refresh = typeof(UI_Scene_PauseMenu).GetMethod("RefreshHero", Instance);
                var foreground = root.transform.Find("Dim/Foreground").gameObject;
                var hero = foreground.transform.Find("Hero").GetComponent<RawImage>();
                var portraits = new Dictionary<(Texture, Rect), Sprite>();
                Assert.That(party.sprites, Is.Not.Empty);
                foreach (var member in party.sprites)
                {
                    refresh.Invoke(menu, new object[] { member.type });
                    Assert.That(foreground.activeSelf, Is.True, member.name);
                    Assert.That(hero.texture, Is.Not.Null, member.name);
                    Assert.That(hero.uvRect.width, Is.Positive, member.name);
                    Assert.That(hero.uvRect.height, Is.Positive, member.name);
                    var key = (hero.texture, hero.uvRect);
                    if (portraits.TryGetValue(key, out var shared))
                        Assert.That(member.fullBodySprite, Is.SameAs(shared), member.name);
                    portraits[key] = member.fullBodySprite;
                }
                refresh.Invoke(menu, new object[] { CharacterActorType.None });
                Assert.That(foreground.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static IEnumerable<TestCaseData> PageCases()
        {
            foreach (var key in Pages)
            {
                yield return new TestCaseData(1280, 720, key);
                yield return new TestCaseData(1024, 768, key);
                yield return new TestCaseData(2100, 900, key);
            }
        }

        [TestCaseSource(nameof(PageCases))]
        public void 모든_본문에서_여덟_탭의_좌우와_중앙을_누를_수_있다(int width, int height, UIKeyType key)
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            Assert.That(db.menuLabels, Is.EqualTo(new[] { "지도", "가방", "제작", "임무", "동료", "펫", "도감", "게임" }));
            var root = new GameObject("메뉴 검사", typeof(Canvas), typeof(GraphicRaycaster));
            var events = new GameObject("포인터", typeof(EventSystem));
            var cameraObject = new GameObject("검사 카메라", typeof(Camera));
            var target = new RenderTexture(width, height, 24);
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                camera.enabled = false;
                // 실제 메뉴는 화면 오버레이다. 해상도별 렌더 타깃도 화면 1픽셀을 직교 좌표 1단위로 맞춘다.
                camera.orthographic = true;
                camera.orthographicSize = height * .5f;
                camera.aspect = (float)width / height;
                camera.targetTexture = target;
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                canvas.scaleFactor = Mathf.Min(width / 2560f, height / 1440f);
                var frame = Object.Instantiate(db.menuFrame, root.transform, false).GetComponent<ConsoleMenuFrame>();
                var page = Object.Instantiate(db.GetPrefabEntry(key.ToKey()).prefab, root.transform, false);
                if (key == UIKeyType.Inventory) Assert.That(page.GetComponent<Animator>(), Is.Null);
                var menu = new SerializedObject(frame);
                var selected = UIKeyType.None;
                int step = 0;
                typeof(ConsoleMenuFrame).GetMethod("Bind", Instance).Invoke(frame,
                    new object[] { db, (Action<UIKeyType>)(targetKey => selected = targetKey), (Action<int>)(delta => step = delta) });
                var present = typeof(ConsoleMenuFrame).GetMethod("Present", Instance);
                present.Invoke(frame, new object[] { page.transform, key });
                var tabs = menu.FindProperty("_tabs");
                var accents = menu.FindProperty("_accents");
                Assert.That(tabs.arraySize, Is.EqualTo(8));
                var body = (RectTransform)page.transform.parent.parent;
                Assert.That(body.GetComponent<RectMask2D>(), Is.Not.Null);
                var hits = new List<RaycastResult>();
                var pointer = new PointerEventData(events.GetComponent<EventSystem>());
                var top = root.GetComponent<GraphicRaycaster>();
                var nested = page.GetComponent<GraphicRaycaster>();

                Canvas.ForceUpdateCanvases();
                camera.Render();
                for (int i = 0; i < tabs.arraySize; i++)
                {
                    var button = (Button)tabs.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.That(((GameObject)accents.GetArrayElementAtIndex(i).objectReferenceValue).activeSelf,
                        Is.EqualTo(key == Pages[i]), "현재 탭을 표시하는 붓결은 하나만 보여야 한다.");
                    var rect = (RectTransform)button.transform;
                    // 아이콘 쪽과 중앙, 글자 쪽을 각각 눌러 실제 포인터 이벤트가 연결되는지 본다.
                    foreach (float x in new[] { .13f, .5f, .87f })
                    {
                        pointer.position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(new Vector2(
                            rect.rect.xMin + rect.rect.width * x, rect.rect.center.y)));
                        Assert.That(pointer.position.x, Is.InRange(0f, (float)width));
                        Assert.That(pointer.position.y, Is.InRange(.90f * height, (float)height));
                        hits.Clear();
                        nested?.Raycast(pointer, hits);
                        Assert.That(hits, Is.Empty, "본문이 탭의 터치 영역을 가렸다.");
                        top.Raycast(pointer, hits);
                        Assert.That(hits, Is.Not.Empty);
                        Assert.That(hits[0].gameObject, Is.SameAs(button.gameObject),
                            $"{button.name} {pointer.position}, 깊이 {button.image.depth}, 제외 {button.image.canvasRenderer.cull}, " +
                            $"화면 {canvas.pixelRect}, 버튼 {rect.rect}, 포인터 카메라 {top.eventCamera?.pixelRect}");
                        selected = UIKeyType.None;
                        ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                        Assert.That(selected, Is.EqualTo(Pages[i]));
                    }
                }
                ((Button)menu.FindProperty("_previous").objectReferenceValue).onClick.Invoke();
                Assert.That(step, Is.EqualTo(-1));
                ((Button)menu.FindProperty("_next").objectReferenceValue).onClick.Invoke();
                Assert.That(step, Is.EqualTo(1));

                if (key == UIKeyType.MonsterCodex)
                {
                    using var codex = new SerializedObject(page.GetComponent<UI_Scene_MonsterCodex>());
                    foreach (string field in new[] { "_portrait", "_name" })
                    {
                        var rect = (RectTransform)((Component)codex.FindProperty(field).objectReferenceValue).transform;
                        var center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                        Assert.That(center.x, Is.EqualTo(width * .5f).Within(1f), field);
                        if (field == "_portrait")
                            Assert.That(center.y, Is.EqualTo(height * .5f).Within(1f), field);
                    }
                }
                if (key == UIKeyType.Party)
                    AssertPartyDetailFits(page);
                if (key == UIKeyType.PauseMenu)
                {
                    var vista = page.transform.Find("Dim/Vista").GetComponent<RawImage>();
                    Assert.That(vista.texture, Is.Not.Null);
                    Assert.That(vista.GetComponent<AspectRatioFitter>().aspectRatio, Is.EqualTo(1.5f).Within(.001f));
                    var actions = page.GetComponentsInChildren<Button>(true);
                    Assert.That(actions.Length, Is.EqualTo(6));
                    UIFocusNavigation.ConfigureVertical(actions);
                    for (int i = 0; i < actions.Length; i++)
                    {
                        Assert.That(actions[i].transform.Find("Icon").GetComponent<RawImage>().texture, Is.Not.Null);
                        if (i > 0) Assert.That(actions[i].navigation.selectOnUp, Is.SameAs(actions[i - 1]));
                        if (i + 1 < actions.Length) Assert.That(actions[i].navigation.selectOnDown, Is.SameAs(actions[i + 1]));
                    }
                }
                if (key != UIKeyType.Inventory) return;
                var inventory = new SerializedObject(page.GetComponent<UI_Scene_Inventory>());
                var detail = (GameObject)inventory.FindProperty("_selectedItemPrefab").objectReferenceValue;
                detail.SetActive(true);
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                foreach (string field in new[] { "_btnClose", "_useButton", "_equipButton", "_dropButton" })
                {
                    var control = (Component)inventory.FindProperty(field).objectReferenceValue;
                    ((RectTransform)control.transform).GetWorldCorners(corners);
                    foreach (var corner in corners)
                        Assert.That(RectTransformUtility.WorldToScreenPoint(camera, corner).y,
                            Is.InRange(.05f * height, .91f * height), field);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(events);
                Object.DestroyImmediate(cameraObject);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        private static void AssertPartyDetailFits(GameObject page)
        {
            var detail = page.GetComponentInChildren<UIPartyDetailPanel>(true);
            using var fields = new SerializedObject(detail);
            var scroll = detail.GetComponentInChildren<ScrollRect>(true);
            var names = fields.FindProperty("_passiveNames");
            var icons = fields.FindProperty("_passiveIcons");
            Assert.That(names.arraySize, Is.EqualTo(4));
            Assert.That(icons.arraySize, Is.EqualTo(names.arraySize));
            for (int i = 0; i < names.arraySize; ++i)
            {
                var label = (TMPro.TMP_Text)names.GetArrayElementAtIndex(i).objectReferenceValue;
                label.text = "치명타 피해 증가";
                Assert.That(icons.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
            }
            ((GameObject)fields.FindProperty("_passiveGroup").objectReferenceValue).SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)page.transform);
            Canvas.ForceUpdateCanvases();
            Assert.That(scroll.content.rect.height, Is.LessThanOrEqualTo(scroll.viewport.rect.height + 1f),
                "역할과 특성 네 개가 첫 화면에서 잘리면 안 된다.");
            foreach (var row in page.GetComponentsInChildren<UIPartyBattleEntry>(true))
            {
                using var entry = new SerializedObject(row);
                Assert.That(entry.FindProperty("_hpText").objectReferenceValue, Is.Not.Null);
                Assert.That(entry.FindProperty("_activeBadge").objectReferenceValue, Is.Not.Null);
                Assert.That(entry.FindProperty("_activeBadge").objectReferenceValue,
                    Is.Not.SameAs(entry.FindProperty("_selectedImage").objectReferenceValue));
                Assert.That(row.transform.Find("Content/HpBar"), Is.Null);
                row.Unbind();
                Assert.That(row.Selectable.interactable, Is.False);
            }
        }

        [Test]
        public void 동료_목록과_출전_순서가_달라도_하단_행동으로_이동할_때_대상을_유지한다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var page = Object.Instantiate(db.GetPrefabEntry("Party").prefab);
            try
            {
                page.SetActive(true);
                var party = page.GetComponent<UI_Scene_PartyMenu>();
                var type = typeof(UI_Scene_PartyMenu);
                var rows = (List<UIPartyMenuEntry>)type.GetField("_menuEntries", Instance).GetValue(party);
                var cards = (List<UIPartyBattleEntry>)type.GetField("_partyBattleEntries", Instance).GetValue(party);
                using var fields = new SerializedObject(party);
                var template = (UIPartyMenuEntry)fields.FindProperty("_partyMenuEntryPrefab").objectReferenceValue;
                var content = (Transform)fields.FindProperty("_content").objectReferenceValue;
                var firstAction = (Button)fields.FindProperty("_autoOrganizationButton").objectReferenceValue;
                var skillTree = (Button)fields.FindProperty("_skillTreeButton").objectReferenceValue;
                // 저장 데이터나 플레이 매니저를 만들지 않고 명단 1·2·3과 출전 순서 3·1을 구성한다.
                for (int i = 1; i <= 3; ++i)
                {
                    var row = Object.Instantiate(template, content, false);
                    typeof(UIPartyMenuEntry).GetField("_type", Instance).SetValue(row, (CharacterActorType)i);
                    rows.Add(row);
                }
                var bound = typeof(UIPartyBattleEntry).GetField("_boundType", Instance);
                bound.SetValue(cards[0], rows[2].Type);
                bound.SetValue(cards[1], rows[0].Type);
                var selected = type.GetField("_selectedType", Instance);
                var rebuild = type.GetMethod("RebuildNavigation", Instance);
                selected.SetValue(party, rows[1].Type);
                rebuild.Invoke(party, null);
                Assert.That(rows[1].Selectable.navigation.selectOnRight, Is.SameAs(firstAction));
                Assert.That(skillTree.navigation.selectOnUp, Is.SameAs(rows[1].Selectable));
                Assert.That(cards[0].Selectable.navigation.selectOnLeft, Is.SameAs(rows[2].Selectable));

                selected.SetValue(party, rows[0].Type);
                rebuild.Invoke(party, null);
                Assert.That(rows[0].Selectable.navigation.selectOnRight, Is.SameAs(cards[1].Selectable));
                Assert.That(cards[1].Selectable.navigation.selectOnDown, Is.SameAs(firstAction));
                Assert.That(skillTree.navigation.selectOnUp, Is.SameAs(cards[1].Selectable));
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }

        [Test]
        public void 본문은_그림을_가리는_원형_장식과_불투명한_스크롤_덮개를_쓰지_않는다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            foreach (var key in new[] { UIKeyType.Map, UIKeyType.Inventory, UIKeyType.Quest, UIKeyType.Craft,
                         UIKeyType.Party, UIKeyType.MonsterCodex, UIKeyType.PetMenu })
            {
                var page = db.GetPrefabEntry(key.ToKey()).prefab;
                foreach (var image in page.GetComponentsInChildren<Image>(true))
                {
                    var sprite = image.sprite;
                    if (sprite != null)
                        Assert.That(sprite.name, Is.Not.EqualTo("Starlight"), $"{key} {image.name}");
                }
                foreach (var scroll in page.GetComponentsInChildren<ScrollRect>(true))
                {
                    if (scroll.viewport != null && scroll.viewport.TryGetComponent<Image>(out var surface))
                        Assert.That(surface.color.a, Is.Zero, $"{key} {scroll.name}");
                }
            }
        }

        [Test]
        public void 임무_상세는_비어_있는_보상_영역을_남기지_않는다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var page = Object.Instantiate(db.GetPrefabEntry("Quest").prefab);
            try
            {
                var menu = page.GetComponent<UI_Scene_QuestMenu>();
                using var so = new SerializedObject(menu);
                var group = (GameObject)so.FindProperty("_rewards").objectReferenceValue;
                var totals = (GameObject)so.FindProperty("_rewardTotals").objectReferenceValue;
                var items = (Transform)so.FindProperty("_rewardItemContent").objectReferenceValue;
                var refresh = menu.GetType().GetMethod("RefreshRewards", Instance);
                refresh.Invoke(menu, new object[] { new QuestRewardData { gold = 250, exp = 120 } });
                Assert.That(group.activeSelf && totals.activeSelf, Is.True);
                Assert.That(items.gameObject.activeSelf, Is.False);
                refresh.Invoke(menu, new object[] { new QuestRewardData { items = null } });
                Assert.That(group.activeSelf, Is.False);
                Assert.That(totals.activeSelf, Is.False);
                Assert.That(items.gameObject.activeSelf, Is.False);
                var slot = (UIQuestRewardSlot)so.FindProperty("_rewardItemSlotPrefab").objectReferenceValue;
                using var fields = new SerializedObject(slot);
                foreach (string field in new[] { "_imgIcon", "_txtName", "_txtCount" })
                    Assert.That(fields.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }

        [Test]
        public void 도감_필터는_선택_붓결과_목록_마스크가_연결돼_있다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var filters = db.GetPrefabEntry("MonsterCodex").prefab.GetComponentsInChildren<TMPro.TMP_Dropdown>(true);
            Assert.That(filters.Length, Is.EqualTo(2));
            foreach (var filter in filters)
            {
                var scroll = filter.template.GetComponent<ScrollRect>();
                Assert.That(scroll.viewport.GetComponent<RectMask2D>(), Is.Not.Null);
                var toggle = scroll.content.GetComponentInChildren<Toggle>(true);
                var selected = (Image)toggle.graphic;
                Assert.That(selected.sprite.name, Is.EqualTo("RedStroke"));
                Assert.That(selected.raycastTarget, Is.False);
                Assert.That(filter.itemText.transform.IsChildOf(toggle.transform), Is.True);
            }
        }

        [Test]
        public void 하위_분류는_가방과_같은_입력_데이터로_양쪽_키를_표시한다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var glyphs = AssetDatabase.LoadAssetAtPath<InputGlyphDataSO>("Assets/10.Datas/UI/Input/InputGlyphData.asset");
            Assert.That(glyphs, Is.Not.Null);
            foreach (var key in new[] { UIKeyType.Inventory, UIKeyType.Quest, UIKeyType.Craft, UIKeyType.PetMenu })
            {
                var page = db.GetPrefabEntry(key.ToKey()).prefab;
                var actions = new List<string>();
                foreach (var prompt in page.GetComponentsInChildren<UIInputPromptIcon>(true))
                {
                    using var so = new SerializedObject(prompt);
                    if (so.FindProperty("_mapName").stringValue != InputMapNames.UI) continue;
                    actions.Add(so.FindProperty("_actionName").stringValue);
                    Assert.That(so.FindProperty("_deviceFilter").enumValueIndex, Is.EqualTo((int)DevicePromptFilter.Any));
                    Assert.That(so.FindProperty("_glyphData").objectReferenceValue, Is.SameAs(glyphs));
                    var icon = (Image)so.FindProperty("_iconImage").objectReferenceValue;
                    Assert.That(icon.raycastTarget, Is.False);
                    Assert.That(so.FindProperty("_fallbackLabel").objectReferenceValue, Is.Not.Null);
                }
                Assert.That(actions, Is.EquivalentTo(new[] { UIAction.SubTabPrevious, UIAction.SubTabNext }), key.ToString());
            }
        }

        [Test]
        public void 제작은_부족한_수를_문자로_알리고_진행이_끝나면_막대를_거둔다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var page = Object.Instantiate(db.GetPrefabEntry("Craft").prefab);
            try
            {
                var menu = page.GetComponent<UI_Scene_CraftMenu>();
                using var so = new SerializedObject(menu);
                var template = (UICraftingIngredientSlot)so.FindProperty("_ingredientSlotPrefab").objectReferenceValue;
                var slot = Object.Instantiate(template, page.transform, false);
                using var fields = new SerializedObject(slot);
                var count = (TMPro.TMP_Text)fields.FindProperty("_txtCount").objectReferenceValue;
                var refresh = typeof(UICraftingIngredientSlot).GetMethod("ApplyCountState", Instance);
                refresh.Invoke(slot, new object[] { 2, 5, null });
                Assert.That(count.text, Does.Contain("3개 부족"));
                var shortage = count.color;
                refresh.Invoke(slot, new object[] { 5, 5, null });
                Assert.That(count.text, Is.EqualTo("5 / 5"));
                Assert.That(count.color, Is.Not.EqualTo(shortage));
                var bar = (GameObject)so.FindProperty("_progressRoot").objectReferenceValue;
                var fill = (Image)so.FindProperty("_imgProgressBar").objectReferenceValue;
                Assert.That(bar.activeSelf, Is.False);
                menu.GetType().GetMethod("SetProgress", Instance).Invoke(menu, new object[] { .5f });
                Assert.That(bar.activeSelf, Is.True);
                Assert.That(fill.fillAmount, Is.EqualTo(.5f));
                menu.GetType().GetMethod("ClearCraftStatus", Instance).Invoke(menu, null);
                Assert.That(bar.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(page);
            }
        }

        [Test]
        public void 가방_프리팹은_동료와_장비_그리고_모든_행동을_연결한다()
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            db.Initialize();
            var inventory = db.GetPrefabEntry("Inventory").prefab.GetComponent<UI_Scene_Inventory>();
            using var bag = new SerializedObject(inventory);
            Assert.That(bag.FindProperty("_equipmentSlots").arraySize, Is.EqualTo(8));
            Assert.That(bag.FindProperty("_quickSlotButtons").arraySize, Is.EqualTo(4));
            foreach (string name in new[] { "_imgWeightFill", "_selectedCharacterExpFill" })
            {
                var fill = (Image)bag.FindProperty(name).objectReferenceValue;
                Assert.That(fill.type, Is.EqualTo(Image.Type.Filled), name);
                Assert.That(fill.sprite, Is.Not.Null, name + "에 스프라이트가 없으면 항상 가득 찬 막대로 그려진다.");
            }
            var group = (UITabGroup)bag.FindProperty("_tabGroup").objectReferenceValue;
            Assert.That(group.TabCount, Is.EqualTo(6));
            foreach (var gear in inventory.GetComponentsInChildren<UIEquipmentSlot>(true))
            {
                Assert.That(gear.Button, Is.Not.Null);
                Assert.That(gear.GetComponentInChildren<RawImage>(true).texture, Is.Not.Null);
            }
            foreach (string field in new[] { "_dropConfirm", "_dropAccept", "_dropCancel", "_detailFocus",
                         "_statTemplate", "_emptyState", "_itemPanelPrefab", "_partyEntryPrefab" })
                Assert.That(bag.FindProperty(field).objectReferenceValue, Is.Not.Null, field);
            Assert.That(((GameObject)bag.FindProperty("_dropConfirm").objectReferenceValue).activeSelf, Is.False);
            Assert.That(((RectTransform)bag.FindProperty("_content").objectReferenceValue).childCount, Is.Zero);
            Assert.That(((UIInventorySlot)bag.FindProperty("_itemPanelPrefab").objectReferenceValue).Selectable,
                Is.Not.Null);
            Assert.That(((UIPartyEquipSelectorEntry)bag.FindProperty("_partyEntryPrefab").objectReferenceValue).Button,
                Is.Not.Null);
        }
    }
}
