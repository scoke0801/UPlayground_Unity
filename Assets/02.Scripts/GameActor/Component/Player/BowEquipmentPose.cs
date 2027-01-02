using System;
using KINEMATION.MotionWarping.Runtime.Core;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Event;

namespace UPlayGround.Components
{
    /// <summary>활의 시위와 장전 화살만 구동한다. 투사체 생성과 판정은 공용 발사 이벤트가 담당한다.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(120)]
    public sealed class BowEquipmentPose : MonoBehaviour
    {
        [Serializable]
        public struct GripJoint
        {
            public Transform joint;
            [Tooltip("스킨 본이 관절마다 분리된 경우 손바닥 또는 앞 마디를 기준으로 삼는다.")]
            public Transform reference;
            public Vector3 position;
            public Quaternion rotation;
            [NonSerialized] public Vector3 previousPosition;
            [NonSerialized] public Quaternion previous;
            [NonSerialized] public bool applied;
        }

        [SerializeField] private Transform _stringCenter;
        [Tooltip("시위를 거는 손가락 사이. 로컬 앞쪽은 화살 방향, 위쪽은 검지 방향이다.")]
        [SerializeField] private Transform _pinch;
        [SerializeField] private Transform _arrowRest;
        [SerializeField] private Transform _arrow;
        [SerializeField] private Renderer _arrowRenderer;
        [SerializeField] private Renderer _bowRenderer;
        [SerializeField] private float _shaftLength;
        [SerializeField] private GripJoint[] _grip = Array.Empty<GripJoint>();
        [SerializeField] private GripJoint[] _drawingHand = Array.Empty<GripJoint>();

        [SerializeField] private Transform _upperArm;
        [SerializeField] private Transform _forearm;
        [SerializeField] private Transform _hand;
        [SerializeField] private bool _alignForwardShots = true;
        private ActorAnimator _motion;
        private Vector3 _restString;
        private Vector3 _slotPosition;
        private Quaternion _slotRotation;
        private Vector3 _slotScale;
        private bool _hasBind;
        private bool _equipped = true;
        private bool _drawing;
        private bool _aimApplied;
        private Quaternion _upperBefore, _forearmBefore, _handBefore;
        private Quaternion _upperAfter, _forearmAfter, _handAfter;

        private void OnEnable()
        {
            _motion = GetComponentInParent<ActorAnimator>();
            Bind();
        }

        private bool Bind()
        {
            if (_hasBind) return true;
            if (!_stringCenter || !_pinch || !_arrowRest || !_arrow || !_arrowRenderer || !_bowRenderer || _shaftLength <= 0f)
                return false;

            _restString = _stringCenter.localPosition;
            _slotPosition = _arrow.localPosition;
            _slotRotation = _arrow.localRotation;
            _slotScale = _arrow.localScale;
            _hasBind = true;
            return true;
        }

        /// <summary>장착 해제나 교체 중 남아 있는 장전 상태를 청소한다.</summary>
        public void SetEquipped(bool equipped)
        {
            _equipped = equipped;
            if (!Bind()) return;
            _bowRenderer.enabled = equipped;
            if (!equipped) ResetEquipment();
        }

        private void OnDisable()
        {
            if (_hasBind) ResetEquipment();
        }

        private void LateUpdate()
        {
            bool playing = _motion && _motion.IsPlayingMotionSet;
            EvaluatePose(playing ? _motion.CurrentMotionSet : null, playing ? _motion.CurrentEvaluatedMotionSetTime : 0f);
        }

        /// <summary>공용 모션의 발사 직전 구간에서만 화살을 꺼내고 오른손에 시위를 연결한다.</summary>
        public void EvaluatePose(MotionSet set, float time)
        {
            if (!Bind()) return;
            RestoreAim();
            if (!_equipped || !_bowRenderer.enabled)
            {
                ResetEquipment();
                return;
            }

            ApplyGrip(_grip);
            float weight = 0f;
            bool released = false;
            float aim = 0f;
            float wrist = 0f;
            if (set != null)
            {
                EvaluateTrack(set, set.globalEvents, time, ref weight, ref released, ref aim, ref wrist);
                if (set.motions != null)
                    for (int i = 0; i < set.motions.Count; ++i)
                        EvaluateTrack(set, set.motions[i]?.events, time, ref weight, ref released, ref aim, ref wrist);
            }

            if ((aim > 0f || wrist > 0f) && _alignForwardShots && _upperArm && _forearm && _hand)
                AlignForwardShot(aim, wrist);

            if (weight <= 0f)
            {
                ResetArrow();
                _arrowRenderer.enabled = !released;
                return;
            }

            _drawing = true;
            _arrowRenderer.enabled = true;
            ApplyGrip(_drawingHand);
            Vector3 rest = _stringCenter.parent.TransformPoint(_restString);
            Vector3 pin = _pinch.position;
            _stringCenter.position = Vector3.Lerp(rest, pin, weight);
            // 화살통의 비균일 배율까지 역변환해야 메시의 뒤끝이 시위에서 떨어지지 않는다.
            // 슬롯 원점은 촉이고, 로컬 +Y 방향으로 화살 길이만큼 떨어진 곳이 뒤끝이다.
            Vector3 axis = _arrowRest.position - _stringCenter.position;
            if (axis.sqrMagnitude < 0.000001f) return;
            Transform socket = _arrow.parent;
            Vector3 forward = socket.InverseTransformVector(axis.normalized);
            Quaternion drawn = Quaternion.FromToRotation(_slotRotation * Vector3.up, -forward) * _slotRotation;
            Vector3 tip = socket.InverseTransformPoint(_stringCenter.position) + forward * _shaftLength;
            // 화살통 없이 배율 0으로 수납하는 화살은 캐릭터 발밑에서 날아오지 않게 시위 위에서 펼친다.
            if (_slotScale == Vector3.zero)
            {
                _arrow.localScale = new Vector3(weight, forward.magnitude, weight);
                _arrow.SetLocalPositionAndRotation(tip, drawn);
                return;
            }
            Vector3 scale = _slotScale;
            scale.y = Mathf.Lerp(scale.y, forward.magnitude, weight);
            _arrow.localScale = scale;
            _arrow.SetLocalPositionAndRotation(Vector3.Lerp(_slotPosition, tip, weight),
                Quaternion.Slerp(_slotRotation, drawn, weight));
        }

        private void AlignForwardShot(float weight, float wrist)
        {
            // 공용 전방 발사와 같은 수평축을 쓴다. 표적을 추적하는 발사는 별도 조준 계층에 맡긴다.
            Vector3 axis = Vector3.ProjectOnPlane(_motion ? _motion.transform.forward : transform.forward, Vector3.up);
            if (axis.sqrMagnitude < 0.000001f) return;
            axis.Normalize();
            _upperBefore = _upperArm.localRotation;
            _forearmBefore = _forearm.localRotation;
            _handBefore = _hand.localRotation;
            if (wrist > 0f)
            {
                // 손등이 위를 보는 원본 자세에서 손목을 돌려 검지와 중지가 시위 위아래를 감싸게 한다.
                var grip = Quaternion.LookRotation(axis, Vector3.up) * Quaternion.Inverse(_pinch.rotation) * _hand.rotation;
                _hand.rotation = Quaternion.Slerp(_hand.rotation, grip, wrist);
            }
            Vector3 offset = _arrowRest.position - _pinch.position;
            float length = Vector3.Dot(offset, axis);
            if (length > 0f && weight > 0f)
            {
                Vector3 target = _hand.position + offset - axis * Mathf.Min(length, _shaftLength);
                TwoBoneIk.SolveTwoBoneIK(_upperArm, _forearm, _hand, (target, _hand.rotation),
                    hint: null, targetWeight: weight, hintWeight: 0f);
            }
            _upperAfter = _upperArm.localRotation;
            _forearmAfter = _forearm.localRotation;
            _handAfter = _hand.localRotation;
            _aimApplied = true;
        }

        private void RestoreAim()
        {
            if (!_aimApplied) return;
            _aimApplied = false;
            // 같은 자세를 재평가할 때만 IK를 되돌린다. 새로 평가된 애니메이션은 보존한다.
            if (_upperArm.localRotation != _upperAfter || _forearm.localRotation != _forearmAfter ||
                _hand.localRotation != _handAfter) return;
            _upperArm.localRotation = _upperBefore;
            _forearm.localRotation = _forearmBefore;
            _hand.localRotation = _handBefore;
        }

        private static void EvaluateTrack(MotionSet set, List<MotionEventBase> events, float time,
            ref float weight, ref bool released, ref float aim, ref float wrist)
        {
            if (events == null) return;
            for (int i = 0; i < events.Count; ++i)
            {
                if (events[i] is SpecialBreakAttackEvent release && release.bowAimBlendIn > 0f)
                {
                    // 브레이크는 장전할 때 손목을 먼저 세우고, 시위를 놓는 프레임부터 손목만 부드럽게 푼다.
                    if (!MotionTimelineResolver.TryGetEventGlobalRange(set, release, out float fire, out _)) continue;
                    float nock = Mathf.Max(0f, fire - release.bowAimBlendIn);
                    float grip = WeaponAimMath.EvaluateWindow(time, nock, fire, nock, release.bowAimBlendOut);
                    wrist = Mathf.Max(wrist, grip);
                    aim = Mathf.Max(aim, WeaponAimMath.EvaluateWindow(time, fire, fire,
                        release.bowAimBlendIn, release.bowAimBlendOut));
                    if (time < fire) weight = Mathf.Max(weight, grip);
                    else released = true;
                    continue;
                }

                if (!(events[i] is SpawnProjectileEvent shot) ||
                    !MotionTimelineResolver.TryGetEventGlobalRange(set, shot, out float start, out _)) continue;
                if (shot.UsesWeaponAimPose && shot.targetMode == ProjectileTargetMode.Forward)
                {
                    float influence = WeaponAimMath.EvaluateWindow(time, start, start,
                        shot.weaponAimBlendIn, shot.weaponAimBlendOut);
                    aim = Mathf.Max(aim, influence);
                }
                if (time >= start)
                {
                    released = true;
                    continue;
                }

                // 조준 구간 진입 전에 장전을 마쳐 발사 직전에도 손과 시위가 일치한다.
                float lead = Mathf.Min(shot.weaponAimBlendIn, start * 0.5f);
                if (lead <= 0f) continue;
                float t = Mathf.InverseLerp(start - 2f * lead, start - lead, time);
                weight = Mathf.Max(weight, Mathf.SmoothStep(0f, 1f, t));
            }
        }

        private static void ApplyGrip(GripJoint[] joints)
        {
            for (int i = 0; i < joints.Length; ++i)
            {
                ref GripJoint grip = ref joints[i];
                if (!grip.joint) continue;
                // 분리된 스킨 본은 서로 부모가 아니므로 손바닥부터 끝마디까지 파지 자세를 다시 연결한다.
                if (grip.reference)
                {
                    if (!grip.applied)
                    {
                        grip.previousPosition = grip.joint.localPosition;
                        grip.previous = grip.joint.localRotation;
                    }
                    grip.joint.SetPositionAndRotation(grip.reference.TransformPoint(grip.position),
                        grip.reference.rotation * grip.rotation);
                    grip.applied = true;
                    continue;
                }
                if (!grip.applied || grip.joint.localRotation != grip.rotation)
                    grip.previous = grip.joint.localRotation;
                grip.joint.localRotation = grip.rotation;
                grip.applied = true;
            }
        }

        private static void RestoreGrip(GripJoint[] joints)
        {
            for (int i = 0; i < joints.Length; ++i)
            {
                ref GripJoint grip = ref joints[i];
                if (!grip.applied || !grip.joint) continue;
                if (grip.reference)
                    grip.joint.SetLocalPositionAndRotation(grip.previousPosition, grip.previous);
                else if (grip.joint.localRotation == grip.rotation)
                    grip.joint.localRotation = grip.previous;
                grip.applied = false;
            }
        }

        private void ResetEquipment()
        {
            RestoreAim();
            RestoreGrip(_grip);
            ResetArrow();
        }

        private void ResetArrow()
        {
            RestoreGrip(_drawingHand);
            if (_drawing)
            {
                _stringCenter.localPosition = _restString;
                _arrow.SetLocalPositionAndRotation(_slotPosition, _slotRotation);
                _arrow.localScale = _slotScale;
                _drawing = false;
            }
            _arrowRenderer.enabled = true;
        }
    }
}
