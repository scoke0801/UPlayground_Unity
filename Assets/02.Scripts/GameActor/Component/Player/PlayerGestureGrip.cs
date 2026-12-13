using Animancer;
using KINEMATION.MotionWarping.Runtime.Core;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>제자리 조작 중 골반을 고정하고 손을 잡는 프레임에만 팔 길이를 보정한다.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerGestureGrip : MonoBehaviour
    {
        [Tooltip("넓은 소매의 첫 관절과 다음 관절. 일반 의상은 비워 둔다.")]
        [SerializeField] private Transform _leftCuff, _leftEdge, _rightCuff, _rightEdge;
        private Quaternion _leftRest, _rightRest;

        private struct Arm
        {
            private Transform _shoulder, _upper, _lower, _hand, _finger;
            private float _length;
            private Vector3 _wrist;
            private Quaternion _rotation;
            private float _weight;

            public Arm(Animator animator, bool right)
            {
                this = default;
                _shoulder = animator.GetBoneTransform(right ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder);
                _upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                _lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                _hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                _finger = animator.GetBoneTransform(right ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
                if (_upper && _lower && _hand)
                    _length = Vector3.Distance(_upper.position, _lower.position) + Vector3.Distance(_lower.position, _hand.position);
            }

            public void Prepare(Vector3 grip, float weight, float limit)
            {
                _weight = _length > 0 && _finger ? Mathf.Clamp01(weight) : 0f;
                if (_weight <= 0f) return;
                _wrist = grip - (_finger.position - _hand.position) * .55f;
                _rotation = _hand.rotation;
                if (_shoulder) _shoulder.rotation = Reach(_shoulder, limit) * _shoulder.rotation;
            }

            // 팔 길이를 늘리지 않고, 부족한 거리만큼 상위 관절을 회전시킨다.
            public Quaternion Reach(Transform joint, float limit)
            {
                if (_weight <= 0 || (_wrist - _upper.position).sqrMagnitude <= _length * _length)
                    return Quaternion.identity;
                Vector3 arm = _upper.position - joint.position;
                Vector3 target = _wrist - joint.position;
                float divisor = 2f * arm.magnitude * target.magnitude;
                if (divisor < 1e-6f) return Quaternion.identity;
                float cos = (arm.sqrMagnitude + target.sqrMagnitude - _length * _length) / divisor;
                float angle = Vector3.Angle(arm, target) - Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;
                return Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(arm, target),
                    Mathf.Clamp(angle, 0f, limit) * _weight);
            }

            public void Solve()
            {
                if (_weight <= 0f) return;
                TwoBoneIk.SolveTwoBoneIK(_upper, _lower, _hand, (_wrist, _rotation),
                    hint: null, targetWeight: _weight, hintWeight: 0f);
            }
        }

        private Arm _right, _left;
        private Transform _pivot;
        private InteractionGestureSO _gesture;
        private AnimancerState _motion;
        private Transform _hips, _spine;
        private Vector3 _stance;
        private Quaternion _facing;
        private bool _planted;

        public void Bind(Animator animator, Transform pivot, InteractionGestureSO gesture, AnimancerState motion)
        {
            _right = new Arm(animator, true);
            _left = new Arm(animator, false);
            _pivot = pivot;
            _gesture = gesture;
            _motion = motion;
            if (_leftCuff) _leftRest = _leftCuff.localRotation;
            if (_rightCuff) _rightRest = _rightCuff.localRotation;
            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _planted = false;
            enabled = true;
        }

        public void Unbind()
        {
            if (_gesture && _gesture.HasDrive)
            {
                if (_leftCuff) _leftCuff.localRotation = _leftRest;
                if (_rightCuff) _rightCuff.localRotation = _rightRest;
            }
            enabled = false;
            _pivot = null;
            _gesture = null;
            _motion = null;
        }

        // 휴머노이드와 발 IK가 관절을 모두 쓴 뒤 실제 화면에 남을 팔 자세를 보정한다.
        private void LateUpdate()
        {
            if (!_pivot || !_gesture || _motion == null || !_motion.IsPlaying) return;
            float time = _motion.Time;
            // 모델마다 다른 중심 질량 보정으로 제자리 클립의 골반이 흔들린다.
            // 전환이 끝난 자세를 모델 기준으로 보존해 KCC의 접근 이동은 그대로 허용한다.
            if (_hips && time >= _gesture.fadeSeconds)
            {
                if (!_planted)
                {
                    _stance = _hips.localPosition;
                    _facing = _hips.localRotation;
                    _planted = true;
                }
                _hips.SetLocalPositionAndRotation(_stance, _facing);
            }
            if (!_gesture.HasDrive) return;
            // FBX 축척과 무관하게 미터 단위로 저작한 오프셋을 회전시킨다.
            float elapsed = time - _gesture.ContactTime;
            bool turning = elapsed >= 0 && elapsed <= _gesture.DriveDuration;
            PrepareHand(ref _right, _gesture.rightGrip, _gesture.rightHold.Evaluate(time), turning);
            PrepareHand(ref _left, _gesture.leftGrip, _gesture.leftHold.Evaluate(time), turning);
            if (_spine)
            {
                var lean = _right.Reach(_spine, _gesture.spineLimit) * _left.Reach(_spine, _gesture.spineLimit);
                _spine.rotation = Quaternion.RotateTowards(Quaternion.identity, lean, _gesture.spineLimit) * _spine.rotation;
            }
            _right.Solve();
            _left.Solve();
            if (!_leftCuff && !_rightCuff) return;
            float blend = Mathf.Min(time, _gesture.clip.length - time) / Mathf.Max(Mathf.Epsilon, _gesture.ContactTime);
            float limit = _gesture.sleeveLimit * Mathf.SmoothStep(0f, 1f, blend);
            Vector3 down = _gesture.sleeveDirection;
            Drape(_rightCuff, _rightEdge, _rightRest, down, limit);
            down.x = -down.x;
            Drape(_leftCuff, _leftEdge, _leftRest, down, limit);
        }

        private void PrepareHand(ref Arm arm, Vector3 grip, float hold, bool turning)
        {
            // 다시 잡는 구간에서는 손을 축 바깥과 몸 쪽으로 빼고, 진입과 종료는 원본 모션에 맡긴다.
            if (turning && grip.sqrMagnitude > 0f && hold < 1f)
            {
                Vector3 radial = new Vector3(grip.x, 0f, grip.z).normalized;
                Vector2 offset = _gesture.regripOffset;
                grip += (radial * offset.x - Vector3.up * offset.y) * (1f - Mathf.Clamp01(hold));
                hold = 1f;
            }
            arm.Prepare(_pivot.position + _pivot.rotation * grip, hold, _gesture.shoulderLimit);
        }

        private void Drape(Transform cuff, Transform edge, Quaternion rest, Vector3 direction, float limit)
        {
            if (!cuff || !edge) return;
            // 손을 다시 잡을 때도 소매가 회전축으로 휘말리지 않게 한다. 프레임 간 회전을 누적하지 않는다.
            cuff.localRotation = rest;
            Quaternion turn = Quaternion.FromToRotation(edge.position - cuff.position, transform.TransformDirection(direction));
            cuff.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, limit) * cuff.rotation;
        }
    }
}
