using System;
using UnityEngine;
using UPlayGround.Manager;
using UPlayGround.Particle;

namespace UPlayGround.Data.Event
{
    /// <summary>검날 소켓의 평가가 끝난 뒤 검흔을 열고, 중단 시 새 표본만 차단한다.</summary>
    [Serializable]
    [MotionEventDescriptor("BladeWake", "VFX / SFX", 0, "몬스터의 검날을 따라 굴절과 잔류 입자를 남깁니다.", "검흔", "blade")]
    public sealed class BladeWakeEvent : MotionEventBase
    {
        public BladeWakeProfile profile;

        public override bool RequiresPostEvaluation => true;
        public override string GetDisplayName() => "검흔";

        public override void Execute(GameObject target)
        {
            if (!target || !profile || !profile.prefab || !SourceExecutor) return;
            var actor = target.GetComponentInParent<MonsterActor>();
            if (!actor || !actor.Combat || !Services.TryGet<IParticleEffectService>(out var pool)) return;
            var combat = actor.Combat;
            combat.DuelSockets(out var guard, out var tip, out _);
            if (!guard || !tip) return;

            combat.ActiveWake?.Finish();
            var particles = pool.RentParticles(profile.prefab, profile.capacity);
            if (!particles) return;
            if (!particles.TryGetComponent<BladeWake>(out var wake))
            {
                pool.ReturnParticles(particles, true);
                return;
            }

            combat.ActiveWake = wake;
            wake.Begin(this, combat, guard, tip, particles, pool);
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (!target) return;
            var actor = target.GetComponentInParent<MonsterActor>();
            if (actor && actor.Combat && actor.Combat.ActiveWake &&
                actor.Combat.ActiveWake.Source == this)
                actor.Combat.ActiveWake.Finish();
        }
    }
}
