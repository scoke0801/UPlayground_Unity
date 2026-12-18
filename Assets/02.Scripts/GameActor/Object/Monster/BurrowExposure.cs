using KinematicCharacterController;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MonsterActor), typeof(KinematicCharacterMotor))]
    public sealed class BurrowExposure : MonoBehaviour
    {
        [SerializeField] private Collider _neckHurtbox;
        [SerializeField] private GameObject _travelCue;
        [SerializeField] private GameObject _breachSand;
        [SerializeField] private Renderer[] _bodyRenderers;

        private MonsterActor _owner;
        private KinematicCharacterMotor _motor;
        private int _actorLayers;
        private Vector3 _rejectedCenter;
        private float _rejectedRadius;
        private float _retryAfter;
        private float _recoveryEnd;
        private float _staggerUntil;
        private bool _extendedRecovery;
        private bool _surfaced;
        private bool _sandOpen;
        private Vector3 _sandLocalPosition;
        private Quaternion _sandLocalRotation;
        private bool _overlayPlaying;
        private bool _hiddenAtDeath;

        internal bool IsExposed => isActiveAndEnabled && _neckHurtbox != null && _neckHurtbox.enabled;
        internal bool HiddenAtDeath => _hiddenAtDeath;
        /// <summary>노출 피격 판정을 지지하는 본. 렉돌 빌더가 지하 구간을 구분할 때 쓴다.</summary>
        public Transform ExposedBone => _neckHurtbox != null ? _neckHurtbox.transform.parent : null;
        internal bool AllowsCollider(Collider candidate) => candidate == _neckHurtbox;

        private void Awake()
        {
            _owner = GetComponent<MonsterActor>();
            _motor = GetComponent<KinematicCharacterMotor>();
            _actorLayers = LayerMask.GetMask("Player", "Enemy", "Pet", "Npc");
        }

        private void Start()
        {
            // 지면 탐색은 그대로 유지하고 액터끼리만 서로 통과한다.
            _motor.SetCapsuleCollisionsActivation(false);
            _motor.CollidableLayers &= ~_actorLayers;
        }

        internal bool HasBreachSpace(Vector3 center, float radius, int groundLayers,
            float probeHeight, float probeDepth, bool beforeCommit)
        {
            if (!isActiveAndEnabled || radius <= 0f) return false;
            // 같은 자리에서 BT 후보를 여러 번 평가해도 실패한 물리 질의를 반복하지 않는다.
            if (!beforeCommit && Time.time < _retryAfter && radius == _rejectedRadius
                && (center - _rejectedCenter).sqrMagnitude < 0.01f)
                return false;

            int solid = _motor.CollidableLayers & ~_actorLayers;
            int ground = solid & groundLayers & _motor.StableGroundLayers;
            float slope = Mathf.Cos(_motor.MaxStableSlopeAngle * Mathf.Deg2Rad);
            bool HasFloor(Vector3 at, out RaycastHit hit) =>
                Physics.Raycast(at + Vector3.up * probeHeight, Vector3.down, out hit,
                    probeHeight + probeDepth, ground, QueryTriggerInteraction.Ignore) && hit.normal.y >= slope;

            bool HasFootprint()
            {
                if (!HasFloor(transform.position, out var feet) || !HasFloor(center, out var middle))
                    return false;
                float step = _motor.MaxStepHeight;
                if (Mathf.Abs(feet.point.y - transform.position.y) > step ||
                    Mathf.Abs(Vector3.Dot(middle.point - feet.point, feet.normal)) > step)
                    return false;

                // 경사면의 접평면으로부터 허용 단차 이내에서 목 주변 전체가 지지되어야 한다.
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * (Mathf.PI / 4f);
                    Vector3 edge = center + radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    if (!HasFloor(edge, out var floor) ||
                        Mathf.Abs(Vector3.Dot(floor.point - middle.point, middle.normal)) > step)
                        return false;
                }
                // 목이 솟는 공간을 경사면의 법선 쪽으로 띄워 평평한 사구 자체와 겹치지 않게 한다.
                Vector3 lower = middle.point + middle.normal * (radius + Physics.defaultContactOffset);
                return !Physics.CheckCapsule(lower, lower + middle.normal * _motor.Capsule.height,
                    radius, solid, QueryTriggerInteraction.Ignore);
            }

            if (HasFootprint()) return true;
            _rejectedCenter = center;
            _rejectedRadius = radius;
            _retryAfter = Time.time + 0.25f;
            return false;
        }

        private void OnEnable() => ResetBurrow();
        private void OnDisable() => ClearWindows();

        internal void SetWindow(BurrowWindow window, bool open, float endTime = 0f)
        {
            if (open && (!isActiveAndEnabled || _owner == null || !_owner.IsAlive()))
                return;

            switch (window)
            {
                case BurrowWindow.Travel:
                    if (_travelCue != null) _travelCue.SetActive(open);
                    break;
                case BurrowWindow.Recovery:
                    _recoveryEnd = open ? endTime : 0f;
                    if (_neckHurtbox != null) _neckHurtbox.enabled = open;
                    if (!open && _overlayPlaying)
                    {
                        if (_extendedRecovery) _owner.Animator?.ReleaseBasePoseHold();
                        _owner.Animator?.StopUpperBodyOverlay();
                        _overlayPlaying = false;
                    }
                    if (!open)
                    {
                        _staggerUntil = 0f;
                        _extendedRecovery = false;
                    }
                    break;
                case BurrowWindow.Surface:
                    _surfaced = open;
                    break;
                case BurrowWindow.Sand:
                    SetSand(open);
                    break;
            }
        }

        private void SetSand(bool open)
        {
            if (_breachSand != null)
            {
                Transform sand = _breachSand.transform;
                if (open && !_sandOpen)
                {
                    _sandLocalPosition = sand.localPosition;
                    _sandLocalRotation = sand.localRotation;
                    Vector3 anchor = sand.position;
                    float distance = Vector3.ProjectOnPlane(anchor - transform.position, Vector3.up).magnitude;
                    float reach = _motor.MaxStepHeight + distance * Mathf.Tan(_motor.MaxStableSlopeAngle * Mathf.Deg2Rad);
                    Vector3 origin = new Vector3(anchor.x, transform.position.y + reach, anchor.z);
                    int ground = _motor.StableGroundLayers & _motor.CollidableLayers & ~_actorLayers;
                    if (Physics.Raycast(origin, Vector3.down, out var hit, 2f * reach, ground, QueryTriggerInteraction.Ignore))
                        sand.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(sand.up, hit.normal) * sand.rotation);
                }
                _breachSand.SetActive(open);
                if (!open && _sandOpen)
                    sand.SetLocalPositionAndRotation(_sandLocalPosition, _sandLocalRotation);
            }
            _sandOpen = open;
        }

        internal void PlayReaction(bool stagger)
        {
            var animator = _owner.Animator;
            if (animator == null || _owner.ActorTime < _staggerUntil || _extendedRecovery) return;
            if (!animator.TryPlayUpperBodyFlinch(stagger ? MotionTags.Stun : MotionTags.Hit_F, out float duration))
                return;
            _overlayPlaying = true;
            if (!stagger) return;
            _staggerUntil = _owner.ActorTime + duration;
            float timelineRate = animator.MotionTimelineSpeed;
            float remaining = Mathf.Max(0f, _recoveryEnd - animator.CurrentEvaluatedMotionSetTime) / timelineRate;
            if (duration > remaining)
                _extendedRecovery = animator.TryHoldBasePose(duration - remaining);
        }

        internal void HandleDeath()
        {
            // 사망 모션이 지상 자세로 바뀌기 전에 잠복 중이던 본체를 숨긴다.
            if (!_surfaced && !IsExposed)
            {
                SetBodyHidden(true);
                _hiddenAtDeath = true;
            }
            ClearWindows();
        }

        internal void ResetBurrow()
        {
            _retryAfter = 0f;
            ClearWindows();
            if (_hiddenAtDeath)
            {
                SetBodyHidden(false);
                _hiddenAtDeath = false;
            }
        }

        private void ClearWindows()
        {
            SetWindow(BurrowWindow.Travel, false);
            SetWindow(BurrowWindow.Recovery, false);
            _surfaced = false;
            SetSand(false);
        }

        private void SetBodyHidden(bool hidden)
        {
            if (_bodyRenderers == null) return;
            foreach (Renderer body in _bodyRenderers)
                if (body != null) body.forceRenderingOff = hidden;
        }
    }
}
