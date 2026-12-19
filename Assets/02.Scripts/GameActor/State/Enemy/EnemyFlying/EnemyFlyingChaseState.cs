using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 비행 보스 지상 추격.
    /// 기존 EnemyChaseState와 유사하나, Brain 판단을 FlyingBrain에 위임.
    /// </summary>
    public class EnemyFlyingChaseState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Flying_Chase;

        private readonly EnemyFlyingAIContext _brain;
        private float _chaseSpeed;

        public EnemyFlyingChaseState(ActorMovementController controller)
            : base(controller)
        {
            _brain = gameActor.GetComponent<EnemyFlyingAIContext>();
        }

        public override bool CanTransitionState(ActorStateId fromState) => true;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            motor.SetGroundSolvingActivation(true); // 공중 State에서 꺼졌을 수 있으므로 복구
            _chaseSpeed = controller.MaxRunMoveSpeed * _brain.ChaseSpeedMultiplier;
            var set = gameActor.Animator.MotionSet;
            if (set) _chaseSpeed = set.LimitTravelSpeed(_chaseSpeed, true, scale: gameActor.Animator.StrideScale(set));
            UpdateGroundGait(_chaseSpeed, true);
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

            if (!_brain.Detection.HasTarget)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }

            // Brain에 판단 위임 (거리 진입 → 공격, 시간 초과 → 이륙)
            _brain.EvaluateChase();
            if (controller.CurrentState == this) UpdateGroundGait(_chaseSpeed, true,
                _brain.Detection.DistanceToTarget <= _brain.ChaseStopDistance);
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (!_brain.Detection.HasTarget) return;

            Vector3 dir = (_brain.Detection.CurrentTarget.position - motor.TransientPosition);
            dir.y = 0;
            if (dir.sqrMagnitude < 0.01f) return;

            Quaternion target = Quaternion.LookRotation(TravelFacing(dir.normalized));
            currentRotation = Quaternion.Slerp(
                currentRotation, target,
                1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
            currentRotation = currentRotation.normalized;
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (!_brain.Detection.HasTarget || !motor.GroundingStatus.IsStableOnGround)
            {
                currentVelocity = AdvanceGround(currentVelocity, Vector3.zero, deltaTime);
                return;
            }

            Vector3 toTarget = _brain.Detection.CurrentTarget.position - motor.TransientPosition;
            toTarget.y = 0;
            float dist = toTarget.magnitude;

            if (dist <= _brain.ChaseStopDistance)
            {
                currentVelocity = AdvanceGround(currentVelocity, Vector3.zero, deltaTime);
                return;
            }

            Vector3 targetVel = toTarget.normalized * _chaseSpeed;
            targetVel = motor.GetDirectionTangentToSurface(targetVel, motor.GroundingStatus.GroundNormal)
                        * targetVel.magnitude;

            currentVelocity = AdvanceGround(currentVelocity, targetVel, deltaTime, dist - _brain.ChaseStopDistance);
        }
    }
}
