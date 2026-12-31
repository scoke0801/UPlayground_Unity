using KINEMATION.MotionWarping.Runtime.Core;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Components
{
    /// <summary>장착한 무기에 손가락을 감고 파지 방식에 맞춰 손목과 팔을 정렬한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(400)]
    public sealed class WeaponHandPose : MonoBehaviour
    {
        private static readonly string LocomotionPrefix = MotionTags.Locomotion.TagName + ".";

        [System.Serializable]
        private struct Finger
        {
            public Transform bone;
            public Quaternion rotation;
            public Quaternion relaxedRotation;
        }

        [System.Serializable]
        private struct FingerRoot
        {
            public Transform bone;
            public Vector3 position;
        }

        [SerializeField] private ParentConstraint _socket;
        [SerializeField] private Renderer _blade;
        [Tooltip("양손에 각각 무기를 쥐는 경우에만 보조 무기의 소켓과 렌더러를 지정한다.")]
        [SerializeField] private ParentConstraint _supportSocket;
        [SerializeField] private Renderer _supportBlade;
        [SerializeField] private Renderer _sheath;
        [SerializeField] private Transform _grip;
        [SerializeField] private Transform _hand;
        [SerializeField] private Vector3 _palm;
        [SerializeField] private Vector3 _wrist;
        [SerializeField] private Quaternion _rotation;
        [SerializeField] private float _holdDistance, _releaseDistance;
        [Tooltip("맨손일 때 고정 손 자세 대신 클립에서 손가락을 움직이는 모션 세트입니다.")]
        [SerializeField] private MotionSetAsset[] _fingerAnimationMotions = System.Array.Empty<MotionSetAsset>();
        [SerializeField] private FingerRoot[] _fingerRoots = System.Array.Empty<FingerRoot>();
        [SerializeField] private Finger[] _mainFingers, _supportFingers;
        [Tooltip("양손으로 계속 잡는 무기의 손목 기준점. 두 기준점을 모두 지정하면 양팔의 도달 범위를 함께 맞춘다.")]
        [SerializeField] private Transform _mainWristTarget, _supportWristTarget;
        private PlayerEquipment _equipment;
        private ActorAnimator _animator;
        private bool _hasSolved;
        private Quaternion _lastSolvedRotation;
        private Pose _mainGrip, _supportGrip;

        private void Awake()
        {
            _equipment = GetComponent<PlayerEquipment>();
            _animator = GetComponent<ActorAnimator>();
        }

        private void OnDisable() => _hasSolved = false;

        private void LateUpdate()
        {
            // 휴머노이드가 원본 아바타의 손가락 간격을 복원하므로 비무장 때도 착의 손에 맞춘다.
            foreach (var root in _fingerRoots)
                root.bone.localPosition = root.position;

            if (_supportSocket && _supportBlade)
            {
                // 쌍수 무기는 손목을 서로 구속하지 않고 각 손에서 무기가 사라지는 만큼 손을 편다.
                bool relax = IsFreeHandMotion();
                UpdateSingleGrip(_socket, _blade, _mainFingers, _equipment ? _equipment.MainWeaponDissolveAmount : 0f, relax);
                UpdateSingleGrip(_supportSocket, _supportBlade, _supportFingers, _equipment ? _equipment.SubWeaponDissolveAmount : 0f, relax);
                return;
            }

            bool attached = _blade && _blade.enabled && _blade.gameObject.activeInHierarchy &&
                            _socket && _socket.isActiveAndEnabled && _socket.constraintActive && _socket.sourceCount > 0;
            if (_mainWristTarget && _supportWristTarget)
            {
                UpdateTwoHandedGrip(attached ? _socket.GetSource(0) : default);
                return;
            }

            if (!attached) return;
            var source = _socket.GetSource(0);
            if (source.weight <= 0f) return;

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

        private static void UpdateSingleGrip(ParentConstraint socket, Renderer blade, Finger[] fingers,
            float dissolve, bool relax)
        {
            float hold = 0f;
            if (blade && blade.enabled && blade.gameObject.activeInHierarchy &&
                socket && socket.isActiveAndEnabled && socket.constraintActive && socket.sourceCount > 0)
            {
                var source = socket.GetSource(0);
                if (source.sourceTransform)
                    hold = socket.weight * source.weight * Mathf.SmoothStep(1f, 0f, dissolve);
            }

            if (hold > 0f || relax)
                PoseFingers(fingers, hold, relax);
        }

        private void UpdateTwoHandedGrip(ConstraintSource source)
        {
            // 내장 무기는 사라지는 동안에도 손 소켓 가중치가 1이다. 실제 디졸브와 양손을 함께 푼다.
            float hold = 0f;
            if (source.sourceTransform && source.weight >= 1f && _socket.weight >= 1f && _hand && _grip)
            {
                float dissolve = _equipment ? _equipment.MainWeaponDissolveAmount : 0f;
                hold = Mathf.SmoothStep(1f, 0f, dissolve);
            }

            if (hold <= 0f)
                _hasSolved = false;
            else if (_hasSolved && hold < 1f && _equipment && !_equipment.IsMainWeaponEquipped &&
                     _animator && _animator.PlayingSlot == MotionTags.Idle)
                ReleaseToIdle(source.sourceTransform, hold);
            else
                FitBothHands(source.sourceTransform, hold);

            // 도구 사용과 대사 동작은 모션 자체의 손짓을 유지한다.
            bool relax = hold < 1f && IsFreeHandMotion();
            if (!relax && hold <= 0f) return;
            PoseFingers(_mainFingers, hold, relax);
            PoseFingers(_supportFingers, hold, relax);
        }

        private bool IsFreeHandMotion()
        {
            if (!_animator) return true;
            if (_animator.IsExternalPreviewActive) return false;
            // 같은 이동 슬롯이라도 장착 상태에 따라 실제 모션과 손가락 보정이 달라진다.
            var motion = _animator.CurrentMotionAsset;
            if (motion && System.Array.IndexOf(_fingerAnimationMotions, motion) >= 0) return false;
            var slot = _animator.PlayingSlot;
            return slot != MotionTags.Walk_Carry &&
                   slot.TagName?.StartsWith(LocomotionPrefix, System.StringComparison.Ordinal) == true;
        }

        private static void PoseFingers(Finger[] fingers, float hold, bool relax)
        {
            // 각 손은 엄지부터 손가락별 세 마디 순이다. 검지가 펴질 때 엄지가 먼저 비켜난다.
            float thumbHold = hold * hold * hold * hold;
            for (int i = 0; i < fingers.Length; i++)
            {
                ref readonly var finger = ref fingers[i];
                if (hold >= 1f)
                {
                    finger.bone.localRotation = finger.rotation;
                    continue;
                }
                // 아직 맨손 자세가 없는 장착본은 영 쿼터니언 대신 원래 모션으로 돌아간다.
                var open = finger.relaxedRotation;
                if (!relax || Quaternion.Dot(open, open) == 0f) open = finger.bone.localRotation;
                finger.bone.localRotation = hold <= 0f ? open :
                    Quaternion.Slerp(open, finger.rotation, i < 3 ? thumbHold : hold);
            }
        }

        private void FitBothHands(Transform mainHand, float hold)
        {
            // 수동 Animator 평가에서도 이번 프레임의 손목을 기준으로 잡는다.
            // 애니메이션이 정지된 프레임에 직전 IK 회전을 다시 누적하지 않는다.
            var weapon = _socket.transform;
            if (_hasSolved && mainHand.localRotation == _lastSolvedRotation)
            {
                AlignWeapon(mainHand);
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

            weapon.position += offset * hold;
            TwoBoneIk.SolveTwoBoneIK(mainHand.parent.parent, mainHand.parent, mainHand,
                (main + offset, _mainWristTarget.rotation), null, hold, 0f);
            TwoBoneIk.SolveTwoBoneIK(_hand.parent.parent, _hand.parent, _hand,
                (support + offset, _supportWristTarget.rotation), null, hold, 0f);
            _lastSolvedRotation = mainHand.localRotation;
            _mainGrip = LocalGrip(mainHand);
            _supportGrip = LocalGrip(_hand);
            // 전투 자세에서 몸을 일으키는 동안 보조 손도 어깨를 따라 올라온다.
            _supportGrip.position.y -= transform.InverseTransformPoint(_hand.parent.parent.position).y;
            _hasSolved = true;
        }

        private Pose LocalGrip(Transform wrist) => new(
            transform.InverseTransformPoint(wrist.position), Quaternion.Inverse(transform.rotation) * wrist.rotation);

        private void AlignWeapon(Transform mainHand)
        {
            var weapon = _socket.transform;
            weapon.rotation = mainHand.rotation * Quaternion.Inverse(_mainWristTarget.rotation) * weapon.rotation;
            weapon.position += mainHand.position - _mainWristTarget.position;
        }

        private void ReleaseToIdle(Transform mainHand, float hold)
        {
            // 사라지는 무기가 내려간 주 손을 따라가면 반대쪽 손목이 허리를 가로지른다.
            // 마지막 파지에서 현재 대기 자세까지 몸 둘레를 따라 손을 편다.
            if (mainHand.localRotation.Equals(_lastSolvedRotation))
            {
                AlignWeapon(mainHand);
                return;
            }
            var support = _supportGrip;
            support.position.y += transform.InverseTransformPoint(_hand.parent.parent.position).y;
            ReleaseWrist(mainHand, _mainGrip, hold, false);
            ReleaseWrist(_hand, support, hold, true);
            AlignWeapon(mainHand);
            _lastSolvedRotation = mainHand.localRotation;
        }

        private void ReleaseWrist(Transform wrist, Pose grip, float hold, bool crossesBody)
        {
            var idle = LocalGrip(wrist);
            float height = Mathf.Lerp(idle.position.y, grip.position.y, hold);
            idle.position.y = grip.position.y = 0f;
            Vector3 arc = Vector3.Slerp(idle.position, grip.position, hold);
            if (crossesBody)
            {
                // 양손을 벌리는 중간에 이동 폭에 비례해 소매와 허리끈을 비켜 간다.
                float span = Vector3.Distance(idle.position, grip.position);
                arc += arc.normalized * (span * hold * (1f - hold));
            }
            arc.y = height;
            var rotation = transform.rotation * Quaternion.Slerp(idle.rotation, grip.rotation, hold);
            TwoBoneIk.SolveTwoBoneIK(wrist.parent.parent, wrist.parent, wrist,
                (transform.TransformPoint(arc), rotation), null, 1f, 0f);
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
