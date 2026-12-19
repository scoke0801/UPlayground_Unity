using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace UPlayGround.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class UIHealthInkEdge : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || graphic is not Image image || image.type != Image.Type.Sliced)
                return;

            var sprite = image.overrideSprite;
            if (sprite == null || sprite.border.x <= 0 || sprite.border.z <= 0)
                return;

            // 9슬라이스의 왼쪽 조각에만 오른쪽 먹끝을 반전해 쓴다.
            // 경계의 정점은 중앙 조각에도 있으므로 사각형 단위로 구분한다.
            var outer = DataUtility.GetOuterUV(sprite);
            var inner = DataUtility.GetInnerUV(sprite);
            var v = default(UIVertex);
            for (int i = 0; i + 3 < mesh.currentVertCount; i += 4)
            {
                mesh.PopulateUIVertex(ref v, i);
                if (v.uv0.x >= inner.x) continue;

                for (int j = i; j < i + 4; j++)
                {
                    mesh.PopulateUIVertex(ref v, j);
                    v.uv0.x = v.uv0.x < inner.x ? outer.z : inner.z;
                    mesh.SetUIVertex(v, j);
                }
            }
        }
    }
}
