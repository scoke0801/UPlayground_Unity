using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 액션성 회피 상태.
    /// 짧은 무적 시간 동안 타겟 공격 축에서 벗어난다.
    /// 검증된 경로의 축과 실제 회피 클립의 진행 방향을 일치시킨다.
    /// </summary>
    public class EnemyDodgeState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Dodge;
        public override bool BlocksBehaviorTree => true;
        public override bool GrantsInvincibility => _dodgeTimer < Mathf.Min(_movementDuration,
            _context?.BehaviorData?.combatMovement?.dodgeInvincibilityDuration ?? _movementDuration);
        public override bool SuppressesHitReaction => GrantsInvincibility;
        public override GravityOwnership GravityOwner => GravityOwnership.State;

        private readonly EnemyAIContext _context;
        private readonly EnemyDetection _detection;
        private GameplayTag _motionKey;

        private Vector3 _dodgeDirection;
        private float _dodgeTimer;
        private bool _motionEnded;
        private float _motionLockDuration;
        private float _movementDuration;
        private EnemyEvadeMotion _evade;

        private const float DODGE_DURATION = 0.32f;
        private const float FALLBACK_DODGE_LOCK_DURATION = 0.45f;
        private const float DODGE_SPEED_RATIO = 1.55f;
        private const float WALL_REDIRECT_MIN_DOT = -0.35f;

        /// <summary>
        /// 이 액터가 Dodge 상태를 실행할 수 있는지 — Dodge_F/B/L/R 또는 기본 Dodge 모션이 있어야 한다.
        /// </summary>
        public static bool CanExecute(GameActor actor)
        {
            var animator = actor?.Animator;
            if (animator == null) return false;
            return animator.HasMotion(MotionTags.Dodge_F)
                || animator.HasMotion(MotionTags.Dodge_B)
                || animator.HasMotion(MotionTags.Dodge_L)
                || animator.HasMotion(MotionTags.Dodge_R)
                || animator.HasMotion(MotionTags.Dodge);
        }

        public static bool TryResolveDodgeMotion(
            GameActor actor,
            EnemyAIContext context,
            EnemyDetection detection,
            Vector3 actorPosition,
            out Vector3 dodgeDirection,
            out GameplayTag motionKey)
        {
            dodgeDirection = CalculateDodgeDirection(actor, context, detection, actorPosition);
            return EnemyEvadeMotion.TryChoose(actor, dodgeDirection, out motionKey);
        }

        public EnemyDodgeState(
            ActorMovementController controller,
            EnemyAIContext context,
            EnemyDetection detection,
            Vector3 dodgeDirection,
            GameplayTag motionKey) : base(controller)
        {
            _context = context;
            _detection = detection;
            _dodgeDirection = dodgeDirection.sqrMagnitude > 0.01f
                ? dodgeDirection.normalized
                : -controller.Actor.transform.forward;
            _motionKey = motionKey;
        }

        /// <summary>직접 상태 요청도 실행 직전에 구역과 모션을 다시 확인한다.</summary>
        public bool TryPrepareExecution()
        {
            if (controller is EnemyMovementController movement
                && !movement.TryChooseCombatDodgeDirection(_dodgeDirection, out _dodgeDirection)) return false;
            return EnemyEvadeMotion.TryChoose(gameActor, _dodgeDirection, out _motionKey);
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return fromState is not (ActorStateId.Death or ActorStateId.Grabbed);
        }

        public override bool BlocksExitTo(GameActorState next)
            => next.StateId is ActorStateId.Dodge or ActorStateId.JumpBack or ActorStateId.Retreat
                or ActorStateId.Flank or ActorStateId.Attack or ActorStateId.Counter or ActorStateId.Guard;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _dodgeTimer = 0f;
            _motionEnded = false;
            _movementDuration = Mathf.Max(0.01f, _context?.BehaviorData?.combatMovement?.dodgeMovementDuration ?? DODGE_DURATION);
            _motionLockDuration = FALLBACK_DODGE_LOCK_DURATION;
            if (controller is EnemyMovementController movement && movement.CombatMovementSettings != null)
                movement.NotifyCombatDodgeStarted();

            if (_motionKey != default)
            {
                var duration = gameActor.Animator.GetMotionSetDuration(_motionKey);
                _motionLockDuration = duration > 0f
                    ? Mathf.Max(_movementDuration, duration)
                    : FALLBACK_DODGE_LOCK_DURATION;

                gameActor.Animator.OnMotionSetCompleted += OnDodgeMotionCompleted;
                var speedRatio = _context?.BehaviorData?.combatMovement?.dodgeSpeedRatio ?? DODGE_SPEED_RATIO;
                float travel = EnemyCombatMovementPolicy.DodgeDistance(controller.MaxRunMoveSpeed, speedRatio, _movementDuration);
                _evade.Begin(gameActor.Animator, _motionKey, _dodgeDirection, travel);
                if (gameActor.Animator.PlayMotion(_motionKey, EnemyEvadeMotion.Fade) == null) _motionEnded = true;
            }
            else
            {
                _motionEnded = true;
            }
        }

        public override void OnExit(GameActorState toState)
        {
            gameActor.Animator.OnMotionSetCompleted -= OnDodgeMotionCompleted;
            if (controller is EnemyMovementController movement) movement.NotifyCombatDodgeEnded();
            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            if (ShouldTransitionToAirborne(deltaTime))
            {
                controller.TransitionToState(
                    ActorStateId.Airborne,
                    EnemyAirborneContext.Natural);
                return;
            }

            _dodgeTimer += deltaTime;

            if (_dodgeTimer < _movementDuration)
                return;

            if (!_motionEnded && _dodgeTimer < _motionLockDuration)
                return;

            if (!_detection.HasTarget)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }

            var distance = _detection.DistanceToTarget;
            if (distance <= _context.OptimalCombatDistance)
            {
                controller.TransitionToState(
                    ActorStateId.Circle,
                    new EnemyCircleContext(_context.CircleDuration * 0.5f));
            }
            else
            {
                controller.TransitionToState(
                    ActorStateId.Chase,
                    EnemyChaseContext.Default);
            }
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (!_motionEnded) currentRotation = _evade.Turn(currentRotation, deltaTime);
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (!motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity += controller.Gravity * deltaTime;
                return;
            }

            currentVelocity = _motionEnded ? Vector3.zero :
                _evade.Velocity(gameActor.Animator, motor.TransientRotation, motor.GroundingStatus.GroundNormal, deltaTime);
        }

        public override void OnMovementHit(
            Collider hitCollider,
            Vector3 hitNormal,
            Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            // 뒤늦게 경로에 들어온 장애물로 인해 구르는 중에 반대편으로 튕기지 않게 한다.
            if (!hitStabilityReport.IsStable && Vector3.Dot(_dodgeDirection, hitNormal) < WALL_REDIRECT_MIN_DOT)
                _evade.Stop();
        }

        private static Vector3 CalculateDodgeDirection(
            GameActor actor,
            EnemyAIContext context,
            EnemyDetection detection,
            Vector3 actorPosition)
        {
            if (actor == null || detection == null || !detection.HasTarget)
                return actor != null ? -actor.transform.forward : Vector3.back;

            var toTarget = detection.CurrentTarget.position - actorPosition;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude <= 0.01f)
                return -actor.transform.forward;

            var dirToTarget = toTarget.normalized;
            var away = -dirToTarget;
            var side = Random.value > 0.5f ? 1f : -1f;
            var lateral = Vector3.Cross(Vector3.up, dirToTarget).normalized * side;

            var tooClose = context != null && detection.DistanceToTarget <= context.PersonalSpaceDistance + 0.4f;
            var direction = tooClose
                ? away * 0.75f + lateral * 0.25f
                : lateral * 0.8f + away * 0.2f;

            direction.y = 0f;
            return direction.sqrMagnitude > 0.01f ? direction.normalized : away;
        }

        private void OnDodgeMotionCompleted()
        {
            if (controller.CurrentState == this)
                _motionEnded = true;
        }
    }
}
