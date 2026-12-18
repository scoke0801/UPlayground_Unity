using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Components;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>배회 상태의 실행 지속시간.</summary>
    public readonly struct EnemyCircleContext
    {
        public float Duration { get; }

        public EnemyCircleContext(float duration)
        {
            Duration = duration;
        }
    }

    /// <summary>
    /// 배회 상태 - 타겟 주변을 자연스럽게 움직이며 거리를 유지
    /// Perlin Noise 기반 방향/속도 변화 + 방향 전환
    /// </summary>
    public class EnemyCircleState : EnemyActorState,
        IConfigurableState<EnemyCircleContext>
    {
        public override ActorStateId StateId => ActorStateId.Circle;
        public override bool BlocksBehaviorTree => true;

        private EnemyAIContext _context;
        private EnemyDetection _detection;

        private float _baseSpeed;
        private float _circleTimer;
        private float _circleDuration;
        private float _circleDirection; // +1 or -1

        // Perlin Noise 오프셋 (인스턴스별 고유)
        private float _noiseOffsetAngle;
        private float _noiseOffsetSpeed;
        private float _noiseOffsetRadial;

        // 방향 전환
        private float _directionChangeTimer;
        private float _nextDirectionChangeTime;
        private UPlayGround.Gameplay.Tag.GameplayTag _lastLocoKey = default;
        private UPlayGround.Gameplay.Tag.GameplayTag _pendingLocoKey = default;
        private float _pendingLocoKeyTimer;
        private bool _usesFormationSlot;
        private bool _formationSlotAcquired;
        private float _stationaryAnimTimer;
        private CombatTurn _turn;

        private const float BASE_SPEED_RATIO = 0.5f;
        private const float NOISE_SPEED = 0.8f;            // 노이즈 변화 속도
        private const float ANGLE_NOISE_STRENGTH = 40f;     // 접선 각도 흔들림 (도)
        private const float SPEED_NOISE_MIN = 0.4f;         // 최소 속도 배율
        private const float SPEED_NOISE_MAX = 1.0f;         // 최대 속도 배율
        private const float RADIAL_NOISE_STRENGTH = 0.4f;   // 거리 보정 흔들림
        private const float STATIONARY_ANIM_DELAY = 0.12f;  // 실제 이동이 없을 때 Idle 전환 지연
        private const float LOCO_KEY_SWITCH_DELAY = 0.18f;  // 방향 키가 잠깐 튀는 경우 모션 재시작 방지
        private const float FORMATION_SLOT_ARRIVAL_DISTANCE = 0.75f;

        public EnemyCircleState(ActorMovementController controller)
            : base(controller)
        {
            _context = gameActor.GetComponent<EnemyAIContext>();
            _detection = gameActor.GetComponent<EnemyDetection>();
        }

        /// <summary>이번 배회 실행의 지속시간을 설정한다.</summary>
        public void Configure(in EnemyCircleContext context)
        {
            _circleDuration = context.Duration;
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _circleTimer = 0f;
            _baseSpeed = controller.MaxRunMoveSpeed * BASE_SPEED_RATIO;
            var set = gameActor.Animator.MotionSet;
            if (set != null) _baseSpeed = set.LimitTravelSpeed(_baseSpeed, false, scale: gameActor.Animator.StrideScale(set));
            _circleDirection = Random.value > 0.5f ? 1f : -1f;

            // 인스턴스별 고유 노이즈 시드
            _noiseOffsetAngle = Random.Range(0f, 1000f);
            _noiseOffsetSpeed = Random.Range(0f, 1000f);
            _noiseOffsetRadial = Random.Range(0f, 1000f);

            // 첫 방향 전환 타이밍 예약
            _directionChangeTimer = 0f;
            ScheduleNextDirectionChange();

            _stationaryAnimTimer = 0f;
            _turn = default;
            _pendingLocoKey = default;
            _pendingLocoKeyTimer = 0f;
            // 추격에서 배회로 넘어갈 때 한 프레임만 대기 자세가 끼지 않게 한다.
            if (!EnemyLocomotionHelper.TryUpdateStride(gameActor.Animator, motor.BaseVelocity, ref _lastLocoKey, 0.15f))
            {
                _lastLocoKey = EnemyLocomotionHelper.ResolveDirection(gameActor.Animator, motor.BaseVelocity,
                    gameActor.transform, EnemyLocomotionHelper.LocoStyle.Walk, default);
                if (_lastLocoKey != default) gameActor.Animator.PlayMotion(_lastLocoKey, 0.15f);
            }
            _usesFormationSlot = _context.TryGetFormationSlotPosition(_context.RetreatDistance, out _);
            _formationSlotAcquired = !_usesFormationSlot;
        }

        public override void OnExit(GameActorState toState)
        {
            base.OnExit(toState);
            if (_usesFormationSlot)
                _context.ReleaseFormationSlot();

            _usesFormationSlot = false;
            _formationSlotAcquired = false;
            _circleDuration = 0f;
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

            if (!_detection.HasTarget)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }

            _circleTimer += deltaTime;

            if (_circleTimer >= _circleDuration)
            {
                // Circle 종료 → 다양한 행동으로 분기 (예측 불가능성)
                float roll = Random.value;
                if (roll < 0.5f)
                {
                    controller.TransitionToState(
                        ActorStateId.Chase,
                        EnemyChaseContext.Default);
                }
                else
                {
                    // Brain의 다음 판단에 맡김 (Idle로 돌아가면 Brain이 즉시 재판단)
                    controller.TransitionToState(ActorStateId.Idle);
                }
                return;
            }

            UpdateDirectionChange(deltaTime);
        }

        public override void AfterCharacterUpdate(float deltaTime)
        {
            UpdateLocomotionAnimation(deltaTime);
        }

        private void UpdateLocomotionAnimation(float deltaTime)
        {
            var velocity = motor.BaseVelocity;
            velocity.y = 0f;

            if (TryTurnToTravel())
            {
                _turn = default;
                _lastLocoKey = default;
                _stationaryAnimTimer = 0f;
                return;
            }
            if (velocity.sqrMagnitude < EnemyLocomotionHelper.MIN_SPEED_SQ)
            {
                _stationaryAnimTimer += deltaTime;
                if (_stationaryAnimTimer < STATIONARY_ANIM_DELAY)
                {
                    if (_lastLocoKey != default && _lastLocoKey != UPlayGround.Data.Actor.Animation.MotionTags.Idle)
                        gameActor.Animator.MatchTravelStride(_lastLocoKey, velocity.magnitude, controller.MaxWalkMoveSpeed);
                    return;
                }
                if (_detection.HasTarget && _turn.Update(gameActor.Animator, gameActor.transform,
                        _detection.CurrentTarget.position - motor.TransientPosition, STATIONARY_ANIM_DELAY))
                {
                    _lastLocoKey = default;
                    return;
                }
                if (_lastLocoKey != UPlayGround.Data.Actor.Animation.MotionTags.Idle)
                {
                    gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Idle, 0.15f);
                    _lastLocoKey = UPlayGround.Data.Actor.Animation.MotionTags.Idle;
                    _pendingLocoKey = default;
                    _pendingLocoKeyTimer = 0f;
                }
                return;
            }

            _stationaryAnimTimer = 0f;
            _turn = default;
            if (EnemyLocomotionHelper.TryUpdateStride(gameActor.Animator, velocity, ref _lastLocoKey, 0.15f)) return;
            var nextKey = EnemyLocomotionHelper.ResolveDirection(gameActor.Animator, velocity,
                gameActor.transform, EnemyLocomotionHelper.LocoStyle.Walk, _lastLocoKey);
            if (nextKey == default) return;
            if (_lastLocoKey != default && _lastLocoKey != UPlayGround.Data.Actor.Animation.MotionTags.Idle)
                gameActor.Animator.MatchTravelStride(_lastLocoKey, velocity.magnitude, controller.MaxWalkMoveSpeed);

            if (nextKey == _lastLocoKey)
            {
                _pendingLocoKey = default;
                _pendingLocoKeyTimer = 0f;
                return;
            }

            if (_lastLocoKey != default && _lastLocoKey != UPlayGround.Data.Actor.Animation.MotionTags.Idle)
            {
                if (nextKey != _pendingLocoKey)
                {
                    _pendingLocoKey = nextKey;
                    _pendingLocoKeyTimer = 0f;
                    return;
                }

                _pendingLocoKeyTimer += deltaTime;
                if (_pendingLocoKeyTimer < LOCO_KEY_SWITCH_DELAY)
                    return;
            }

            gameActor.Animator.PlayMotion(nextKey, 0.15f);
            gameActor.Animator.MatchTravelStride(nextKey, velocity.magnitude, controller.MaxWalkMoveSpeed);
            _lastLocoKey = nextKey;
            _pendingLocoKey = default;
            _pendingLocoKeyTimer = 0f;
        }

        private void UpdateDirectionChange(float deltaTime)
        {
            _directionChangeTimer += deltaTime;
            if (_directionChangeTimer >= _nextDirectionChangeTime)
            {
                _circleDirection *= -1f;
                _directionChangeTimer = 0f;
                ScheduleNextDirectionChange();
            }
        }

        private void ScheduleNextDirectionChange()
        {
            _nextDirectionChangeTime = Random.Range(1.5f, 3.5f);
            _directionChangeTimer = 0f;
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (!_detection.HasTarget) return;
            if (!_turn.Active && !IsTurningToTravel && _lastLocoKey == UPlayGround.Data.Actor.Animation.MotionTags.Idle) return;

            Vector3 dirToTarget = (_detection.CurrentTarget.position - motor.TransientPosition).normalized;
            dirToTarget.y = 0;
            if (!_turn.Active)
                dirToTarget = TravelFacing(dirToTarget);

            if (dirToTarget.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(dirToTarget);
                currentRotation = _turn.Active
                    ? Quaternion.RotateTowards(currentRotation, targetRotation, _turn.DegreesPerSecond * deltaTime)
                    : Quaternion.Slerp(
                    currentRotation,
                    targetRotation,
                    1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
            }

            currentRotation = currentRotation.normalized;
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (!_detection.HasTarget || !motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = Vector3.Lerp(currentVelocity, Vector3.zero,
                    1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
                return;
            }

            Vector3 toTarget = _detection.CurrentTarget.position - motor.TransientPosition;
            toTarget.y = 0;
            float currentDistance = toTarget.magnitude;

            if (currentDistance < 0.1f)
            {
                currentVelocity = Vector3.Lerp(currentVelocity, Vector3.zero,
                    1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
                return;
            }

            Vector3 dirToTarget = toTarget / currentDistance;

            if (_usesFormationSlot
                && !_formationSlotAcquired
                && _context.TryGetFormationSlotPosition(_context.RetreatDistance, out var formationTarget))
            {
                var toFormation = formationTarget - motor.TransientPosition;
                toFormation.y = 0f;
                if (toFormation.sqrMagnitude > FORMATION_SLOT_ARRIVAL_DISTANCE * FORMATION_SLOT_ARRIVAL_DISTANCE)
                {
                    var formationVelocity = toFormation.normalized * _baseSpeed;
                    formationVelocity = motor.GetDirectionTangentToSurface(
                        formationVelocity,
                        motor.GroundingStatus.GroundNormal) * formationVelocity.magnitude;

                    currentVelocity = AdvanceGround(currentVelocity, formationVelocity, deltaTime,
                        toFormation.magnitude - FORMATION_SLOT_ARRIVAL_DISTANCE);
                    return;
                }

                _formationSlotAcquired = true;
            }

            float time = _circleTimer;

            // --- Perlin Noise 기반 자연스러운 변화 ---

            // 1) 접선 각도 흔들림: 순수 접선(90도)이 아니라 노이즈로 ±40도 변동
            float angleNoise = (Mathf.PerlinNoise(time * NOISE_SPEED, _noiseOffsetAngle) - 0.5f) * 2f;
            float strafeAngle = 90f * _circleDirection + angleNoise * ANGLE_NOISE_STRENGTH;
            Vector3 moveDir = Quaternion.Euler(0, strafeAngle, 0) * dirToTarget;

            // 2) 거리 보정 + 노이즈: 목표 거리 유지하되 흔들림 추가
            float optimalDist = _context.RetreatDistance;
            float distanceDiff = currentDistance - optimalDist;
            float radialNoise = (Mathf.PerlinNoise(time * NOISE_SPEED * 0.7f, _noiseOffsetRadial) - 0.5f) * 2f;
            float radialCorrection = Mathf.Clamp(distanceDiff / optimalDist, -0.6f, 0.6f)
                                     + radialNoise * RADIAL_NOISE_STRENGTH;

            moveDir = (moveDir + dirToTarget * radialCorrection).normalized;

            // 3) 속도 변화: 일정하지 않고 느려졌다 빨라졌다
            float speedNoise = Mathf.PerlinNoise(time * NOISE_SPEED * 1.2f, _noiseOffsetSpeed);
            float speedMultiplier = Mathf.Lerp(SPEED_NOISE_MIN, SPEED_NOISE_MAX, speedNoise);

            float speed = _baseSpeed * speedMultiplier;
            var set = gameActor.Animator.MotionSet;
            Vector3 targetVelocity = moveDir * (set ? set.LimitTravelSpeed(speed, false,
                scale: gameActor.Animator.StrideScale(set)) : speed);

            targetVelocity = motor.GetDirectionTangentToSurface(
                targetVelocity,
                motor.GroundingStatus.GroundNormal) * targetVelocity.magnitude;

            currentVelocity = AdvanceGround(currentVelocity, targetVelocity, deltaTime);
        }

        public override void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            if (!_detection.HasTarget) return;

            Vector3 toTarget = (_detection.CurrentTarget.position - motor.TransientPosition).normalized;
            toTarget.y = 0;
            Vector3 tangent = Vector3.Cross(Vector3.up, toTarget) * _circleDirection;
            float dot = Vector3.Dot(tangent, hitNormal);

            if (dot < -0.3f)
            {
                _circleDirection *= -1f;
            }
        }
    }
}
