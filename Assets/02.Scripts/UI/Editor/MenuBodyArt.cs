using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.InputDefine;
using UPlayGround.UI.InputPrompt;

namespace UPlayGround.UI
{
    /// <summary>가방과 같은 원화를 프리팹에 직접 연결한다.</summary>
    public static class MenuBodyArt
    {
        private const string Root = "Assets/04.Images/UI/";
        internal const float HeaderHeightRatio = .09f;
        internal const float BodyHeightRatio = .86f;

        public static void Paper(Image image) => Set(image, AssetDatabase.LoadAssetAtPath<Sprite>(Root + "InventoryPaper.png"));
        public static void Night(Image image) => Set(image, AssetDatabase.LoadAssetAtPath<Sprite>(Root + "InventoryNight.png"));

        /// <summary>가방과 같은 남색 바탕 위에 반투명 수묵을 얹는다.</summary>
        public static void Detail(Image panel)
        {
            panel.sprite = null;
            panel.type = Image.Type.Simple;
            panel.color = new Color32(32, 35, 49, 255);
            // 펫 화면처럼 기존 패널을 다시 꾸미는 경우에도 수묵 레이어는 하나만 유지한다.
            var rect = panel.transform.Find("InkWash") as RectTransform;
            if (rect == null)
            {
                var layer = new GameObject("InkWash", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                rect = (RectTransform)layer.transform;
                rect.SetParent(panel.transform, false);
            }
            rect.GetComponent<LayoutElement>().ignoreLayout = true;
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var wash = rect.GetComponent<Image>();
            Night(wash);
            wash.color = new Color32(159, 192, 255, 186);
            wash.raycastTarget = false;
        }

        public static void Card(Image image) => Set(image, Frame("IvoryTile"));
        public static void Brush(Image image, bool red) => Set(image, Frame(red ? "RedStroke" : "InkStroke"));

        public static void Divider(Transform parent, string name)
        {
            var line = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            line.transform.SetParent(parent, false);
            var size = line.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 3;
            var image = line.GetComponent<Image>();
            image.color = new Color32(241, 216, 172, 116);
            image.raycastTarget = false;
        }

        /// <summary>가방과 같은 바인딩과 글리프를 사용한다. 탭 폭과 선택 순서에는 관여하지 않는다.</summary>
        public static void SubTabKeys(Transform strip, float inset)
        {
            var font = strip.GetComponentInChildren<TMP_Text>(true).font;
            for (int i = 0; i < 2; i++)
            {
                bool previous = i == 0;
                var key = Child(strip, "TabPrompt" + i);
                var layout = key.GetComponent<LayoutElement>() ?? key.gameObject.AddComponent<LayoutElement>();
                layout.ignoreLayout = true;
                key.anchorMin = key.anchorMax = new Vector2(previous ? 0 : 1, .5f);
                key.anchoredPosition = new Vector2(previous ? inset : -inset, 0);
                key.sizeDelta = new Vector2(98, 78);

                var icon = key.GetComponent<Image>() ?? key.gameObject.AddComponent<Image>();
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;
                var fallback = Child(key, "Key");
                fallback.anchorMin = Vector2.zero;
                fallback.anchorMax = Vector2.one;
                fallback.offsetMin = fallback.offsetMax = Vector2.zero;
                var label = fallback.GetComponent<TextMeshProUGUI>() ?? fallback.gameObject.AddComponent<TextMeshProUGUI>();
                label.font = font;
                label.fontSize = 34;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                label.text = string.Empty;
                icon.color = label.color = new Color32(32, 35, 49, 255);
                var prompt = key.GetComponent<UIInputPromptIcon>() ?? key.gameObject.AddComponent<UIInputPromptIcon>();
                using var so = new SerializedObject(prompt);
                BindPrompt(so, icon, label, previous ? UIAction.SubTabPrevious : UIAction.SubTabNext, false);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        internal static void BindPrompt(SerializedObject so, Image icon, TMP_Text label, string action, bool player)
        {
            var glyphs = AssetDatabase.LoadAssetAtPath<InputGlyphDataSO>("Assets/10.Datas/UI/Input/InputGlyphData.asset");
            if (!glyphs) throw new InvalidOperationException("메뉴 입력 아이콘 데이터가 없습니다.");
            so.FindProperty("_mapName").stringValue = player ? InputMapNames.PlayerAction : InputMapNames.UI;
            so.FindProperty("_actionName").stringValue = action;
            so.FindProperty("_deviceFilter").enumValueIndex = (int)DevicePromptFilter.Any;
            so.FindProperty("_glyphData").objectReferenceValue = glyphs;
            so.FindProperty("_iconImage").objectReferenceValue = icon;
            so.FindProperty("_fallbackLabel").objectReferenceValue = label;
        }

        private static RectTransform Child(Transform parent, string name)
        {
            if (parent.Find(name) is RectTransform child) return child;
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Sprite Frame(string name) => AssetDatabase.LoadAllAssetsAtPath(Root + "BagInkFrames.png")
            .OfType<Sprite>().Single(sprite => sprite.name == name);

        private static void Set(Image image, Sprite sprite)
        {
            if (!sprite) throw new InvalidOperationException($"메뉴 그림 누락 {image.name}");
            image.sprite = sprite;
            image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            image.color = Color.white;
        }
    }
}
