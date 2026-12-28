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

        internal static UIHudGauge Create(Transform parent, bool energy)
        {
            var gauge = new GameObject(energy ? "Energy" : "Health", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(UIHudGauge)).GetComponent<UIHudGauge>();
            gauge._energy = energy;
            gauge.transform.SetParent(parent, false);
            gauge.raycastTarget = false;
            return gauge;
        }

        internal void Show(float amount, float trail, Color tint, float shine)
        {
            if (_amount == amount && _trail == trail && _tint == tint && _shine == shine) return;
            _amount = amount;
            _trail = trail;
            _tint = tint;
            _shine = shine;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float h = box.height, w = box.width;
            if (w <= h || h <= 0) return;
            if (_energy)
            {
                Strip(mesh, box, 0, w, 0, h, new Color32(131, 106, 66, 255), new Color32(180, 149, 97, 255));
                box.xMin += 1.6f;
                box.xMax -= 1.6f;
                box.yMin += 1.6f;
                box.yMax -= 1.6f;
                h = box.height;
                w = box.width;
                Strip(mesh, box, 0, w, 0, h, new Color32(53, 48, 40, 255), new Color32(26, 29, 32, 255));
            }
            float end = w * _amount;
            if (_trail > _amount)
                Strip(mesh, box, end, w * _trail, 0, h, new Color32(157, 65, 44, 255), new Color32(255, 202, 134, 255));
            if (end <= 0) return;
            Color top = Color.Lerp(_tint, Color.white, _energy ? .32f : .25f);
            Color bottom = _tint * new Color(.54f, .67f, .72f);
            Strip(mesh, box, 0, end, 0, h * .48f, bottom, _tint);
            Strip(mesh, box, 0, end, h * .48f, h * .91f, _tint, top);
            Strip(mesh, box, 0, end, h * .91f, h, Color.Lerp(top, Color.white, .48f), top);
            if (!_energy)
            {
                // 충전량이 바뀌어도 결의 위치는 움직이지 않는다.
                for (float x = 8; x < end; x += 27 + 12 * Mathf.Sin(x))
                {
                    float y = (.29f + .16f * Mathf.Sin(x * .4f)) * h;
                    Strip(mesh, box, x, Mathf.Min(end, x + 13), y, y + h * .24f,
                        new Color(.72f, 1, .94f, .055f), new Color(.72f, 1, .94f, 0));
                }
            }
            if (_amount < 1)
                Strip(mesh, box, Mathf.Max(0, end - 2.4f), end, 0, h, top, Color.white);
            if (_shine <= 0 || _shine >= 1) return;
            float center = Mathf.Lerp(-36, end + 36, _shine);
            Color light = new Color(1, 1, .91f, .54f * Mathf.Sin(_shine * Mathf.PI));
            Strip(mesh, box, Mathf.Max(0, center - 36), Mathf.Min(center, end), 0, h, light, light, 0, 1);
            Strip(mesh, box, Mathf.Max(0, center), Mathf.Min(center + 36, end), 0, h, light, light, 1, 0);
        }

        // 각 수평 띠를 고정된 둥근 양 끝과 실제 잔량 경계에서 자른다.
        private static void Strip(VertexHelper mesh, Rect box, float left, float right,
            float low, float high, Color bottom, Color top, float a = 1, float b = 1)
        {
            if (right <= left) return;
            float r = box.height * .5f;
            int steps = left >= r && right <= box.width - r ? 1 : Mathf.CeilToInt((high - low) * .75f);
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float y = Mathf.Lerp(low, high, t);
                float inset = r - Mathf.Sqrt(Mathf.Max(0, y * (2 * r - y)));
                float x1 = Mathf.Min(right, box.width - inset);
                float x0 = Mathf.Min(x1, Mathf.Max(left, inset));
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
