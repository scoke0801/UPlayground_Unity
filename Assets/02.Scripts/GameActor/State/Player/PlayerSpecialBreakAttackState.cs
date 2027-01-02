using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.State
{
    public class PlayerSpecialBreakAttackState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.SpecialBreakAttack;
        protected override ActorStateTag StateTagsCore => ActorStateTag.Combat;

        private const float DEFAULT_DURATION = 1.2f;
        private const float DEFAULT_DAMAGE = 400f;
        // 폴백은 임팩트 모션 이벤트가 끝내 발화하지 않을 때를 위한 백스톱이므로
        // duration에 근접한 늦은 시각으로 잡아 이벤트가 항상 우선되게 한다.
        private const float DEFAULT_FALLBACK_HIT_TIME = 1.0f;
        private const float DEFAULT_START_DISTANCE = 1.5f;
        private const float DEFAULT_SLIDE_DURATION = 0.25f;
        private const float DEFAULT_MAX_SLIDE_SPEED = 18f;

        // 처형(FinishAttack)과 동일하게, break 공격 중 주변 적의 AI를 정지시키는 반경
        private const float FREEZE_RADIUS = 15f;

        private readonly Transform _target;
        private MonsterActor _targetMonster;
        private SpecialBreakAttackAsset _attackData;
        private bool _applied;
        private MotionWarpController.ApproachWarp _approach;
        private MonsterBreakGauge _lockedGauge;
        private ulong _sequence;
        private float _windup, _arrival, _nextEcho;
        private bool _linked;
        private SpecialBreakAttackAsset.RangedShot _shot;
        private Transform _muzzle;
        private IParticleEffectService _pool;
        private ParticleSystem _shotFx;
        private bool _released;
        private Vector3 _shotPosition;
        public bool IsDashing { get; private set; }
        // 교대 잔상은 발사 이벤트를 즉시 피해로 해석하므로 착탄까지 원래 공격자가 소유한다.
        public bool IsTransitionLocked => IsDashing || (_shot != null && !_applied);
        public override bool GrantsInvincibility => IsDashing && _attackData.linkDash.invincible;
        private float _remainingDuration;
        private float _elapsedTime;
        private Vector3 _targetPosition;
        private bool _isSliding;
        private bool _cameraSequenceStarted;
        private readonly List<IEnemyAIController> _frozenEnemyControllers = new List<IEnemyAIController>();

        public PlayerSpecialBreakAttackState(ActorMovementController controller, Transform target) : base(controller)
        {
            _target = target;
        }

        public override bool CanTransitionState(ActorStateId fromState) => fromState is ActorStateId.Death or ActorStateId.Hit or ActorStateId.Grabbed;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _targetMonster = _target != null
                ? _target.GetComponent<MonsterActor>() ?? _target.GetComponentInParent<MonsterActor>()
                : null;

            if (_targetMonster == null
                || !_targetMonster.CanTakeDamage()
                || _targetMonster.BreakGauge == null
                || !_targetMonster.BreakGauge.IsExposed)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }

            var combat = playerActor.GetCombat();
            combat?.RefreshCombatState();
            _attackData = combat?.SpecialBreakAttackData;
            _shot = combat?.BreakShot;
            _linked = combat != null && combat.IsLinkedBreak(_targetMonster);
            if (_shot != null || _linked)
            {
                var gauge = _targetMonster.BreakGauge;
                _sequence = gauge.ExposureSequence;
                if (!combat.CanReachBreak(_targetMonster) || !gauge.TryLockExposure(_sequence))
                {
                    Finish();
                    return;
                }
                _lockedGauge = gauge;
            }
            if (_linked && _shot == null)
            {
                IsDashing = true;
                var dash = _attackData.linkDash;
                _windup = dash.anticipation;
                float distance = Vector3.ProjectOnPlane(_target.position - playerActor.transform.position, Vector3.up).magnitude;
                _approach = controller.MotionWarp.BeginApproach(_target, StartDistance,
                    dash.TravelTime(distance - StartDistance), dash.progress);
                playerActor.GetPlayerEquipment()?.SetMainWeaponDrawn(true);
                FaceTarget();
                var animator = playerActor.Animator;
                var key = animator.HasMotion(MotionTags.Dash_F) ? MotionTags.Dash_F : MotionTags.Dash;
                animator.PlayMotion(key, .05f);
                FreezeSurroundingEnemies();
                return;
            }
            controller.MotionWarp?.ClearTarget();
            FreezeSurroundingEnemies();
            BeginAttack(_shot == null);
        }

        private void BeginAttack(bool slide)
        {
            playerActor.GetCombat()?.SetupSpecialBreakAttackData(_attackData, _targetMonster);

            _elapsedTime = 0f;
            _remainingDuration = Duration;
            _applied = false;
            _cameraSequenceStarted = false;

            playerActor.GetPlayerEquipment()?.SetMainWeaponDrawn(true);
            FaceTarget();
            if (slide) PrepareSlideTarget();
            if (_shot != null)
            {
                // 왼손 소켓을 별도로 등록하지 않은 활 모델도 손의 실제 시위 높이를 따른다.
                if (!playerActor.TryGetSocket(_shot.socket, out _muzzle)
                    && _shot.socket == ActorSocketType.LeftHand
                    && playerActor.Animator.GetAnimator is { isHuman: true } rig)
                    _muzzle = rig.GetBoneTransform(HumanBodyBones.LeftHand);
                Services.TryGet(out _pool);
                PlayShotFx(_shot.focus, MuzzlePosition);
            }
            PlayCameraSequence();

            var targetController = _targetMonster.GetComponent<ActorMovementController>();
            targetController?.TransitionToState(
                new EnemySpecialBreakVictimState(
                    targetController,
                    Duration,
                    playerActor.transform,
                    VictimKnockbackDistance,
                    VictimKnockbackDuration,
                    VictimMaxKnockbackSpeed));

            var animState = playerActor.Animator.PlayMotion(GetMotionKey(), 0.15f);
            if (animState != null && _shot == null)
                animState.OwnedEvents.OnEnd = Finish;
        }

        public override void OnExit(GameActorState toState)
        {
            if (_cameraSequenceStarted && _attackData?.cameraProfile != null)
                CameraManager.Instance.StopCameraSnapshotSequence(_attackData.cameraProfile);

            if (_lockedGauge) _lockedGauge.UnlockExposure(_sequence);
            StopShotFx(true);
            if (IsDashing) CameraManager.Instance.SetApproachFeedback(null, 0);
            IsDashing = false;
            UnfreezeSurroundingEnemies();

            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            if (IsTransitionLocked && !HasLockedTarget())
            {
                Finish();
                return;
            }
            if (IsDashing)
            {
                var dash = _attackData.linkDash;
                if (_windup > 0)
                {
                    _windup = Mathf.Max(0, _windup - deltaTime);
                    return;
                }
                float t = _approach.Elapsed / _approach.Duration;
                float peak = Mathf.Sin(t * Mathf.PI);
                CameraManager.Instance.SetApproachFeedback(dash.followDelay, dash.fov * peak, dash.speedLines * peak);
                if (t < 1)
                {
                    if (_approach.Elapsed >= _nextEcho)
                    {
                        playerActor.ShowDashAfterimage();
                        _nextEcho += dash.echoInterval;
                    }
                    return;
                }
                _arrival += deltaTime;
                if (_arrival < dash.arrivalPause) return;
                Vector3 delta = _target.position - motor.TransientPosition;
                if (Mathf.Abs(delta.y) > dash.height || Vector3.ProjectOnPlane(delta, Vector3.up).magnitude
                    > StartDistance + dash.tolerance || !motor.GroundingStatus.IsStableOnGround
                    || Physics.Linecast(motor.TransientPosition + Vector3.up, _target.position + Vector3.up,
                        playerActor.GetCombat().BreakObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    Finish();
                    return;
                }
                IsDashing = false;
                CameraManager.Instance.SetApproachFeedback(null, 0);
                BeginAttack(false);
                return;
            }
            _elapsedTime += deltaTime;

            if (!_applied && !_released && _elapsedTime >= FallbackHitTime)
                TriggerAttack();

            if (_shot != null && !_applied)
            {
                if (_released) AdvanceShot(deltaTime);
                else if (_shotFx) _shotFx.transform.position = MuzzlePosition;
            }

            _remainingDuration -= deltaTime;
            if (_remainingDuration <= 0f)
                Finish();
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_targetMonster == null)
            {
                currentRotation = currentRotation.normalized;
                return;
            }

            Vector3 dir = _targetMonster.transform.position - gameActor.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                currentRotation = Quaternion.LookRotation(dir.normalized).normalized;
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (_shot != null)
            {
                currentVelocity = motor.GroundingStatus.IsStableOnGround
                    ? Vector3.zero : Vector3.Project(currentVelocity, motor.CharacterUp);
                return;
            }
            if (IsDashing)
            {
                currentVelocity = _windup > 0 ? Vector3.zero : _approach.Step(motor.TransientPosition, deltaTime);
                return;
            }
            if (_isSliding && _targetMonster != null)
            {
                Vector3 toTarget = _targetPosition - gameActor.transform.position;
                toTarget.y = 0f;

                if (toTarget.sqrMagnitude > 0.0025f && _elapsedTime < SlideDuration)
                {
                    float speed = Mathf.Clamp(toTarget.magnitude * 12f, 0f, MaxSlideSpeed);
                    currentVelocity = toTarget.normalized * speed;
                    return;
                }

                _isSliding = false;
            }

            if (!motor.GroundingStatus.IsStableOnGround) return;
            currentVelocity = Vector3.Lerp(
                currentVelocity,
                Vector3.zero,
                1f - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
        }

        public void ApplySpecialBreakAttackFromMotionEvent()
        {
            TriggerAttack();
        }

        private bool HasLockedTarget() =>
            _targetMonster && _targetMonster.isActiveAndEnabled && _targetMonster.IsAlive()
            && _lockedGauge && _lockedGauge.ExposureLocked && _lockedGauge.ExposureSequence == _sequence;

        private Vector3 MuzzlePosition => _muzzle && _shot.socket == ActorSocketType.Weapon
            ? _muzzle.TransformPoint(_shot.offset)
            : (_muzzle ? _muzzle.position : playerActor.transform.position + Vector3.up)
                + playerActor.transform.TransformDirection(_shot.offset);

        private void TriggerAttack()
        {
            if (IsDashing || _released || _applied) return;
            if (_shot == null)
            {
                ApplySpecialBreakAttack();
                return;
            }
            if (!HasLockedTarget()) return;
            _released = true;
            StopShotFx(true);
            _shotPosition = MuzzlePosition;
            PlayShotFx(_shot.flight, _shotPosition);
        }

        private void AdvanceShot(float deltaTime)
        {
            // 탄은 시각 효과만 담당한다. 모션 이벤트와 시간 예비 경로 모두 이 지점에서 한 번만 판정한다.
            var aim = _targetMonster.BreakAimPoint;
            float distance = Vector3.Distance(_shotPosition, aim);
            float step = Mathf.Max(_shot.speed, distance / Mathf.Max(_remainingDuration, .001f)) * deltaTime;
            var next = Vector3.MoveTowards(_shotPosition, aim, step);
            if (Physics.Linecast(_shotPosition, next, playerActor.GetCombat().BreakObstacleMask,
                QueryTriggerInteraction.Ignore))
            {
                Finish();
                return;
            }
            _shotPosition = next;
            if (_shotFx) _shotFx.transform.position = next;
            if (next != aim) return;
            StopShotFx(false);
            ApplySpecialBreakAttack();
        }

        private void PlayShotFx(GameObject prefab, Vector3 position)
        {
            if (!prefab || _pool == null) return;
            _shotFx = _pool.RentParticles(prefab, 2);
            if (!_shotFx) return;
            _shotFx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Vector3 direction = _targetMonster.BreakAimPoint - position;
            _shotFx.transform.SetPositionAndRotation(position, direction.sqrMagnitude > .001f
                ? Quaternion.LookRotation(direction) : playerActor.transform.rotation);
            _shotFx.Play(true);
        }

        private void StopShotFx(bool clear)
        {
            if (_shotFx) _pool.ReturnParticles(_shotFx, clear);
            _shotFx = null;
        }

        private void ApplySpecialBreakAttack()
        {
            // 모션 이벤트와 폴백 타이머가 동일 임팩트를 중복 적용하는 것을 차단.
            if (IsDashing || _applied) return;
            _applied = true;
            if (_targetMonster == null || !_targetMonster.IsAlive()) return;

            _targetMonster.OnTakeSpecialBreakAttack(
                playerActor,
                Damage,
                _shot?.contact);

            var feedback = _linked ? _attackData.linkDash : null;
            CombatFeedbackDispatcher.ApplyPlayerSpecialBreakImpactFeedback(
                playerActor,
                _targetMonster,
                _shot != null ? _shotPosition : _targetMonster.transform.position,
                feedback?.impactStop ?? HitStopDuration,
                HitStopScale,
                feedback?.globalStop ?? GlobalHitStopDuration,
                GlobalHitStopScale,
                CameraShakeKey,
                feedback?.punch ?? CameraPunchStrength,
                feedback?.punchDuration ?? CameraPunchDuration);
            // 전역 정지가 먼저 풀리면 남은 시간 동안 약한 슬로만 유지된다.
            if (feedback != null)
                ActorSvc.Combat?.ExecuteHitStop(feedback.slowDuration, feedback.slowScale);
        }

        private void FaceTarget()
        {
            if (_targetMonster == null) return;
            Vector3 dir = _targetMonster.transform.position - playerActor.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                playerActor.transform.rotation = Quaternion.LookRotation(dir.normalized);
        }

        private GameplayTag GetMotionKey() =>
            _attackData != null && _attackData.motionSlot.IsValid()
                ? _attackData.motionSlot
                : MotionTags.BreakAttack;

        private void PrepareSlideTarget()
        {
            if (_targetMonster == null) return;

            Vector3 dirFromTarget = playerActor.transform.position - _targetMonster.transform.position;
            dirFromTarget.y = 0f;
            if (dirFromTarget.sqrMagnitude <= 0.001f)
                dirFromTarget = -_targetMonster.transform.forward;

            _targetPosition = _targetMonster.transform.position + dirFromTarget.normalized * StartDistance;
            _isSliding = true;
        }

        private void PlayCameraSequence()
        {
            if (_attackData?.cameraProfile == null)
                return;

            _cameraSequenceStarted = CameraManager.Instance.PushCameraSnapshotSequence(
                _attackData.cameraProfile,
                CameraSnapshotActorReference.ActivePlayer(ActorSocketType.Center),
                new CameraSnapshotActorReference
                {
                    enabled = true,
                    useActivePlayerWhenEmpty = false,
                    actorIdType = ActorIdType.None,
                    actorId = _targetMonster != null ? _targetMonster.ActorId : string.Empty,
                    socketType = ActorSocketType.Center
                });
        }

        private void Finish()
        {
            // 상태 이탈 뒤 이전 AnimancerState의 OnEnd가 늦게 도착할 수 있다.
            // 이 인스턴스가 여전히 현재 상태일 때만 후속 상태를 선택한다.
            if (controller.CurrentState != this)
                return;

            if (playerController.HasMoveInput())
                controller.TransitionToState(ActorStateId.GroundMove);
            else
                controller.TransitionToState(ActorStateId.Idle);
        }

        /// <summary>
        /// 처형(FinishAttack)과 동일하게 주변 적의 AI를 정지시킨다.
        /// 단, break 타겟 몬스터는 EnemySpecialBreakVictimState로 별도 연출 중이므로 제외한다
        /// (Freeze 시 EnemyIdleState로 강제 전환되어 피격 연출이 덮어써짐).
        /// </summary>
        private void FreezeSurroundingEnemies()
        {
            var combat = playerActor.GetCombat();
            if (combat == null)
                return;

            combat.FillEnemyAIControllersInRadius(FREEZE_RADIUS, _frozenEnemyControllers, _target.position);

            var targetController = _targetMonster != null ? _targetMonster.AIController : null;
            for (int i = _frozenEnemyControllers.Count - 1; i >= 0; i--)
            {
                var brain = _frozenEnemyControllers[i];
                if (!IsValidAIController(brain) || ReferenceEquals(brain, targetController))
                {
                    _frozenEnemyControllers.RemoveAt(i);
                    continue;
                }

                brain.Freeze();
            }
        }

        private void UnfreezeSurroundingEnemies()
        {
            foreach (var brain in _frozenEnemyControllers)
            {
                if (IsValidAIController(brain))
                    brain.Unfreeze();
            }
            _frozenEnemyControllers.Clear();
        }

        private static bool IsValidAIController(IEnemyAIController controller)
        {
            return controller is UnityEngine.Object unityObject && unityObject != null;
        }

        private float Duration => _attackData != null ? Mathf.Max(0.1f, _attackData.duration) : DEFAULT_DURATION;
        private float FallbackHitTime => _attackData != null ? Mathf.Max(0f, _attackData.fallbackHitTime) : DEFAULT_FALLBACK_HIT_TIME;
        private float Damage => _attackData != null ? Mathf.Max(0f, _attackData.damage) : DEFAULT_DAMAGE;
        private float HitStopDuration => _attackData != null ? Mathf.Max(0f, _attackData.hitStopDuration) : 0.08f;
        private float StartDistance => _attackData != null ? Mathf.Max(0f, _attackData.startDistance) : DEFAULT_START_DISTANCE;
        private float SlideDuration => _attackData != null ? Mathf.Max(0f, _attackData.slideDuration) : DEFAULT_SLIDE_DURATION;
        private float MaxSlideSpeed => _attackData != null ? Mathf.Max(0f, _attackData.maxSlideSpeed) : DEFAULT_MAX_SLIDE_SPEED;
        private float VictimKnockbackDistance => _attackData != null ? Mathf.Max(0f, _attackData.victimKnockbackDistance) : 0.75f;
        private float VictimKnockbackDuration => _attackData != null ? Mathf.Max(0f, _attackData.victimKnockbackDuration) : 0.18f;
        private float VictimMaxKnockbackSpeed => _attackData != null ? Mathf.Max(0f, _attackData.victimMaxKnockbackSpeed) : 7f;
        private float HitStopScale => _attackData != null ? Mathf.Clamp(_attackData.hitStopScale, 0.001f, 1f) : 0.01f;
        private float GlobalHitStopDuration => _attackData != null ? Mathf.Max(0f, _attackData.globalHitStopDuration) : 0.055f;
        private float GlobalHitStopScale => _attackData != null ? Mathf.Clamp(_attackData.globalHitStopScale, 0.001f, 1f) : 0.02f;
        private UPlayGround.Data.Path.CameraShakeIdType CameraShakeKey => _attackData != null ? _attackData.cameraShakeKey : UPlayGround.Data.Path.CameraShakeIdType.CriticalHit;
        private float CameraPunchStrength => _attackData != null ? Mathf.Max(0f, _attackData.cameraPunchStrength) : 0.26f;
        private float CameraPunchDuration => _attackData != null ? Mathf.Max(0f, _attackData.cameraPunchDuration) : 0.16f;
    }
}
