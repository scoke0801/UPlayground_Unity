using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    /// <summary>파티 게이지의 고정 좌표 위에 잔상, 현재량, 반사광을 한 메시로 그린다.</summary>
    internal sealed class UIHudGauge : MaskableGraphic
    {
        private bool _energy;
        private float _amount, _trail, _shine;
        private Color _tint;
        private RawImage _grain;

        internal static UIHudGauge Create(Transform parent, bool energy)
        {
            var gauge = new GameObject(energy ? "Energy" : "Health", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(UIHudGauge)).GetComponent<UIHudGauge>();
            gauge._energy = energy;
            gauge.transform.SetParent(parent, false);
            gauge.raycastTarget = false;
            var theme = UIVisualThemeProvider.Current;
            Texture texture = theme ? (energy ? theme.AmberGrain : theme.JadeGrain) : null;
            if (texture)
            {
                var grain = new GameObject("Grain", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                grain.transform.SetParent(gauge.transform, false);
                grain.texture = texture;
                grain.raycastTarget = false;
                grain.rectTransform.anchorMin = grain.rectTransform.pivot = new Vector2(0, .5f);
                gauge._grain = grain;
            }
            return gauge;
        }

        internal void Show(float amount, float trail, Color tint, float shine)
        {
            if (_amount == amount && _trail == trail && _tint == tint && _shine == shine) return;
            _amount = amount;
            _trail = trail;
            _tint = tint;
            _shine = shine;
            if (_grain)
            {
                // 원화 가운데의 결. 양쪽 금속 장식은 사용하지 않는다.
                _grain.enabled = amount > .04f && (_energy || tint.g > tint.r);
                if (_grain.enabled)
                {
                    float fraction = Mathf.Min(amount - .025f, .91f);
                    _grain.rectTransform.anchorMax = new Vector2(.015f + fraction, .5f);
                    _grain.rectTransform.anchoredPosition = Vector2.right * 5;
                    _grain.rectTransform.sizeDelta = new Vector2(0, _energy ? 8 : 13);
                    _grain.uvRect = new Rect(.068f, .446f, fraction * .88f, .108f);
                    _grain.color = new Color(1, 1, 1, _energy ? .42f : .28f);
                }
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float h = box.height, w = box.width;
            if (w <= h || h <= 0) return;
            // 아래쪽 먹과 윗면 반사광 사이에 가는 종이색 단면을 남긴다.
            Strip(mesh, box, 0, w, 0, h, new Color32(86, 76, 56, 245), new Color32(209, 189, 142, 240));
            float rim = _energy ? 1.05f : 1.5f;
            box.xMin += rim;
            box.xMax -= rim * 2;
            box.yMin += rim;
            box.yMax -= rim;
            h = box.height;
            w = box.width;
            Strip(mesh, box, 0, w, 0, h, new Color32(41, 41, 38, 255), new Color32(12, 16, 20, 255));
            float end = w * _amount;
            if (_trail > _amount)
                Strip(mesh, box, end, w * _trail, 0, h, _energy ? new Color32(116, 84, 56, 255) : new Color32(157, 65, 44, 255),
                    _energy ? new Color32(226, 179, 99, 255) : new Color32(255, 202, 134, 255));
            if (end <= 0) return;
            Color top = _energy ? Color.Lerp(_tint, new Color32(255, 241, 180, 255), .72f) : Color.Lerp(_tint, Color.white, .27f);
            Color bottom = _energy ? new Color32(182, 134, 54, 255) : _tint * new Color(.54f, .67f, .72f);
            Strip(mesh, box, 0, end, 0, h * .48f, bottom, _tint);
            Strip(mesh, box, 0, end, h * .48f, h * .91f, _tint, top);
            Strip(mesh, box, 0, end, h * .91f, h, Color.Lerp(top, Color.white, .48f), top);
            if (_amount < 1)
                Strip(mesh, box, Mathf.Max(0, end - 2.4f), end, 0, h, top, Color.white);
            if (_shine <= 0 || _shine >= 1) return;
            float center = Mathf.Lerp(-36, end + 36, _shine);
            Color light = new Color(1, 1, .91f, .54f * Mathf.Sin(_shine * Mathf.PI));
            Strip(mesh, box, Mathf.Max(0, center - 36), Mathf.Min(center, end), 0, h, light, light, 0, 1);
            Strip(mesh, box, Mathf.Max(0, center), Mathf.Min(center + 36, end), 0, h, light, light, 1, 0);
        }

        // 초상 쪽은 둥근 테에 물리고, 붓을 떼는 쪽은 비스듬히 가늘어진다.
        private void Strip(VertexHelper mesh, Rect box, float left, float right,
            float low, float high, Color bottom, Color top, float a = 1, float b = 1)
        {
            if (right <= left) return;
            int steps = right >= box.width * .86f ? 6 : 1;
            for (int i = 0; i <= steps; ++i)
            {
                float t = (float)i / steps;
                float y = Mathf.Lerp(low, high, t);
                float q = y / box.height;
                float cut = box.height * (_energy ? 1.68f : 1.12f) * (1 - q * q);
                float x0 = left - cut * Mathf.InverseLerp(box.width * .86f, box.width, left);
                float x1 = right - cut * Mathf.InverseLerp(box.width * .86f, box.width, right);
                Color c = Color.Lerp(bottom, top, t);
                int v = mesh.currentVertCount;
                mesh.AddVert(box.min + new Vector2(x0, y), c * new Color(1, 1, 1, a), Vector2.zero);
                mesh.AddVert(box.min + new Vector2(x1, y), c * new Color(1, 1, 1, b), Vector2.zero);
                if (i == 0) continue;
                mesh.AddTriangle(v - 2, v, v + 1);
                mesh.AddTriangle(v - 2, v + 1, v - 1);
            }
        }
    }
}
