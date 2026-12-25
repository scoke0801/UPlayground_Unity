using System.Collections;
using UnityEngine;
using UPlayGround.Data.ReactiveEnvironment;

namespace UPlayGround.Gameplay.World.ReactiveEnvironment
{
    /// <summary>평평한 실내 바닥용 파편. 한 렌더러에서 조각별 강체 운동을 재생한다.</summary>
    internal sealed class EnvironmentFragmentBurst
    {
        private struct Piece
        {
            public Bounds bounds;
            public Vector3 start, end;
            public float speed, flight, spin;
            public Matrix4x4 pose;
        }

        private readonly MeshFilter _filter;
        private readonly Mesh _source;
        private readonly EnvironmentDestructionRecipeSO _recipe;
        private Mesh _mesh;
        private Piece[] _pieces;
        private Vector2[] _groups;
        private Vector3[] _points, _normals, _output, _outputNormals;
        private Vector4[] _tangents, _outputTangents;
        private float _duration;
        private const float Gravity = 9.81f;
        private const float Bounce = 0.22f;

        internal EnvironmentFragmentBurst(MeshFilter filter, EnvironmentDestructionRecipeSO recipe)
        {
            _filter = filter;
            _source = filter.sharedMesh;
            _recipe = recipe;
        }

        internal IEnumerator Play(Vector3 direction, float height, ReactiveEnvironmentObject owner)
        {
            Prepare(direction, height);
            _filter.gameObject.SetActive(true);
            for (float time = 0; time < _duration; time += Time.deltaTime)
            {
                Sample(time);
                yield return null;
            }
            Sample(_duration);
            _mesh.UploadMeshData(true);
            _pieces = null;
            _points = _output = _normals = _outputNormals = null;
            _tangents = _outputTangents = null;
            _groups = null;

            owner.SettleFragments(this);
        }

        internal void Release()
        {
            if (_filter != null)
            {
                _filter.gameObject.SetActive(false);
                _filter.sharedMesh = _source;
            }
            if (_mesh != null) Object.Destroy(_mesh);
            _mesh = null;
        }

        private void Prepare(Vector3 direction, float height)
        {
            _points = _source.vertices;
            _normals = _source.normals;
            _tangents = _source.tangents;
            _groups = _source.uv3;
            _pieces = new Piece[(int)_groups[0].y];
            _output = new Vector3[_points.Length];
            _outputNormals = new Vector3[_points.Length];
            _outputTangents = new Vector4[_tangents.Length];
            var initialized = new bool[_pieces.Length];
            for (int i = 0; i < _points.Length; i++)
            {
                int index = (int)_groups[i].x;
                ref Piece part = ref _pieces[index];
                if (!initialized[index]) part.bounds.center = _points[i];
                initialized[index] = true;
                part.bounds.Encapsulate(_points[i]);
            }

            Transform frame = _filter.transform;
            Vector3 forward = Vector3.ProjectOnPlane(frame.InverseTransformDirection(direction), Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            forward.Normalize();
            PhysicsScene scene = frame.gameObject.scene.GetPhysicsScene();
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece part = ref _pieces[i];
                // 황금각 순서로 재질이 비슷한 조각도 부채꼴 전체에 분배한다.
                float lane = Mathf.Repeat(i * 0.618034f + 0.5f, 1f);
                float reach = Mathf.Repeat(i * 0.414214f + 0.3f, 1f);
                Vector3 ray = Quaternion.AngleAxis((lane * 2 - 1) * _recipe.scatterHalfAngle, Vector3.up) * forward;
                part.start = part.bounds.center;
                part.start.y = height * Mathf.Lerp(0.26f, 0.88f, Mathf.Repeat(i * 0.73f, 1f));
                float distance = _recipe.scatterDistance * Mathf.Lerp(0.2f, 1f, reach);
                float radius = part.bounds.extents.magnitude;
                Vector3 origin = frame.TransformPoint(part.start.x, radius + 0.04f, part.start.z);
                if (scene.SphereCast(origin, radius, frame.TransformDirection(ray), out var hit, distance,
                    _recipe.fragmentBlockers, QueryTriggerInteraction.Ignore))
                    distance = Mathf.Max(0, hit.distance - 0.02f);
                part.end = part.start + ray * distance;
                part.end.y = part.bounds.extents.y + 0.003f;
                part.speed = Mathf.Sqrt(2 * Gravity * _recipe.fragmentLift * (0.4f + 0.6f * reach));
                float impact = Mathf.Sqrt(part.speed * part.speed + 2 * Gravity * (part.start.y - part.end.y));
                part.flight = (part.speed + impact) / Gravity;
                part.spin = (i % 2 == 0 ? 1 : -1) * (120 + 270 * lane);
                _duration = Mathf.Max(_duration, part.flight + 2 * impact * Bounce / Gravity);
            }
            _mesh = Object.Instantiate(_source);
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;
        }

        private void Sample(float time)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece part = ref _pieces[i];
                float t = Mathf.Min(time, part.flight);
                float phase = t / part.flight;
                Vector3 center = Vector3.Lerp(part.start, part.end, phase);
                center.y = part.start.y + t * (part.speed - 0.5f * Gravity * t);
                float elapsed = time - t;
                float rebound = (Gravity * part.flight - part.speed) * Bounce;
                center.y += Mathf.Max(0, elapsed * (rebound - 0.5f * Gravity * elapsed));
                float tilt = Mathf.Sin(phase * Mathf.PI) * 78;
                Quaternion rotation = Quaternion.Euler(tilt, phase * part.spin, tilt * 0.5f);
                part.pose = Matrix4x4.TRS(center - rotation * part.bounds.center, rotation, Vector3.one);
            }
            for (int i = 0; i < _points.Length; i++)
            {
                ref Matrix4x4 pose = ref _pieces[(int)_groups[i].x].pose;
                _output[i] = pose.MultiplyPoint3x4(_points[i]);
                _outputNormals[i] = pose.MultiplyVector(_normals[i]);
                if (i >= _tangents.Length) continue;
                _outputTangents[i] = pose.MultiplyVector(_tangents[i]);
                _outputTangents[i].w = _tangents[i].w;
            }
            _mesh.SetVertices(_output);
            _mesh.SetNormals(_outputNormals);
            _mesh.SetTangents(_outputTangents);
            _mesh.RecalculateBounds();
        }
    }
}
