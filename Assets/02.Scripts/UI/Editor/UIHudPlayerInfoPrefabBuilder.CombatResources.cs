using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI.HUD.EditorTools
{
    public static partial class UIHudPlayerInfoPrefabBuilder
    {
        private const string LayerLabSkin =
            "Assets/ExternalAssets/UI/Layer Lab/GUI Pro-FantasyRPG/ResourcesData/Sprites/Component/";
        private const string StaminaWaterMaterialPath = "Assets/10.Datas/UI/StaminaWater.mat";

        /// <summary>스태미나 곡선의 물결 재질과 비상호작용 표시 그룹을 저작한다.</summary>
        private static void ApplyStamina(GameObject root)
        {
            var panel = root.transform.Find("StaminaPanel") as RectTransform;
            if (panel == null)
                throw new System.InvalidOperationException("StaminaPanel이 없습니다.");
            panel.anchoredPosition = new Vector2(80f, 400f);
            panel.sizeDelta = Vector2.one * 128f;
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true)) text.gameObject.SetActive(false);
            var water = AssetDatabase.LoadAssetAtPath<Material>(StaminaWaterMaterialPath);
            if (water == null) throw new System.InvalidOperationException("스태미나 곡선 재질이 없습니다.");
            var group = panel.GetComponent<CanvasGroup>() ?? panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            var data = new SerializedObject(root.GetComponent<UI_HUD_PlayerInfo>());
            var fill = data.FindProperty("_staminaFill").objectReferenceValue as Image;
            if (fill == null) throw new System.InvalidOperationException("_staminaFill 참조가 없습니다.");
            SetRef(data, "_staminaGroup", group);
            SetRef(data, "_staminaText", null);
            data.FindProperty("_staminaNormalColor").colorValue = Color.white;
            data.FindProperty("_staminaLowColor").colorValue = new Color(1f, .55f, .38f, 1f);
            data.ApplyModifiedPropertiesWithoutUndo();
            foreach (var image in panel.GetComponentsInChildren<Image>(true))
                image.gameObject.SetActive(image == fill);
            // 프레임과 잔량을 한 쿼드에서 그려 끝부분이 잘리지 않게 한다.
            fill.sprite = LoadSprite(LayerLabSkin + "Frame/BorderFrame_Circle.png");
            fill.type = Image.Type.Simple;
            fill.material = water;
            fill.color = Color.white;
            fill.preserveAspect = false;
            fill.useSpriteMesh = false;
            fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(.5f, .5f);
            fill.rectTransform.sizeDelta = Vector2.one * 128f;
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.rectTransform.localRotation = Quaternion.identity;
            fill.raycastTarget = false;
            panel.gameObject.SetActive(false);
        }

        /// <summary>먹선 위에 비취색 체력과 피해 잔상, 수치를 표시한다.</summary>
        private static void ApplyHealthFrame(GameObject root)
        {
            var panel = root.transform.Find("HpPanel");
            if (panel == null) return;
            var hud = root.GetComponent<UI_HUD_PlayerInfo>();
            var data = new SerializedObject(hud);
            var fill = data.FindProperty("_boardHpFill").objectReferenceValue as Image;
            var trail = data.FindProperty("_boardHpWhiteFill").objectReferenceValue as Image;
            var text = data.FindProperty("_hpText").objectReferenceValue as TMP_Text;
            var background = panel.Find("BG")?.GetComponent<Image>();
            if (fill == null || trail == null || background == null) return;

            const string ink = "Assets/04.Images/UI/HudItemInk.png";
            background.sprite = LoadSprite(ink);
            background.type = Image.Type.Sliced;
            background.material = null;
            background.color = Color.white;
            background.pixelsPerUnitMultiplier = 7f;
            EnsureComponent<UIHealthInkEdge>(background.gameObject);
            Place(background.rectTransform, new Vector2(520f, 36f), Vector2.zero);
            background.transform.SetAsFirstSibling();

            var area = MakeImage("HpFillArea", panel, ink,
                new Vector2(480f, 22f), Vector2.zero);
            area.type = Image.Type.Sliced;
            area.pixelsPerUnitMultiplier = 10f;
            EnsureComponent<UIHealthInkEdge>(area.gameObject);
            area.preserveAspect = false;
            area.color = Color.white;
            area.transform.SetSiblingIndex(1);
            var mask = EnsureComponent<Mask>(area.gameObject);
            mask.showMaskGraphic = false;
            // Filled는 채움 비율, 부모의 9슬라이스 Mask는 고정된 양 끝 윤곽만 담당한다.
            trail.transform.SetParent(area.transform, false);
            fill.transform.SetParent(area.transform, false);
            trail.transform.SetAsFirstSibling();
            fill.transform.SetAsLastSibling();
            Place(trail.rectTransform, new Vector2(480f, 22f), Vector2.zero);
            Place(fill.rectTransform, new Vector2(480f, 22f), Vector2.zero);
            fill.sprite = trail.sprite = LoadSprite(LayerLabSkin + "Slider/Slider_Level_Slider_Fill_Bg.png");
            trail.material = null;
            fill.material = AssetDatabase.LoadAssetAtPath<Material>("Assets/10.Datas/UI/HealthWater.mat")
                ?? throw new System.InvalidOperationException("체력 물결 재질이 없습니다.");
            fill.type = trail.type = Image.Type.Filled;
            fill.fillMethod = trail.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = trail.fillOrigin = 0;
            fill.color = Color.white;
            trail.color = new Color(.94f, .51f, .42f, .82f);
            // 기존 프리팹을 다시 저작할 때 금속 테두리가 먹선을 덮지 않게 한다.
            foreach (var child in new[] { "HpInnerBorder", "HpBorder" })
            {
                var edge = panel.Find(child)?.GetComponent<Image>();
                if (edge != null) edge.enabled = false;
            }
            ApplyUltimateInk(root.transform.Find("EnergyRail"), ink);
            if (text != null)
            {
                Place(text.rectTransform, new Vector2(480f, 24f), Vector2.zero);
                text.enableAutoSizing = false;
                text.fontSize = 19f;
                text.color = new Color(.9f, .95f, .94f, 1f);
                text.alignment = TextAlignmentOptions.Center;
                text.transform.SetAsLastSibling();
            }
            ApplyCharacterIdentity(root, data, text);
        }

        private static void ApplyUltimateInk(Transform rail, string ink)
        {
            if (rail == null) return;
            var brush = LoadSprite(ink);
            // 프레임 양 끝의 장식은 고정하고 내부 잔량만 수평으로 채운다.
            SetRailPart("Frame", -88f, 18f);
            if (rail.Find("Frame")?.GetComponent<Image>() is Image frame)
            {
                frame.sprite = LoadSprite("Assets/04.Images/UI/UltimateRail/Rail_CloudInk.png");
                frame.type = Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 8.4f;
                frame.color = Color.white;
                if (frame.TryGetComponent<UIHealthInkEdge>(out var edge)) edge.enabled = false;
            }
            if (rail.Find("FillArea/EmptyStroke")?.GetComponent<Image>() is Image stroke)
                stroke.enabled = false;
            if (rail.Find("CooldownText")?.GetComponent<TMP_Text>() is TMP_Text timer)
            {
                timer.rectTransform.anchoredPosition = new Vector2(-230f, 0f);
                timer.alignment = TextAlignmentOptions.Right;
            }
            SetRailPart("KeyPrompt", 124f, 38f, 16f, new Vector2(320f, 20f));
            // 두 장치 모두 기본 조합은 두 버튼이다. 구분자 자리만큼 밀린 아이콘 중심을 보정한다.
            if (rail.Find("KeyPrompt/KeyCap/ComboGlyphs") is RectTransform combo)
            {
                combo.localScale = new Vector3(1.16f, 1.16f, 1f);
                combo.anchoredPosition = new Vector2(-3f * combo.localScale.x, 0f);
            }
            SetRailPart("ReadyGlow", -174f, 5f);
            SetRailPart("FillArea", -174f, 8f);
            SetRailPart("FillArea/Energy", 0f, 8f);
            SetRailPart("FillArea/Head", 12f, 14f);
            var railData = new SerializedObject(rail.GetComponent<UIUltimateEnergyRail>());
            var markers = railData.FindProperty("_markers");
            for (int i = 1; i <= 2; i++)
            {
                string path = $"FillArea/Marker_{i}";
                var seal = rail.Find(path).GetComponent<Image>();
                seal.gameObject.SetActive(true);
                seal.sprite = LoadSprite("Assets/04.Images/UI/UltimateRail/Rail_CloudSeal.png");
                seal.color = railData.FindProperty("_emptySealTint").colorValue;
                SetRailPart(path, 20f, 20f, position: new Vector2((i - 1.5f) * 316f / 3f, 0f));
                var glint = seal.transform.Find("Lit").GetComponent<Image>();
                glint.sprite = rail.Find("Glint_L").GetComponent<Image>().sprite;
                glint.transform.localScale = Vector3.one;
                SetRailPart(path + "/Sparks", 36f, 36f, position: new Vector2(0f, 3f));
                var marker = markers.GetArrayElementAtIndex(i - 1);
                marker.FindPropertyRelative("seal").objectReferenceValue = seal;
                marker.FindPropertyRelative("sparks").objectReferenceValue = seal.transform.Find("Sparks").GetComponent<Image>();
            }
            railData.ApplyModifiedPropertiesWithoutUndo();
            SetRailPart("Glint_L", 26f, 26f, position: new Vector2(-171f, 4f));
            SetRailPart("Glint_R", 26f, 26f, position: new Vector2(171f, 4f));
            SetRailPart("Sparks", -94f, 48f, position: new Vector2(0f, -16f));

            void SetRailPart(string path, float width, float height, float ppu = 0f, Vector2 position = default)
            {
                if (rail.Find(path) is not RectTransform part) return;
                part.sizeDelta = new Vector2(width, height);
                part.anchoredPosition = position;
                if (ppu <= 0f) return;
                var image = part.GetComponent<Image>();
                image.sprite = brush;
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
                image.pixelsPerUnitMultiplier = ppu;
                EnsureComponent<UIHealthInkEdge>(part.gameObject);
            }
        }

        /// <summary>체력 바 옆에 레벨과 속성 표시를 만들고 속성별 아이콘 목록을 연결한다.</summary>
        private static void ApplyCharacterIdentity(GameObject root, SerializedObject data, TMP_Text fontSource)
        {
            var panel = EnsureRect("LevelPanel", root.transform, new Vector2(84f, 64f), new Vector2(330f, 14f));
            var level = MakeText("LevelText", panel, fontSource, new Vector2(84f, 28f), new Vector2(0f, -14f));
            level.fontSize = 20f;
            level.enableAutoSizing = false;
            level.textWrappingMode = TextWrappingModes.NoWrap;
            level.text = "LV 1";
            var element = MakeText("ElementText", panel, fontSource, new Vector2(84f, 24f), new Vector2(-44f, -14f));
            element.fontSize = 18f;
            element.enableAutoSizing = false;
            element.textWrappingMode = TextWrappingModes.NoWrap;
            element.text = "무속성";
            SetRef(data, "_levelText", level);
            SetRef(data, "_elementText", element);
            var frame = MakeImage("ElementFrame", panel, "Assets/04.Images/UI/HudInkCircle.png",
                new Vector2(42f, 42f), new Vector2(-44f, -14f));
            const string iconFolder = LayerLabSkin + "Icon_PictoIcons/Original/function_icon_";
            var icon = MakeImage("ElementIcon", panel, iconFolder + "diamond.png",
                new Vector2(25f, 25f), new Vector2(-44f, -14f));
            SetRef(data, "_elementFrame", frame);
            SetRef(data, "_elementIcon", icon);
            string[] iconNames = { "diamond", "fire", "water", "leaf", "sun", "moon" };
            var entries = data.FindProperty("_elementIcons");
            entries.arraySize = iconNames.Length;
            for (int i = 0; i < iconNames.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("element").intValue = i;
                entry.FindPropertyRelative("sprite").objectReferenceValue = LoadSprite(iconFolder + iconNames[i] + ".png");
            }
            level.gameObject.SetActive(false);
            icon.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
            element.gameObject.SetActive(false);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path)
            ?? throw new System.InvalidOperationException("스프라이트 누락: " + path);

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            if (component == null) component = go.AddComponent<T>();
            return component;
        }

        private static RectTransform EnsureRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect == null)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                rect = (RectTransform)go.transform;
            }
            Place(rect, size, position);
            rect.gameObject.SetActive(true);
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static Image MakeImage(string name, Transform parent, string path, Vector2 size, Vector2 position)
        {
            var image = EnsureComponent<Image>(EnsureRect(name, parent, size, position).gameObject);
            image.sprite = LoadSprite(path);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text MakeText(string name, Transform parent, TMP_Text source, Vector2 size, Vector2 position)
        {
            var text = EnsureComponent<TextMeshProUGUI>(EnsureRect(name, parent, size, position).gameObject);
            text.font = source.font;
            text.fontSize = 16f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.text = string.Empty;
            text.raycastTarget = false;
            text.outlineWidth = .15f;
            text.outlineColor = Color.black;
            return text;
        }
    }
}
