using UnityEngine;
using Kind = UPlayGround.Data.Event.WeaponTechniqueEvent.Kind;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private Vector3 _jawPoint;
        private float _jawAt, _jawRadius;
        private bool _jawFalls;

        private void ReleaseRotationView()
        {
            if (_artRoot) Object.Destroy(_artRoot.gameObject);
            if (_edgeMaterial) Object.Destroy(_edgeMaterial);
            _artRoot = null;
        }
        private readonly LineRenderer[] _edges = new LineRenderer[8];
        private Material _edgeMaterial;
        private Transform _artRoot;

        private void HideRotation()
        {
            if (_artRoot) _artRoot.gameObject.SetActive(false);
        }

        private void EnsureRotationView()
        {
            if (!_artRoot)
            {
                _artRoot = new GameObject("회전과 날").transform;
                var light = Rotation.bladeLight;
                if (!light)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader) light = _edgeMaterial = new Material(shader);
                }
                for (int i = 0; i < _edges.Length; i++)
                {
                    var edge = new GameObject("날빛").AddComponent<LineRenderer>();
                    edge.transform.SetParent(_artRoot, false);
                    edge.sharedMaterial = light;
                    edge.enabled = false;
                    edge.useWorldSpace = true;
                    edge.numCapVertices = 2;
                    edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    edge.receiveShadows = false;
                    _edges[i] = edge;
                }
            }
            _artRoot.SetParent(_actor.transform, false);
            _artRoot.gameObject.SetActive(true);
        }

        private void DrawRotation()
        {
            if (!Rotating && Breath >= 1 && _bladeMove == null && _crack == null)
            {
                HideRotation();
                return;
            }
            if (!_artRoot || !_artRoot.gameObject.activeSelf || _artRoot.parent != _actor.transform) EnsureRotationView();
            int used = 0;
            Vector3 center = _actor.transform.position + Vector3.up;
            if (RotationLevel > 0 || RollingBlade)
            {
                int k = Mathf.Max(0, RotationLevel - 1);
                float angle = RollingBlade ? (Now - _moveStart) * 24 : _turnTime * Mathf.PI * 2 / Rotation.periods[k];
                Vector2 profile = Rotation.bladeProfiles != null && k < Rotation.bladeProfiles.Length
                    ? Rotation.bladeProfiles[k] : new Vector2(.16f, 150f);
                float radius = RollingBlade ? 1.1f : Rotation.radii[k];
                Vector3 axis = RollingBlade ? Vector3.up : _actor.transform.right;
                var tint = Rotation.colors[k];
                var hot = Color.Lerp(tint, Color.white, .72f);
                // 1회전 판정마다 한 번만 선두가 지나간다. 잔광은 같은 선두를 뒤따른다.
                var body = Edge(used++, 49, profile.x, tint);
                var rim = Edge(used++, 49, profile.x * .31f, hot);
                var wake = Edge(used++, 33, profile.x * .14f, tint);
                var tip = Edge(used++, 2, profile.x * .8f, hot);
                for (int j = 0; j <= 48; j++)
                {
                    float t = j / 48f;
                    float a = angle - t * profile.y * Mathf.Deg2Rad;
                    var dir = axis * Mathf.Sin(a) + _actor.transform.forward * Mathf.Cos(a);
                    var head = center + dir * (radius - t * t * profile.x);
                    body.SetPosition(j, head);
                    rim.SetPosition(j, head + dir * (.32f * profile.x * (1f - t)));
                    if (j >= 6 && j <= 38)
                        wake.SetPosition(j - 6, head - dir * profile.x * (.45f + t));
                    if (j == 0)
                    {
                        tip.SetPosition(0, head + dir * profile.x * .5f);
                        tip.SetPosition(1, head - dir * profile.x * 2f);
                    }
                }
            }
            if (_bladeMove?.technique == Kind.Hook)
            {
                for (int i = 0; i < _hooks.Count && used < _edges.Length; i++)
                {
                    var enemy = _hooks[i].Current;
                    if (!enemy || Blocked(center, enemy.transform.position + Vector3.up)) continue;
                    var line = Edge(used++, 31, .055f, Rotation.colors[1]);
                    var end = enemy.transform.position + Vector3.up;
                    line.endWidth = line.startWidth;
                    line.endColor = Rotation.colors[0];
                    for (int j = 0; j <= 30; j++)
                    {
                        float t = j / 30f;
                        float wave = Mathf.Sin((t * 5f + (Now - _moveStart) * 4f) * Mathf.PI * 2f);
                        line.SetPosition(j, Vector3.Lerp(center, end, t)
                            + Vector3.up * (Mathf.Sin(Mathf.PI * t) * (.045f * wave - .12f)));
                    }
                }
            }
            if (_bladeMove?.technique == Kind.Crescent)
            {
                var line = Edge(used++, 33, 0.19f, Rotation.colors[0]);
                for (int i = 0; i <= 32; i++)
                {
                    float t = Mathf.Clamp01((Now - _moveStart) / _bladeMove.duration - i / 90f);
                    line.SetPosition(i, OrbitPoint(t));
                }
            }
            if (_jawRadius > 0 && Now < _jawAt + Rotation.jawSeconds)
            {
                float progress = (Now - _jawAt) / Rotation.jawSeconds;
                Vector3 axis = _jawFalls ? Vector3.down : Vector3.up;
                var root = _jawPoint + Vector3.up * (_jawFalls ? 2.6f - progress : 0f);
                for (int j = -2; j <= 2 && used < _edges.Length; j++)
                {
                    var side = _actor.transform.right * _jawRadius;
                    Vector3 foot = root + side * (j * 0.42f);
                    var line = Edge(used++, 5, .26f, Color.Lerp(Rotation.colors[1], Rotation.colors[0], progress));
                    var height = Mathf.Sin(progress * Mathf.PI) * _jawRadius * 2;
                    for (int i = 0; i < 5; i++)
                    {
                        float t = i * .25f;
                        line.SetPosition(i, foot + axis * (height * t) - side * (j * .12f * t * t));
                    }
                }
            }
            if (_crack != null)
            {
                for (int branch = -1; branch <= 1 && used < _edges.Length; branch++)
                {
                    var dir = Quaternion.AngleAxis(_crack.spreadAngle * branch, Vector3.up) * _crackForward;
                    int count = Mathf.CeilToInt(_length);
                    var line = Edge(used++, count + 1, 0.11f, Rotation.colors[2]);
                    int visible = 0;
                    for (int j = _row - 1; j <= count; j++)
                    {
                        Vector3 at = _crackOrigin + dir * Mathf.Min(_length, j)
                            + Vector3.Cross(Vector3.up, dir) * (.16f * Mathf.Sin(j * 5.3f + branch * 2f));
                        if (!Floor(at, out var ground) || Blocked(_crackOrigin + Vector3.up, ground + Vector3.up)) break;
                        line.SetPosition(visible++, ground + Vector3.up * 0.07f);
                    }
                    line.positionCount = visible;
                }
            }
            for (int i = used; i < _edges.Length; i++) _edges[i].enabled = false;
        }

        private LineRenderer Edge(int slot, int count, float width, Color color)
        {
            var line = _edges[slot];
            line.enabled = true;
            line.positionCount = count;
            line.startWidth = width;
            line.endWidth = 0f;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            return line;
        }
    }
}
