using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Components;
using UPlayGround.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Manager;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 타겟과 너무 붙었거나 압박 루프를 끊어야 할 때 쓰는 후방 점프 또는 지상 회피.
    /// 일반 Retreat보다 빠르게 압박만 끊고 착지 후 BT가 다음 패턴을 고르게 한다.
    /// </summary>
    public class EnemyJumpBackState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.JumpBack;
        public override bool BlocksBehaviorTree => true;
        public override GravityOwnership GravityOwner => GravityOwnership.State;

        private readonly EnemyAIContext _context;
        private readonly EnemyDetection _detection;
        private readonly EnemyTacticalMemory _memory;

        private Vector3 _jumpDirection;
        private float _timer;
        private bool _hasLeftGround;
        private bool _canJumpBack;
        private bool _launchStarted;
        private bool _usesMotionFallback;
        private bool _turnToWalk;
        private GameplayTag _retreatGait;
        private EnemyEvadeMotion _evade;
        internal bool UsesGroundEvade { get; private set; }
        private bool _motionEnded;
        private float _motionLockDuration;
        private float _maxSafeTargetDistance;

        private const float HORIZONTAL_SPEED_RATIO = 1.75f;
        private const float JUMP_SPEED_RATIO = 0.52f;
        private const float WALL_REDIRECT_MIN_DOT = -0.35f;
        private const float LOCK_ON_SAFE_DISTANCE_FALLBACK = 12f;
        private const float TARGET_DISTANCE_SAFETY_MARGIN = 0.75f;
        private const float TARGET_DISTANCE_EXTRA_MARGIN = 1.1f;
        private const float MIN_RETREAT_ROOM = 0.35f;
        private const float MIN_HORIZONTAL_LAUNCH_SPEED = 1.2f;
        private const float HORIZONTAL_DAMPING = 2.2f;
        private const float FALLBACK_RETREAT_DURATION = 0.38f;
        private const float FALLBACK_SPEED_RATIO = 1.25f;
        private const float MOTION_COMPLETION_GRACE = 0.1f;

        public EnemyJumpBackState(
            ActorMovementController controller,
            EnemyAIContext context,
            EnemyDetection detection,
            EnemyTacticalMemory memory = null) : base(controller)
        {
            _context = context;
            _detection = detection;
            _memory = memory;
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return fromState is not (ActorStateId.Death or ActorStateId.Grabbed);
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _timer = 0f;
            _hasLeftGround = false;
            _launchStarted = false;
            _usesMotionFallback = false;
            _motionEnded = false;
            _jumpDirection = CalculateJumpDirection();
            _maxSafeTargetDistance = ResolveMaxSafeTargetDistance();
            float room = RetreatRoom();
            _canJumpBack = room >= MIN_RETREAT_ROOM;
            UsesGroundEvade = _turnToWalk = false;
            _memory?.NotifyRetreated();

            var animator = gameActor.Animator;
            bool groundOnly = animator.MotionSet && animator.MotionSet.groundRetreat;
            if (_canJumpBack && !groundOnly && animator.HasMotion(MotionTags.Jump) && Play(MotionTags.Jump)) return;

            // 일반 구르기는 한 바퀴 돌 공간이 필요하다. 체형에 맞춘 지상 동작은 실제 이동 거리를 재서 고른다.
            if (_canJumpBack && (groundOnly || room >= motor.Capsule.height) &&
                EnemyEvadeMotion.TryChoose(gameActor, _jumpDirection, out var roll) &&
                TryGroundEvade(roll, room, groundOnly)) return;

            // 한 바퀴 구를 자리가 모자라면 같은 축의 짧은 스텝을 먼저 시도한다.
            if (_canJumpBack && (groundOnly || room >= motor.Capsule.radius * 2f) &&
                EnemyEvadeMotion.TryChooseStep(gameActor, _jumpDirection, out var stepKey) &&
                TryGroundEvade(stepKey, groundOnly ? room : Mathf.Min(room, EnemyStepState.StepDistance(controller.MaxRunMoveSpeed)), groundOnly)) return;

            _usesMotionFallback = true;
            _motionLockDuration = FALLBACK_RETREAT_DURATION;
            float step = controller.MaxRunMoveSpeed * FALLBACK_SPEED_RATIO * FALLBACK_RETREAT_DURATION * 0.5f;
            _canJumpBack = _canJumpBack && CanTravel(Mathf.Min(step, room));
            _retreatGait = MotionTags.Idle;
            if (_canJumpBack)
            {
                float meanSpeed = Mathf.Min(step, room) / FALLBACK_RETREAT_DURATION;
                bool run = meanSpeed > controller.MaxWalkMoveSpeed;
                if (animator.TryMeasuredGait(meanSpeed, false, out bool measuredRun)) run = measuredRun;
                _retreatGait = RetreatGait(animator, run, out _turnToWalk);
                _canJumpBack = _retreatGait != MotionTags.Idle;
            }
            animator.PlayMotion(_retreatGait, EnemyEvadeMotion.Fade);
        }

        // 전진 전용 리그의 후진 키는 정방향과 같은 클립일 수 있다.
        internal static GameplayTag RetreatGait(ActorAnimator animator, bool run, out bool turn)
        {
            turn = false;
            if (!animator.MotionSet || !animator.MotionSet.faceTravel)
            {
                if (run && animator.HasMoveClip(MotionTags.Run_B)) return MotionTags.Run_B;
                if (animator.HasMoveClip(MotionTags.Walk_B)) return MotionTags.Walk_B;
                if (animator.HasMoveClip(MotionTags.Run_B)) return MotionTags.Run_B;
            }

            turn = true;
            if (run && animator.HasMoveClip(MotionTags.Run)) return MotionTags.Run;
            if (animator.HasMoveClip(MotionTags.Walk)) return MotionTags.Walk;
            return animator.HasMoveClip(MotionTags.Run) ? MotionTags.Run : MotionTags.Idle;
        }

        private bool TryGroundEvade(GameplayTag key, float room, bool fullTravel)
        {
            float travel = _evade.Begin(gameActor.Animator, key, _jumpDirection, room,
                limitToClip: true, requireFullTravel: fullTravel);
            if (travel <= 0f || !CanTravel(travel)) return false;
            UsesGroundEvade = true;
            if (Play(key)) return true;
            UsesGroundEvade = false;
            return false;
        }

        private bool CanTravel(float distance) =>
            controller is not EnemyMovementController movement || movement.CanTravelOnGround(_jumpDirection, distance);

        private bool Play(GameplayTag key)
        {
            var animator = gameActor.Animator;
            _motionLockDuration = Mathf.Max(FALLBACK_RETREAT_DURATION,
                animator.GetMotionSetDuration(key) + MOTION_COMPLETION_GRACE);
            animator.OnMotionSetCompleted += OnMotionCompleted;
            if (animator.PlayMotion(key, EnemyEvadeMotion.Fade) != null) return true;
            animator.OnMotionSetCompleted -= OnMotionCompleted;
            return false;
        }

        public override void OnExit(GameActorState toState)
        {
            gameActor.Animator.OnMotionSetCompleted -= OnMotionCompleted;

            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            _timer += deltaTime;

            if ((UsesGroundEvade || _usesMotionFallback) && ShouldTransitionToAirborne(deltaTime))
            {
                controller.TransitionToState(ActorStateId.Airborne, EnemyAirborneContext.Natural);
                return;
            }

            // MotionSet 디렉터는 마지막 포즈를 샘플링한 뒤 개별 AnimancerState의
            // OnEnd 전에 속도를 0으로 만들 수 있다. 완료 신호가 유실되더라도
            // 상태가 BT를 영구 차단하지 않도록 재생 길이를 최종 안전장치로 사용한다.
            if (_motionEnded || _timer >= _motionLockDuration)
                ChangeToNextState();
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (UsesGroundEvade)
            {
                currentRotation = _evade.Turn(currentRotation, deltaTime);
                return;
            }
            if (!_canJumpBack || !_turnToWalk && (_detection == null || !_detection.HasTarget)) return;

            var dirToTarget = _turnToWalk ? _jumpDirection : _detection.CurrentTarget.position - motor.TransientPosition;
            dirToTarget.y = 0f;
            if (dirToTarget.sqrMagnitude <= 0.01f)
                return;

            currentRotation = Quaternion.Slerp(
                currentRotation,
                Quaternion.LookRotation(dirToTarget.normalized),
                1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
            currentRotation = currentRotation.normalized;
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (UsesGroundEvade || _usesMotionFallback)
            {
                if (!motor.GroundingStatus.IsStableOnGround)
                {
                    currentVelocity += controller.Gravity * deltaTime;
                    return;
                }
                if (UsesGroundEvade)
                {
                    currentVelocity = _evade.Velocity(gameActor.Animator, motor.TransientRotation,
                        motor.GroundingStatus.GroundNormal, deltaTime);
                }
                else
                {
                    float scale = 1f - Mathf.Clamp01(_timer / FALLBACK_RETREAT_DURATION);
                    float speed = Mathf.Min(controller.MaxRunMoveSpeed * FALLBACK_SPEED_RATIO * scale,
                        2f * RetreatRoom() / Mathf.Max(deltaTime, FALLBACK_RETREAT_DURATION - _timer));
                    if (!_canJumpBack || (_turnToWalk && Vector3.Dot(motor.TransientRotation * Vector3.forward, _jumpDirection) < 0.9f))
                        speed = 0f;
                    currentVelocity = motor.GetDirectionTangentToSurface(_jumpDirection, motor.GroundingStatus.GroundNormal) * speed;
                }
                currentVelocity = LimitTravel(currentVelocity, deltaTime);
                if (_usesMotionFallback && _retreatGait != MotionTags.Idle)
                {
                    float reference = EnemyLocomotionHelper.IsRunning(_retreatGait)
                        ? controller.MaxRunMoveSpeed : controller.MaxWalkMoveSpeed;
                    gameActor.Animator.MatchStride(_retreatGait, currentVelocity.magnitude, reference);
                }
                return;
            }

            float horizontalScale = Mathf.Lerp(1f, 0.35f, 1f - Mathf.Exp(-HORIZONTAL_DAMPING * _timer));

            var horizontalVelocity = _jumpDirection
                                     * (controller.MaxRunMoveSpeed * HORIZONTAL_SPEED_RATIO * horizontalScale);
            ClampHorizontalVelocityToSafeDistance(ref horizontalVelocity, deltaTime);

            var verticalVelocity = currentVelocity.y;
            bool hasRetreatVelocity =
                horizontalVelocity.sqrMagnitude >= MIN_HORIZONTAL_LAUNCH_SPEED * MIN_HORIZONTAL_LAUNCH_SPEED;

            if (!_hasLeftGround && _timer <= 0.08f && hasRetreatVelocity)
            {
                _launchStarted = true;
                motor.ForceUnground();
                verticalVelocity = Mathf.Max(verticalVelocity, controller.JumpSpeed * JUMP_SPEED_RATIO);
            }
            else if (!_hasLeftGround && !_launchStarted)
            {
                verticalVelocity = Mathf.Min(verticalVelocity, 0f);
            }
            else
            {
                verticalVelocity += controller.Gravity.y * controller.RiseGravityMultiplier * deltaTime;
            }

            currentVelocity = horizontalVelocity;
            currentVelocity.y = verticalVelocity;
        }

        public override void PostGroundingUpdate(float deltaTime)
        {
            if (!_hasLeftGround && !motor.GroundingStatus.IsStableOnGround)
                _hasLeftGround = true;

        }

        public override void OnMovementHit(
            Collider hitCollider,
            Vector3 hitNormal,
            Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            if (UsesGroundEvade || _usesMotionFallback)
            {
                if (!hitStabilityReport.IsStable && Vector3.Dot(_jumpDirection, hitNormal) < WALL_REDIRECT_MIN_DOT)
                {
                    _evade.Stop();
                    _canJumpBack = false;
                }
                return;
            }

            var dot = Vector3.Dot(_jumpDirection, hitNormal);
            if (dot >= WALL_REDIRECT_MIN_DOT)
                return;

            _jumpDirection = Vector3.ProjectOnPlane(_jumpDirection, hitNormal).normalized;
            if (_jumpDirection.sqrMagnitude <= 0.01f)
                _jumpDirection = CalculateJumpDirection();
        }

        private Vector3 CalculateJumpDirection()
        {
            if (_detection == null || !_detection.HasTarget)
                return -gameActor.transform.forward;

            var away = motor.TransientPosition - _detection.CurrentTarget.position;
            away.y = 0f;
            if (away.sqrMagnitude <= 0.01f)
                away = -gameActor.transform.forward;

            var awayDir = away.normalized;
            var side = Random.value > 0.5f ? 1f : -1f;
            var lateral = Vector3.Cross(Vector3.up, -awayDir).normalized * side;
            var direction = (awayDir * 0.86f + lateral * 0.14f).normalized;
            return direction.sqrMagnitude > 0.01f ? direction : awayDir;
        }

        private float ResolveMaxSafeTargetDistance()
        {
            var safeDistance = LOCK_ON_SAFE_DISTANCE_FALLBACK;
            if (_context != null)
            {
                var tacticalDistance = Mathf.Max(
                    _context.OptimalCombatDistance + TARGET_DISTANCE_EXTRA_MARGIN,
                    _context.PersonalSpaceDistance + TARGET_DISTANCE_EXTRA_MARGIN);
                safeDistance = Mathf.Min(safeDistance, tacticalDistance);
            }

            if (_detection != null)
                safeDistance = Mathf.Min(
                    safeDistance,
                    Mathf.Max(0f, _detection.LostTargetRadius - TARGET_DISTANCE_SAFETY_MARGIN));

            var cameraManager = CameraManager.Instance;
            if (cameraManager != null)
                safeDistance = Mathf.Min(
                    safeDistance,
                    Mathf.Max(0f, cameraManager.GetLockOnRange() - TARGET_DISTANCE_SAFETY_MARGIN));

            return safeDistance > 0.1f ? safeDistance : LOCK_ON_SAFE_DISTANCE_FALLBACK;
        }

        private float RetreatRoom()
        {
            if (_detection == null || !_detection.HasTarget) return _maxSafeTargetDistance;
            float distance = EnemyCombatMovementPolicy.PlanarDistance(motor.TransientPosition, _detection.CurrentTarget.position);
            return Mathf.Max(0f, _maxSafeTargetDistance - distance);
        }

        private Vector3 LimitTravel(Vector3 velocity, float deltaTime)
        {
            if (_detection == null || !_detection.HasTarget || deltaTime <= 0f) return velocity;
            var away = motor.TransientPosition - _detection.CurrentTarget.position;
            away.y = 0f;
            if (Vector3.Dot(velocity, away) <= 0f) return velocity;
            return Vector3.ClampMagnitude(velocity, RetreatRoom() / deltaTime);
        }

        private void ClampHorizontalVelocityToSafeDistance(ref Vector3 horizontalVelocity, float deltaTime)
        {
            if (_detection == null || !_detection.HasTarget || deltaTime <= 0f)
                return;

            var away = motor.TransientPosition - _detection.CurrentTarget.position;
            away.y = 0f;
            var currentDistance = away.magnitude;
            if (currentDistance <= 0.001f)
                return;

            var awayDir = away / currentDistance;
            var outwardSpeed = Vector3.Dot(horizontalVelocity, awayDir);
            if (outwardSpeed <= 0f)
                return;

            var remainingDistance = _maxSafeTargetDistance - currentDistance;
            var maxOutwardSpeed = remainingDistance > 0f
                ? remainingDistance / deltaTime
                : 0f;

            if (outwardSpeed <= maxOutwardSpeed)
                return;

            horizontalVelocity -= awayDir * (outwardSpeed - maxOutwardSpeed);
            if (horizontalVelocity.sqrMagnitude <= 0.01f)
                horizontalVelocity = Vector3.zero;
        }

        private void ChangeToNextState()
        {
            if (controller.CurrentState != this)
                return;

            gameActor.Animator.OnMotionSetCompleted -= OnMotionCompleted;

            if (_detection == null || !_detection.HasTarget)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }

            var distance = _detection.DistanceToTarget;
            if (distance > _context.OptimalCombatDistance + 0.8f)
                controller.TransitionToState(
                    ActorStateId.Chase,
                    EnemyChaseContext.Default);
            else
                controller.TransitionToState(ActorStateId.Idle);
        }

        private void OnMotionCompleted()
        {
            if (controller.CurrentState == this)
                _motionEnded = true;
        }
    }
}
