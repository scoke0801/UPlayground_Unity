using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 적 지상 상태의 공통 베이스.
    /// KCC 접지 판정이 짧게 흔들리는 프레임을 자연 낙하로 오인하지 않도록 보정한다.
    /// </summary>
    public abstract class EnemyActorState : GameActorState
    {
        /// <summary> 지면 이탈 후 Airborne 전환까지 유예 시간 (초). </summary>
        protected override float AirborneGracePeriod => 0.15f;

        private Vector3 _strideTarget;
        private CombatTurn _pivot;
        protected bool IsTurningToTravel { get; private set; }
        protected bool IsBrakingToStop { get; private set; }

        protected EnemyActorState(ActorMovementController controller) : base(controller)
        {
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            _strideTarget = Vector3.zero;
            _pivot = default;
            IsTurningToTravel = IsBrakingToStop = false;
            // 진입한 상태를 몬스터의 현재 리액션 상태로 반영한다(통합 취약 배율 산출용).
            // 모든 지상 적 상태가 이 베이스를 거치므로, 일반 상태로 복귀하면 자동으로 None으로 초기화된다.
            if (gameActor is MonsterActor monster)
                monster.SetCurrentReactionState(MapReactionState(StateId));
        }

        // KCC는 회전을 먼저 갱신한다. 이전 물리 스텝의 의도를 보관해야 정지에서 역방향으로도 출발할 수 있다.
        protected Vector3 TravelFacing(Vector3 target)
        {
            var set = gameActor.Animator.MotionSet;
            if (set && set.faceTravel && _strideTarget.sqrMagnitude > 0.0001f)
            {
                var velocity = motor.BaseVelocity;
                velocity.y = 0f;
                // 벽을 따라 미끄러질 때는 벽 안쪽의 목표보다 실제로 남은 접선 방향을 향한다.
                if (gameActor.Animator.GroundMotionBlocked)
                {
                    if (!set.UsesStrideLimits) return EnemyLocomotionHelper.SlideFacing(_strideTarget, velocity);
                    if (velocity.sqrMagnitude >= EnemyLocomotionHelper.MIN_SPEED_SQ) return velocity.normalized;
                }
                // 반전할 때는 기존 속도를 먼저 죽이고 새로운 방향으로 디딘다.
                if (Vector3.Dot(velocity, _strideTarget) < 0f && velocity.sqrMagnitude >= EnemyLocomotionHelper.MIN_SPEED_SQ)
                    return velocity.normalized;
                return _strideTarget.normalized;
            }
            return EnemyLocomotionHelper.Facing(gameActor.Animator, motor.BaseVelocity, target);
        }

        protected Vector3 AdvanceGround(Vector3 velocity, Vector3 target, float dt, float remaining = float.PositiveInfinity)
        {
            var animator = gameActor.Animator;
            var set = animator.MotionSet;
            _strideTarget = target;
            _strideTarget.y = 0f;
            IsBrakingToStop = IsTurningToTravel = false;
            if (set && set.UsesStrideLimits)
            {
                float scale = animator.StrideScale(set);
                if (!float.IsPositiveInfinity(remaining))
                {
                    float desired = target.magnitude;
                    float speed = scale * set.LimitApproach(desired / scale, remaining / scale, velocity.magnitude / scale,
                        EnemyLocomotionHelper.IsRunning(animator.PlayingSlot));
                    IsBrakingToStop = speed < desired && speed <= velocity.magnitude;
                    target = target.normalized * speed;
                }
                var forward = motor.TransientRotation * Vector3.forward;
                // 측면과 뒷걸음은 전진 질주의 속도를 물려받지 않는다.
                if (!set.faceTravel && target.sqrMagnitude > 0.0001f && Vector3.Dot(forward, target.normalized) < 0.924f)
                {
                    var slot = EnemyLocomotionHelper.ResolveDirection(animator, target, animator.transform,
                        EnemyLocomotionHelper.LocoStyle.Run, animator.PlayingSlot);
                    float pace = animator.TryGetStridePace(slot, out float measured, out _)
                        ? measured : set.runStride.speed * scale;
                    target = Vector3.ClampMagnitude(target, pace * set.maxStrideRate);
                }
            }
            // 방향만 확인된 리그도 선회 중에는 먼저 몸을 돌린다. 최고 속도와 제동 수치는 따로 실측한다.
            if (set && set.faceTravel && _strideTarget.sqrMagnitude > 0.0001f)
            {
                var forward = motor.TransientRotation * Vector3.forward;
                IsTurningToTravel = Vector3.Dot(forward, _strideTarget.normalized) <
                    Mathf.Cos(CombatTurn.ForwardCone * Mathf.Deg2Rad);
                target = set.AlignTravel(forward, target);
                if (motor.GroundingStatus.IsStableOnGround && target.sqrMagnitude > 0.0001f)
                    target = motor.GetDirectionTangentToSurface(target, motor.GroundingStatus.GroundNormal) * target.magnitude;
            }
            return EnemyLocomotionHelper.Move(animator, velocity, target, controller.StableMovementSharpness, dt);
        }

        // 비행형도 착륙 후에는 지상 이동 중인 모터의 속도와 진행 방향에 맞춰 보폭을 고른다.
        protected void UpdateGroundGait(float speed, bool running, bool stopping = false)
        {
            if (!stopping && TryTurnToTravel()) return;
            var animator = gameActor.Animator;
            var current = animator.PlayingSlot;
            var velocity = motor.BaseVelocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude < EnemyLocomotionHelper.MIN_SPEED_SQ &&
                !EnemyLocomotionHelper.Sliding(animator, velocity.sqrMagnitude))
            {
                if (current != MotionTags.Idle && animator.HasMoveClip(MotionTags.Idle))
                    animator.PlayMotion(MotionTags.Idle, 0.15f);
                return;
            }

            var style = running ? EnemyLocomotionHelper.LocoStyle.Run : EnemyLocomotionHelper.LocoStyle.Walk;
            EnemyLocomotionHelper.UpdateAnim(gameActor, motor, ref current, style, speed,
                stopping: stopping || IsBrakingToStop);
        }

        protected bool TryTurnToTravel()
        {
            Vector3 travel = motor.BaseVelocity;
            travel.y = 0f;
            if (!IsTurningToTravel || travel.sqrMagnitude >= EnemyLocomotionHelper.MIN_SPEED_SQ ||
                EnemyLocomotionHelper.Sliding(gameActor.Animator, travel.sqrMagnitude))
            {
                _pivot = default;
                return false;
            }
            // 이동 전에 신체만 회전하지 않도록 제자리 턴을 우선한다.
            return _pivot.Update(gameActor.Animator, gameActor.transform, _strideTarget, 0.1f);
        }

        // StateId → 행동불능 리액션 상태. 비-리액션 상태는 모두 None으로 떨어진다.
        private static CombatReactionState MapReactionState(ActorStateId stateId)
            => stateId switch
            {
                ActorStateId.Hit => CombatReactionState.Hit,
                ActorStateId.Stun => CombatReactionState.Stun,
                ActorStateId.Knockdown => CombatReactionState.Knockdown,
                ActorStateId.Airborne => CombatReactionState.Airborne,
                ActorStateId.Grabbed => CombatReactionState.Grabbed,
                _ => CombatReactionState.None,
            };
    }
}
