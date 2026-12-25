using KINEMATION.MotionWarping.Runtime.Core;
using UnityEngine;
using UnityEngine.Animations;

namespace UPlayGround.Components
{
    /// <summary>장착한 무기에 손가락을 감고 양손 동작에서만 보조 팔을 손잡이에 맞춘다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(400)]
    public sealed class WeaponHandPose : MonoBehaviour
    {
        [System.Serializable]
        private struct Finger
        {
            public Transform bone;
            public Quaternion rotation;
        }

        [System.Serializable]
        private struct FingerRoot
        {
            public Transform bone;
            public Vector3 position;
        }

        [SerializeField] private ParentConstraint _socket;
        [SerializeField] private Renderer _blade;
        [SerializeField] private Renderer _sheath;
        [SerializeField] private Transform _grip;
        [SerializeField] private Transform _hand;
        [SerializeField] private Vector3 _palm;
        [SerializeField] private Vector3 _wrist;
        [SerializeField] private Quaternion _rotation;
        [SerializeField] private float _holdDistance, _releaseDistance;
        [SerializeField] private FingerRoot[] _fingerRoots = System.Array.Empty<FingerRoot>();
        [SerializeField] private Finger[] _mainFingers, _supportFingers;

        private void LateUpdate()
        {
            // 휴머노이드가 원본 아바타의 손가락 간격을 복원하므로 비무장 때도 착의 손에 맞춘다.
            foreach (var root in _fingerRoots)
                root.bone.localPosition = root.position;

            if (!_blade || !_blade.enabled || !_blade.gameObject.activeInHierarchy ||
                !_socket || !_socket.constraintActive || _socket.sourceCount == 0 ||
                _socket.GetSource(0).weight <= 0f) return;

            Close(_mainFingers, 1f);
            // 발도·납도 중에는 칼집을 따라가는 손을 원본 모션이 제어한다.
            if (!_hand || !_grip || (_sheath && _sheath.enabled)) return;
            float distance = Vector3.Distance(_hand.TransformPoint(_palm), _grip.position);
            if (distance >= _releaseDistance) return;
            float weight = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_holdDistance, _releaseDistance, distance));
            var lower = _hand.parent;
            TwoBoneIk.SolveTwoBoneIK(lower.parent, lower, _hand,
                (_grip.TransformPoint(_wrist), _grip.rotation * _rotation),
                hint: null, targetWeight: weight, hintWeight: 0f);
            Close(_supportFingers, weight);
        }

        private static void Close(Finger[] fingers, float weight)
        {
            foreach (var finger in fingers)
                finger.bone.localRotation = Quaternion.Slerp(finger.bone.localRotation, finger.rotation, weight);
        }
    }
}
