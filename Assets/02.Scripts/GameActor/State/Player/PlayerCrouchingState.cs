using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 웅크리기 상태
    /// </summary>
    public class PlayerCrouchingState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Crouching;
        
        private Collider[] _probedColliders = new Collider[8];
        private const float CrouchSpeedMultiplier = 0.5f;
        // 일어서기 모션이 끝나지 않는 설정(루프·홀드)이어도 빠져나가도록 모션 길이에 얹는 여유분.
        private const float StandUpTimeoutMargin = 0.5f;

        private bool _isPlayedWakeUp = false;
        private bool _isPlayedCrouching = false;
        private bool _isIdleAnim = false;
        private MotionSet _standUpMotionSet;
        private float _standUpTimeoutTime;
        
        public PlayerCrouchingState(ActorMovementController controller) : base(controller)
        {
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            // 캡슐 크기 축소
            motor.SetCapsuleDimensions(0.5f, 1f, 0.5f);
            var animState = gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Idle_To_Crouch, 0.25f);
            if (animState != null)
            {
                _isPlayedCrouching = true;
                animState.OwnedEvents.OnEnd += PlayCrouchingAnimation;
            }
        }

        private void PlayCrouchingAnimation()
        {
            if (controller.CurrentState != this)
                return;

            if (playerController.HasMoveInput())
            {
                _isIdleAnim = false;
                gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Crouch_Walk, 0.25f);
            }
            else if(_isIdleAnim == false)
            {
                _isIdleAnim = true; 
                gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Crouch_Idle, 0.25f);
            }
        }

        public override void OnExit(GameActorState toState)
        {
            base.OnExit(toState);
            gameActor.Animator.MotionTimelineSpeed = 1f;

            playerActor.ClearCrouchInput();
            
            // 캡슐 크기 복원 (안전하게 체크 후)
            TryStandUp();
        }
        
        public override void UpdateState(float deltaTime)
        {
            if (_isPlayedWakeUp && IsStandUpFinished())
            {
                // 이동 입력이 있으면 GroundMove, 없으면 Idle
                playerController.TransitionToState(playerController.HasMoveInput()
                    ? ActorStateId.GroundMove
                    : ActorStateId.Idle);
                return;
            }

            // 웅크리기 해제 입력이 있으면 일어서기 시도
            if (!playerController.HasCrouchInput() && _isPlayedWakeUp == false)
            {
                if (CanStandUp())
                {
                    PlayStandUpMotion();
                    return;
                }
            }
            
            // 일어서기, 앉기 애니메이션 상태 재생 조건 검사 확인 후 일반 걷기 이동 or 걷기 Idle 애니메이션 재생
            if(_isPlayedWakeUp == false && _isPlayedCrouching == true)
            {
                PlayCrouchingAnimation();
                // 느려진 속도에 발걸음을 맞춘다. 대기 자세의 호흡은 늦추지 않는다.
                gameActor.Animator.MotionTimelineSpeed = _isIdleAnim ? 1f : playerActor.MoveSpeedScale;
            }

            if (CanStandUp())
            {
                if (playerController.HasJumpInput())
                {
                    controller.TransitionToState(ActorStateId.Airborne);
                    return;
                }

                if (playerController.HasDodgeInput())
                {
                    controller.TransitionToState(new PlayerDodgeState(controller));
                    return;
                }
            }
            
            // 지면에서 떨어지면 Airborne 상태로 전환 (유예 시간 적용)
            if (ShouldTransitionToAirborne(deltaTime))
            {
                controller.TransitionToState(ActorStateId.Airborne);
                return;
            }
        }
        
        private void PlayStandUpMotion()
        {
            _isPlayedWakeUp = true;

            // 일어서는 동작은 걸음 배율을 물려받지 않는다.
            gameActor.Animator.MotionTimelineSpeed = 1f;
            var animState = gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Crouch_To_Idle, 0.25f);

            _standUpMotionSet = animState != null ? gameActor.Animator.CurrentMotionSet : null;
            _standUpTimeoutTime = Time.time + (_standUpMotionSet?.TotalDuration ?? 0f) + StandUpTimeoutMargin;
        }

        /// <summary>
        /// 일어서기 모션의 종료를 재생기 상태로 판정한다.
        /// MotionSet 재생기가 마지막 포즈에서 멈추면 AnimancerState.OwnedEvents.OnEnd가 불리지 않아
        /// 콜백에 의존하면 웅크림에서 빠져나오지 못한다.
        /// </summary>
        private bool IsStandUpFinished()
        {
            var animator = gameActor.Animator;
            return _standUpMotionSet == null
                || !animator.IsPlayingMotionSet
                || animator.CurrentMotionSet != _standUpMotionSet
                || Time.time >= _standUpTimeoutTime;
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            Vector3 lookDirection = playerController.LookInputVector;
            
            if (lookDirection != Vector3.zero && controller.OrientationSharpness > 0f)
            {
                // 웅크린 상태에서는 회전이 조금 느림
                float crouchRotationSharpness = controller.OrientationSharpness * 0.7f;
                Vector3 smoothedLookInputDirection = Vector3.Slerp(
                    motor.CharacterForward, 
                    lookDirection, 
                    1 - Mathf.Exp(-crouchRotationSharpness * deltaTime)).normalized;
                
                currentRotation = Quaternion.LookRotation(smoothedLookInputDirection, motor.CharacterUp);
            }

            currentRotation = currentRotation.normalized;
        }
        
        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            // 앉거나 일어나는 중에는 처리하지 않음.
            if (_isPlayedWakeUp == true || _isPlayedCrouching == false)
            {
                currentVelocity = Vector3.Lerp(
                    currentVelocity, 
                    Vector3.zero,
                    1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime)); 
                
                return;
            }
            
            // 경사로 이동 보정
            currentVelocity = motor.GetDirectionTangentToSurface(
                currentVelocity, 
                motor.GroundingStatus.GroundNormal) * currentVelocity.magnitude;
            
            // 지면 노멀을 고려한 타겟 속도 계산 (웅크린 상태는 느림)
            Vector3 moveInputVector = playerController.MoveInputVector;
            Vector3 inputRight = Vector3.Cross(moveInputVector, motor.CharacterUp);
            Vector3 reorientedInput = Vector3.Cross(
                motor.GroundingStatus.GroundNormal, 
                inputRight).normalized * moveInputVector.magnitude;
            
            Vector3 targetMovementVelocity = reorientedInput
                * (controller.MaxSprintMoveSpeed * CrouchSpeedMultiplier * playerActor.MoveSpeedScale);
            
            // 부드럽게 목표 속도로 이동
            currentVelocity = Vector3.Lerp(
                currentVelocity, 
                targetMovementVelocity, 
                1 - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
        }
        
        /// <summary>
        /// 일어설 수 있는지 체크 (천장 확인)
        /// </summary>
        private bool CanStandUp()
        {
            // 일어선 크기로 임시 변경하여 충돌 체크
            motor.SetCapsuleDimensions(0.5f, 1.6f, 0.8f);
            
            int hitCount = motor.CharacterCollisionsOverlap(
                motor.TransientPosition,
                motor.TransientRotation,
                _probedColliders);
            
            // 원래 크기로 되돌림
            motor.SetCapsuleDimensions(0.5f, 1f, 0.5f);
            
            return hitCount == 0;
        }
        
        /// <summary>
        /// 안전하게 일어서기 시도
        /// </summary>
        private void TryStandUp()
        {
            if (CanStandUp())
            {
                motor.SetCapsuleDimensions(0.5f, 1.6f, 0.8f);
            }
            else
            {
                // 일어설 수 없으면 웅크린 상태 유지
                motor.SetCapsuleDimensions(0.5f, 1f, 0.5f);
            }
        }
    }
}
