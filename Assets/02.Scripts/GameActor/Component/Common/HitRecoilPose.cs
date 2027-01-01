using UnityEngine;
using UPlayGround.Data.Combat;

namespace UPlayGround.Components
{
    /// <summary>
    /// 맞은 방향으로 상체를 튕겼다 되돌리는 절차적 피격 자세. 상태를 바꾸지 않아 이동과 공격이 끊기지 않는다.
    /// 부위 렉돌(실행 순서 500)과 관절 보정(510)이 끝난 자세에 겹친다. 먼저 겹치면 빠른 흔들림이 물리 관절을 때려
    /// 몸이 맞은 방향과 다르게 크게 꺾인다. 흔들림이 끝나면 스스로 꺼진다.
    /// </summary>
    [DefaultExecutionOrder(520)]
    [DisallowMultipleComponent]
    public sealed class HitRecoilPose : MonoBehaviour
    {
        [Tooltip("휴머노이드가 아닌 몬스터만 지정한다. 골반 쪽부터 가슴 쪽 순서. 비어 있으면 휴머노이드 척추를 쓴다.")]
        [SerializeField] private Transform[] _spineBones = System.Array.Empty<Transform>();
        [Tooltip("휴머노이드가 아닌 몬스터의 머리 본. 없으면 비워 둔다.")]
        [SerializeField] private Transform _headBone;

        private GameActor _actor;
        private SpinePoseRig _rig;
        private HitRecoilSpring _spring;
        private Vector2 _tremor;
        private float _tremorStart, _tremorDuration;
        private CombatReactionPolicySO.HitRecoilRule _rule;
        private Quaternion[] _sourceRotations;
        private Quaternion[] _writtenRotations;
        private bool _hasWritten;

        public bool IsBound => _rig != null;
        public Vector2 CurrentAngle => _spring.Angle;

        // 프리팹에 미리 붙인 컴포넌트도 첫 피격 전에는 돌지 않아야 한다.
        private void Awake() => enabled = false;

        /// <summary>액터의 본을 찾는다. 지정한 본도 휴머노이드 척추도 없으면 false를 반환하고 아무 일도 하지 않는다.</summary>
        public bool TryBind(GameActor actor, Animator animator)
        {
            _actor = actor;
            _rig = _spineBones.Length > 0
                ? SpinePoseRig.FromBones(transform, _spineBones, _headBone)
                : SpinePoseRig.FromHumanoid(animator);
            enabled = false;
            if (_rig == null) return false;

            int count = _rig.Spine.Length + (_rig.Head != null ? 1 : 0);
            _sourceRotations = new Quaternion[count];
            _writtenRotations = new Quaternion[count];
            return true;
        }

        /// <summary>월드 방향 direction으로 상체를 튕긴다.</summary>
        public void Play(CombatReactionPolicySO.HitRecoilRule rule, Vector3 direction, float peakDegrees,
            float tremorSeconds = 0f, float tremorRatio = 0f)
        {
            if (_rig == null || rule == null || peakDegrees <= 0f) return;
            _rule = rule;
            Vector2 push = new Vector2(direction.x, direction.z);
            _tremor = new Vector2(-push.y, push.x).normalized * (peakDegrees * tremorRatio);
            _tremorStart = Time.unscaledTime;
            _tremorDuration = tremorSeconds;
            _spring.Kick(push, peakDegrees, rule.maximumDegrees, rule.stiffness, rule.damping);
            enabled = true;
        }

        /// <summary>남은 흔들림을 버리고 다음 피격까지 꺼 둔다.</summary>
        private void Stop()
        {
            _spring.Reset();
            enabled = false;
        }

        private void OnDisable() => _hasWritten = false;

        private void LateUpdate()
        {
            // 대표 강타의 전역 감속과 피격자의 정지가 겹쳐도 상체는 충돌 순간부터 움직인다.
            float dt = Time.deltaTime;
            if (_actor != null && dt > 0f)
                dt = Mathf.Lerp(Time.unscaledDeltaTime * _rule.hitStopRate, dt, _actor.LocalTimeScale);
            _spring.Step(dt, _rule.maximumDegrees, _rule.stiffness, _rule.damping);
            RestoreUnwrittenBones();
            // 충격 직후 한 주기만 타격 축과 직각으로 떤다. 루트와 충돌체는 건드리지 않는다.
            float t = _tremorDuration > 0f ? Mathf.Clamp01((Time.unscaledTime - _tremorStart) / _tremorDuration) : 1f;
            if (_spring.IsSettled && t >= 1f)
            {
                Stop();
                return;
            }

            Transform[] spine = _rig.Spine;
            Vector2 angle = _spring.Angle;
            if (t < 1f) angle += _tremor * (Mathf.Cos(t * 2f * Mathf.PI) * (1f - t));
            Vector2 share = Vector2.ClampMagnitude(angle, _rule.maximumDegrees) / spine.Length;
            for (int i = 0; i < spine.Length; i++)
                Rotate(spine[i], share, i);
            if (_rig.Head != null)
                Rotate(_rig.Head, Vector2.ClampMagnitude(-_spring.Velocity * _rule.headLagSeconds, _rule.maximumDegrees), spine.Length);
            _hasWritten = true;
            _rig.SyncFollowConstraints();
        }

        /// <summary>화면 밖이라 애니메이션이 본을 다시 쓰지 않은 프레임에는 지난 프레임의 회전이 남아 있다. 겹치기 전에 원래 자세로 되돌린다.</summary>
        private void RestoreUnwrittenBones()
        {
            if (!_hasWritten) return;
            Transform[] spine = _rig.Spine;
            for (int i = 0; i < _writtenRotations.Length; i++)
            {
                Transform bone = i < spine.Length ? spine[i] : _rig.Head;
                if (bone.localRotation == _writtenRotations[i])
                    bone.localRotation = _sourceRotations[i];
            }
        }

        private void Rotate(Transform bone, Vector2 lean, int index)
        {
            _sourceRotations[index] = bone.localRotation;
            float degrees = lean.magnitude;
            if (degrees > 0.001f)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, new Vector3(lean.x, 0f, lean.y) / degrees);
                bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
            }
            _writtenRotations[index] = bone.localRotation;
        }
    }
}
