using KinematicCharacterController;
using UnityEngine;

namespace UPlayGround.Animation
{
    /// <summary>애니메이션 평가 뒤 지면 아래로 들어간 발만 들어 올린다. 떠 있는 발은 건드리지 않는다.</summary>
    public struct FootGroundLift
    {
        private const float FadeSpeed = 8f;

        private StrideFoot _left, _right;
        private Transform _hips, _leftAnkle, _rightAnkle, _leftToe, _rightToe;
        private Vector3 _leftHeelSole, _rightHeelSole, _leftToeSole, _rightToeSole;
        private KinematicCharacterMotor _motor;
        private float _weight;

        public bool IsBound => _motor;

        /// <summary>바인드 자세의 발바닥 높이를 발목과 발끝 기준으로 기억한다. 첫 애니메이션 평가 전에 호출한다.</summary>
        public void Bind(Animator rig, float soleHeight)
        {
            this = default;
            _left.Bind(rig, true);
            _right.Bind(rig, false);
            _hips = rig.GetBoneTransform(HumanBodyBones.Hips);
            if (!_left.IsBound || !_right.IsBound || !_hips) return;

            _leftAnkle = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightAnkle = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            _leftToe = _left.Toe;
            _rightToe = _right.Toe;
            float sole = rig.transform.position.y + soleHeight;
            _leftHeelSole = SolePoint(_leftAnkle, sole);
            _rightHeelSole = SolePoint(_rightAnkle, sole);
            _leftToeSole = SolePoint(_leftToe, sole);
            _rightToeSole = SolePoint(_rightToe, sole);
            _motor = rig.GetComponentInParent<KinematicCharacterMotor>();
        }

        /// <summary>두 발이 함께 묻힌 만큼은 골반을 올리고, 한 발만 더 묻힌 만큼은 그 다리를 굽힌다.</summary>
        public void Apply(float maxLift, float deltaTime, bool standing)
        {
            bool grounded = standing && _motor.GroundingStatus.IsStableOnGround;
            _weight = Mathf.MoveTowards(_weight, grounded ? 1f : 0f, FadeSpeed * deltaTime);
            if (_weight <= 0f) return;

            Vector3 normal = grounded ? _motor.GroundingStatus.GroundNormal : Vector3.up;
            CapsuleCollider capsule = _motor.Capsule;
            Vector3 ground = _motor.transform.position + Vector3.up *
                (capsule.center.y - capsule.height * 0.5f - KinematicCharacterMotor.CollisionOffset);
            float left = Mathf.Min(maxLift, Mathf.Max(Depth(_leftAnkle, _leftHeelSole, ground, normal),
                Depth(_leftToe, _leftToeSole, ground, normal))) * _weight;
            float right = Mathf.Min(maxLift, Mathf.Max(Depth(_rightAnkle, _rightHeelSole, ground, normal),
                Depth(_rightToe, _rightToeSole, ground, normal))) * _weight;

            float shared = Mathf.Max(0f, Mathf.Min(left, right));
            if (shared > 0f) _hips.position += Vector3.up * shared;
            if (left > shared) _left.Shift(Vector3.up * (left - shared));
            if (right > shared) _right.Shift(Vector3.up * (right - shared));
        }

        private static Vector3 SolePoint(Transform bone, float height)
        {
            Vector3 point = bone.position;
            point.y = height;
            return bone.InverseTransformPoint(point);
        }

        private static float Depth(Transform bone, Vector3 sole, Vector3 ground, Vector3 normal)
        {
            Vector3 point = bone.TransformPoint(sole);
            return Vector3.Dot(ground - point, normal) / Mathf.Max(0.5f, normal.y);
        }
    }
}
