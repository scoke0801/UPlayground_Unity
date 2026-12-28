using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.State
{
    /// <summary>
    /// 지면 이동 상태 - 걷기/달리기
    /// </summary>
    public class PlayerGroundMoveState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.GroundMove;
        
        private bool _walking;
        private float _startTime;
        
        internal PlayerGroundMoveState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            gameActor.Tags?.AddTag(GameplayTags.State_Move);

            _walking = false;
            _startTime = Time.time;
            UpdateMoveMotion();
        }

        public override void OnExit(GameActorState toState)
        {
            gameActor.Tags?.RemoveTag(GameplayTags.State_Move);
            gameActor.Tags?.RemoveTag(GameplayTags.State_Sprint);
            gameActor.MoveAnimType = BaseMoveAnimType.Run;
            gameActor.Animator.MotionTimelineSpeed = 1f;
            base.OnExit(toState);
        }
        public override void UpdateState(float deltaTime)
        {
            // 점프 입력이 있으면 Airborne 상태로 전환
            if (playerController.HasJumpInput())
            {
                playerController.TransitionToState(ActorStateId.Airborne);
                return;
            }

            if (playerController.HasDodgeInput())
            {
                if (playerController.TryTransitionToState(
                        new PlayerDodgeState(playerController)))
                    return;
            }

            if (playerController.HasDashInput())
            {
                if (controller.TryTransitionToState(new PlayerDashState(controller)))
                {
                    return;
                }
            }

            // 웅크리기 입력이 있으면 Crouching 상태로 전환
            if (playerController.HasCrouchInput())
            {
                playerController.TransitionToState(new PlayerCrouchingState(controller));
                return;
            }

            // 지면에서 떨어지면 Airborne 상태로 전환 (유예 시간 적용)
            if (ShouldTransitionToAirborne(deltaTime))
            {
                playerController.TransitionToState(ActorStateId.Airborne);
                return;
            }

            if (playerController.HasInteractInput())
            {
                Transform breakTarget = playerActor.FindBreakTargetForInput();
                if (breakTarget != null)
                {
                    Svc.Input.InputBuffer.ConsumeInput(PlayerAction.Interact);
                    playerController.TransitionToState(new PlayerSpecialBreakAttackState(playerController, breakTarget));
                    return;
                }

                if (!playerActor.CanStartInteraction())
                    return;

                if (ActorSvc.Objects?.InteractionHandler?.CurrentClosestInteractable is DropItemActor drop)
                {
                    Svc.Input.InputBuffer.ConsumeInput(PlayerAction.Interact);
                    drop.Interact(playerActor);
                    return;
                }
                playerController.TransitionToState(new PlayerInteractionState(playerController));
                return;
            }

            // 이동 입력이 없으면 Stop 전환 시도 — 전방 기본 클립이 등록된 경우에만 Stop 상태 사용
            if (!playerController.HasMoveInput())
            {
                var forwardStopKey = PlayerStopState.GetStopAnimKeyForward(gameActor.MoveAnimType);
                bool hasStop = gameActor.Animator.HasMotion(forwardStopKey, true);
                if (hasStop && gameActor.MoveAnimType == BaseMoveAnimType.Sprint)
                {
                    playerController.TransitionToState(
                        new PlayerStopState(controller, gameActor.MoveAnimType, playerController.LookInputVector));
                }
                else
                {
                    playerController.TransitionToState(ActorStateId.Idle);
                }
                return;
            }

            if (playerController.HasGuardInput())
            {
                playerController.TransitionToState(new PlayerGuardState(playerController));
                return;
            }

            // 공격 입력 소비는 PlayerAttackState.OnEnter의 중재기가 한 번만 담당한다.
            // 여기서 먼저 소비하면 빠른 연타의 두 번째 입력까지 OnEnter에서 연달아 소비되어
            // 콤보 선입력이 사라진다.
            if (Svc.Input.InputBuffer.HasInput(PlayerAction.Attack))
            {
                if (PlayerAttackState.TryEnter(playerController))
                    return;
            }

            // 차지 공격: 홀드 임계값 초과 시 우선 진입 (HeavyAttack 버퍼 체크보다 앞)
            if (playerController.IsChargeAttackHeld())
            {
                playerController.TransitionToState(new PlayerChargeState(playerController));
                return;
            }

            if (Svc.Input.InputBuffer.HasInput(PlayerAction.HeavyAttack))
            {
                if (gameActor.MoveAnimType == BaseMoveAnimType.Sprint
                    && playerController.TryTransitionToState(new PlayerDashAttackState(playerController)))
                {
                    return;
                }

                // TryEnter 가 OnEnter 안에서 HeavyAttack 입력을 소비한다.
                if (PlayerAttackState.TryEnter(playerController))
                    return;
            }


            var skillGauge = playerActor.SkillGauge;
            for (int ordinal = 0; ordinal < PlayerAbilityResourceView.SkillSlotCount; ordinal++)
            {
                int i = (int)UPlayGround.Data.Combat.PlayerSkillLayout.At(ordinal);
                if (skillGauge == null) break;
                if (!playerController.HasSkillInput(i)) continue;
                if (skillGauge.CanUseSkill(i) == false) continue;

                if (PlayerAttackState.TryEnter(playerController)) return;
            }
            
            UpdateMoveMotion();
        }

        // 스틱의 목표 속도가 걷기 범위일 때만 보행을 허용해 전력 입력의 첫 프레임에 걷기가 끼지 않게 한다.
        private static bool ShouldWalk(BaseMoveAnimType mode, bool walking, float requested,
            float actual, float walk, float run, float ceiling)
        {
            if (mode != BaseMoveAnimType.Run) return mode == BaseMoveAnimType.Walk;
            if (walk <= 0f || walk >= run) return false;
            // 두 클립의 상대 배율 오차가 같아지는 속도까지 유지하되 보행 상한을 넘지 않는다.
            float startRun = Mathf.Sqrt(walk * run);
            if (ceiling > 0f) startRun = Mathf.Min(startRun, walk * ceiling);
            // 저속 달리기가 반속으로 남지 않게 복귀점도 두 보폭 사이에 둔다.
            float returnWalk = Mathf.Min(startRun, Mathf.Lerp(walk, startRun, .5f));
            return walking || actual * actual < EnemyLocomotionHelper.MIN_SPEED_SQ
                ? requested <= startRun : requested <= returnWalk && actual <= returnWalk;
        }

        private void UpdateMoveMotion()
        {
            var animator = gameActor.Animator;
            float scale = playerActor.MoveSpeedScale;
            float walk = controller.MaxWalkMoveSpeed;
            float run = controller.MaxRunMoveSpeed;
            float speed = motor.BaseVelocity.magnitude;
            float requested = playerController.MoveInputVector.magnitude * GetMaxMovementSpeed();
            bool blocked = controller.GroundMotionBlocked && requested > 0f;
            bool starting = controller.StableMovementSharpness > 0f &&
                (Time.time - _startTime) * controller.StableMovementSharpness < 1f;
            // 중립 직후에는 이전 방향의 잔속이 남아 있다. 첫 응답 구간만 현재 입력의 접선으로 걸음을 고른다.
            if ((Time.time == _startTime || starting) && requested > 0f &&
                playerController.TryWallStart(playerController.MoveInputVector, requested * scale, out var slide))
            {
                blocked = true;
                speed = slide.magnitude * GetMaxMovementSpeed() * scale;
            }
            bool stopped = blocked && speed * speed < EnemyLocomotionHelper.MIN_SPEED_SQ;
            // 벽을 비스듬히 밀면 접선을 따라가는 걸음을 고른다. 정면이 완전히 막히면 제자리 달리기를 하지 않는다.
            float actual = speed / Mathf.Max(scale, .001f);
            var mode = blocked && gameActor.MoveAnimType == BaseMoveAnimType.Sprint
                ? BaseMoveAnimType.Run : gameActor.MoveAnimType;
            bool sprint = !playerActor.IsAiming && mode == BaseMoveAnimType.Sprint && animator.HasMoveClip(MotionTags.Sprint);
            animator.TryGetStridePace(MotionTags.Walk, out float walkPace, out float limit);
            animator.TryGetStridePace(MotionTags.Run, out float runPace, out _);
            _walking = !stopped && !sprint && animator.HasMoveClip(MotionTags.Walk) &&
                (!animator.HasMoveClip(MotionTags.Run) || ShouldWalk(mode, _walking,
                    blocked ? actual : requested, actual,
                    walkPace > 0f ? walkPace : walk, runPace > 0f ? runPace : run, limit));
            // 락온도 자유 이동이다. 회전이 입력을 따라가는 동안에만 실제 변위가 몸의 정면과 다를 수 있다.
            var style = _walking ? EnemyLocomotionHelper.LocoStyle.Walk : EnemyLocomotionHelper.LocoStyle.Run;
            var key = stopped ? MotionTags.Idle : sprint ? MotionTags.Sprint : EnemyLocomotionHelper.ResolveDirection(
                animator, motor.BaseVelocity, gameActor.transform, style, animator.PlayingSlot);
            if (key == MotionTags.Run && animator.UseLongerStride(speed, motor.BaseVelocity))
            {
                sprint = true;
                key = MotionTags.Sprint;
            }
            if (!stopped && !animator.HasMoveClip(key)) key = EnemyLocomotionHelper.ForwardKey(style);
            if (!stopped && !animator.HasMoveClip(key)) key = MotionTags.Idle;
            if (animator.PlayingSlot != key ||
                (animator is global::UPlayGround.Animation.PlayerActorAnimator player && !player.IsPlayingMoveSource(key)))
            {
                if (!animator.HasMotion(key, true)) return;
                animator.PlayMotion(key, 0.25f);
            }

            if (animator.PlayingSlot != key) return;
            if (key == MotionTags.Idle || !motor.GroundingStatus.IsStableOnGround)
            {
                animator.MotionTimelineSpeed = key == MotionTags.Idle ? 1f : scale;
                return;
            }
            // 플랫폼 이동은 빼고 지면을 따른 실제 속도를 사용한다. 장비별 보폭이 없으면 이동 설정을 쓴다.
            float basis = sprint ? controller.MaxSprintMoveSpeed : _walking ? walk : run;
            speed = Mathf.Min(speed, GetMaxMovementSpeed() * scale);
            bool measured = animator.TryGetStridePace(key, out float pace, out _);
            // 벽에 투영된 속도를 그대로 배율에 쓰지 않는다. 약한 입력과 이동 효과의 의도는 유지한다.
            // KCC 1차 응답 시간 동안은 직전 정지 프레임의 속도를 새 클립에 적용하지 않는다.
            // 반대 방향으로 꺾을 때 두 속도가 상쇄돼도 디딘 발은 몸이 도는 동안 떼어야 한다.
            speed = ContactSpeed(speed, requested, measured ? pace : basis, scale, blocked || starting);
            if (measured && !blocked && controller.OrientationSharpness > 0f)
                speed = TurnSpeed(speed, requested * scale, motor.CharacterForward, playerController.LookInputVector);
            if (measured)
            {
                animator.MotionTimelineSpeed = 1f;
                animator.MatchStride(key, speed, basis);
            }
            else animator.MotionTimelineSpeed = scale *
                global::UPlayGround.Animation.ActorAnimator.StrideRate(speed, 0f, basis * scale);
        }

        private static float ContactSpeed(float speed, float requested, float pace, float scale, bool blocked) =>
            blocked ? Mathf.Max(speed, Mathf.Min(requested, pace) * scale) : speed;

        // 방향 차이가 직각 이상이면 요청한 보폭을 유지하고 정면으로 돌아오며 실제 속도에 맞춘다.
        // 몸과 발의 방향 전환에만 쓰고 모터 가속과 감속에는 적용하지 않는다.
        internal static float TurnSpeed(float speed, float requested, Vector3 forward, Vector3 look)
        {
            if (requested <= speed || look.sqrMagnitude <= 0f) return speed;
            float turn = Mathf.Clamp01(1f - Vector3.Dot(forward, look));
            return Mathf.Max(speed, requested * turn);
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (TryFaceAim(ref currentRotation, deltaTime)) return;
            Vector3 lookDirection = playerController.LookInputVector;
            // 전진 클립만 있을 때 벽을 보고 옆으로 미끄러지지 않도록 실제 이동을 향한다.
            if (controller.GroundMotionBlocked && motor.BaseVelocity.sqrMagnitude >= EnemyLocomotionHelper.MIN_SPEED_SQ &&
                (gameActor.Animator.PlayingSlot == MotionTags.Walk || gameActor.Animator.PlayingSlot == MotionTags.Run ||
                 gameActor.Animator.PlayingSlot == MotionTags.Sprint))
            {
                var tangent = Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp);
                if (Vector3.Dot(tangent, lookDirection) > 0f) lookDirection = tangent.normalized;
            }
            
            if (lookDirection != Vector3.zero && controller.OrientationSharpness > 0f)
            {
                // 부드럽게 이동 방향으로 회전
                Vector3 smoothedLookInputDirection = Vector3.Slerp(
                    motor.CharacterForward, 
                    lookDirection, 
                    1 - Mathf.Exp(-controller.OrientationSharpness * deltaTime)).normalized;
                
                currentRotation = Quaternion.LookRotation(smoothedLookInputDirection, motor.CharacterUp);
            }

            currentRotation = currentRotation.normalized;
        }
        
        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (motor.GroundingStatus.IsStableOnGround)
            {
                // 경사로 이동 보정: 현재 속도를 지면 기울기에 맞게 재지향
                currentVelocity = motor.GetDirectionTangentToSurface(
                    currentVelocity, 
                    motor.GroundingStatus.GroundNormal) * currentVelocity.magnitude;
            
                // 지면 노멀을 고려한 타겟 속도 계산
                Vector3 moveInputVector = playerController.MoveInputVector;
                Vector3 inputRight = Vector3.Cross(moveInputVector, motor.CharacterUp);
                Vector3 reorientedInput = Vector3.Cross(
                    motor.GroundingStatus.GroundNormal, 
                    inputRight).normalized * moveInputVector.magnitude;
            
                Vector3 targetMovementVelocity =
                    reorientedInput * (GetMaxMovementSpeed() * playerActor.MoveSpeedScale);
            
                // 부드럽게 목표 속도로 이동
                currentVelocity = Vector3.Lerp(
                    currentVelocity, 
                    targetMovementVelocity, 
                    PlayerMovementController.GroundResponse(controller.StableMovementSharpness, deltaTime));
            }
        }

#if UNITY_EDITOR
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
#endif
        private float GetMaxMovementSpeed()
        {
            if (playerActor.IsAiming) return playerActor.GetCombat().DefenseController.Rules.aimWalkSpeed;
            switch (gameActor.MoveAnimType)
            {
                case BaseMoveAnimType.Walk: return controller.MaxWalkMoveSpeed;
                case BaseMoveAnimType.Sprint: return controller.MaxSprintMoveSpeed;
                case BaseMoveAnimType.Run: return controller.MaxRunMoveSpeed;        
                default: break;
            }

            return controller.MaxRunMoveSpeed;
        }
    }
}
