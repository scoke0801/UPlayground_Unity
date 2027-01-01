using UnityEngine;
using Kind = UPlayGround.Data.Event.WeaponTechniqueEvent.Kind;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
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
            // 수레바퀴의 공중 궤적은 모션이 그린다. 지상 회전의 날빛을 발밑에 겹치지 않는다.
            if (!Rotating && Breath >= 1 && (_bladeMove == null || _bladeMove.technique == Kind.Roll) && _crack == null)
            {
                HideRotation();
                return;
            }
            if (!_artRoot || !_artRoot.gameObject.activeSelf || _artRoot.parent != _actor.transform) EnsureRotationView();
            int used = 0;
            Vector3 center = _actor.transform.position + Vector3.up;
            if (RotationLevel > 0)
            {
                int k = RotationLevel - 1;
                float angle = _turnTime * Mathf.PI * 2 / Rotation.periods[k];
                Vector2 profile = Rotation.bladeProfiles != null && k < Rotation.bladeProfiles.Length
                    ? Rotation.bladeProfiles[k] : new Vector2(.16f, 150f);
                float radius = Rotation.radii[k];
                Vector3 axis = _actor.transform.right;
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
            if (_crack != null)
            {
                var profile = Rotation.fissureProfile;
                float heat = Mathf.InverseLerp(_crackStart, _crackStart + _crack.delay, Now);
                var color = Color.Lerp(Rotation.colors[2], Rotation.colors[0], heat);
                for (int branch = -1; branch <= 1 && used < _edges.Length; branch++)
                {
                    var dir = Quaternion.AngleAxis(_crack.spreadAngle * branch, Vector3.up) * _crackForward;
                    var side = Vector3.Cross(Vector3.up, dir);
                    int count = Mathf.CeilToInt(_length);
                    var line = Edge(used++, count * 2 + 1, profile.x, color);
                    line.endColor = Rotation.colors[2];
                    int visible = 0;
                    Vector3 previous = default;
                    for (int j = _row - 1; j <= count; j++)
                    {
                        Vector3 at = _crackOrigin + dir * Mathf.Min(_length, j);
                        if (!Floor(at, out var ground) || Blocked(_crackOrigin + Vector3.up, ground + Vector3.up)) break;
                        ground += Vector3.up * profile.z;
                        // 중간점만 옆으로 꺾어 각 파열 위치와 균열이 만난다. 열이 지나가도 남은 굴곡은 고정된다.
                        if (visible > 0)
                            line.SetPosition(visible++, (previous + ground) * .5f +
                                side * (profile.y * Mathf.Sin(j * 2.4f + branch * 2f)));
                        line.SetPosition(visible++, ground);
                        previous = ground;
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
