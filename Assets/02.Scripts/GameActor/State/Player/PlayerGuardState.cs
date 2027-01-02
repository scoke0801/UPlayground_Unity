using System.Collections;
using UnityEngine;
using UPlayGround;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Path;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.InputDefine;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Ability;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Manager;
using UPlayGround.Data.Sound;
using UPlayGround.MovementController;
using UPlayGround.Diagnostics;
using UPlayGround.Combat;

namespace UPlayGround.State
{
    /// <summary>
    /// 방어 상태
    /// </summary>
    public partial class PlayerGuardState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Guard;
        private PlayerCombat _combat;
        private PlayerEquipment _equipment;
        private float _guardStartTime;
        private const float GuardBlockRecoilSpeed = 1.8f;
        private const float GuardBlockRecoilDuration = 0.16f;
        private const float HeavyGuardPushMultiplier = 1.2f;
        private Vector3 _guardBlockRecoilDirection;
        private float _guardBlockRecoilTimer;
        private bool _guardMotionRestoreFailed;

        public PlayerGuardState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            // Guard 중에는 Hit 상태로 전환 불가 (Guard가 막아줌)
            if (fromState == ActorStateId.Hit)
                return false;
            return true;
        }
        
        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            RuntimeLog.Trace(
                RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                "[PlayerGuardState] 방어 시작",
                playerActor);
            if (!playerActor.CanPlayGuardMotion())
            {
                TransitionToIdleOrMove();
                return;
            }

            _combat = playerActor.GetCombat();
            if (_combat == null)
            {
                TransitionToIdleOrMove();
                return;
            }
            
            // 가드 브레이크 쿨타임 중이면 가드 불가
            if (!_combat.CanGuard())
            {
                TransitionToIdleOrMove();
                return;
            }

            _combat.IsGuarding = true;
            _combat.OnGuardStart();
            _combat.RefreshCombatState();

            _equipment = playerActor.GetPlayerEquipment();
            _equipment?.SetMainWeaponDrawn(true);
            _guardStartTime = playerActor.ActorTime;
            _guardBlockRecoilDirection = Vector3.zero;
            _guardBlockRecoilTimer = 0f;
            _guardMotionRestoreFailed = false;
            BeginGuardMove();

            playerActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Guard, 0.1f);
        }
        
        public override void OnExit(GameActorState toState)
        {
            if (_combat != null)
            {
                _combat.DefenseController?.EndGuard();
                _combat.IsGuarding = false;
            }

            EndGuardMove();

            // Guard 모션의 InfiniteLoop(유지 구간) 해제 → 다음 모션으로 진행 허용
            playerActor.Animator.BreakAllInfiniteLoops();

            base.OnExit(toState);
        }
        
        public override void UpdateState(float deltaTime)
        {
            // Guard 유지 자체를 전투 의도로 본다.
            // 전투 타임아웃으로 예약된 납도 요청이 Guard 중 실행되는 것을 막는다.
            _combat?.RefreshCombatState();

            if (playerActor.Techniques?.UsesShield == true && playerController.IsChargeAttackHeld())
            {
                playerController.TransitionToState(new PlayerChargeState(playerController));
                return;
            }
            if (playerActor.Techniques?.UsesShield == true && Svc.Input.InputBuffer.HasInput(PlayerAction.Attack))
            {
                // 계속 들고 찌르거나 방어를 놓고 반월 베기로 잇는다.
                _combat.ClosePerfectGuardCounterWindow();
                _combat.CloseParryCounterWindow();
                if (PlayerAttackState.TryEnter(playerController)) return;
            }

            // 퍼펙트 가드 반격 창이 열려 있을 때 Attack 입력 → 반격 전환
            // 카운터 모션이 없으면 진입 자체를 막고 카운터 창/태그도 손대지 않는다.
            if (_combat.IsPerfectGuardCounterAvailable &&
                Svc.Input.InputBuffer.HasInput(PlayerAction.Attack))
            {
                playerActor.Tags?.AddTag(GameplayTags.State_Combat_Counter);
                if (PlayerAttackState.TryEnter(playerController))
                {
                    // 공격 입력은 PlayerAttackState.OnEnter에서 이미 소비된다.
                    _combat.ClosePerfectGuardCounterWindow();
                    return;
                }
                // 진입 실패: 추가했던 카운터 태그를 원복.
                playerActor.Tags?.RemoveTag(GameplayTags.State_Combat_Counter);
            }

            // Guard 입력을 떼면 Idle/Move로 복귀.
            // 카운터 입력 처리를 먼저 봐야 퍼펙트 가드 직후 가드를 놓고 공격해도 반격이 나간다.
            if (!playerController.HasGuardInput())
            {
                TransitionToIdleOrMove();
                return;
            }

            // 지면에서 떨어지면 Airborne 상태로 전환
            if (!motor.GroundingStatus.IsStableOnGround)
            {
                playerController.TransitionToState(ActorStateId.Airborne);
                return;
            }

            if (!UpdateGuardMoveMotion())
                EnsureGuardMotionPlaying();
        }

        /// <summary>
        /// 가드 유지 중 재생 중인 MotionSet이 없으면 Guard 루프 모션을 다시 건다.
        /// Block 모션은 완료 시점에 타임라인이 마지막 포즈에서 정지(Speed = 0)하므로
        /// AnimancerState.OwnedEvents.OnEnd가 발화하지 않을 수 있다. 종료 콜백에 의존하면
        /// Block 모션이 끝난 뒤 그 포즈로 굳은 채 가드 루프로 돌아오지 못하므로,
        /// 상태가 매 프레임 직접 복구한다. (이미 재생 중이면 PlayMotion이 조기 반환한다)
        /// 재생이 실패하면(모션 없음·섹션 검증 실패) 매 프레임 재시도가 되어 해석 비용과
        /// 에러 로그가 반복되므로, 이번 가드 동안은 복구를 포기한다.
        /// </summary>
        private void EnsureGuardMotionPlaying()
        {
            var animator = playerActor.Animator;
            if (animator == null || _guardMotionRestoreFailed || animator.IsPlayingMotionSet)
                return;

            if (animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Guard, 0.1f, 0) == null)
                _guardMotionRestoreFailed = true;
        }
        
        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (TryFaceGuardTarget(ref currentRotation, deltaTime))
                return;

            // 가드는 정면만 막으므로, 유지 중에도 이동 입력 방향으로 돌아설 수 있어야 한다.
            Vector3 aim = playerController.MoveInputVector;
            if (aim.sqrMagnitude > 0.01f)
            {
                currentRotation = Quaternion.Slerp(
                    currentRotation,
                    Quaternion.LookRotation(aim.normalized, motor.CharacterUp),
                    1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
            }
            currentRotation = currentRotation.normalized;
        }
        
        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (motor.GroundingStatus.IsStableOnGround)
            {
                if (!TryUpdateGuardMoveVelocity(ref currentVelocity, deltaTime))
                {
                    currentVelocity = Vector3.Lerp(
                        currentVelocity,
                        Vector3.zero,
                        1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
                }

                if (_guardBlockRecoilTimer > 0f)
                {
                    float t = Mathf.Clamp01(_guardBlockRecoilTimer / GuardBlockRecoilDuration);
                    float speed = GuardBlockRecoilSpeed * t * t;
                    currentVelocity += _guardBlockRecoilDirection * speed;
                    _guardBlockRecoilTimer = Mathf.Max(0f, _guardBlockRecoilTimer - deltaTime);
                }
            }
        }
        
        /// <summary>현재 가드 입력이 퍼펙트 가드 판정 창 안에 있는지 반환한다.</summary>
        public bool IsPerfectGuardWindow =>
            _combat.DefenseController?.Rules != null
                ? playerActor.ActorTime - _guardStartTime < _combat.PerfectGuardWindowDuration
                : playerActor.ActorTime - _guardStartTime <= _combat.PerfectGuardWindowDuration;

        /// <summary>파이프라인이 확정한 가드 결과를 연출과 상태에 한 번만 적용한다.</summary>
        public void ApplyGuardOutcome(AttackData incomingAttack, DefenseOutcome outcome)
        {
            FaceIncomingAttack(incomingAttack);
            HoldGuardMoveForBlock(incomingAttack);
            _combat.CommitGuardOutcome(outcome);

            // 일반 가드 드롭 스폰
            Vector3 guardDropPos = gameActor.transform.position + gameActor.transform.forward;
            ActorSvc.Combat?.TrySpawnVitalOrb(VitalOrbTrigger.Guard, guardDropPos);

            if (outcome == DefenseOutcome.GuardBreak)
            {
                TriggerGuardBreak();
                return;
            }

            Svc.EventPublisher?.Send(GameMilestoneEvent.Guarded);
            bool isPerfectGuard = outcome == DefenseOutcome.PerfectGuard;
            
            // Block 모션이 없는 무기(예: Whip)면 재생 결과가 null이므로 그대로 가드 루프를 유지한다.
            // Block 종료 후 Guard 복귀는 UpdateState의 EnsureGuardMotionPlaying이 담당한다.
            if (playerActor.Animator.PlayMotion(
                    UPlayGround.Data.Actor.Animation.MotionTags.Block, 0.05f, 0) != null)
            {
                // Block이 실제로 재생됐다면 애니메이터가 정상이므로 Guard 복구를 다시 시도할 수 있다.
                _guardMotionRestoreFailed = false;
            }
            BeginGuardBlockRecoil(incomingAttack, isPerfectGuard);

            if (isPerfectGuard)
            {
                _combat.NotifyDefenseSucceeded(DefenseOutcome.PerfectGuard, incomingAttack.attacker);
                var rules = _combat.DefenseController?.Rules;
                if (incomingAttack.attacker is MonsterActor attacker && (rules == null || !incomingAttack.isProjectile))
                {
                    if (rules != null && attacker.Grade == MonsterActorGrade.Boss)
                        attacker.ReceiveBossParry(playerActor, rules);
                    else
                    {
                        if (Svc.Party?.ExecutionPolicy is { } policy)
                            attacker.BreakGauge?.ApplyBreakDamage(policy.perfectGuardBreakDamage, playerActor);
                        if (incomingAttack.defenseType == AttackDefenseType.Parryable && attacker.HasActorType(ActorType.Monster))
                            attacker.OnParried();
                    }
                }

                if (rules != null || incomingAttack.defenseType == AttackDefenseType.Parryable)
                {
                    _combat.OpenPerfectGuardCounterWindow(
                        ActorSvc.Combat?.GetCounterWindowDuration(
                            DefenseOutcome.PerfectGuard,
                            playerActor) ?? -1f);
                }

                Vector3 spawnPos = gameActor.transform.position + gameActor.transform.forward;
                ActorSvc.Combat?.PlayDefenseSuccess(
                    DefenseOutcome.PerfectGuard,
                    playerActor,
                    incomingAttack?.attacker,
                    incomingAttack,
                    spawnPos);
                playerActor.NotifyPassiveActivation(PassiveActivationType.PerfectGuard);
            }
            else
            {
                var feedbackSocket = playerActor.GetSocket(ActorSocketType.GuardPosition);
                if (feedbackSocket == null)
                    feedbackSocket = playerActor.GetSocket(ActorSocketType.Center);

                Vector3 feedbackPosition = feedbackSocket != null ? feedbackSocket.position : playerActor.transform.position;
                ActorSvc.Objects?.ShowFX(FXKeyType.playerGuardFX, feedbackPosition);
                Svc.Sound?.PlaySfx(GameSoundKey.CombatGuard, feedbackPosition);
            }
            if (_combat.IsGuardBroken) TransitionToIdleOrMove();
        }

        private void BeginGuardBlockRecoil(AttackData incomingAttack, bool isPerfectGuard)
        {
            if (isPerfectGuard)
                return;

            Vector3 pushDirection = ResolveGuardPushDirection(incomingAttack);
            if (pushDirection.sqrMagnitude <= 0.0001f)
                return;

            float duration = GuardBlockRecoilDuration;
            if (IsHeavyGuardImpact(incomingAttack))
                duration *= HeavyGuardPushMultiplier;

            _guardBlockRecoilDirection = pushDirection;
            _guardBlockRecoilTimer = duration;
        }

        private Vector3 ResolveGuardPushDirection(AttackData incomingAttack)
        {
            Vector3 direction = Vector3.zero;

            if (incomingAttack?.attacker != null)
                direction = motor.TransientPosition - incomingAttack.attacker.transform.position;
            else if (incomingAttack != null && incomingAttack.attackDirection != Vector3.zero)
                direction = incomingAttack.attackDirection;
            else
                direction = -gameActor.transform.forward;

            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
        }

        private static bool IsHeavyGuardImpact(AttackData incomingAttack)
        {
            if (incomingAttack == null)
                return false;

            return incomingAttack.reactionType is
                AttackReactionType.Heavy or
                AttackReactionType.KnockBack or
                AttackReactionType.Airborne or
                AttackReactionType.Knockdown or
                AttackReactionType.Stun or
                AttackReactionType.Grab;
        }

        /// <summary>
        /// 가드 브레이크 애니메이션 재생 후 Idle로 복귀
        /// </summary>
        private void TriggerGuardBreak()
        {
            _combat.OnGuardBreakConfirmed();

            controller.TransitionToState(new PlayerGuardBreakState(controller));
        }

        private void TransitionToIdleOrMove()
        {
            if (playerController.HasMoveInput())
            {
                controller.TransitionToState(ActorStateId.GroundMove);
            }
            else
            {
                controller.TransitionToState(ActorStateId.Idle);
            }
        }
    }
}
