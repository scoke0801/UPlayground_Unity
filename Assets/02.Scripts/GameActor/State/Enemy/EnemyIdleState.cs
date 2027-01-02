using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Components;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 대기 상태 - 지면에 서있고 움직이지 않는 상태
    /// </summary>
    public class EnemyIdleState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Idle;

        // 정지형(이동 불가) 액터의 대기 중 조준 회전용. OnEnter에서 1회 캐싱.
        private EnemyAIContext _context;
        private EnemyDetection _detection;
        private bool _isRevealing;
        private bool _isDisguised = true;
        private CombatTurn _turn;
        private bool _turnsWithoutSteps;

        public override bool BlocksBehaviorTree => _isRevealing
            || (_isDisguised && _context?.BehaviorData?.engagementMotion != null
                && _detection != null && _detection.HasTarget);

        internal EnemyIdleState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            _turn = default;
            _context ??= gameActor.GetComponent<EnemyAIContext>();
            _detection ??= gameActor.GetComponent<EnemyDetection>();
            if (_detection == null || !_detection.HasTarget)
                _isDisguised = true;
            PlayIdle();
        }

        public override void OnExit(GameActorState toState)
        {
            if (_isRevealing)
                _isDisguised = true;
            _isRevealing = false;
            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            // 지면에서 떨어지면 Airborne 상태로 전환
            if (ShouldTransitionToAirborne(deltaTime))
            {
                controller.TransitionToState(
                    ActorStateId.Airborne,
                    EnemyAirborneContext.Natural);
                return;
            }

            if (!_isRevealing && !BlocksBehaviorTree && TryGetFacing(out Vector3 facing))
            {
                bool turning = _turn.Active;
                if (!_turn.Update(gameActor.Animator, gameActor.transform, facing, 0.15f) && turning)
                    PlayIdle();
                // 뿌리내린 적은 디딜 걸음 모션이 없어 몸만 돌린다.
                facing.y = 0f;
                _turnsWithoutSteps = !_turn.Active
                    && Vector3.Angle(gameActor.transform.forward, facing) > CombatTurn.ForwardCone;
            }
            else if (_turn.Active)
            {
                _turn = default;
                _turnsWithoutSteps = false;
                PlayIdle();
            }
            else
                _turnsWithoutSteps = false;
            var reveal = _context?.BehaviorData?.engagementMotion;
            if (reveal == null || _detection == null || !_context.isActiveAndEnabled)
                return;

            if (_isRevealing)
            {
                if (gameActor.Animator.CurrentMotionSet == reveal.motionSet)
                    return;
                _isRevealing = false;
                _isDisguised = !_detection.HasTarget;
                PlayIdle();
            }
            else if (_isDisguised && _detection.HasTarget)
            {
                _isDisguised = false;
                _isRevealing = gameActor.Animator.PlayMotion(reveal) != null;
                if (!_isRevealing)
                    PlayIdle();
            }
            else if (!_isDisguised && !_detection.HasTarget)
            {
                _isDisguised = true;
                PlayIdle();
            }
        }

        /// <summary>표적이 있으면 표적을, 없으면 낌새를 챈 쪽을 본다. 뿌리내려 걸어갈 수 없는 적도 고개는 돌린다.</summary>
        private bool TryGetFacing(out Vector3 direction)
        {
            direction = default;
            if (_context == null || !_context.FaceTargetWhileIdle || _detection == null) return false;
            if (_detection.HasTarget) direction = _detection.CurrentTarget.position;
            else if (_detection.IsInvestigating) direction = _detection.Notice.Focus;
            else return false;
            direction -= motor.TransientPosition;
            return true;
        }

        private void PlayIdle()
        {
            var combatIdle = _context?.BehaviorData?.combatIdleMotion;
            if (!_isDisguised && combatIdle != null)
                gameActor.Animator.PlayMotion(combatIdle, 0.25f);
            else
                gameActor.Animator.PlayMotion(MotionTags.Idle, 0.25f);
        }
        
        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            // 정지형 액터는 이동하지 않는 대신 대기 중에도 타겟을 향해 몸을 돌린다.
            if ((_turn.Active || _turnsWithoutSteps) && TryGetFacing(out Vector3 dir))
            {
                dir.y = 0f;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
                    var facing = Quaternion.Slerp(currentRotation, targetRot,
                        1f - Mathf.Exp(-_context.IdleFaceTargetSharpness * deltaTime));
                    currentRotation = Quaternion.RotateTowards(currentRotation, facing, _turn.DegreesPerSecond * deltaTime);
                    return;
                }
            }

            // Idle 상태에서는 회전 유지 (또는 부드럽게 정면으로)
            currentRotation = currentRotation.normalized;
        }
        
        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (motor.GroundingStatus.IsStableOnGround)
            {
                // 지면에 있으므로 경사면에 맞춰 속도 조정
                currentVelocity = motor.GetDirectionTangentToSurface(
                    currentVelocity,
                    motor.GroundingStatus.GroundNormal) * currentVelocity.magnitude;

                // 정지 상태로 부드럽게 감속
                Vector3 targetVelocity = Vector3.zero;
                currentVelocity = Vector3.Lerp(
                    currentVelocity,
                    targetVelocity,
                    1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
            }
        }
    }
}
