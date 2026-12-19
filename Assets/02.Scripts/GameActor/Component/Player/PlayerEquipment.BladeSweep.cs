using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Event;

namespace UPlayGround.Components
{
    public partial class PlayerEquipment
    {
        private BladeSurface _bladeSurface;
        private BladeSweepEvent _sweep;
        private float _sweepTime;

        internal void BeginSweep(BladeSweepEvent sweep)
        {
            if (_mainWeaponConstraint == null) return;
            EndSweep(_sweep);
            ActorWeaponTrailController.SuppressAttackTrails(this);
            _sweep = sweep;
            _sweepTime = sweep.startTime;
            _bladeSurface ??= new BladeSurface(transform);
            _bladeSurface.SetMaterial(sweep.material);
            // 손 제약까지 평가된 뒤, 카메라 컬링 전에 한 번만 표본을 남긴다.
            RenderPipelineManager.beginContextRendering += RenderSweep;
        }

        internal void SampleSweep(BladeSweepEvent sweep, float time)
        {
            if (_sweep == sweep) _sweepTime = time;
        }

        private void RenderSweep(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (_mainWeaponConstraint == null || !_mainWeaponConstraint.gameObject.activeInHierarchy)
            {
                EndSweep(_sweep);
                return;
            }
            var element = _signatureVisibilityActor != null ? _signatureVisibilityActor.CurrentElement : CombatElement.None;
            _bladeSurface.Draw(_sweep, _sweepTime, _mainWeaponConstraint.transform,
                element == CombatElement.None ? _sweep.fallbackElement : element);
        }

        internal void EndSweep(BladeSweepEvent sweep)
        {
            if (_sweep == null || _sweep != sweep) return;
            RenderPipelineManager.beginContextRendering -= RenderSweep;
            _bladeSurface.Clear();
            _sweep = null;
        }

        // 표본은 월드에 고정한다. 프레임 사이에는 손잡이 이동과 날 회전을 따로 보간한다.
        private sealed class BladeSurface
        {
            private struct Sample
            {
                public float time;
                public Vector3 root, blade;
            }

            private const int Capacity = 96;
            private const int Facets = 6;
            private const int Shards = 40;
            private readonly Sample[] _history = new Sample[Capacity];
            private readonly List<Vector3> _points = new(Capacity * Facets * 2 + Shards * 4);
            private readonly List<Vector4> _uv = new(Capacity * Facets * 2 + Shards * 4);
            private readonly List<int> _indices = new((Capacity * Facets + Shards) * 6);
            private readonly Mesh _mesh;
            private readonly MeshRenderer _renderer;
            private readonly Transform _space;
            private int _count, _stroke = -1, _frame = -1;
            private Vector3 _impact;
            private bool _hit;
            private float _element;

            public BladeSurface(Transform parent)
            {
                var go = new GameObject("Blade Sweep") { layer = parent.gameObject.layer };
                _space = go.transform;
                _space.SetParent(parent, false);
                _mesh = new Mesh { name = "Blade Sweep" };
                _mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = go.AddComponent<MeshRenderer>();
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
                _renderer.enabled = false;
            }

            public void SetMaterial(Material material) => _renderer.sharedMaterial = material;
            public void Dispose() => Object.Destroy(_mesh);

            public void Clear()
            {
                _renderer.enabled = false;
                _stroke = -1;
                _count = 0;
                _hit = false;
            }

            public void Draw(BladeSweepEvent effect, float now, Transform weapon, CombatElement element)
            {
                if (_frame == Time.frameCount) return;
                _frame = Time.frameCount;
                int active = -1;
                for (int i = 0; i < effect.strokes.Length; i++)
                {
                    var window = effect.strokes[i];
                    if (now >= window.begin && now <= window.release + window.lifetime * 2f) active = i;
                }
                if (_stroke != active || (_count > 0 && now < _history[_count - 1].time)) Clear();
                if (active < 0) return;
                _stroke = active;
                _element = (float)element;
                var stroke = effect.strokes[active];
                Vector3 root = weapon.TransformPoint(effect.bladeBase);
                Vector3 tip = weapon.TransformPoint(effect.bladeTip);
                if (now <= stroke.release && (_count == 0 || now > _history[_count - 1].time + .0001f))
                {
                    if (_count == Capacity)
                    {
                        System.Array.Copy(_history, 1, _history, 0, Capacity - 1);
                        _count--;
                    }
                    _history[_count++] = new Sample { time = now, root = root, blade = tip - root };
                }
                if (!_hit && now >= stroke.peak)
                {
                    _impact = tip;
                    _hit = true;
                }
                _points.Clear();
                _uv.Clear();
                _indices.Clear();
                bool connected = false;
                for (int i = 1; i < _count; i++)
                {
                    var a = _history[i - 1];
                    var b = _history[i];
                    if (now - b.time > stroke.lifetime || (a.root - b.root).sqrMagnitude > 4f)
                    {
                        connected = false;
                        continue;
                    }
                    int slices = Mathf.Clamp(Mathf.CeilToInt(Vector3.Angle(a.blade, b.blade) / 9f), 1, Facets);
                    for (int j = connected ? 1 : 0; j <= slices; j++)
                    {
                        float t = (float)j / slices;
                        Vector3 pivot = Vector3.Lerp(a.root, b.root, t);
                        Vector3 blade = Vector3.Slerp(a.blade, b.blade, t);
                        float time = Mathf.Lerp(a.time, b.time, t);
                        float age = (now - time) / stroke.lifetime;
                        float power = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(stroke.begin, stroke.peak, time));
                        power = (.32f + .68f * power) * (1f - Mathf.InverseLerp(stroke.peak, stroke.release, time));
                        Add(pivot, 0, age, power);
                        Add(pivot + blade * 1.12f, 1.12f, age, power);
                        if (j > 0) Quad();
                        connected = true;
                    }
                }
                if (_hit && stroke.sparks > 0) Sparks(now - stroke.peak, stroke);
                _renderer.enabled = _indices.Count > 0;
                if (!_renderer.enabled) return;
                _mesh.Clear();
                _mesh.SetVertices(_points);
                _mesh.SetUVs(0, _uv);
                _mesh.SetTriangles(_indices, 0);
            }

            private void Sparks(float dt, BladeSweepEvent.Stroke stroke)
            {
                // 고정 분포로 타격점에서 흩어지는 불티와 결정 파편을 같은 메시로 그린다.
                for (int i = 0; i < Shards; i++)
                {
                    float phase = Mathf.Repeat(i * .618034f, 1);
                    float life = dt / (stroke.lifetime * (1f + phase));
                    if (life >= 1) continue;
                    float phi = i * 2.4f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi), Mathf.Repeat(i * .37f, 1) * 1.7f - .45f, Mathf.Cos(phi));
                    Vector3 pos = _impact + dir * (stroke.sparks * life * (2 - life)) + Vector3.down * (dt * dt * 4);
                    Vector3 width = Vector3.Cross(dir, Vector3.up) * (.017f * stroke.sparks * (1 - life));
                    Vector3 len = dir * ((.035f + phase * .14f) * stroke.sparks * (1 - life));
                    Add(pos - len, 0, 0, -1);
                    Add(pos - width, 1, 0, -1);
                    Add(pos + width, 0, 1, -1);
                    Add(pos + len, 1, 1, -1);
                    Quad();
                }
            }

            private void Add(Vector3 point, float u, float v, float power)
            {
                _points.Add(_space.InverseTransformPoint(point));
                _uv.Add(new Vector4(u, v, power, _element));
            }

            private void Quad()
            {
                int i = _points.Count - 4;
                _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
                _indices.Add(i + 2); _indices.Add(i + 1); _indices.Add(i + 3);
            }
        }
    }
}
