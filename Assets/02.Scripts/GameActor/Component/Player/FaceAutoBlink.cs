using UnityEngine;
using UPlayGround.Dialogue;

namespace UPlayGround.Components
{
    /// <summary>대화 밖에서도 활성 얼굴의 눈을 깜빡인다. 명시적인 눈 표정이 우선한다.</summary>
    [DisallowMultipleComponent]
    public sealed class FaceAutoBlink : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer _face;
        [SerializeField] private DialogueFaceProfileSO _profile;
        private readonly DialogueFaceBinding _binding = new();
        private int[] _eyeShapes;

        /// <summary>빌더에서 얼굴과 깜빡임 설정을 연결한다.</summary>
        public void Configure(SkinnedMeshRenderer face, DialogueFaceProfileSO profile)
        {
            _face = face;
            _profile = profile;
        }

        private void Awake()
        {
            if (!_face || !_face.sharedMesh || !_profile) { enabled = false; return; }
            _binding.profile = _profile;
            _binding.eyelids = _face;
            _binding.head = _face.rootBone ? _face.rootBone : transform;
            _binding.Initialize(transform);
            var mesh = _face.sharedMesh;
            var indices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < mesh.blendShapeCount; i++)
                if (mesh.GetBlendShapeName(i).StartsWith("Eye_", System.StringComparison.Ordinal))
                    indices.Add(i);
            _eyeShapes = indices.ToArray();
        }

        private void LateUpdate()
        {
            _binding.Restore();
            if (!_face || !_face.enabled) return;
            foreach (int index in _eyeShapes)
                if (_face.GetBlendShapeWeight(index) > 0.001f) { _binding.Clear(); return; }
            _binding.Apply(null, false, true, false, Time.deltaTime);
        }

        private void OnDisable() => _binding.Clear();
    }
}
