using KINEMATION.MotionWarping.Runtime.Core;
using UnityEngine;
using UnityEngine.Animations;

namespace UPlayGround.Components
{
    /// <summary>장착한 무기에 손가락을 감고 파지 방식에 맞춰 손목과 팔을 정렬한다.</summary>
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
        [Tooltip("양손으로 계속 잡는 무기의 손목 기준점. 두 기준점을 모두 지정하면 양팔의 도달 범위를 함께 맞춘다.")]
        [SerializeField] private Transform _mainWristTarget, _supportWristTarget;
        private bool _hasSolved;
        private Quaternion _lastSolvedRotation;

        private void OnDisable() => _hasSolved = false;

        private void LateUpdate()
        {
            // 휴머노이드가 원본 아바타의 손가락 간격을 복원하므로 비무장 때도 착의 손에 맞춘다.
            foreach (var root in _fingerRoots)
                root.bone.localPosition = root.position;

            if (!_blade || !_blade.enabled || !_blade.gameObject.activeInHierarchy ||
                !_socket || !_socket.constraintActive || _socket.sourceCount == 0) return;
            var source = _socket.GetSource(0);
            if (source.weight <= 0f) return;

            Close(_mainFingers, 1f);
            // 발도·납도 중에는 칼집을 따라가는 손을 원본 모션이 제어한다.
            if (!_hand || !_grip || (_sheath && _sheath.enabled)) return;
            if (_mainWristTarget && _supportWristTarget)
            {
                if (!source.sourceTransform || source.weight < 1f || _socket.weight < 1f) return;
                FitBothHands(source.sourceTransform);
                Close(_supportFingers, 1f);
                return;
            }
            float distance = Vector3.Distance(_hand.TransformPoint(_palm), _grip.position);
            if (distance >= _releaseDistance) return;
            float weight = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_holdDistance, _releaseDistance, distance));
            var lower = _hand.parent;
            TwoBoneIk.SolveTwoBoneIK(lower.parent, lower, _hand,
                (_grip.TransformPoint(_wrist), _grip.rotation * _rotation),
                hint: null, targetWeight: weight, hintWeight: 0f);
            Close(_supportFingers, weight);
        }

        private void FitBothHands(Transform mainHand)
        {
            // 수동 Animator 평가에서도 이번 프레임의 손목을 기준으로 잡는다.
            // 애니메이션이 정지된 프레임에 직전 IK 회전을 다시 누적하지 않는다.
            var weapon = _socket.transform;
            if (_hasSolved && mainHand.localRotation == _lastSolvedRotation)
            {
                weapon.rotation = mainHand.rotation * Quaternion.Inverse(_mainWristTarget.rotation) * weapon.rotation;
                weapon.position += mainHand.position - _mainWristTarget.position;
            }
            else
            {
                weapon.SetPositionAndRotation(mainHand.position + mainHand.rotation * _socket.GetTranslationOffset(0),
                    mainHand.rotation * Quaternion.Euler(_socket.GetRotationOffset(0)));
            }

            // 제약이 결정한 칼날 방향을 유지하고, 팔이 닿지 않는 거리만큼 두 손과 검을 함께 옮긴다.
            Vector3 main = _mainWristTarget.position;
            Vector3 support = _supportWristTarget.position;
            Vector3 offset = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                Vector3 previous = offset;
                offset += ReachCorrection(_hand, support + offset);
                offset += ReachCorrection(mainHand, main + offset);
                if ((offset - previous).sqrMagnitude < 1e-10f) break;
            }

            weapon.position += offset;
            TwoBoneIk.SolveTwoBoneIK(mainHand.parent.parent, mainHand.parent, mainHand,
                (main + offset, _mainWristTarget.rotation), null, 1f, 0f);
            TwoBoneIk.SolveTwoBoneIK(_hand.parent.parent, _hand.parent, _hand,
                (support + offset, _supportWristTarget.rotation), null, 1f, 0f);
            _lastSolvedRotation = mainHand.localRotation;
            _hasSolved = true;
        }

        private static Vector3 ReachCorrection(Transform hand, Vector3 target)
        {
            Vector3 elbow = hand.parent.position;
            Vector3 shoulder = hand.parent.parent.position;
            float reach = Vector3.Distance(shoulder, elbow) + Vector3.Distance(elbow, hand.position);
            Vector3 delta = target - shoulder;
            return Vector3.ClampMagnitude(delta, reach) - delta;
        }

        private static void Close(Finger[] fingers, float weight)
        {
            foreach (var finger in fingers)
                finger.bone.localRotation = Quaternion.Slerp(finger.bone.localRotation, finger.rotation, weight);
        }
    }
}
