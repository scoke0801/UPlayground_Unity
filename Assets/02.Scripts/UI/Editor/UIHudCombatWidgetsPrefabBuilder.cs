using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Item;
using UPlayGround.Data.Path;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI.HUD.EditorTools
{
    /// <summary>
    /// UI_HUD 시안의 좌하단 퀵슬롯과 우하단 전투 스킬 가이드를 uGUI 프리팹으로 생성한다.
    /// UI Toolkit/UI Builder를 사용하지 않으며, 프로젝트의 기존 코드형 프리팹 빌더와 같은 방식이다.
    /// </summary>
    public static class UIHudCombatWidgetsPrefabBuilder
    {
        private const string SkillPrefabPath = "Assets/03.Prefabs/UI/HUD/Skill/UI_HUD_Skill.prefab";
        private const string QuickSlotPrefabPath = "Assets/03.Prefabs/UI/HUD/QuickSlot/UI_HUD_QuickSlot.prefab";
        private const string DatabasePath = "Assets/10.Datas/Path/UIPrefabDatabase.asset";
        private const string QuickSlotKey = "HudQuickSlot";
        private const string GlyphDataPath = "Assets/10.Datas/UI/Input/InputGlyphData.asset";
        private const string HudSlotSpritePath = "Assets/04.Images/UI/Img_HudSlot.png";

        private static readonly Color KeyShadow = new(.01f, .035f, .09f, .98f);
        private static readonly Color Navy = new(0.025f, 0.075f, 0.13f, 0.88f);
        private static readonly Color Cyan = new(0.12f, 0.68f, 1f, 0.95f);
        private static readonly Color CyanSoft = new(0.20f, 0.75f, 1f, 0.28f);
        private static readonly Color Gold = new(1f, 0.78f, 0.22f, 1f);
        private static readonly Color TextMain = new(0.93f, 0.97f, 1f, 1f);
        private static readonly Color TextSub = new(0.58f, 0.78f, 0.93f, 1f);

        private static Sprite UISprite =>
            AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        public static void Build()
        {
            EnsureFolder(Path.GetDirectoryName(SkillPrefabPath)?.Replace('\\', '/'));
            EnsureFolder(Path.GetDirectoryName(QuickSlotPrefabPath)?.Replace('\\', '/'));

            GameObject skill = BuildSkillPrefab();
            GameObject quickSlot = BuildQuickSlotPrefab();
            RegisterDatabase(skill, quickSlot);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = skill;
            Debug.Log("[HudCombatBuilder] UI_HUD_Skill / UI_HUD_QuickSlot 생성 및 DB 등록 완료.");
        }

        private static GameObject BuildSkillPrefab()
        {
            var root = NewUI("UI_HUD_Skill", null);
            try
            {
                ConfigureHudRoot(root, UI_HUD_Skill.CombatHudSize, new Vector2(-36, 26), true);
                var hud = root.AddComponent<UI_HUD_Skill>();
                var glyphs = AssetDatabase.LoadAssetAtPath<InputGlyphDataSO>(GlyphDataPath);
                var slots = new[]
                {
                    MakeSkillSlot(root.transform, ComboInputToken.Skill1, "스킬 1", "Skill", glyphs, true),
                    MakeSkillSlot(root.transform, ComboInputToken.Equipped2, "스킬 2", "Skill", glyphs, true),
                    MakeSkillSlot(root.transform, ComboInputToken.Equipped3, "스킬 3", "Skill", glyphs, true),
                    MakeSkillSlot(root.transform, ComboInputToken.Equipped4, "스킬 4", "Skill", glyphs, true),
                    MakeSkillSlot(root.transform, ComboInputToken.LightAttack, "공격", "Strike", glyphs, false),
                    MakeSkillSlot(root.transform, ComboInputToken.HeavyAttack, "강공격", "Smash", glyphs, false),
                    MakeSkillSlot(root.transform, ComboInputToken.Dash, "대시", "Step", glyphs, false),
                    MakeSkillSlot(root.transform, ComboInputToken.Jump, "점프", "Leap", glyphs, false),
                };
                var so = new SerializedObject(hud);
                SetObjectArray(so, "_slots", slots);
                SetBool(so, "_ensureDashSlot", false);
                SetEnum(so, "_layer", (int)CanvasLayer.HUD);
                SetBool(so, "_canCloseWithEsc", false);
                so.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, SkillPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject Centered(string name, Transform parent, float w, float h, float x = 0, float y = 0)
        {
            var go = NewUI(name, parent);
            var center = Vector2.one * .5f;
            SetAnchored(Rt(go), center, center, center, new Vector2(w, h), new Vector2(x, y));
            return go;
        }

        private static Sprite CombatSprite(string name)
        {
            string path = $"Assets/04.Images/UI/SkillIcon/Hud{name}.png";
            return LoadSprite(path) ?? throw new FileNotFoundException(path);
        }

        private static void AddChord(Transform parent, SerializedObject prompt)
        {
            var row = Centered("ComboGlyphs", parent, 88, 32);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var item = Centered("Template", row.transform, 40, 32);
            var glyph = item.AddComponent<UIInputPromptGlyphItem>();
            var so = new SerializedObject(glyph);
            var icon = AddImage(Centered("Icon", item.transform, 32, 32), Color.white);
            AddOutline(icon.gameObject, KeyShadow, 1.6f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            SetRef(so, "_icon", icon);
            SetRef(so, "_label", AddText(Centered("Fallback", item.transform, 38, 32),
                "", 14, Color.white, TextAlignmentOptions.Center));
            var separator = Centered("Separator", item.transform, 10, 24, -20);
            AddText(separator, "+", 16, Color.white, TextAlignmentOptions.Center);
            AddOutline(separator, KeyShadow, 1.2f);
            SetRef(so, "_separator", separator);
            so.ApplyModifiedPropertiesWithoutUndo();
            SetRef(prompt, "_comboContainer", row.transform);
            SetRef(prompt, "_comboItemTemplate", glyph);
            item.SetActive(false);
        }

        private static UISkillSlot MakeSkillSlot(Transform parent, ComboInputToken token, string label,
            string symbol, InputGlyphDataSO glyphData, bool usesGauge)
        {
            ComboTokenInput.TryGetAction(token, out _, out string action, out _);
            var go = NewUI($"UISkillSlot_{token}", parent);
            var anchor = new Vector2(1, 0);
            SetAnchored(Rt(go), anchor, anchor, Vector2.one * .5f, new Vector2(96, 106),
                UI_HUD_Skill.SlotPosition(token));
            var slot = go.AddComponent<UISkillSlot>();
            var dimGroup = go.AddComponent<CanvasGroup>();
            dimGroup.alpha = usesGauge ? 0f : 1f;
            dimGroup.blocksRaycasts = !usesGauge;
            var frame = CombatSprite("Frame");
            var icon = CombatSprite(symbol);
            const float size = 94;
            var diamond = Centered("Diamond", go.transform, size, size);
            AddImage(diamond, new Color(.58f, .91f, 1), frame);
            var glow = Centered("ComboGlow", diamond.transform, size, size);
            AddImage(glow, Color.white, frame).raycastTarget = false;
            AddOutline(glow, Cyan, 4);
            glow.SetActive(false);
            var iconImage = AddImage(Centered("Icon", diamond.transform, 54, 54), Color.white, icon);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            var cooldown = Centered("Cooldown", diamond.transform, size, size);
            var cooldownImage = AddImage(cooldown, new Color(.12f, .16f, .3f, .88f), frame);
            cooldownImage.type = Image.Type.Filled;
            cooldownImage.fillMethod = Image.FillMethod.Radial360;
            cooldownImage.fillOrigin = 2;
            cooldownImage.fillClockwise = false;
            cooldownImage.raycastTarget = false;
            cooldown.SetActive(false);
            var cooldownText = AddText(Centered("CooldownText", diamond.transform, 86, 42), "", 26,
                Color.white, TextAlignmentOptions.Center);
            cooldownText.fontStyle = FontStyles.Bold;
            cooldownText.raycastTarget = false;
            cooldownText.gameObject.SetActive(false);

            var theme = AssetDatabase.LoadAssetAtPath<UIVisualThemeSO>(UPlayGround.UI.EditorTools.UIVisualThemeSetupTool.ThemePath);
            if (theme == null || !theme.CombatPanel || !theme.ModifierRing || !theme.RevivalRing)
                throw new FileNotFoundException("HUD 테마의 원형 패널과 강조 링 연결을 확인하세요.");
            var ribbon = NewUI("LabelRibbon", go.transform);
            var strip = AddImage(ribbon, Color.clear);
            var ribbonText = AddText(NewUI("Label", ribbon.transform), label, 19, Color.white, TextAlignmentOptions.Center);
            Stretch(ribbonText.gameObject);
            UI_HUD_Skill.StyleCombatLabel(strip, ribbonText, theme);
            ribbonText.enableAutoSizing = true;
            ribbonText.fontSizeMin = 13;
            ribbonText.textWrappingMode = TextWrappingModes.NoWrap;
            ribbonText.overflowMode = TextOverflowModes.Ellipsis;
            ribbonText.raycastTarget = false;

            var keyCap = Centered("KeyCap", go.transform, usesGauge ? 86 : 42, 34);
            // 글리프 자체의 윤곽만 살리고 클릭 영역은 투명하게 둔다.
            AddImage(keyCap, Color.clear);
            var glyphImage = AddImage(Centered("Glyph", keyCap.transform, 34, 34), Color.white);
            AddOutline(glyphImage.gameObject, KeyShadow, 1.6f);
            glyphImage.preserveAspect = true;
            glyphImage.raycastTarget = false;
            var fallback = AddText(NewUI("Fallback", keyCap.transform), "", 17, Color.white, TextAlignmentOptions.Center);
            AddOutline(fallback.gameObject, KeyShadow, 1.2f);
            Stretch(fallback.gameObject);
            fallback.enableAutoSizing = true;
            fallback.fontSizeMin = 10;
            fallback.fontSizeMax = 17;
            fallback.raycastTarget = false;
            var prompt = keyCap.AddComponent<UIInputPromptIcon>();
            var promptSo = new SerializedObject(prompt);
            SetString(promptSo, "_mapName", InputMapNames.PlayerAction);
            SetString(promptSo, "_actionName", action);
            SetRef(promptSo, "_glyphData", glyphData);
            SetRef(promptSo, "_iconImage", glyphImage);
            SetRef(promptSo, "_fallbackLabel", fallback);
            if (usesGauge) AddChord(keyCap.transform, promptSo);
            promptSo.ApplyModifiedPropertiesWithoutUndo();

            var slotSo = new SerializedObject(slot);
            if (usesGauge)
            {
                var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/04.Images/UI/SkillSlot/SkillHudAtlas_v2.png");
                var padlock = System.Array.Find(sprites, item => item is Sprite && item.name == "Lock") as Sprite;
                var locked = AddImage(Centered("LockedIcon", diamond.transform, 22, 28, 23, -14), Color.white, padlock);
                locked.preserveAspect = true;
                locked.gameObject.SetActive(false);
                SetRef(slotSo, "_lockedIcon", locked);
                var ready = AddImage(Centered("AvailableEffect", go.transform, size + 9, size + 9), Color.white, frame);
                ready.transform.SetAsFirstSibling();
                AddOutline(ready.gameObject, Gold, 3);
                ready.gameObject.SetActive(false);
                SetRef(slotSo, "_availableEffect", ready);
            }
            SetEnum(slotSo, "_token", (int)token);
            SetRef(slotSo, "_icon", icon);
            SetBool(slotSo, "_useGaugeFeature", usesGauge);
            SetBool(slotSo, "_showGaugeUi", false);
            SetBool(slotSo, "_showCooldownUi", usesGauge || token == ComboInputToken.Dash);
            SetRef(slotSo, "_iconImage", iconImage);
            SetRef(slotSo, "_keyIcon", prompt);
            SetRef(slotSo, "_labelText", ribbonText);
            SetString(slotSo, "_defaultLabel", label);
            SetRef(slotSo, "_readyGlow", glow);
            SetRef(slotSo, "_comboGlow", glow);
            SetRef(slotSo, "_dimGroup", dimGroup);
            SetFloat(slotSo, "_dimAlpha", 0.74f);
            SetBool(slotSo, "_hideIconWhenUnavailable", true);
            SetRef(slotSo, "_cooldownRoot", cooldown);
            SetRef(slotSo, "_cooldownFill", cooldownImage);
            SetRef(slotSo, "_cooldownText", cooldownText);
            SetRef(slotSo, "_tweenTarget", Rt(diamond));
            slotSo.ApplyModifiedPropertiesWithoutUndo();
            slot.AlignCombatIcons(theme);
            return slot;
        }

        private static GameObject BuildQuickSlotPrefab()
        {
            var root = NewUI("UI_HUD_QuickSlot", null);
            ConfigureHudRoot(root, new Vector2(320f, 320f), new Vector2(40f, 42f), rightAligned: false);
            var hud = root.AddComponent<UI_HUD_QuickSlot>();
            var glyphData = AssetDatabase.LoadAssetAtPath<InputGlyphDataSO>(GlyphDataPath);

            var positions = new[]
            {
                new Vector2(0f, 58f), new Vector2(58f, 0f),
                new Vector2(0f, -58f), new Vector2(-58f, 0f),
            };
            var actions = new[]
            {
                PlayerAction.QuickSlot_Up,
                PlayerAction.QuickSlot_Right,
                PlayerAction.QuickSlot_Down,
                PlayerAction.QuickSlot_Left,
            };
            var slots = new UIHudQuickSlotEntry[4];

            for (int i = 0; i < slots.Length; i++)
                slots[i] = MakeQuickSlot(
                    root.transform, $"Slot_{i + 1}", i, actions[i], positions[i], glyphData);

            var so = new SerializedObject(hud);
            SetObjectArray(so, "_slots", slots);
            SetEnum(so, "_layer", (int)CanvasLayer.HUD);
            SetBool(so, "_canCloseWithEsc", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, QuickSlotPrefabPath);
            Object.DestroyImmediate(root);
            return asset;
        }

        private static UIHudQuickSlotEntry MakeQuickSlot(
            Transform parent,
            string name,
            int slotIndex,
            string actionName,
            Vector2 position,
            InputGlyphDataSO glyphData)
        {
            var go = NewUI(name, parent);
            SetAnchored(Rt(go), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(100f, 100f), position);
            var entry = go.AddComponent<UIHudQuickSlotEntry>();
            var state = go.AddComponent<CanvasGroup>();

            var diamond = NewUI("Diamond", go.transform);
            SetAnchored(Rt(diamond), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(82f, 82f), Vector2.zero);
            Rt(diamond).localRotation = Quaternion.Euler(0f, 0f, 45f);
            var background = AddImage(diamond, Color.white, LoadSprite(HudSlotSpritePath));
            var rarityOutline = AddOutline(diamond, Cyan, 2f);

            var content = NewUI("Content", diamond.transform);
            InsetStretch(Rt(content), 12f);
            Rt(content).localRotation = Quaternion.Euler(0f, 0f, -45f);

            var icon = AddImage(NewUI("Icon", content.transform), Color.white);
            SetAnchored(Rt(icon.gameObject), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(50f, 50f), Vector2.zero);
            icon.sprite = null;
            icon.enabled = false;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var cooldown = NewUI("Cooldown", content.transform);
            Stretch(cooldown);
            Rt(cooldown).localRotation = Quaternion.Euler(0f, 0f, 45f);
            var cooldownFill = AddImage(
                cooldown,
                new Color(.1764706f, .1764706f, .1764706f, .60784316f),
                UISprite);
            cooldownFill.type = Image.Type.Filled;
            cooldownFill.fillMethod = Image.FillMethod.Radial360;
            cooldownFill.fillOrigin = 2;
            cooldownFill.fillClockwise = false;
            cooldownFill.raycastTarget = false;
            var cooldownText = AddText(
                NewUI("CooldownText", cooldown.transform),
                string.Empty,
                15f,
                Color.white,
                TextAlignmentOptions.Center);
            Stretch(cooldownText.gameObject);
            Rt(cooldownText.gameObject).localRotation = Quaternion.Euler(0f, 0f, -45f);
            cooldownText.raycastTarget = false;
            cooldown.SetActive(false);

            var countBadge = NewUI("CountBadge", content.transform);
            SetAnchored(Rt(countBadge), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(30f, 20f), new Vector2(15f, -15f));
            AddImage(countBadge, new Color(.02f, .055f, .09f, .9f), UISprite, true).raycastTarget = false;
            var count = AddText(NewUI("Count", countBadge.transform), string.Empty, 17f, TextMain,
                TextAlignmentOptions.Center);
            Stretch(count.gameObject);
            count.fontStyle = FontStyles.Bold;
            count.raycastTarget = false;

            var keyCap = NewUI("KeyCap", go.transform);
            Vector2 keyPosition = slotIndex switch
            {
                0 => new Vector2(0f, 62f),
                1 => new Vector2(62f, 0f),
                2 => new Vector2(0f, -62f),
                _ => new Vector2(-62f, 0f),
            };
            SetAnchored(Rt(keyCap), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(28f, 28f), keyPosition);
            AddImage(keyCap, new Color(.04f, .10f, .18f, 1f), UISprite, true);
            AddOutline(keyCap, Cyan, 2f);

            var glyphImageGo = NewUI("Glyph", keyCap.transform);
            InsetStretch(Rt(glyphImageGo), 4f);
            var glyphImage = AddImage(glyphImageGo, Color.white);
            glyphImage.preserveAspect = true;
            glyphImage.raycastTarget = false;

            var keyText = AddText(NewUI("Fallback", keyCap.transform), actionName, 12f, Color.white,
                TextAlignmentOptions.Center);
            Stretch(keyText.gameObject);
            keyText.enableAutoSizing = true;
            keyText.fontSizeMin = 7f;
            keyText.fontSizeMax = 13f;
            keyText.raycastTarget = false;

            var prompt = keyCap.AddComponent<UIInputPromptIcon>();
            var promptSo = new SerializedObject(prompt);
            SetString(promptSo, "_mapName", InputMapNames.PlayerAction);
            SetString(promptSo, "_actionName", actionName);
            SetRef(promptSo, "_glyphData", glyphData);
            SetRef(promptSo, "_iconImage", glyphImage);
            SetRef(promptSo, "_fallbackLabel", keyText);
            promptSo.ApplyModifiedPropertiesWithoutUndo();

            var empty = AddText(NewUI("Empty", content.transform), "+", 30f, TextSub,
                TextAlignmentOptions.Center);
            Stretch(empty.gameObject);
            empty.gameObject.SetActive(false);

            var button = go.AddComponent<Button>();
            button.targetGraphic = background;
            var so = new SerializedObject(entry);
            SetEnum(so, "_slotIndex", slotIndex);
            SetRef(so, "_slotBackground", background);
            SetRef(so, "_rarityOutline", rarityOutline);
            SetRef(so, "_iconImage", icon);
            SetRef(so, "_countRoot", countBadge);
            SetRef(so, "_countText", count);
            SetRef(so, "_emptyMark", empty.gameObject);
            SetRef(so, "_stateGroup", state);
            SetRef(so, "_useButton", button);
            SetRef(so, "_cooldownRoot", cooldown);
            SetRef(so, "_cooldownFill", cooldownFill);
            SetRef(so, "_cooldownText", cooldownText);
            SetRef(so, "_tweenTarget", Rt(diamond));
            so.ApplyModifiedPropertiesWithoutUndo();
            return entry;
        }

        private static void RegisterDatabase(GameObject skill, GameObject quickSlot)
        {
            var db = AssetDatabase.LoadAssetAtPath<UIPrefabDatabase>(DatabasePath);
            if (db == null)
            {
                Debug.LogWarning("[HudCombatBuilder] UIPrefabDatabase를 찾지 못해 등록을 건너뜁니다.");
                return;
            }

            db.RemovePrefab(UIKeyType.HudSkill.ToKey());
            db.AddPrefab(UIKeyType.HudSkill.ToKey(), skill, CanvasLayer.HUD, "우하단 전투/스킬 입력 HUD");
            db.RemovePrefab(QuickSlotKey);
            db.AddPrefab(QuickSlotKey, quickSlot, CanvasLayer.HUD, "좌하단 소비 아이템 퀵슬롯 HUD");
            EditorUtility.SetDirty(db);
        }

        private static void ConfigureHudRoot(GameObject root, Vector2 size, Vector2 position, bool rightAligned)
        {
            var rt = Rt(root);
            rt.anchorMin = rt.anchorMax = rightAligned ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            rt.pivot = rightAligned ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            var canvas = root.AddComponent<Canvas>();
            canvas.overrideSorting = false;
            root.AddComponent<CanvasGroup>();
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null)
                go.transform.SetParent(parent, false);
            return go;
        }

        private static RectTransform Rt(GameObject go) => go.GetComponent<RectTransform>();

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

        private static void SetAnchored(
            RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        private static Image AddImage(GameObject go, Color color, Sprite sprite = null, bool sliced = false)
        {
            var image = go.AddComponent<Image>();
            image.color = color;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            }
            return image;
        }

        private static Outline AddOutline(GameObject go, Color color, float distance)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
            return outline;
        }

        private static TextMeshProUGUI AddText(
            GameObject go, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            if (TMP_Settings.defaultFontAsset != null)
                label.font = TMP_Settings.defaultFontAsset;
            return label;
        }

        private static void SetRef(SerializedObject so, string propertyName, Object value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
            else
                Debug.LogWarning($"[HudCombatBuilder] 직렬화 필드 없음: {propertyName}");
        }

        private static void SetBool(SerializedObject so, string propertyName, bool value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.boolValue = value;
        }

        private static void SetEnum(SerializedObject so, string propertyName, int value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.intValue = value;
        }

        private static void SetInt(SerializedObject so, string propertyName, int value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.intValue = value;
        }

        private static void SetString(SerializedObject so, string propertyName, string value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.stringValue = value;
        }

        private static void SetFloat(SerializedObject so, string propertyName, float value)
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property != null)
                property.floatValue = value;
        }

        private static void SetObjectArray<T>(SerializedObject so, string propertyName, T[] values)
            where T : Object
        {
            SerializedProperty property = so.FindProperty(propertyName);
            if (property == null)
                return;

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }


    }
}
