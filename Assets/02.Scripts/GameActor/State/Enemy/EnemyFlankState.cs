using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 측면 기동 상태
    /// 타겟의 측면 또는 후방으로 이동한 뒤, 무리의 공격 순번을 얻으면 공격한다.
    /// Circle과 달리 '목적지를 정하고 최단 경로로 이동 → 즉시 공격' 패턴이다.
    /// 
    /// Walk/Run 애니를 그대로 쓰되, 이동 목적지 계산으로 행동을 차별화한다.
    /// 사용 조건:
    ///   - 일반 공격이 자주 빗나갈 때 (플레이어가 회피 잘함)
    ///   - 페이즈 2 이상에서 확률적으로 선택
    /// </summary>
    public class EnemyFlankState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Flank;
        public override bool BlocksBehaviorTree => true;

        private readonly EnemyCombat _combat;
        private readonly EnemyAIContext _context;
        private readonly EnemyDetection _detection;

        private Vector3 _flankTarget;
        private float _flankSpeed;
        private float _flankTimer;
        private bool _hasReachedFlank;
        private bool _usesFormationSlot;
        private bool _usesArc;
        private Vector3 _arcGoal;
        private float _arcRadius;
        private float _arcAttackDistance;
        private UPlayGround.Gameplay.Tag.GameplayTag _lastLocoKey = default;

        private const float FLANK_SPEED_RATIO   = 1.1f;
        private const float ARRIVAL_THRESHOLD   = 1.2f;
        private const float MAX_FLANK_DURATION  = 2.5f;
        // 측면 목적지: 타겟으로부터 이 거리만큼 옆에 위치
        private const float FLANK_OFFSET_DIST   = 2.5f;
        // 목표 측면까지 이 각도 안으로 들어오면 돌아 들어간 것으로 본다.
        private const float ARC_ARRIVAL_DEGREES = 20f;

        public EnemyFlankState(
            ActorMovementController controller,
            EnemyCombat combat,
            EnemyAIContext context,
            EnemyDetection detection) : base(controller)
        {
            _combat    = combat;
            _context   = context;
            _detection = detection;
        }

        public override bool CanTransitionState(ActorStateId fromState) => true;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _flankTimer      = 0f;
            _hasReachedFlank = false;
            _flankSpeed      = controller.MaxRunMoveSpeed * FLANK_SPEED_RATIO;
            var set = gameActor.Animator.MotionSet;
            if (set != null) _flankSpeed = set.LimitTravelSpeed(_flankSpeed, true, scale: gameActor.Animator.StrideScale(set));

            _usesArc = TryBeginArc();
            if (!_usesArc) CalculateFlankTarget();
            if (!_usesArc && _context.TryGetFormationSlotPosition(FLANK_OFFSET_DIST, out var formationTarget))
            {
                _flankTarget = formationTarget;
                _usesFormationSlot = true;
            }
            if (EnemyLocomotionHelper.TryUpdateStride(gameActor.Animator, motor.BaseVelocity, ref _lastLocoKey, 0.2f)) return;
            _lastLocoKey = EnemyLocomotionHelper.ResolveDirection(gameActor.Animator, motor.BaseVelocity,
                gameActor.transform, EnemyLocomotionHelper.LocoStyle.Run, default);
            if (_lastLocoKey != default) gameActor.Animator.PlayMotion(_lastLocoKey, 0.2f);
        }

        public override void OnExit(GameActorState toState)
        {
            base.OnExit(toState);
            if (_usesFormationSlot)
                _context.ReleaseFormationSlot();
        }

        /// <summary>
        /// 전략에 측면 각도가 있으면 진입할 때 본 플레이어의 정면을 기준으로 돌아 들어갈 방향을 정한다.
        /// 플레이어가 그 사이에 돌아서면 정면에서 맞이할 수 있다.
        /// </summary>
        private bool TryBeginArc()
        {
            var data = _context != null ? _context.BehaviorData : null;
            var strategy = data != null ? data.combatStrategy : null;
            if (strategy == null || strategy.flankAngle <= 0f || !_detection.HasTarget) return false;
            Transform target = _detection.CurrentTarget;
            _arcGoal = EnemyFlankPolicy.ResolveGoalDirection(target.forward, motor.TransientPosition - target.position,
                strategy.flankAngle, Random.value < 0.5f ? -1f : 1f);
            _arcRadius = strategy.flankRadius;
            _arcAttackDistance = Mathf.Max(_context.PersonalSpaceDistance, _context.OptimalCombatDistance * 0.9f);
            return true;
        }

        private void UpdateArc()
        {
            _flankTarget = EnemyFlankPolicy.ResolveArcPoint(_detection.CurrentTarget.position, motor.TransientPosition,
                _arcGoal, _arcRadius, _arcAttackDistance, out float remaining);
            if (remaining <= ARC_ARRIVAL_DEGREES && _combat != null
                && _combat.HasAvailableSkillAtDistance(_detection.DistanceToTarget))
                FinishFlank(_context.IsActionDelayElapsed);
        }

        /// <summary>자리를 잡은 뒤 공격하거나, 차례가 아니면 다시 거리를 둔다.</summary>
        private void FinishFlank(bool canAttack)
        {
            if (_hasReachedFlank) return;
            _hasReachedFlank = true;
            // 달리던 쪽을 보고 도착하면 허공을 치므로, 멈춰 서서 BT가 돌아선 뒤 공격을 고르게 한다.
            if (canAttack && gameActor.TryGetComponent(out EnemyTacticalMemory memory) && memory.IsTargetBehind)
                controller.TransitionToState(ActorStateId.Idle);
            else if (canAttack && _context.TryRequestAttackSlot())
                controller.TransitionToState(new EnemyAttackState(controller, _combat, _context, _detection));
            else
                controller.TransitionToState(ActorStateId.Circle, new EnemyCircleContext(_context.CircleDuration * 0.5f));
        }

        /// <summary>
        /// 타겟의 왼쪽/오른쪽 중 현재 내 위치와 반대쪽을 목적지로 설정한다.
        /// → 항상 타겟이 예측하지 못한 방향에서 접근
        /// </summary>
        private void CalculateFlankTarget()
        {
            if (!_detection.HasTarget)
            {
                _flankTarget = motor.TransientPosition;
                return;
            }

            Vector3 toEnemy = (motor.TransientPosition - _detection.CurrentTarget.position).normalized;
            toEnemy.y = 0;

            // 타겟 기준으로 내가 왼쪽에 있으면 오른쪽으로, 오른쪽이면 왼쪽으로
            Vector3 right = Vector3.Cross(Vector3.up, toEnemy).normalized;
            float side    = Vector3.Dot(right, toEnemy) >= 0 ? -1f : 1f;

            _flankTarget = _detection.CurrentTarget.position + right * (FLANK_OFFSET_DIST * side);
            _flankTarget.y = motor.TransientPosition.y;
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

            _flankTimer += deltaTime;
            if (_usesArc)
            {
                UpdateArc();
                if (_hasReachedFlank) return;
            }
            else if (_usesFormationSlot)
                _context.TryGetFormationSlotPosition(FLANK_OFFSET_DIST, out _flankTarget);

            float distToFlank = Vector3.Distance(
                new Vector3(motor.TransientPosition.x, 0, motor.TransientPosition.z),
                new Vector3(_flankTarget.x, 0, _flankTarget.z));

            if (!_usesArc && distToFlank <= ARRIVAL_THRESHOLD && !_hasReachedFlank)
            {
                // 진형 슬롯은 도착 허용 반경 때문에 실제 타겟으로부터 공격 사거리 밖일 수 있다.
                // 이 상태에서 Attack으로 바로 들어가면 선택 가능한 Ability가 없어
                // Flank → Attack 실패를 반복하므로, 실제 거리에서 재검증한다.
                if (_combat != null
                    && _combat.HasAvailableSkillAtDistance(_detection.DistanceToTarget))
                {
                    FinishFlank(canAttack: true);
                }
                else
                {
                    _hasReachedFlank = true;
                    controller.TransitionToState(
                        ActorStateId.Chase,
                        EnemyChaseContext.Default);
                }
                return;
            }

            if (_flankTimer >= MAX_FLANK_DURATION)
            {
                controller.TransitionToState(
                    ActorStateId.Chase,
                    EnemyChaseContext.Default);
                return;
            }

            if (TryTurnToTravel()) return;
            EnemyLocomotionHelper.UpdateAnim(gameActor, motor, ref _lastLocoKey,
                EnemyLocomotionHelper.LocoStyle.Run, controller.MaxRunMoveSpeed, stopping: IsBrakingToStop);
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_detection.HasTarget)
            {
                Vector3 dirToTarget = (_detection.CurrentTarget.position - motor.TransientPosition).normalized;
                dirToTarget.y = 0;
            dirToTarget = TravelFacing(dirToTarget);
                if (dirToTarget.sqrMagnitude > 0.01f)
                {
                    currentRotation = Quaternion.Slerp(
                        currentRotation,
                        Quaternion.LookRotation(dirToTarget),
                        1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
                }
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

            Vector3 dirToFlank = _flankTarget - motor.TransientPosition;
            dirToFlank.y = 0;

            Vector3 targetVelocity = dirToFlank.normalized * _flankSpeed;
            targetVelocity = motor.GetDirectionTangentToSurface(
                targetVelocity, motor.GroundingStatus.GroundNormal) * targetVelocity.magnitude;

            currentVelocity = AdvanceGround(currentVelocity, targetVelocity, deltaTime,
                _usesArc ? dirToFlank.magnitude : dirToFlank.magnitude - ARRIVAL_THRESHOLD);
        }

        public override void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            // 측면 경로 막혔으면 재계산
            if (!_usesArc) CalculateFlankTarget();
        }
    }
}
