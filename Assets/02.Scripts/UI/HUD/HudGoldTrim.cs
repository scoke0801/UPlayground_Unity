using UnityEngine;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    // 크기가 다른 초상과 체력바에 같은 선 굵기를 적용한다. 투명 영역은 입력을 받지 않는다.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HudGoldTrim : MaskableGraphic
    {
        internal enum Shape
        {
            Ring, Portrait, Knot, Track, Key, LeftMouse, RightMouse,
            Button, Trigger, Shoulder, Cross, Circle, Square, Triangle, Up, Right, Down, Left, Plus,
            WheelPress, WheelUp, WheelDown, WheelScroll, MouseMove, MouseBack, MouseForward,
            StickPress, StickMove, StickUp, StickRight, StickDown, StickLeft, StickX, StickY,
            ArrowUp, ArrowRight, ArrowDown, ArrowLeft, Dpad, Marker
        }
        [SerializeField] private Shape _shape;
        internal static readonly Color Gold = new Color(.77f, .66f, .47f);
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
            if (_shape == Shape.Marker)
            {
                var tip = new Vector2(.4f, 0) * r;
                var upper = new Vector2(-.32f, .72f) * r;
                var lower = new Vector2(-.32f, -.72f) * r;
                Stroke(mesh, upper, tip, r * 3.35f, Ink);
                Stroke(mesh, lower, tip, r * 3.35f, Ink);
                Stroke(mesh, upper, tip, r * 2, Highlight);
                Stroke(mesh, lower, tip, r * 2, Highlight);
                return;
            }
            if (_shape == Shape.Plus)
            {
                Rounded(mesh, new Rect(-r, -1.4f, r * 2, 2.8f), 1, Ivory);
                Rounded(mesh, new Rect(-1.4f, -r, 2.8f, r * 2), 1, Ivory);
                return;
            }
            if (_shape >= Shape.Key)
            {
                bool mouse = _shape is Shape.LeftMouse or Shape.RightMouse or >= Shape.WheelPress and <= Shape.MouseForward;
                float radius = _shape switch
                {
                    Shape.Key or >= Shape.ArrowUp and <= Shape.ArrowLeft => r * .29f,
                    Shape.Trigger => r * .56f,
                    Shape.Shoulder => r,
                    _ => mouse ? box.width * .5f : r
                };
                Rounded(mesh, box, radius, mouse ? Ivory : new Color32(210, 186, 139, 255));
                float inset = Mathf.Max(1.6f, r * .113f);
                box.min += Vector2.one * inset;
                box.max -= Vector2.one * inset;
                Rounded(mesh, box, radius - inset, new Color32(23, 29, 36, 252));
                if (_shape is Shape.LeftMouse or Shape.RightMouse)
                {
                    float width = box.width * .45f;
                    float x = _shape == Shape.LeftMouse ? box.xMin : box.xMax - width;
                    Rounded(mesh, new Rect(x, 0, width, box.height * .49f), width * .46f,
                        new Color32(255, 230, 161, 255));
                    Rounded(mesh, new Rect(-1, -r * .43f, 2, r * .34f), 1, Gold);
                }
                else if (mouse)
                    DrawMouse(mesh, r);
                else if (_shape == Shape.StickPress)
                    Band(mesh, Vector2.zero, r * .79f, r * .71f, 0, Gold, 32);
                else if (_shape is >= Shape.StickMove and <= Shape.StickY)
                    DrawDirections(mesh, r);
                else if (_shape is >= Shape.ArrowUp and <= Shape.ArrowLeft)
                    Arrow(mesh, Vector2.zero, Direction(_shape - Shape.ArrowUp), r * .56f, Ivory);
                else if (_shape >= Shape.Cross)
                    DrawSymbol(mesh, r);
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
                Band(mesh, box.center, r - 5, r - 6.4f, 0, Color.Lerp(Gold, Ivory, _accent), 100);
        }

        private float _accent;
        internal void SetAccent(float amount)
        {
            if (_accent == amount) return;
            _accent = amount;
            SetVerticesDirty();
        }

        private static readonly Color Highlight = new Color32(249, 219, 150, 255);

        private static Vector2 Direction(int i) => i switch
        {
            0 => Vector2.up, 1 => Vector2.right, 2 => Vector2.down, _ => Vector2.left
        };

        private static void Arrow(VertexHelper mesh, Vector2 center, Vector2 axis, float size, Color color)
        {
            var side = new Vector2(-axis.y, axis.x) * size;
            int start = mesh.currentVertCount;
            mesh.AddVert(center + axis * size, color, Vector2.zero);
            mesh.AddVert(center - side - axis * (.45f * size), color, Vector2.zero);
            mesh.AddVert(center + side - axis * (.45f * size), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }

        private void DrawDirections(VertexHelper mesh, float r)
        {
            for (int i = 0; i < 4; i++)
            {
                bool show = _shape switch
                {
                    Shape.MouseMove or Shape.StickMove => true,
                    Shape.StickX => i % 2 == 1,
                    Shape.StickY => i % 2 == 0,
                    _ => i == _shape - Shape.StickUp
                };
                if (!show) continue;
                var axis = Direction(i);
                float distance = _shape == Shape.MouseMove && i % 2 == 1 ? .37f : .6f;
                Arrow(mesh, axis * (distance * r), axis, r * .23f, Highlight);
            }
        }

        private void DrawMouse(VertexHelper mesh, float r)
        {
            if (_shape == Shape.MouseMove)
            {
                DrawDirections(mesh, r);
                return;
            }
            if (_shape is Shape.MouseBack or Shape.MouseForward)
            {
                for (int i = 0; i < 2; i++)
                    Rounded(mesh, new Rect(-.58f*r, (.04f - .46f*i)*r, .25f*r, .38f*r), .1f*r,
                        (i == 0) == (_shape == Shape.MouseForward) ? Highlight : Gold * .55f);
                return;
            }
            bool press = _shape == Shape.WheelPress;
            float y = press ? .3f * r : 0;
            Rounded(mesh, new Rect(-.16f*r, y - .29f*r, .32f*r, .58f*r), .15f*r, press ? Highlight : Ivory);
            if (press)
            {
                Arrow(mesh, Vector2.left * (.42f*r) + Vector2.up*y, Vector2.right, r*.2f, Highlight);
                Arrow(mesh, Vector2.right * (.42f*r) + Vector2.up*y, Vector2.left, r*.2f, Highlight);
            }
            if (_shape is Shape.WheelUp or Shape.WheelScroll)
                Arrow(mesh, Vector2.up * (.54f*r), Vector2.up, r*.3f, Highlight);
            if (_shape is Shape.WheelDown or Shape.WheelScroll)
                Arrow(mesh, Vector2.down * (.54f*r), Vector2.down, r*.3f, Highlight);
        }

        private void DrawSymbol(VertexHelper mesh, float r)
        {
            if (_shape == Shape.Circle)
            {
                Band(mesh, Vector2.zero, r * .59f, r * .43f, 0, Ivory, 32);
                return;
            }
            if (_shape >= Shape.Up)
            {
                // 선택 방향만 밝게 칠한다.
                int direction = (int)_shape - (int)Shape.Up;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = new Vector2(Mathf.Sin(i * Mathf.PI / 2), Mathf.Cos(i * Mathf.PI / 2));
                    Vector2 size = (i % 2 == 0 ? new Vector2(.38f, .52f) : new Vector2(.52f, .38f)) * r;
                    Rounded(mesh, new Rect(axis * (.46f * r) - size / 2, size), r * .06f,
                        i == direction || _shape == Shape.Dpad ? Highlight : new Color32(119, 117, 111, 255));
                }
                return;
            }
            float d = r * .43f;
            if (_shape == Shape.Triangle)
            {
                Stroke(mesh, new Vector2(0, .59f*r), new Vector2(-.56f*r, -d), r);
                Stroke(mesh, new Vector2(0, .59f*r), new Vector2(.56f*r, -d), r);
                Stroke(mesh, new Vector2(-.56f*r, -d), new Vector2(.56f*r, -d), r);
            }
            else if (_shape == Shape.Cross)
            {
                Stroke(mesh, new Vector2(-d, -d), new Vector2(d, d), r);
                Stroke(mesh, new Vector2(-d, d), new Vector2(d, -d), r);
            }
            else
            {
                Stroke(mesh, new Vector2(-d, -d), new Vector2(d, -d), r);
                Stroke(mesh, new Vector2(-d, d), new Vector2(d, d), r);
                Stroke(mesh, new Vector2(-d, -d), new Vector2(-d, d), r);
                Stroke(mesh, new Vector2(d, -d), new Vector2(d, d), r);
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float radius) =>
            Stroke(mesh, a, b, radius, Ivory);

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float radius, Color tint)
        {
            var edge = (b - a).normalized * (radius * .078f);
            var side = new Vector2(-edge.y, edge.x);
            int start = mesh.currentVertCount;
            mesh.AddVert(a - edge + side, tint, Vector2.zero);
            mesh.AddVert(b + edge + side, tint, Vector2.zero);
            mesh.AddVert(b + edge - side, tint, Vector2.zero);
            mesh.AddVert(a - edge - side, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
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
