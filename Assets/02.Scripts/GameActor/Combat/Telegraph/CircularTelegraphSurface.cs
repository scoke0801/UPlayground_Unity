using UnityEngine;

namespace UPlayGround.Combat
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class CircularTelegraphSurface : MonoBehaviour
    {
        private const int Cells = 12;
        private const int Side = Cells + 1;
        private static readonly int Progress = Shader.PropertyToID("_Progress");
        private static readonly int Angle = Shader.PropertyToID("_Angle");
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private MaterialPropertyBlock _properties;
        // 움직이는 표시도 되풀이해 맞출 수 있도록 정점 버퍼를 다시 쓴다.
        private Vector3[] _vertices;
        private int _ground;

        public void FitToGround()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "원형 예고 지면" };
                GetComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = GetComponent<MeshRenderer>();
                _properties = new MaterialPropertyBlock();
                _vertices = new Vector3[Side * Side];
                _ground = LayerMask.GetMask("Ground");
                BuildGrid();
            }

            var vertices = _vertices;
            int ground = _ground;
            float probe = Mathf.Max(2f, transform.lossyScale.x);
            var centerRay = new Ray(transform.position + Vector3.up * 0.75f, Vector3.down);
            Physics.Raycast(centerRay, out var centerHit, probe + 0.75f, ground | 1, QueryTriggerInteraction.Ignore);
            var support = centerHit.collider;
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                int i = z * Side + x;
                var point = transform.TransformPoint(new Vector3(2f * x / Cells - 1f, 0f, 2f * z / Cells - 1f));
                var origin = point + Vector3.up * probe;
                // 같은 바닥 위의 소품이 가장 먼저 맞아도 외곽선이 소품을 타고 오르지 않게 한다.
                RaycastHit hit;
                if ((support != null && support.Raycast(new Ray(origin, Vector3.down), out hit, 2f * probe))
                    || Physics.Raycast(origin, Vector3.down, out hit, 2f * probe, ground, QueryTriggerInteraction.Ignore)
                    || Physics.Raycast(origin, Vector3.down, out hit, 2f * probe, 1, QueryTriggerInteraction.Ignore))
                    point.y = hit.point.y;
                vertices[i] = transform.InverseTransformPoint(point + Vector3.up * 0.04f);
            }
            _mesh.vertices = vertices;
            _mesh.RecalculateBounds();
        }

        private void BuildGrid()
        {
            var uv = new Vector2[_vertices.Length];
            var triangles = new int[6 * Cells * Cells];
            int t = 0;
            for (int z = 0; z < Side; z++)
            for (int x = 0; x < Side; x++)
            {
                int i = z * Side + x;
                uv[i] = new Vector2((float)x / Cells, (float)z / Cells);
                if (x == Cells || z == Cells) continue;
                triangles[t++] = i;
                triangles[t++] = i + Side;
                triangles[t++] = i + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + Side;
                triangles[t++] = i + Side + 1;
            }
            _mesh.vertices = _vertices;
            _mesh.uv = uv;
            _mesh.triangles = triangles;
        }

        public void SetProgress(float progress, float angle)
        {
            _properties.SetFloat(Progress, progress);
            _properties.SetFloat(Angle, angle * Mathf.Deg2Rad);
            _renderer.SetPropertyBlock(_properties);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
