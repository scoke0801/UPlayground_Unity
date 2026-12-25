using UnityEngine;
using UPlayGround.Dialogue;

namespace UPlayGround.Components
{
    /// <summary>머리 애니메이션을 보존하고 분리된 두 홍채만 대화 상대 쪽으로 회전한다.</summary>
    [DisallowMultipleComponent]
    public sealed class FaceEyeGaze : MonoBehaviour
    {
        [SerializeField] private DialogueFaceProfileSO _profile;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _left;
        [SerializeField] private Transform _right;
        [SerializeField] private Quaternion _basis;
        private NpcActor _actor;
        private Vector2 _angles;
        private Quaternion _leftBase, _rightBase, _leftWritten, _rightWritten;
        private bool _applied;

        /// <summary>연출에서 지정한 대상이 없으면 NPC의 대화 대상을 사용한다.</summary>
        public Transform Target { get; set; }

        /// <summary>빌더의 기준 자세에서 본 축과 모델 정면을 맞춘다.</summary>
        public void Configure(DialogueFaceProfileSO profile, Transform head, Transform left, Transform right, Transform model)
        {
            _profile = profile;
            _head = head;
            _left = left;
            _right = right;
            _basis = Quaternion.Inverse(head.rotation) * model.rotation;
        }

        private void OnEnable() => _actor = GetComponentInParent<NpcActor>();

        private void Restore()
        {
            if (!_applied) return;
            if (_left && _left.localRotation == _leftWritten) _left.localRotation = _leftBase;
            if (_right && _right.localRotation == _rightWritten) _right.localRotation = _rightBase;
            _applied = false;
        }

        private void LateUpdate()
        {
            Restore();
            if (!_profile || !_head || !_left || !_right) return;
            var target = Target ? Target : _actor ? _actor.DialogueStageLookTarget : null;
            var frame = _head.rotation * _basis;
            var goal = Vector2.zero;
            if (target)
            {
                var local = Quaternion.Inverse(frame) * (target.position - (_left.position + _right.position) * .5f);
                if (local.z > 0 && local.sqrMagnitude >= _profile.minimumDistance * _profile.minimumDistance)
                {
                    float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                    goal = new Vector2(Mathf.Clamp(pitch, -_profile.eyePitch, _profile.eyePitch),
                        Mathf.Clamp(yaw, -_profile.eyeYaw, _profile.eyeYaw));
                }
            }
            _angles = Vector2.Lerp(_angles, goal, 1f - Mathf.Exp(-_profile.eyeSpeed * Time.deltaTime));
            if (_angles.sqrMagnitude < .0001f) return;
            // 동일한 각도를 써서 근접 대화에서 두 눈이 과도하게 모이지 않게 한다.
            var delta = frame * Quaternion.Euler(_angles.x, _angles.y, 0f) * Quaternion.Inverse(frame);
            _leftBase = _left.localRotation;
            _rightBase = _right.localRotation;
            _left.rotation = delta * _left.rotation;
            _right.rotation = delta * _right.rotation;
            _leftWritten = _left.localRotation;
            _rightWritten = _right.localRotation;
            _applied = true;
        }

        private void OnDisable()
        {
            Restore();
            _angles = Vector2.zero;
            Target = null;
        }
    }
}
