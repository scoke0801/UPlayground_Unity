using UPlayGround.Data;
using UPlayGround.Ability.Core;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Combat;
using UnityEngine;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Animation;
using UPlayGround.Data.Stat;

namespace UPlayGround.Combat
{
    public enum HitRequestType
    {
        Standard,
        SpecialBreak,
        CompanionLink,
    }

    /// <summary>
    /// 공격자 영역에서 피격자 영역으로 전달되는 불변 입력 값.
    /// 가변 런타임 데이터인 AttackData를 피격 경계에서 복사해 이후 처리 중 값이 바뀌지 않게 한다.
    /// </summary>
    public readonly struct HitRequest
    {
        public readonly GameActor Attacker;
        public readonly MotionSetAsset MotionAsset;
        public readonly string AbilityId;
        public readonly int CastFrame;
        public readonly bool RouteFinish, PreciseInput, SwapAttack, JumpFinish;
        public readonly string AbilityVariantId;
        public readonly string MotionKey;
        public readonly int HitPhaseIndex;
        public readonly AttackKind AttackKind;
        public readonly AttackReactionType ReactionType;
        public readonly AttackDefenseType DefenseType;
        public readonly float Damage;
        public readonly UPlayGround.Data.ReactiveEnvironment.EnvironmentHitPayload EnvironmentHit;
        public readonly float PoiseDamage;
        public readonly float BreakDamage;
        public readonly float ReactionDuration;
        public readonly bool ForceReaction;
        public readonly bool ForceBreakExpose;
        public readonly float CriticalMultiplier;
        public readonly bool IsCounterAttack;
        public readonly bool UseCounterHitFeedback;
        public readonly bool IsProjectile;
        public readonly WeaponImpact WeaponHit;
        public readonly ContactFeedbackSO ContactFeedback;
        public readonly PlayerImpactRole ImpactRole;
        public readonly int SpentCells;
        public readonly bool IsReflectableProjectile;
        public readonly ProjectileContact ProjectileContact;
        public readonly ProjectileDamageSource ProjectileDamageSource;
        public readonly Vector3 HitPoint;
        public readonly Vector3 AttackDirection;
        public readonly float? MotionPower;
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
        public readonly float SpecialDamageByMaxHpRate;
        public readonly float SpecialFixedDamage;
        public readonly float SpecialMinReferenceHealth;
        public readonly CombatTargetPolicy TargetPolicy;
        /// <summary>같은 창의 결과를 모은 뒤 대표 피격자 한 명에게만 충돌음을 요청한다.</summary>
        public readonly bool GroupImpact;

        public bool IsSpecialBreak => RequestType == HitRequestType.SpecialBreak;

        public HitRequest(
            GameActor attacker,
            MotionSetAsset motionAsset,
            int hitPhaseIndex,
            AttackKind attackKind,
            AttackReactionType reactionType,
            AttackDefenseType defenseType,
            float damage,
            float poiseDamage,
            float breakDamage,
            float reactionDuration,
            bool forceReaction,
            bool forceBreakExpose,
            float criticalMultiplier,
            bool isCounterAttack,
            bool useCounterHitFeedback,
            bool isProjectile,
            Vector3 hitPoint,
            Vector3 attackDirection,
            GameObject hitTarget,
            string hitParticleName,
            float pullForce,
            float airborneForce,
            float knockbackForce,
            float knockbackDrag,
            float grabDuration,
            GameplayTag victimForcedMotionSlot,
            bool guaranteedReaction,
            AttackReactionData reactionData,
            HitRequestType requestType = HitRequestType.Standard,
            float specialDamageByMaxHpRate = 0f,
            float specialFixedDamage = 0f,
            float specialMinReferenceHealth = 0f,
            bool isReflectableProjectile = false,
            string abilityId = null,
            string abilityVariantId = null,
            string motionKey = null,
            CombatTargetPolicy targetPolicy = CombatTargetPolicy.Hostile,
            UPlayGround.Data.ReactiveEnvironment.EnvironmentHitPayload environment = default,
            ProjectileContact projectileContact = default, ProjectileDamageSource projectileDamageSource = null,
            bool groupImpact = false, float? motionPower = null, float airborneSlamSpeed = 0f,
            bool routeFinish = false, bool preciseInput = false, bool swapAttack = false, bool jumpFinish = false,
            WeaponImpact weaponHit = default, ContactFeedbackSO contactFeedback = null,
            PlayerImpactRole impactRole = PlayerImpactRole.Default, int spentCells = 0, int castFrame = 0)
        {
            GroupImpact = groupImpact;
            CastFrame = castFrame;
            MotionPower = motionPower;
            Attacker = attacker;
            MotionAsset = motionAsset;
            AbilityId = abilityId;
            RouteFinish = routeFinish;
            PreciseInput = preciseInput;
            SwapAttack = swapAttack;
            JumpFinish = jumpFinish;
            AbilityVariantId = abilityVariantId;
            MotionKey = motionKey;
            HitPhaseIndex = hitPhaseIndex;
            AttackKind = attackKind;
            ReactionType = reactionType;
            DefenseType = defenseType;
            Damage = damage;
            EnvironmentHit = environment;
            PoiseDamage = poiseDamage;
            BreakDamage = breakDamage;
            ReactionDuration = reactionDuration;
            ForceReaction = forceReaction;
            ForceBreakExpose = forceBreakExpose;
            CriticalMultiplier = criticalMultiplier;
            IsCounterAttack = isCounterAttack;
            UseCounterHitFeedback = useCounterHitFeedback;
            IsProjectile = isProjectile;
            WeaponHit = weaponHit;
            ContactFeedback = contactFeedback;
            ImpactRole = impactRole;
            SpentCells = spentCells;
            IsReflectableProjectile = isReflectableProjectile;
            ProjectileContact = projectileContact;
            ProjectileDamageSource = projectileDamageSource;
            HitPoint = hitPoint;
            AttackDirection = attackDirection;
            HitTarget = hitTarget;
            HitParticleName = hitParticleName;
            PullForce = pullForce;
            AirborneForce = airborneForce;
            AirborneSlamSpeed = airborneSlamSpeed;
            KnockbackForce = knockbackForce;
            KnockbackDrag = knockbackDrag;
            GrabDuration = grabDuration;
            VictimForcedMotionSlot = victimForcedMotionSlot;
            GuaranteedReaction = guaranteedReaction;
            ReactionData = reactionData;
            RequestType = requestType;
            SpecialDamageByMaxHpRate = specialDamageByMaxHpRate;
            SpecialFixedDamage = specialFixedDamage;
            SpecialMinReferenceHealth = specialMinReferenceHealth;
            TargetPolicy = targetPolicy;
        }

        public static HitRequest FromAttackData(AttackData data, bool groupImpact = false)
            => FromAttackData(data, groupImpact, 1f);

        /// <summary>노출을 소비하지 않는 동료의 확정 타격이다.</summary>
        public static HitRequest FromCompanionLink(AttackData data)
            => FromAttackData(data, false, 1f, HitRequestType.CompanionLink);

        public static HitRequest FromAttackData(AttackData data, bool groupImpact, float damageScale)
            => FromAttackData(data, groupImpact, damageScale, HitRequestType.Standard);

        private static HitRequest FromAttackData(AttackData data, bool groupImpact, float damageScale,
            HitRequestType requestType)
        {
            if (data == null)
                return default;

            float criticalMultiplier = ResolveCriticalMultiplier(data);

            return new HitRequest(
                // 유효한 투사체도 발사한 동료가 교대 도중 파괴될 수 있다.
                data.attacker != null ? data.attacker : null,
                data.motionAsset,
                data.hitPhaseIndex,
                data.attackKind,
                data.reactionType,
                data.defenseType,
                data.ResolvedDamage * damageScale,
                data.poiseDamage,
                data.breakDamage,
                data.reactionDuration,
                data.forceReaction,
                data.forceBreakExpose,
                criticalMultiplier,
                data.isCounterAttack,
                data.useCounterHitFeedback,
                data.isProjectile,
                data.hitPoint,
                data.ResolvedAttackDirection,
                data.hitTarget,
                data.hitParticleName,
                data.pullForce,
                data.airborneForce,
                data.knockbackForce,
                data.knockbackDrag,
                data.grabDuration,
                data.victimForcedMotionSlot,
                data.guaranteedReaction,
                data.ResolveReactionData(),
                requestType: requestType,
                isReflectableProjectile: data.isReflectableProjectile,
                abilityId: data.abilityId,
                abilityVariantId: data.abilityVariantId,
                motionKey: data.motionKey,
                environment: data.environment,
                projectileContact: data.projectileContact,
                projectileDamageSource: data.projectileDamageSource, groupImpact: groupImpact,
                motionPower: data.HasMotionImpact ? data.motionImpact.Power : null,
                airborneSlamSpeed: data.airborneSlamSpeed,
                routeFinish: data.routeFinish, preciseInput: data.preciseInput,
                swapAttack: data.swapAttack, jumpFinish: data.jumpFinish, weaponHit: data.weaponHit,
                contactFeedback: data.contactFeedback, impactRole: data.impactRole, spentCells: data.spentCells, castFrame: data.castFrame);
        }

        private static float ResolveCriticalMultiplier(AttackData data)
        {
            if (data == null)
                return 1f;
            if (data.projectileDamageSource != null)
                return data.projectileDamageSource.Launch.CriticalMultiplier;

            // AttackData가 이미 1보다 큰 배율을 들고 있으면 스킬/특수공격이 강제한 치명타로 본다.
            if (data.criticalMultiplier > 1f)
                return data.criticalMultiplier;

            GameActor attacker = data.attacker;
            if (attacker == null || attacker.AbilitySystem == null)
                return 1f;

            attacker.AbilitySystem.TryGetAttribute(
                global::UPlayGround.Data.Stat.Attributes.Combat.CritRate,
                current: true,
                out float rawCritRate);
            float critRate = Mathf.Clamp01(rawCritRate);
            if (critRate <= 0f)
                return 1f;

            if (Random.value > critRate)
                return 1f;

            return attacker.AbilitySystem.TryGetAttribute(
                global::UPlayGround.Data.Stat.Attributes.Combat.CritMultiplier,
                current: true,
                out float multiplier)
                ? Mathf.Max(1f, multiplier)
                : 1f;
        }

        public static HitRequest CreateSpecialBreak(
            GameActor attacker,
            MonsterActor victim,
            float damageByMaxHpRate,
            float fixedDamage,
            float minReferenceHealth,
            Vector3 hitPoint)
        {
            float effectiveHealth = Mathf.Max(
                victim != null ? victim.MaxHealth : 0f,
                Mathf.Max(0f, minReferenceHealth));
            float requestedDamage = Mathf.Max(0f, fixedDamage)
                                    + effectiveHealth * Mathf.Max(0f, damageByMaxHpRate);
            return new HitRequest(
                attacker,
                default,
                0,
                AttackKind.FinishAttack,
                AttackReactionType.Knockdown,
                AttackDefenseType.Unblockable,
                requestedDamage,
                0f,
                0f,
                0f,
                false,
                false,
                1f,
                false,
                false,
                false,
                hitPoint,
                Vector3.zero,
                victim != null ? victim.gameObject : null,
                null,
                0f,
                0f,
                0f,
                0f,
                0f,
                default,
                true,
                null,
                HitRequestType.SpecialBreak,
                damageByMaxHpRate,
                fixedDamage,
                minReferenceHealth);
        }

        /// <summary>MotionEvent 기반 피니시 공격을 치명 피해 정책에 전달할 불변 문맥으로 만든다.</summary>
        public static HitRequest CreateFinishAttack(
            GameActor attacker,
            MonsterActor victim,
            Vector3 attackDirection)
        {
            return new HitRequest(
                attacker,
                default,
                0,
                AttackKind.FinishAttack,
                AttackReactionType.Knockdown,
                AttackDefenseType.Unblockable,
                victim != null ? victim.CurrentHealth : 0f,
                0f,
                0f,
                0f,
                false,
                false,
                1f,
                false,
                false,
                false,
                victim != null ? victim.transform.position : Vector3.zero,
                attackDirection,
                victim != null ? victim.gameObject : null,
                null,
                0f,
                0f,
                0f,
                0f,
                0f,
                default,
                true,
                null);
        }

        /// <summary>
        /// 상태/애니메이션 계층의 기존 API를 위한 변환이다.
        /// 전투 판정과 계산에는 이 객체를 사용하지 않는다.
        /// </summary>
        public AttackData ToReactionData()
        {
            return new AttackData
            {
                attacker = Attacker,
                motionAsset = MotionAsset,
                abilityId = AbilityId, castFrame = CastFrame,
                abilityVariantId = AbilityVariantId,
                motionKey = MotionKey,
                hitPhaseIndex = HitPhaseIndex,
                attackKind = AttackKind,
                reactionType = ReactionType,
                defenseType = DefenseType,
                damage = Damage,
                environment = EnvironmentHit,
                poiseDamage = PoiseDamage,
                breakDamage = BreakDamage,
                reactionDuration = ReactionDuration,
                forceReaction = ForceReaction,
                forceBreakExpose = ForceBreakExpose,
                criticalMultiplier = CriticalMultiplier,
                isCounterAttack = IsCounterAttack,
                useCounterHitFeedback = UseCounterHitFeedback,
                isProjectile = IsProjectile,
                weaponHit = WeaponHit,
                contactFeedback = ContactFeedback,
                impactRole = ImpactRole,
                spentCells = SpentCells,
                preciseInput = PreciseInput,
                isReflectableProjectile = IsReflectableProjectile,
                projectileContact = ProjectileContact,
                projectileDamageSource = ProjectileDamageSource,
                hitPoint = HitPoint,
                attackDirection = AttackDirection,
                hitTarget = HitTarget,
                hitParticleName = HitParticleName,
                pullForce = PullForce,
                airborneForce = AirborneForce,
                airborneSlamSpeed = AirborneSlamSpeed,
                knockbackForce = KnockbackForce,
                knockbackDrag = KnockbackDrag,
                grabDuration = GrabDuration,
                victimForcedMotionSlot = VictimForcedMotionSlot,
                guaranteedReaction = GuaranteedReaction,
                reactionData = ReactionData,
            };
        }
    }
}
