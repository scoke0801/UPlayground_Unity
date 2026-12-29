using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    /// <summary>한 획을 채워 시위를 당기고, 완충 뒤에는 깃부터 지워 발사까지의 시간을 보인다.</summary>
    internal sealed class WeaponDrawArc : MaskableGraphic
    {
        private float _draw, _keep;
        private bool _flash;
        private WeaponResourceStyleSO _style;
        private const int Segments = 48;

        // 당길수록 두 고자가 가까워지고 줌통과 오늬 사이가 벌어진다.
        internal static Vector2 Point(float t, float pull)
        {
            float z = 2 * t - 1;
            float r = z * z;
            float bend = .11f + .09f * pull;
            float tip = r * r * r * r * r;
            return new Vector2(bend - (bend + .166f) * r + .125f * tip,
                (.736f - .085f * pull) * z);
        }

        internal void Set(WeaponResourceStyleSO style, float draw, float keep, bool flash)
        {
            if (_style == style && _draw == draw && _keep == keep && _flash == flash) return;
            _style = style;
            _draw = draw;
            _keep = keep;
            _flash = flash;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_style) return;
            bool holding = _keep >= 0 && !_flash;
            float pull = holding || _flash ? 1 : _draw;
            float start = holding ? 1 - _keep : 0;
            float end = holding ? 1 : pull;
            Color ink = _style.unlit;
            Color jade = Color.Lerp(_style.breath, Color.white, .27f);
            Color paper = Color.Lerp(_style.trim, Color.white, .67f);
            Color lit = _flash ? Color.white : holding
                ? (_keep < .35f ? _style.warning : Color.Lerp(paper, _style.trim, .5f)) : jade;
            Vector2 nock = new(-.103f - .25f * pull, 0);
            Vector2 foot = Point(0, pull), head = Point(1, pull);
            Color thread = Color.Lerp(paper, lit, pull);
            thread.a = .72f + .28f * pull;
            Line(mesh, foot, nock, .017f, .022f, ink);
            Line(mesh, head, nock, .017f, .022f, ink);
            Line(mesh, foot, nock, .006f, .009f, thread);
            Line(mesh, head, nock, .006f, .009f, thread);

            Stroke(mesh, pull, 0, 1, .077f, ink);
            paper.a = .62f;
            Stroke(mesh, pull, 0, 1, .019f, paper);
            if (_flash) Stroke(mesh, pull, 0, 1, .134f, new Color(.84f, 1, .93f, .36f), 0);
            Stroke(mesh, pull, start, end, _flash ? .057f : .044f, lit);
            Stroke(mesh, pull, start, end, .016f, Color.Lerp(lit, Color.white, .76f));

            // 두 갈래로 갈라지는 오늬만 시위와 함께 움직인다.
            Vector2 root = nock + Vector2.right * .055f;
            Vector2 up = nock + new Vector2(-.078f, .059f);
            Vector2 down = nock + new Vector2(-.09f, -.054f);
            Line(mesh, root, up, .032f, .007f, ink);
            Line(mesh, root, down, .032f, .007f, ink);
            Line(mesh, root, up, .021f, 0, lit);
            Line(mesh, root, down, .021f, 0, thread);
        }

        private void Line(VertexHelper mesh, Vector2 from, Vector2 to, float a, float b, Color tint)
        {
            Vector2 axis = Vector2.Perpendicular(to - from).normalized;
            Band(mesh, from, axis * a, tint, .54f, true);
            Band(mesh, to, axis * b, tint, .54f, false);
        }

        private void Stroke(VertexHelper mesh, float pull, float start, float end, float width,
            Color tint, float core = .67f)
        {
            if (end <= start) return;
            // 진행 경계만 이동시키고 먹의 농담과 갈라진 결은 활대에 고정한다.
            int first = Mathf.FloorToInt(start * Segments);
            int last = Mathf.CeilToInt(end * Segments);
            for (int i = first; i <= last; ++i)
            {
                float t = Mathf.Clamp((float)i / Segments, start, end);
                Vector2 center = Point(t, pull);
                Vector2 tangent = Point(t + .003f, pull) - Point(t - .003f, pull);
                float pressure = .11f + .69f * Mathf.Sin(Mathf.PI * t)
                    + .34f * Mathf.Sin(2 * Mathf.PI * t) * Mathf.Sin(2 * Mathf.PI * t);
                float grain = .94f + .07f * Mathf.Sin(97 * t) + .05f * Mathf.Sin(47 * t);
                Band(mesh, center, Vector2.Perpendicular(tangent).normalized * (width * pressure * grain),
                    tint, core, i == first);
            }
        }

        private void Band(VertexHelper mesh, Vector2 center, Vector2 edge, Color tint, float core, bool first)
        {
            center *= _style.arcRadius;
            edge *= _style.arcRadius;
            Vector2 feather = edge + edge.normalized * 1.1f;
            Color clear = tint;
            clear.a = 0;
            int k = mesh.currentVertCount;
            mesh.AddVert(center - feather, clear, Vector2.zero);
            mesh.AddVert(center - edge * core, tint, Vector2.zero);
            mesh.AddVert(center + edge * core, tint, Vector2.zero);
            mesh.AddVert(center + feather, clear, Vector2.zero);
            if (first) return;
            for (int j = k; j < k + 3; j++)
            {
                mesh.AddTriangle(j - 4, j, j - 3);
                mesh.AddTriangle(j - 3, j, j + 1);
            }
        }
    }
}
