using UnityEngine;

namespace UPlayGround.Animation
{
    /// <summary>양팔의 실제 굽힘 각도로 인접한 두 팔꿈치 보정 키를 혼합한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public sealed class ElbowCorrective : MonoBehaviour
    {
        // FBX 키 이름의 숫자는 펴진 팔에서 잰 굽힘 각도다.
        private static readonly int[] Angles = { 45, 90, 120, 145, 155 };

        [System.Serializable]
        private sealed class Arm
        {
            public Transform upper;
            public Transform lower;
            public Transform hand;
            private readonly int[] _indices = new int[Angles.Length];

            /// <summary>메시 교체 시에만 이름으로 키를 찾는다.</summary>
            public bool Bind(Mesh mesh, string prefix)
            {
                if (!upper || !lower || !hand) return false;
                for (int i = 0; i < Angles.Length; i++)
                {
                    _indices[i] = mesh.GetBlendShapeIndex(prefix + Angles[i]);
                    if (_indices[i] < 0) return false;
                }
                return true;
            }

            /// <summary>팔을 비트는 회전은 제외하고 두 뼈 사이의 각도만 사용한다.</summary>
            public void Apply(SkinnedMeshRenderer body, bool reset)
            {
                float angle = reset ? 0f : MeasureFlexion();
                for (int i = 0; i < Angles.Length; i++)
                {
                    float start = i == 0 ? 0 : Angles[i - 1];
                    float mix = Mathf.InverseLerp(start, Angles[i], angle);
                    if (angle > Angles[i] && i + 1 < Angles.Length)
                        mix = 1f - Mathf.InverseLerp(Angles[i], Angles[i + 1], angle);
                    float weight = 100f * mix;
                    if (body.GetBlendShapeWeight(_indices[i]) != weight)
                        body.SetBlendShapeWeight(_indices[i], weight);
                }
            }

            private float MeasureFlexion()
            {
                // 팔을 폈을 때 내적 반올림으로 작은 굽힘이 생기지 않도록 외적도 함께 사용한다.
                Vector3 elbow = lower.position;
                Vector3 arm = elbow - upper.position;
                Vector3 forearm = hand.position - elbow;
                float angle = Mathf.Atan2(Vector3.Cross(arm, forearm).magnitude,
                    Vector3.Dot(arm, forearm)) * Mathf.Rad2Deg;
                return angle < 0.001f ? 0f : angle;
            }
        }

        [SerializeField] private SkinnedMeshRenderer _body;
        [SerializeField] private Arm _left = new Arm();
        [SerializeField] private Arm _right = new Arm();
        private Mesh _mesh;
        private bool _isBound;

        private void OnEnable() => RefreshPose();
        private void LateUpdate() => RefreshPose();

        /// <summary>애니메이션이나 프리뷰가 마지막으로 적용한 자세를 반영한다.</summary>
        public void RefreshPose()
        {
            if (!_body) return;
            Mesh mesh = _body.sharedMesh;
            if (_mesh != mesh)
            {
                _mesh = mesh;
                _isBound = mesh && _left.Bind(mesh, "ElbowLeft") && _right.Bind(mesh, "ElbowRight");
            }
            if (!_isBound || !mesh) return;
            _left.Apply(_body, false);
            _right.Apply(_body, false);
        }

        private void OnDisable()
        {
            if (!_isBound || !_body || !_mesh || _mesh != _body.sharedMesh) return;
            _left.Apply(_body, true);
            _right.Apply(_body, true);
        }
    }
}
