using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Event;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.InputDefine;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 구르기 상태
    /// </summary>
    public class PlayerDodgeState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Dodge;
        public override bool GrantsInvincibility => Time.time <= _invincibilityEndsAt;
        private float _invincibilityEndsAt;
        private bool _dodgeStarted;
        private RootMotionStepDistributor _travel;
        
        private readonly List<Collider> _ignoredOnDodge = new();
        private readonly List<EnemyMovementController> _enemyControllers = new();

        public PlayerDodgeState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            if (fromState == ActorStateId.Hit)
                return false;
            return playerActor?.Stamina?.CanDodge != false;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            _dodgeStarted = false;
            if (playerActor?.Stamina?.TrySpendDodge() == false)
            {
                ChangeToNextState();
                return;
            }
            _dodgeStarted = true;
            _travel = default;
            playerActor.CancelHeldHeavyAttack();
            PlayerAttackInputArbiter.TryConsumeAttackInput(out _);
            Svc.EventPublisher?.Send(GameMilestoneEvent.Dodged);
            playerActor.ComboInputTracker.Push(ComboInputToken.Dodge);
            _invincibilityEndsAt = Time.time + (playerActor.GetCombat()?.DefenseController?.Rules?.dodgeInvulnerability
                ?? playerActor.CurrentDodgeIFrameSeconds);

            // 도지 시작 즉시 퍼펙트 도지 판정 창 열기
            playerActor.GetCombat()?.OpenPerfectDodgeWindow();
            playerActor?.PrepareEvadeAfterimage();

            IgnoreMonsterColliders();


            UPlayGround.Gameplay.Tag.GameplayTag dodgeKey = ResolveDirectionalMotionKey(
                UPlayGround.Data.Actor.Animation.MotionTags.Dodge_F, UPlayGround.Data.Actor.Animation.MotionTags.Dodge_B, UPlayGround.Data.Actor.Animation.MotionTags.Dodge_L, UPlayGround.Data.Actor.Animation.MotionTags.Dodge_R, UPlayGround.Data.Actor.Animation.MotionTags.Dodge);
            var animState = gameActor.Animator.PlayMotion(dodgeKey, 0.25f);
            if (animState != null)
                gameActor.Animator.OnMotionSetCompleted += ChangeToNextState;
        }

        public override void OnExit(GameActorState toState)
        {
            if (_dodgeStarted)
            {
                playerActor?.Stamina?.StartDodgeCooldown();
                _dodgeStarted = false;
            }
            if (playerActor?.GetCombat()?.DefenseController?.Rules != null)
                playerActor.GetCombat().ClosePerfectDodgeWindow();
            playerActor?.CancelEvadeAfterimage();
            RestoreAndResolvePenetration();
            
            
            gameActor.Animator.OnMotionSetCompleted -= ChangeToNextState;

            base.OnExit(toState);
        }
        
        public override void UpdateState(float deltaTime)
        {
            if (_dodgeStarted && playerActor.GetCombat()?.CanAttackDuringDodge == true &&
                Svc.Input.InputBuffer.HasInput(PlayerAction.Attack))
                playerController.TryTransitionToState(new PlayerDashAttackState(playerController, true));
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            var animator = gameActor.Animator;
            Vector3 step = _travel.Consume(animator.RootMotionStepDeltaPosition, animator.RootMotionStepDuration, deltaTime);
            currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                deltaTime > 0f ? step / deltaTime : Vector3.zero,
                currentVelocity,
                motor.CharacterUp);
        }
        private void ChangeToNextState()
        {
            if (_dodgeStarted) playerActor.GetCombat()?.FinishDodge();
            else playerActor.GetCombat()?.ForgetDodge();
            // 이동 입력이 있으면 GroundMove, 없으면 Idle
            if (playerController.HasMoveInput())
            {
                controller.TransitionToState(ActorStateId.GroundMove);
            }
            else
            {
                controller.TransitionToState(ActorStateId.Idle);
            }
        }
         private void IgnoreMonsterColliders()
        {
            _ignoredOnDodge.Clear();
            _enemyControllers.Clear();

            int monsterLayer = LayerMask.GetMask("Enemy");

            Vector3 capsuleBottom = motor.TransientPosition + motor.CharacterUp * motor.Capsule.radius;
            Vector3 capsuleTop    = motor.TransientPosition + motor.CharacterUp * (motor.Capsule.height - motor.Capsule.radius);

            var hits = Physics.OverlapCapsule(capsuleBottom, capsuleTop, 5f, monsterLayer);

            foreach (var col in hits)
            {
                _ignoredOnDodge.Add(col);

                // 1. 플레이어 컨트롤러에서 몬스터 콜라이더 무시
                controller.AddIgnoreCollider(col);

                // 2. 몬스터 컨트롤러에서 플레이어 캡슐 무시 (양방향)
                var enemyController = col.GetComponentInParent<EnemyMovementController>();
                if (enemyController != null)
                {
                    enemyController.AddIgnoreCollider(motor.Capsule);
                    _enemyControllers.Add(enemyController);
                }
            }
        }

        private void RestoreAndResolvePenetration()
        {
            Vector3 resolvedPosition = motor.TransientPosition;

            // ComputePenetration으로 겹침 해소
            foreach (var col in _ignoredOnDodge)
            {
                if (col == null) continue;

                bool overlapping = Physics.ComputePenetration(
                    motor.Capsule,      resolvedPosition,        motor.TransientRotation,
                    col,                col.transform.position,  col.transform.rotation,
                    out Vector3 dir,    out float dist
                );

                if (overlapping)
                    resolvedPosition += dir * (dist + 0.01f);
            }

            if (resolvedPosition != motor.TransientPosition)
                motor.SetPosition(resolvedPosition);

            // 플레이어 쪽 무시 목록 해제
            foreach (var col in _ignoredOnDodge)
            {
                if (col != null)
                    controller.RemoveIgnoreCollider(col);
            }

            // 몬스터 쪽 무시 목록 해제 (양방향)
            foreach (var enemyController in _enemyControllers)
            {
                if (enemyController != null)
                    enemyController.RemoveIgnoreCollider(motor.Capsule);
            }

            _ignoredOnDodge.Clear();
            _enemyControllers.Clear();
        }
    }
}
