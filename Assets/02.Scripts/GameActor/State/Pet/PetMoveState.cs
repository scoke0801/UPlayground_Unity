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
            float speed = Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp).magnitude;
            PlayMovement(PetMovementController.ShouldRun(PetController.Profile, speed, false));
        }

        internal void RefreshGait(float speed)
        {
            bool running = PetMovementController.ShouldRun(PetController.Profile, speed, _isRunning);
            if (running != _isRunning) PlayMovement(running);
        }

        private void PlayMovement(bool running)
        {
            _isRunning = running;
            gameActor.Animator?.PlayMotion(running ? MotionTags.Run : MotionTags.Walk);
        }
    }
}
