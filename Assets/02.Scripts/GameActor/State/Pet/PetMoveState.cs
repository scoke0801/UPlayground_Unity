using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>이동 속도 구간이 바뀔 때만 걷기·달리기 모션을 전환한다.</summary>
    public sealed class PetMoveState : PetIdleState
    {
        private bool _isRunning;
        public PetMoveState(PetMovementController controller) : base(controller) { }
        public override ActorStateId StateId => ActorStateId.GroundMove;
        public override void OnEnter(GameActorState fromState)
        {
            _isRunning = false;
            RefreshGait(Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp).magnitude);
        }

        internal void RefreshGait(float speed)
        {
            var animator = gameActor.Animator;
            if (!animator) return;
            bool calibrated = animator.TryMeasuredGait(speed, _isRunning, out bool run);
            _isRunning = calibrated ? run : PetMovementController.ShouldRun(PetController.Profile, speed, _isRunning);
            var slot = _isRunning ? MotionTags.Run : MotionTags.Walk;
            if (calibrated && _isRunning && animator.UseLongerStride(speed, motor.BaseVelocity))
                slot = MotionTags.Sprint;
            if (animator.PlayingSlot != slot) animator.PlayMotion(slot);
            if (calibrated) animator.MatchStride(slot, speed,
                _isRunning ? PetController.Profile.runSpeed : PetController.Profile.walkSpeed);
        }
    }
}
