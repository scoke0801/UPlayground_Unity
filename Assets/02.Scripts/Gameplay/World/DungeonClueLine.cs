using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>장치 상태를 월드 공간의 발광 선으로 표시한다.</summary>
    internal sealed class DungeonClueLine
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private readonly LineRenderer _line;
        private readonly MaterialPropertyBlock _properties = new();

        public DungeonClueLine(Transform owner, string name, DungeonMechanismFeedbackSO feedback)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(owner, false);
            _line = marker.AddComponent<LineRenderer>();
            _line.sharedMaterial = feedback.clueMaterial;
            _line.widthMultiplier = feedback.clueWidth;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.enabled = false;
        }

        public void Begin(int points, Color color)
        {
            _line.positionCount = points;
            _properties.SetColor(BaseColor, color);
            _line.SetPropertyBlock(_properties);
            _line.enabled = true;
        }

        public void Point(int index, Vector3 position) => _line.SetPosition(index, position);

        public void Segment(Vector3 from, Vector3 to, Color color)
        {
            Begin(2, color);
            Point(0, from);
            Point(1, to);
        }

        public void Polygon(Vector3 center, Vector3 right, Vector3 up, float radius, int sides, Color color,
            float fraction = 1f, float startAngle = 0f)
        {
            Begin(sides + 1, color);
            for (int i = 0; i <= sides; i++)
            {
                float angle = startAngle + i * (2f * Mathf.PI * fraction / sides);
                Point(i, center + radius * (right * Mathf.Sin(angle) + up * Mathf.Cos(angle)));
            }
        }

        public void Hide() => _line.enabled = false;
    }
}
