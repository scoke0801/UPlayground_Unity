using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    // 크기가 다른 초상과 체력바에 같은 선 굵기를 적용한다. 투명 영역은 입력을 받지 않는다.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HudGoldTrim : MaskableGraphic
    {
        internal enum Shape { Ring, Portrait, Knot, Track, Key, LeftMouse, RightMouse }
        [SerializeField] private Shape _shape;
        internal static readonly Color Gold = new Color(.773f, .643f, .42f);
        internal static readonly Color Ivory = new Color(.957f, .933f, .863f);
        private static readonly Color Ink = new Color(.045f, .055f, .06f, .92f);

        internal static HudGoldTrim Create(Transform parent, Shape shape, Vector2 size, Vector2 offset)
        {
            var trim = new GameObject(shape.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(HudGoldTrim)).GetComponent<HudGoldTrim>();
            trim._shape = shape;
            trim.raycastTarget = false;
            trim.rectTransform.SetParent(parent, false);
            trim.rectTransform.sizeDelta = size;
            trim.rectTransform.anchoredPosition = offset;
            return trim;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float r = box.height * .5f;
            if (_shape is Shape.Key or Shape.LeftMouse or Shape.RightMouse)
            {
                bool mouse = _shape != Shape.Key;
                float radius = mouse ? box.width * .5f : r * .29f;
                Rounded(mesh, box, radius, mouse ? Ivory : new Color32(210, 186, 139, 255));
                float inset = Mathf.Max(1.6f, r * .113f);
                box.min += Vector2.one * inset;
                box.max -= Vector2.one * inset;
                Rounded(mesh, box, radius - inset, new Color32(23, 29, 36, 252));
                if (mouse)
                {
                    float width = box.width * .45f;
                    float x = _shape == Shape.LeftMouse ? box.xMin : box.xMax - width;
                    Rounded(mesh, new Rect(x, 0, width, box.height * .49f), width * .46f,
                        new Color32(249, 219, 150, 255));
                    Rounded(mesh, new Rect(-1, -r * .43f, 2, r * .34f), 1, Gold);
                }
                return;
            }
            if (_shape == Shape.Knot)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * .5f;
                    var pivot = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * .56f);
                    Band(mesh, pivot, r * .45f, r * .18f, 0, Ink, 4);
                    Band(mesh, pivot, r * .4f, r * .24f, 0, Gold, 4);
                }
                Band(mesh, Vector2.zero, r * .21f, 0, 0, Gold, 4);
                return;
            }
            float half = Mathf.Max(0, (box.width - box.height) * .5f);
            if (_shape == Shape.Track)
            {
                Band(mesh, box.center, r, 0, half, Ink, 24);
                Band(mesh, box.center, r - 1, r - 2.35f, half, Gold, 24);
                return;
            }
            Band(mesh, box.center, r, r - 4, 0, Ink, 100);
            Band(mesh, box.center, r - 1, r - 3, 0, Gold, 100);
            if (_shape == Shape.Portrait)
                Band(mesh, box.center, r - 5, r - 6.2f, 0, Gold, 100);
        }

        internal void SetKeyShape(Shape shape)
        {
            if (_shape == shape) return;
            _shape = shape;
            SetVerticesDirty();
        }

        private static void Rounded(VertexHelper mesh, Rect rect, float radius, Color tint)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(rect.center, tint, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var pivot = new Vector2(corner is 0 or 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                for (int step = 0; step <= 6; step++)
                {
                    float angle = (corner + step / 6f) * Mathf.PI * .5f;
                    int vertex = mesh.currentVertCount;
                    mesh.AddVert(pivot + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), tint, Vector2.zero);
                    if (vertex > center + 1) mesh.AddTriangle(center, vertex, vertex - 1);
                }
            }
            mesh.AddTriangle(center, center + 1, mesh.currentVertCount - 1);
        }

        private static void Band(VertexHelper mesh, Vector2 center, float outer, float inner,
            float half, Color tint, int steps)
        {
            // 수평 구간 양 끝에 반원을 연결한다. 반지름이 0인 안쪽은 중심선으로 채운다.
            int first = mesh.currentVertCount;
            for (int i = 0; i <= steps + 1; i++)
            {
                bool right = i <= steps / 2;
                float angle = (right ? i : i - 1) * (2 * Mathf.PI / steps) - Mathf.PI * .5f;
                Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 p = center + Vector2.right * (right ? half : -half);
                mesh.AddVert(p + normal * outer, tint, Vector2.zero);
                mesh.AddVert(p + normal * inner, tint, Vector2.zero);
                int a = first + i * 2;
                int b = i == steps + 1 ? first : a + 2;
                mesh.AddTriangle(a, a + 1, b);
                mesh.AddTriangle(b, a + 1, b + 1);
            }
        }
    }
}
