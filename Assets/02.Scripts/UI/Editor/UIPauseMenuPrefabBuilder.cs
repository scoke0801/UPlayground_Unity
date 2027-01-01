using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI.PauseMenu.EditorTools
{
    /// <summary>게임 화면의 원화와 여섯 행동을 기존 루트에 연결한다.</summary>
    public static class UIPauseMenuPrefabBuilder
    {
        private const string Path = "Assets/03.Prefabs/UI/Scene/UI_Scene_PauseMenu.prefab";
        private const string Art = "Assets/04.Images/UI/";

        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var root = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                using var so = new SerializedObject(root.GetComponent<UI_Scene_PauseMenu>());
                void Bind(string key, Object value) => so.FindProperty(key).objectReferenceValue = value;
                for (int i = root.transform.childCount - 1; i >= 0; --i)
                    Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                var vista = Node(root.transform, "Dim", 0, 0, .66f, 1);
                Bind("_dim", vista.gameObject.AddComponent<CanvasGroup>());
                var art = Node(vista, "Vista", 0, 0, 1, 1);
                var painting = art.gameObject.AddComponent<RawImage>();
                BindVista(so, painting);
                // 저장 시 부모 크기가 0이어도 비율을 다시 계산하지 않도록 비활성 상태에서 설정한다.
                art.gameObject.SetActive(false);
                var fit = art.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = 1.5f;
                art.gameObject.SetActive(true);
                vista.gameObject.AddComponent<RectMask2D>();
                var panel = Node(root.transform, "Panel", .66f, 0, 1, 1);
                Bind("_panel", panel);
                panel.gameObject.AddComponent<Image>().color = new Color32(32, 35, 49, 255);
                var night = Node(panel, "Night", 0, 0, 1, 1).gameObject.AddComponent<Image>();
                MenuBodyArt.Night(night);
                night.color = new Color32(159, 192, 255, 186);
                night.raycastTarget = false;
                var title = Label(panel, "Title", "일시정지", .08f, .845f, .92f, .96f, 62);
                title.fontStyle = FontStyles.Bold;
                Bind("pauseStatusText", Label(panel, "Status", "모험을 계속합니다.", .08f, .03f, .92f, .14f, 34));
                var line = Node(panel, "Rule", .09f, .16f, .91f, .162f);
                line.gameObject.AddComponent<Image>().color = new Color32(255, 214, 151, 195);
                var list = Node(panel, "Actions", .07f, .19f, .93f, .83f);
                var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childControlHeight = layout.childControlWidth = true;
                layout.childForceExpandHeight = layout.childForceExpandWidth = true;
                layout.spacing = 12;
                string[] ids = { "resumeButton", "saveButton", "_settings", "_training", "gotoTitleButton", "exitButton" };
                string[] titles = { "재개", "저장", "설정", "수련장", "타이틀로 이동", "게임 종료" };
                var icons = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "GameActions.png");
                for (int i = 0; i < ids.Length; i++)
                {
                    var row = Node(list, ids[i], 0, 0, 1, 1);
                    var image = row.gameObject.AddComponent<Image>();
                    MenuBodyArt.Brush(image, true);
                    image.color = i == 0 ? Color.white : Color.clear;
                    var button = row.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.targetGraphic = image;
                    row.gameObject.AddComponent<UISelectOnPointerEnter>();
                    Bind(ids[i], button);
                    var icon = Node(row, "Icon", .1f, .19f, .26f, .81f).gameObject.AddComponent<RawImage>();
                    icon.texture = icons;
                    icon.uvRect = new Rect(i % 3 / 3f, i < 3 ? .5f : 0, 1f / 3, .5f);
                    icon.raycastTarget = false;
                    var ratio = icon.gameObject.AddComponent<AspectRatioFitter>();
                    ratio.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
                    ratio.aspectRatio = 1;
                    Label(row, "Label", titles[i], .30f, .08f, .91f, .92f, 44).alignment = TextAlignmentOptions.Left;
                }
                so.FindProperty("_layer").intValue = (int)Manager.CanvasLayer.Scene;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, Path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void BindVista(SerializedObject so, RawImage painting)
        {
            Texture2D Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                ?? throw new System.IO.FileNotFoundException("일시정지 원화 누락", path);

            painting.texture = Load(Art + "PauseCrossroads.png");
            var parent = painting.transform.parent;
            var layer = Node(parent, "Foreground", .265f, .145f, .265f, .725f);
            layer.SetAsLastSibling();
            var fit = layer.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = 496f / 1024;
            so.FindProperty("_foreground").objectReferenceValue = layer.gameObject;

            var shadow = Node(layer, "Shadow", -.25f, -.026f, 1.1f, .075f).gameObject.AddComponent<RawImage>();
            shadow.texture = Load(AssetDatabase.GUIDToAssetPath("a14382567192c4fc98d48eaef7301e12"));
            shadow.color = new Color32(36, 27, 46, 130);
            shadow.raycastTarget = false;
            var hero = Node(layer, "Hero", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            hero.raycastTarget = false;
            so.FindProperty("_hero").objectReferenceValue = hero;

            var entries = so.FindProperty("_heroArt");
            entries.ClearArray();
            void Sheet(string file, params CharacterActorType[] characters)
            {
                var sheet = Load(Art + file);
                // 세 번째 시트의 머리카락까지 포함하도록 투명한 열에서 자른다.
                int[] starts = { 0, 496, 1024 };
                for (int i = 0; i < characters.Length; i++)
                {
                    if (characters[i] == CharacterActorType.None) continue;
                    int index = entries.arraySize;
                    entries.arraySize = index + 1;
                    var entry = entries.GetArrayElementAtIndex(index);
                    entry.FindPropertyRelative("character").intValue = (int)characters[i];
                    entry.FindPropertyRelative("sheet").objectReferenceValue = sheet;
                    var uv = new Rect(starts[i] / 1536f, 0, 496f / 1536, 1);
                    entry.FindPropertyRelative("uv").rectValue = uv;
                    if (index != 0) continue;
                    hero.texture = sheet;
                    hero.uvRect = uv;
                }
            }
            Sheet("PauseHeroes1.png", CharacterActorType.Raon, CharacterActorType.Hwarin, CharacterActorType.Reine);
            Sheet("PauseHeroes2.png", CharacterActorType.Lian, CharacterActorType.SeolA, CharacterActorType.Sera);
            Sheet("PauseHeroes3.png", CharacterActorType.YeonHoa, CharacterActorType.Yura, CharacterActorType.MyoRyeong);
            Sheet("PauseHeroes4.png", CharacterActorType.Myomyo, CharacterActorType.Lili, CharacterActorType.Arin);
            Sheet("PauseHeroes5.png", CharacterActorType.Mukhwa, CharacterActorType.Cheongun, CharacterActorType.Geumhwi);
            Sheet("PauseHeroes6.png", CharacterActorType.Woryeong, CharacterActorType.Danhong, CharacterActorType.Bom);
            Sheet("PauseHeroes7.png", CharacterActorType.Eunseol, CharacterActorType.Seolhwa, CharacterActorType.Yawol);
            // 여화는 화린의 모델과 파티 전신 원화를 공유한다.
            Sheet("PauseHeroes1.png", CharacterActorType.None, CharacterActorType.Yeohwa);
        }

        private static RectTransform Node(Transform parent, string name, float x, float y, float right, float top)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text,
            float x, float y, float right, float top, float size)
        {
            var label = Node(parent, name, x, y, right, top).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                AssetDatabase.GUIDToAssetPath("e88fd27ae7a659a499a5588366bd6a47"));
            label.text = text;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = 30;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }
    }
}
