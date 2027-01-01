using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Animation;

namespace UPlayGround.Combat
{
    /// <summary>
    /// 단일 히트 1회의 입력 정보를 표현하는 값 객체 (P1 도입).
    /// HitRequest와 피격 대상을 결합한 파이프라인 입력이다.
    /// </summary>
    public readonly struct HitContext
    {
        public readonly GameActor Attacker;
        public readonly GameActor Victim;
        public readonly MotionSetAsset MotionAsset;
        public readonly string AbilityId;
        public readonly bool WasAirborne;
        public readonly bool RouteFinish, PreciseInput, SwapAttack, JumpFinish;
        public readonly string AbilityVariantId;
        public readonly string MotionKey;
        public readonly int HitPhaseIndex;
        public readonly AttackKind AttackKind;
        public readonly WeaponImpact WeaponHit;
        public readonly bool IsHaftContact;
        public readonly ContactFeedbackSO ContactFeedback;
        public readonly PlayerImpactRole ImpactRole;
        public readonly int SpentCells;
        public readonly AttackReactionType ReactionType;
        public readonly AttackDefenseType DefenseType;

        /// <summary>적용 전 raw 입력 피해(attackData.damage). 최종 피해는 <see cref="DamageResult"/>가 담는다.</summary>
        public readonly float Damage;
        public readonly float PoiseDamage;
        public readonly float BreakDamage;
        public readonly bool IsCounterAttack;
        public readonly bool UseCounterHitFeedback;
        public readonly bool IsProjectile;
        public readonly bool IsReflectableProjectile;
        public readonly ProjectileContact ProjectileContact;
        public readonly ProjectileDamageSource ProjectileDamageSource;
        public readonly float ReactionDuration;
        public readonly bool ForceReaction;
        public readonly bool ForceBreakExpose;
        public readonly float CriticalMultiplier;

        /// <summary>raw attackData.hitPoint. 피드백의 zero 폴백 판정이 동일하게 동작하도록 가공하지 않고 보관한다.</summary>
        public readonly Vector3 HitPoint;
        public readonly Vector3 AttackDirection;
        public readonly GameObject HitTarget;
        public readonly string HitParticleName;
        public readonly float PullForce;
        public readonly float AirborneForce;
        public readonly float AirborneSlamSpeed;
        public readonly float KnockbackForce;
        public readonly float KnockbackDrag;
        public readonly float GrabDuration;
        public readonly GameplayTag VictimForcedMotionSlot;
        public readonly bool GuaranteedReaction;
        public readonly AttackReactionData ReactionData;
        public readonly HitRequestType RequestType;
        public bool IsSpecialBreak => RequestType == HitRequestType.SpecialBreak;

        public HitContext(in HitRequest request, GameActor victim)
        {
            Attacker = request.Attacker;
            Victim = victim;
            WasAirborne = victim is MonsterActor monster && monster.CurrentReactionState == CombatReactionState.Airborne;
            MotionAsset = request.MotionAsset;
            AbilityId = request.AbilityId;
            RouteFinish = request.RouteFinish;
            PreciseInput = request.PreciseInput;
            SwapAttack = request.SwapAttack;
            JumpFinish = request.JumpFinish;
            AbilityVariantId = request.AbilityVariantId;
            MotionKey = request.MotionKey;
            HitPhaseIndex = request.HitPhaseIndex;
            AttackKind = request.AttackKind;
            WeaponHit = request.WeaponHit;
            // 피격 직후의 밀림이나 기술 종료로 소리와 입자의 거리 판정이 갈리지 않도록 한 번만 읽는다.
            IsHaftContact = request.WeaponHit.thrust && request.Attacker != null
                && request.Attacker.Techniques?.IsHaftContact(request.HitPoint) == true;
            ContactFeedback = request.ContactFeedback;
            ImpactRole = request.ImpactRole;
            SpentCells = request.SpentCells;
            ReactionType = request.ReactionType;
            DefenseType = request.DefenseType;
            Damage = request.Damage;
            PoiseDamage = request.PoiseDamage;
            BreakDamage = request.BreakDamage;
            ReactionDuration = request.ReactionDuration;
            ForceReaction = request.ForceReaction;
            ForceBreakExpose = request.ForceBreakExpose;
            CriticalMultiplier = request.CriticalMultiplier;
            IsCounterAttack = request.IsCounterAttack;
            UseCounterHitFeedback = request.UseCounterHitFeedback;
            IsProjectile = request.IsProjectile;
            IsReflectableProjectile = request.IsReflectableProjectile;
            ProjectileContact = request.ProjectileContact;
            ProjectileDamageSource = request.ProjectileDamageSource;
            HitPoint = request.HitPoint;
            AttackDirection = request.AttackDirection;
            HitTarget = request.HitTarget;
            HitParticleName = request.HitParticleName;
            PullForce = request.PullForce;
            AirborneForce = request.AirborneForce;
            AirborneSlamSpeed = request.AirborneSlamSpeed;
            KnockbackForce = request.KnockbackForce;
            KnockbackDrag = request.KnockbackDrag;
            GrabDuration = request.GrabDuration;
            VictimForcedMotionSlot = request.VictimForcedMotionSlot;
            GuaranteedReaction = request.GuaranteedReaction;
            ReactionData = request.ReactionData;
            RequestType = request.RequestType;
        }

        public static HitContext Create(in HitRequest request, GameActor victim)
            => new HitContext(request, victim);
    }
}
