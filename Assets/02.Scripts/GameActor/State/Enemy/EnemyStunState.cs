using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    public class EnemyStunState : EnemyActorState
    {
        public override ActorStateId StateId => ActorStateId.Stun;
        public override bool BlocksBehaviorTree => true;

        private readonly HitContext _hit;
        private float _remainingDuration;

        public EnemyStunState(ActorMovementController controller, in HitContext hit = default) : base(controller)
        {
            _hit = hit;
        }

        private readonly float _durationOverride;

        private readonly bool _preferGuardBreakMotion;
        private readonly BossPatternMotion _reaction;
        private OpeningPose _pose;

        internal EnemyStunState(ActorMovementController controller, float duration, BossPatternMotion reaction)
            : this(controller, duration) => _reaction = reaction;

        public override bool CanPlayHitReaction(in HitContext hit) =>
            _pose == null && base.CanPlayHitReaction(hit);

        /// <summary>피격 정보 없이 지정한 시간만큼 기절시킨다(시전 저지, 가드 브레이크 등).</summary>
        public EnemyStunState(ActorMovementController controller, float durationSeconds,
            bool preferGuardBreakMotion = false) : base(controller)
        {
            _durationOverride = durationSeconds;
            _preferGuardBreakMotion = preferGuardBreakMotion;
        }

        public override bool CanTransitionState(ActorStateId fromState)
            => fromState is not (ActorStateId.Death
                or ActorStateId.Grabbed
                or ActorStateId.SpecialBreakVictim);

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            controller.MotionWarp?.ClearTarget();
            _remainingDuration = _durationOverride > 0f ? _durationOverride
                : _hit.ReactionDuration > 0f ? _hit.ReactionDuration : 2.5f;
            if (_reaction && gameActor is MonsterActor monster)
                _pose = new OpeningPose(monster,_reaction,_remainingDuration);
            else gameActor.Animator.PlayMotion(GetStunAnimKey(), 0.15f);
        }

        public override void OnExit(GameActorState toState)
        {
            if (_reaction && gameActor is MonsterActor monster) monster.BreakGauge?.EndStun();
            _pose=null;
            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            _remainingDuration -= deltaTime;
            _pose?.Tick(_durationOverride-_remainingDuration);
            if (_remainingDuration <= 0f)
                controller.TransitionToState(ActorStateId.Idle);
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            currentRotation = currentRotation.normalized;
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (!motor.GroundingStatus.IsStableOnGround) return;
            if (_pose != null) { currentVelocity = Vector3.zero; return; }
            currentVelocity = Vector3.Lerp(
                currentVelocity,
                Vector3.zero,
                1f - Mathf.Exp(-controller.StableMovementSharpness * deltaTime));
        }

        private UPlayGround.Gameplay.Tag.GameplayTag GetStunAnimKey()
        {
            if (_preferGuardBreakMotion
                && gameActor.Animator.HasMotion(UPlayGround.Data.Actor.Animation.MotionTags.GuardBreak, true))
                return UPlayGround.Data.Actor.Animation.MotionTags.GuardBreak;
            if (gameActor.Animator.HasMotion(UPlayGround.Data.Actor.Animation.MotionTags.Stun, true)) return UPlayGround.Data.Actor.Animation.MotionTags.Stun;
            if (gameActor.Animator.HasMotion(UPlayGround.Data.Actor.Animation.MotionTags.GuardBreak, true)) return UPlayGround.Data.Actor.Animation.MotionTags.GuardBreak;
            if (gameActor.Animator.HasMotion(UPlayGround.Data.Actor.Animation.MotionTags.Hit_F, true)) return UPlayGround.Data.Actor.Animation.MotionTags.Hit_F;
            return UPlayGround.Data.Actor.Animation.MotionTags.Idle;
        }
    }
}
