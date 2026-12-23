using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Actor;

namespace UPlayGround.UI
{
    // 조우 카메라와 동일한 비배율 시계로 이름표와 화면 효과를 평가한다.
    public sealed class UIBossIntro : MonoBehaviour, IMonsterIntroView
    {
        public Texture2D panel;
        public TMP_FontAsset font;
        public Shader shader;
        private Material _material;
        private RawImage _effect;
        private RawImage _cover;
        private CanvasGroup _name;
        private MonsterIntro _intro;

        public void Bind(Camera camera, MonsterIntro intro, Transform actor, string title)
        {
            _intro = intro;
            // 굴절 효과만 월드 카메라의 불투명 텍스처를 사용한다.
            Canvas canvas = CreateCanvas("화면 효과");
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .05f;
            canvas.sortingOrder = 32000;
            _material = new Material(shader) { hideFlags = HideFlags.DontSave };
            _effect = Add<RawImage>("파동", canvas.transform, Vector2.zero, Vector2.one);
            _effect.material = _material;
            _effect.raycastTarget = false;
            _effect.enabled = false;
            // 원점에서 멀리 떨어진 보스도 글자가 카메라 좌표의 반올림 오차를 받지 않게 한다.
            Canvas overlay = CreateCanvas("자막");
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 32001;
            overlay.pixelPerfect = true;
            var plate = Add<RawImage>("먹선", overlay.transform, new Vector2(.23f,.155f),new Vector2(.77f,.155f));
            plate.texture = panel;
            plate.raycastTarget = false;
            plate.rectTransform.sizeDelta = new Vector2(0, camera.pixelWidth * .54f * panel.height / panel.width);
            _name = plate.gameObject.AddComponent<CanvasGroup>();
            _name.blocksRaycasts = false;
            _name.alpha = 0;
            var label = Add<TextMeshProUGUI>("이름", plate.transform, new Vector2(.18f,.404f),new Vector2(.82f,.606f));
            label.font = font;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(255,238,193,255);
            label.characterSpacing = 6;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12;
            label.fontSizeMax = 96;
            label.raycastTarget = false;
            label.text = title;
            _cover = Add<RawImage>("암전", overlay.transform, Vector2.zero, Vector2.one);
            _cover.color = Color.clear;
            _cover.raycastTarget = false;
        }

        private Canvas CreateCanvas(string label)
        {
            var node = new GameObject(label, typeof(RectTransform));
            node.layer = gameObject.layer;
            node.transform.SetParent(transform, false);
            return node.AddComponent<Canvas>();
        }

        private static T Add<T>(string label, Transform parent, Vector2 min, Vector2 max) where T : Graphic
        {
            var node = new GameObject(label, typeof(RectTransform));
            node.layer = parent.gameObject.layer;
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return node.AddComponent<T>();
        }

        public void Draw(float time, float remaining, Vector2 start, Vector2 end)
        {
            float fade = _intro.returnSeconds;
            float black = fade > 0 ? 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(remaining) / fade) : 0;
            if (_intro.LeapSeconds > 0 && _intro.leap.openSeconds > 0)
                black = Mathf.Max(black, 1 - Mathf.SmoothStep(0, 1, (_intro.EndTime - remaining) / _intro.leap.openSeconds));
            _cover.color = new Color(0,0,0,black);
            float appear = Mathf.SmoothStep(0, 1, (_intro.titleSeconds - remaining) / fade);
            _name.alpha = remaining > 0 ? appear : 0;
            bool impact = _intro.IsImpact(time);
            var w = impact ? _intro.impactWindow : _intro.cueWindow;
            var cue = impact ? MonsterIntro.Cue.Landing : _intro.cue;
            bool visible = remaining > 0 && !(impact && _intro.hideImpactCue) && cue != MonsterIntro.Cue.None && time > w.x && time < w.y;
            _effect.enabled = visible;
            if (!visible) return;
            _material.SetVector("_Points", new Vector4(start.x,start.y,end.x,end.y));
            _material.SetVector("_Cue", new Vector4((int)cue, Mathf.InverseLerp(w.x,w.y,time),_intro.cueSize,0));
        }

        public void Release()
        {
            if (_material == null) return;
            if (Application.isPlaying) Destroy(_material);
            else DestroyImmediate(_material);
            _material = null;
        }
    }
}
