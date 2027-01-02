using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Event;
using UPlayGround.Manager;

namespace UPlayGround.Particle
{
    /// <summary>검날의 월드 궤적을 보간해 굴절면을 만들고 같은 표본에서 연무와 재를 방출한다.</summary>
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class BladeWake : MonoBehaviour
    {
        [SerializeField] private MeshFilter ribbon;
        private const int Capacity = 192;
        private struct Sample
        {
            public Vector3 guard, blade;
            public float time, distance, strength;
        }

        private readonly Sample[] _history = new Sample[Capacity];
        private readonly Vector3[] _vertices = new Vector3[Capacity * 2];
        private readonly Vector4[] _uv = new Vector4[Capacity * 2];
        private readonly int[] _indices = new int[(Capacity - 1) * 6];
        private int _first, _count;
        private Mesh _mesh;
        private Transform _guard, _tip;
        private ParticleSystem _particles;
        private EnemyCombat _owner;
        private MotionEventExecutor _executor;
        private IParticleEffectService _pool;
        private BladeWakeProfile _profile;
        private float _age, _fraction, _scale;
        private uint _seed;

        internal BladeWakeEvent Source { get; private set; }

        private void Awake()
        {
            _mesh = new Mesh { name = "BladeWake" };
            _mesh.MarkDynamic();
            ribbon.sharedMesh = _mesh;
            for (int i = 0; i < Capacity - 1; i++)
            {
                int k = i * 6, v = i * 2;
                _indices[k] = v;
                _indices[k + 1] = _indices[k + 4] = v + 1;
                _indices[k + 2] = _indices[k + 3] = v + 2;
                _indices[k + 5] = v + 3;
            }
        }

        internal void Begin(BladeWakeEvent source, EnemyCombat owner, Transform guard, Transform tip,
            ParticleSystem particles, IParticleEffectService pool)
        {
            Source = source;
            _profile = source.profile;
            _executor = source.SourceExecutor;
            _owner = owner;
            _guard = guard;
            _tip = tip;
            _pool = pool;
            _particles = particles;
            _age = _fraction = 0;
            _seed = 54879;
            _first = 0;
            _count = 1;
            _scale = Mathf.Max(.01f, owner.transform.lossyScale.y);
            transform.SetPositionAndRotation(owner.transform.position, Quaternion.identity);
            _history[0] = new Sample { guard = guard.position, blade = tip.position - guard.position };
            _particles.Play();
        }

        internal void Finish()
        {
            if (_owner && _owner.ActiveWake == this) _owner.ActiveWake = null;
            Source = null;
            _owner = null;
            _executor = null;
            _guard = _tip = null;
        }

        private void LateUpdate()
        {
            if (_pool == null || Time.deltaTime <= 0) return;
            _age += Time.deltaTime;
            if (Source != null)
            {
                if (!_owner || !_owner.isActiveAndEnabled || !_guard || !_tip || !_executor ||
                    !_executor.isActiveAndEnabled || _executor.CurrentEvaluationTime > Source.endTime)
                    Finish();
                else
                    SampleBlade();
            }

            while (_count > 0 && _age - _history[_first].time > _profile.trailLife)
            {
                _first = (_first + 1) % Capacity;
                _count--;
            }
            DrawRibbon();
            if (Source == null && _count == 0)
            {
                // 방출 중지 후 남은 월드 입자의 수명은 기존 풀이 관리한다.
                var pool = _pool;
                _pool = null;
                pool.ReturnParticles(_particles, false);
            }
        }

        private void SampleBlade()
        {
            var previous = _history[(_first + _count - 1) % Capacity];
            Vector3 guard = _guard.position, blade = _tip.position - guard;
            float dt = _age - previous.time;
            if (dt <= 0) return;
            // 순간이동 및 긴 프레임 공백을 가로질러 리본을 잇지 않는다.
            if (dt > _profile.trailLife || (guard - previous.guard).sqrMagnitude > 4 * blade.sqrMagnitude)
            {
                _first = 0;
                _count = 1;
                _history[0] = new Sample { guard = guard, blade = blade, time = _age };
                return;
            }

            float t = Mathf.InverseLerp(Source.startTime, Source.endTime, _executor.CurrentEvaluationTime);
            float envelope = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, _profile.fadeIn, t)) *
                             Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, _profile.fadeOut, 1 - t));
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 240), 1, 16);
            Vector3 lastTip = previous.guard + previous.blade;
            float distance = previous.distance;
            for (int i = 1; i <= steps; i++)
            {
                float f = i / (float)steps;
                Vector3 root = Vector3.Lerp(previous.guard, guard, f);
                Vector3 edge = Vector3.Slerp(previous.blade, blade, f);
                Vector3 delta = root + edge - lastTip;
                lastTip = root + edge;
                float travel = delta.magnitude / _scale;
                distance += travel;
                float speed = travel * steps / dt;
                float weight = Mathf.InverseLerp(_profile.speedRange.x, _profile.speedRange.y, speed);
                float strength = envelope * Mathf.SmoothStep(.15f, 1, weight);
                if (_count == Capacity)
                {
                    _first = (_first + 1) % Capacity;
                    _count--;
                }
                _history[(_first + _count++) % Capacity] = new Sample
                {
                    guard = root, blade = edge, time = previous.time + dt * f,
                    distance = distance, strength = strength
                };
                if (strength < .075f) continue;
                _fraction += travel * _profile.particlesPerMetre;
                int emit = Mathf.FloorToInt(_fraction);
                _fraction -= emit;
                for (int j = 0; j < Mathf.Min(10, emit); j++)
                    Emit(root, edge, delta.normalized, strength);
            }
        }

        // 전투 난수 상태를 건드리지 않는다.
        private float Next()
        {
            _seed ^= _seed << 13;
            _seed ^= _seed >> 17;
            _seed ^= _seed << 5;
            return (_seed >> 8) * (1f / 16777216f);
        }

        private float Range(Vector2 range) => Mathf.Lerp(range.x, range.y, Next());

        private void Emit(Vector3 root, Vector3 blade, Vector3 direction, float strength)
        {
            bool smoke = Next() < _profile.smokeRatio;
            float radius = Range(smoke ? _profile.smokeRadius : _profile.ashRadius) * _scale;
            var drift = new Vector3(Next() - .5f, Next() - .5f, Next() - .5f);
            var velocity = direction * Range(_profile.drift) +
                           drift * (smoke ? _profile.spread.x : _profile.spread.y) +
                           blade.normalized * (.31f + Next() * .73f);
            var point = root + blade * (.32f + .71f * Mathf.Sqrt(Next()));
            float alpha = strength * (smoke ? _profile.opacity.x : _profile.opacity.y);
            var particle = new ParticleSystem.EmitParams
            {
                position = point,
                velocity = velocity * _scale,
                startSize3D = new Vector3(smoke ? 2.7f : 3.3f, smoke ? 2 : .46f + Next() * .64f, 1) * radius,
                startLifetime = Range(_profile.particleLife),
                startColor = new Color(smoke ? 1 : 0, 0, 0, alpha),
                rotation = Next() * 360,
                angularVelocity = smoke ? 220 : 0,
                randomSeed = _seed
            };
            _particles.Emit(particle, 1);
        }

        private void DrawRibbon()
        {
            _mesh.Clear();
            if (_count < 2) return;
            var matrix = ribbon.transform.worldToLocalMatrix;
            for (int i = 0; i < _count; i++)
            {
                var s = _history[(_first + i) % Capacity];
                float life = Mathf.Clamp01((_age - s.time) / _profile.trailLife);
                float a = s.strength * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.33f, 1, life)));
                var root = s.guard + Vector3.up * (life * life * _profile.lift * _scale);
                _vertices[2 * i] = matrix.MultiplyPoint3x4(root);
                _vertices[2 * i + 1] = matrix.MultiplyPoint3x4(root + s.blade * 1.28f);
                // 음수 나이는 같은 재질을 쓰는 입자의 AgePercent와 구분한다.
                _uv[2 * i] = new Vector4(s.distance, 0, -1 - life, a);
                _uv[2 * i + 1] = new Vector4(s.distance, 1.28f, -1 - life, a);
            }
            _mesh.SetVertices(_vertices, 0, 2 * _count);
            _mesh.SetUVs(0, _uv, 0, 2 * _count);
            _mesh.SetTriangles(_indices, 0, 6 * (_count - 1), 0);
        }

        private void OnDisable()
        {
            Finish();
            _pool = null;
            if (_mesh) _mesh.Clear();
        }

        private void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
        }
    }
}
