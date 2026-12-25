using UnityEngine;
using GameplayTag = UPlayGround.Gameplay.Tag.GameplayTag;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Components.LivingWorld;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>대화를 잠그지 않고 기존 KCC로 명시 경유점 사이를 걷는 일과 상태다.</summary>
    public sealed class NpcRoutineState : NpcActorState
    {
        private readonly NpcRoutine _routine;
        private bool _isWalking;
        private GameplayTag _travelSlot;
        private Vector3 _passage;
        private float _passageSpeed;
        public override ActorStateId StateId => ActorStateId.Wander;

        public NpcRoutineState(NpcMovementController controller, NpcRoutine routine) : base(controller) => _routine = routine;
        public override bool CanTransitionState(ActorStateId fromState) => true;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            _isWalking = true;
            PlayTravelMotion(true);
        }

        public override void UpdateState(float deltaTime)
        {
            if (npcActor.IsInteracting() || npcActor.IsDialogueStaged)
            { npcController.TransitionToState(new NpcTalkState(npcController)); return; }
            if (_routine == null || !_routine.Tick(deltaTime))
            { npcController.TransitionToState(new NpcIdleState(npcController)); return; }
            if (_routine.IsWorking) return;
            var velocity = Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp);
            bool moving = SteppingAround || velocity.sqrMagnitude >=
                EnemyLocomotionHelper.MIN_SPEED_SQ * (_isWalking ? 0.5f : 1f);
            if (moving != _isWalking)
            {
                _isWalking = moving;
                PlayTravelMotion(moving);
            }
            if (moving && _travelSlot.IsValid()) MatchTravel(_travelSlot);
        }

        private GameplayTag ResolveTravelSlot()
        {
            if (!_routine.TravelMotion) return MotionTags.Walk;
            // 명시한 실제 운반 클립과 일치할 때만 운반 보폭을 쓴다. 다른 전용 동작은 일과 설정을 따른다.
            var animator = gameActor.Animator;
            return animator && animator.MotionSet &&
                   animator.MotionSet.GetMotionSetAsset(MotionTags.Walk_Carry) == _routine.TravelMotion &&
                   animator.TryGetStridePace(MotionTags.Walk_Carry, out _, out _)
                ? MotionTags.Walk_Carry : default;
        }

        private void PlayTravelMotion(bool isMoving)
        {
            var motion = isMoving ? _routine.TravelMotion : _routine.TravelIdleMotion;
            var animator = gameActor.Animator;
            _travelSlot = isMoving ? ResolveTravelSlot() : default;
            if (!animator) return;
            if (_travelSlot.IsValid()) animator.PlayMotion(_travelSlot, _routine.FadeSeconds);
            else if (motion) animator.PlayMotion(motion, _routine.FadeSeconds);
            else animator.PlayMotion(MotionTags.Idle, _routine.FadeSeconds);
        }

        public override void OnExit(GameActorState nextState)
        {
            _routine?.CancelRoutine();
            base.OnExit(nextState);
        }

        public override void UpdateRotation(ref Quaternion rotation, float deltaTime)
        {
            _passage = default;
            if (_routine == null || !_routine.CanRun || _routine.Target == null) return;
            if (_routine.TryGetWorkAlignmentRotation(rotation, deltaTime, out var aligned))
            { rotation = aligned; return; }
            Vector3 direction = Vector3.ProjectOnPlane(_routine.Target.position - motor.TransientPosition, motor.CharacterUp);
            float remaining = direction.magnitude - _routine.ArrivalDistance;
            if (remaining > 0f && !_routine.IsWorking && motor.GroundingStatus.IsStableOnGround)
            {
                _passageSpeed = npcController.MaxWalkMoveSpeed * _routine.SpeedMultiplier;
                _passage = npcController.ChoosePassage(direction.normalized, remaining, deltaTime, ref _passageSpeed);
                direction = _passage;
            }
            Quaternion target = remaining <= 0f
                ? _routine.Target.rotation : Quaternion.LookRotation(direction.normalized, motor.CharacterUp);
            rotation = Quaternion.Slerp(rotation, target, 1f - Mathf.Exp(-npcController.OrientationSharpness * deltaTime)).normalized;
        }

        public override void UpdateVelocity(ref Vector3 velocity, float deltaTime)
        {
            SteppingAround = false;
            var previous = velocity;
            // 접지를 잃었을 때 컨트롤러가 누적한 중력을 다음 KCC 스텝에도 보존한다.
            velocity = motor.GroundingStatus.IsStableOnGround
                ? Vector3.zero : Vector3.Project(velocity, motor.CharacterUp);
            if (_routine != null && motor.GroundingStatus.IsStableOnGround
                && _routine.TryGetWorkAlignmentVelocity(motor.TransientPosition, motor.CharacterUp, deltaTime, out var alignmentVelocity))
            {
                velocity += alignmentVelocity;
                return;
            }
            if (_routine == null || !_routine.CanRun || _routine.IsWorking || _routine.Target == null
                || !motor.GroundingStatus.IsStableOnGround) return;
            Vector3 offset = Vector3.ProjectOnPlane(_routine.Target.position - motor.TransientPosition, motor.CharacterUp);
            if (offset.magnitude <= _routine.ArrivalDistance) return;
            bool hasPassage = _passage != Vector3.zero;
            Vector3 direction = motor.GetDirectionTangentToSurface(hasPassage ? _passage : offset.normalized,
                motor.GroundingStatus.GroundNormal);
            float speed = hasPassage ? _passageSpeed : npcController.MaxWalkMoveSpeed * _routine.SpeedMultiplier;
            var target = direction * Mathf.Min(speed, offset.magnitude / Mathf.Max(deltaTime, 0.0001f));
            // 도착·작업 정렬은 기존 일과에 맡긴다. 경유점 간 접근에서만 방향과 실제 보폭을 반영한다.
            var gait = ResolveTravelSlot();
            if (!gait.IsValid())
            {
                velocity = target;
                return;
            }
            var approach = ApproachOnFoot(previous, target, offset.magnitude - _routine.ArrivalDistance, deltaTime, gait);
            velocity = Vector3.ClampMagnitude(approach, offset.magnitude / Mathf.Max(deltaTime, .0001f));
        }

        public override void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            if (_routine == null || _routine.IsWorking && !_routine.IsAligningWork
                || _routine.Target == null || hitStabilityReport.IsStable) return;
            // 보행자와 잠시 스치면 다음 스텝에서 다시 양보한다. 작업 접촉 정렬은 실패 판정을 유지한다.
            if (!_routine.IsAligningWork && NpcMovementController.IsPedestrian(hitCollider)) return;
            // KCC의 가장자리 판정은 걸을 수 있는 지형도 일시적으로 불안정하다고 보고한다.
            // 지면 법선까지 벽으로 취급하면 완만한 흙길에서 일과가 즉시 취소된다.
            if (Vector3.Dot(hitNormal, motor.CharacterUp) >= Mathf.Cos(motor.MaxStableSlopeAngle * Mathf.Deg2Rad)) return;
            Vector3 direction = Vector3.ProjectOnPlane(_routine.Target.position - motor.TransientPosition, motor.CharacterUp);
            if (Vector3.Dot(direction, hitNormal) < 0f) _routine.ReportBlocked();
        }

        public override void AfterCharacterUpdate(float deltaTime)
        {
            base.AfterCharacterUpdate(deltaTime);
            _routine?.CompleteWorkAlignmentStep(deltaTime);
        }
    }
}
