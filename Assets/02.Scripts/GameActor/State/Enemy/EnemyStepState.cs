using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 짧은 스텝 회피 상태.
    /// Dodge보다 짧고 빠른 방향성 이동으로 압박 라인에서 살짝 빠지거나 옆걸음으로 각을 만든다.
    /// 계산된 방향의 Dash F/B/L/R 모션이 있을 때만 실행한다.
    /// 무적은 부여하지 않고, BT는 차단한다.
    /// </summary>
    public class EnemyStepState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Dash;
        public override bool BlocksBehaviorTree => true;
        public override GravityOwnership GravityOwner => GravityOwnership.State;

        private readonly EnemyAIContext _context;
        private readonly EnemyDetection _detection;
        private GameplayTag _motionKey;
        private EnemyEvadeMotion _evade;

        private readonly Vector3 _stepDirection;
        private float _stepTimer;
        private bool _motionEnded;
        private float _motionLockDuration;
        private float _movementDuration;

        private const float STEP_DURATION = 0.22f;
        private const float FALLBACK_STEP_LOCK_DURATION = 0.32f;
        private const float STEP_SPEED_RATIO = 1.2f;
        private const float WALL_REDIRECT_MIN_DOT = -0.35f;

        public EnemyStepState(
            ActorMovementController controller,
            EnemyAIContext context,
            EnemyDetection detection,
            Vector3 stepDirection,
            GameplayTag motionKey) : base(controller)
        {
            _context = context;
            _detection = detection;
            _stepDirection = stepDirection.sqrMagnitude > 0.01f
                ? stepDirection.normalized
                : -controller.Actor.transform.forward;
            _motionKey = motionKey;
        }

        /// <summary>
        /// 이 액터가 Step 상태를 실행할 수 있는지 — Dash_F/B/L/R 중 하나라도 있어야 한다.
        /// </summary>
        public static bool CanExecute(GameActor actor)
        {
            var animator = actor?.Animator;
            if (animator == null) return false;
            return animator.HasMotion(MotionTags.Dash_F)
                || animator.HasMotion(MotionTags.Dash_B)
                || animator.HasMotion(MotionTags.Dash_L)
                || animator.HasMotion(MotionTags.Dash_R);
        }

        public static bool TryResolveStepMotion(
            GameActor actor,
            EnemyAIContext context,
            EnemyDetection detection,
            Vector3 actorPosition,
            out Vector3 stepDirection,
            out GameplayTag motionKey)
        {
            stepDirection = CalculateStepDirection(actor, context, detection, actorPosition);
            return EnemyEvadeMotion.TryChooseStep(actor, stepDirection, out motionKey);
        }

        internal static float StepDistance(float speed) =>
            EnemyCombatMovementPolicy.DodgeDistance(speed, STEP_SPEED_RATIO, STEP_DURATION);

        internal bool TryPrepareExecution()
        {
            if (controller is EnemyMovementController movement &&
                !movement.CanTravelOnGround(_stepDirection, StepDistance(controller.MaxRunMoveSpeed))) return false;
            return EnemyEvadeMotion.TryChooseStep(gameActor, _stepDirection, out _motionKey);
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return fromState is not (ActorStateId.Death or ActorStateId.Grabbed);
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _stepTimer = 0f;
            _motionEnded = false;
            _movementDuration = STEP_DURATION;
            _motionLockDuration = FALLBACK_STEP_LOCK_DURATION;

            if (_motionKey != default)
            {
                var duration = gameActor.Animator.GetMotionSetDuration(_motionKey);
                _motionLockDuration = duration > 0f
                    ? Mathf.Max(_movementDuration, duration)
                    : FALLBACK_STEP_LOCK_DURATION;

                gameActor.Animator.OnMotionSetCompleted += OnStepMotionCompleted;
                _evade.Begin(gameActor.Animator, _motionKey, _stepDirection, StepDistance(controller.MaxRunMoveSpeed));
                if (gameActor.Animator.PlayMotion(_motionKey, EnemyEvadeMotion.Fade) == null) _motionEnded = true;
            }
            else
            {
                _motionEnded = true;
            }
        }

        public override void OnExit(GameActorState toState)
        {
            gameActor.Animator.OnMotionSetCompleted -= OnStepMotionCompleted;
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

            _stepTimer += deltaTime;

            if (_stepTimer < _movementDuration)
                return;

            if (!_motionEnded && _stepTimer < _motionLockDuration)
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
            if (!hitStabilityReport.IsStable && Vector3.Dot(_stepDirection, hitNormal) < WALL_REDIRECT_MIN_DOT)
                _evade.Stop();
        }

        private static Vector3 CalculateStepDirection(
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
            var side = Random.value > 0.5f ? 1f : -1f;
            var lateral = Vector3.Cross(Vector3.up, dirToTarget).normalized * side;

            // Step은 Dodge보다 측면 비중을 더 키운다 (짧게 옆걸음 위주)
            var tooClose = context != null && detection.DistanceToTarget <= context.PersonalSpaceDistance + 0.4f;
            var away = -dirToTarget;
            var direction = tooClose
                ? away * 0.5f + lateral * 0.5f
                : lateral * 0.9f + away * 0.1f;

            direction.y = 0f;
            return direction.sqrMagnitude > 0.01f ? direction.normalized : lateral;
        }

        private void OnStepMotionCompleted()
        {
            if (controller.CurrentState == this)
                _motionEnded = true;
        }
    }
}
