using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Item;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.MovementController
{
    public partial class PlayerMovementController
    {
        public PlayerGliderBinding GliderBinding { get; private set; }
        public bool HasUsedSuperJump { get; private set; }
        public bool IsTraversing => CurrentState is PlayerSuperJumpGlidingState { IsActive: true };

        /// <summary>카메라와 무관한 원본 스틱 입력. 가로축은 선회, 세로축은 상승·하강이다.</summary>
        internal Vector2 GlidingStickInput => _inputState.MoveInput;

        /// <summary>파티가 장착한 행글라이더의 비행 성능. 장착하지 않았거나 값이 잘못되면 null.</summary>
        internal GliderGradeProfileSO EquippedGlider =>
            Svc.Inventory?.EquippedGliderProfile is { HasValidValues: true } profile ? profile : null;

        /// <summary>모델 교체 전에 이전 활공을 정리하고 새 모델의 검수된 바인딩을 받는다.</summary>
        public void SetGliderBinding(PlayerGliderBinding binding)
        {
            CancelGliding();
            GliderBinding = binding;
        }

        /// <summary>지상 슈퍼 점프를 시작하거나 실행 중인 도약의 공중 재상승을 요청한다.</summary>
        public bool TryStartSuperJump()
        {
            if (CurrentState is PlayerSuperJumpGlidingState gliding)
                return gliding.TryRequestAirJump();

            if (Actor is not PlayerActor { IsInputSuppressed: false, IsInCombat: false } player || !player.IsAlive()
                || Motor == null || !Motor.GroundingStatus.IsStableOnGround
                || CurrentState?.StateId is not (ActorStateId.Idle or ActorStateId.GroundMove
                    or ActorStateId.Stop or ActorStateId.TurnInPlace)
                || GliderBinding == null || !GliderBinding.CanUse || EquippedGlider == null)
                return false;

            // 이전 도약의 권한은 실제 접지와 조작 가능한 지상 상태가 함께 확인될 때만 회복한다.
            HasUsedSuperJump = false;
            return TryTransitionToState(ActorStateId.SuperJumpGliding);
        }

        /// <summary>놓기 입력은 새 performed 콜백에서만 전달한다. 기존 점프 버퍼는 사용하지 않는다.</summary>
        public void ReleaseGlider()
        {
            if (CurrentState is PlayerSuperJumpGlidingState state) state.RequestRelease();
        }

        /// <summary>모델·액터 비활성화와 강제 교체에서 중복 호출 가능한 종료를 수행한다.</summary>
        public void CancelGliding()
        {
            if (CurrentState is PlayerSuperJumpGlidingState state) state.Cleanup();
        }

        internal void SpendSuperJump() => HasUsedSuperJump = true;

        /// <summary>한 번 떠 있는 동안 체공 콤보는 한 번만 쓴다. 착지하면 회복한다.</summary>
        public bool HasUsedAerialHover { get; private set; }

        internal void SpendAerialHover() => HasUsedAerialHover = true;

        public override void PostGroundingUpdate(float deltaTime)
        {
            base.PostGroundingUpdate(deltaTime);
            if (!IsTraversing && Motor.GroundingStatus.IsStableOnGround)
                HasUsedSuperJump = false;
            if (Motor.GroundingStatus.IsStableOnGround)
                HasUsedAerialHover = false;
            UpdateFalling();
        }

        protected override void OnDisable()
        {
            CancelGliding();
            base.OnDisable();
        }
    }
}
