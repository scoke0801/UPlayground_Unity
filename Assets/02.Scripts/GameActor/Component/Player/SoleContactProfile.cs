using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>신발 메시에서 추출한 발목·발끝 보조 본 기준의 밑창 접점이다.</summary>
    [DisallowMultipleComponent]
    public sealed class SoleContactProfile : MonoBehaviour
    {
        [System.Serializable]
        public struct Foot
        {
            public Transform heel;
            public Transform toe;
            public Vector3[] heelPoints;
            public Vector3[] toePoints;

            private Vector3 _heelRest, _toeRest;
            private bool _raised;

            internal void Bind()
            {
                if (!heel || !toe) return;
                _heelRest = heel.localPosition;
                _toeRest = toe.localPosition;
            }

            internal void Restore()
            {
                if (!_raised) return;
                if (heel) heel.localPosition = _heelRest;
                if (toe) toe.localPosition = _toeRest;
                _raised = false;
            }

            internal void Raise(float height)
            {
                // 발목과 발가락 양쪽에 가중치가 있는 정점도 같은 거리만큼 이동한다.
                heel.position += Vector3.up * height;
                toe.position += Vector3.up * height;
                _raised = true;
            }
        }

        public Foot left;
        public Foot right;

        private void Awake()
        {
            left.Bind();
            right.Bind();
        }

        private void OnDisable() => Restore();

        internal void Restore()
        {
            left.Restore();
            right.Restore();
        }
    }
}
