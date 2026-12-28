using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UnityEngine;

namespace UPlayGround.Combat
{
    /// <summary>
    /// 모든 피격의 실행 진입점. 계산 후 대상에게 적용을 위임하고 최종 결과를 한 번만 기록한다.
    /// </summary>
    public static class CombatResolutionPipeline
    {
        public static CombatResult Execute(IDamageable victim, in HitRequest request)
        {
            if (victim == null
                || victim is UnityEngine.Object unityVictim && unityVictim == null)
                return default;

            if (victim is not ICombatResolvable resolvable)
            {
                Debug.LogError(
                    $"[CombatResolutionPipeline] {victim.GetType().Name}은 ICombatResolvable 계약을 구현하지 않습니다.");
                return default;
            }

            ICombatAffiliationView source = request.ProjectileDamageSource ?? (ICombatAffiliationView)request.Attacker;
            if (source != null
                && victim is ICombatAffiliationView target
                && !CombatRelationUtility.CanDamage(source, target, request.TargetPolicy))
            {
                return default;
            }

            if (!resolvable.CanResolveHit(request))
                return default;
            if (request.ProjectileContact.IsValid && !request.ProjectileContact.Runtime.IsCurrentContact(request.ProjectileContact))
                return default;

            CombatResult resolved = resolvable.ResolveHit(request);
            if (resolved.Defense.ProjectileSource != ProjectileDefenseSource.None)
            {
                ProjectileContact contact = request.ProjectileContact;
                if (!contact.IsValid || !contact.Runtime.TryCommitDefense(contact, resolved.Victim, out ProjectileResponse response))
                    return default;
                DefenseResult defense = new(resolved.Defense.Outcome, false,
                    resolved.Defense.ProjectileSource, resolved.Defense.DefenseActionId, response, resolved.Defense.WardAbsorbed);
                resolved = CombatResult.Build(resolved.Hit, defense, default, ReactionDecision.None, ResourceChangeSet.Empty);
            }
            else if (request.ProjectileContact.IsValid
                && !request.ProjectileContact.Runtime.TryCommitHitContact(request.ProjectileContact)) return default;
            CombatResult result = resolvable.ApplyResolvedHit(request, resolved);
            if (result.Victim is MonsterActor enemy)
                result.Attacker?.Techniques?.OnDamageDealt(enemy, result);
            if ((result.Attacker is CompanionActor && result.Victim is MonsterActor) ||
                (result.Attacker is MonsterActor && result.Victim is CompanionActor))
                CombatFeedbackDispatcher.ShowCompanionContact(result);

            if (request.Attacker is PlayerActor player && victim is MonsterActor
                && result.Damage.FinalDamage > 0f) player.NotifyPetBondCombatAction();

            RecordIfObservable(result);
            return result;
        }

        public static CombatResult ResolvePlayerHit(
            PlayerActor victim,
            in HitRequest request,
            in PlayerDefenseQuery defenseQuery)
        {
            HitContext hit = HitContext.Create(request, victim);
            DefenseResult defense = DefenseResolver.ResolvePlayerDefense(defenseQuery, hit);

            float remaining = 1f;
            if (victim != null && victim.Techniques is { WardCapacity: > 0f } techniques &&
                hit.DefenseType != AttackDefenseType.Unblockable &&
                defense.Outcome is not (DefenseOutcome.Invincible or DefenseOutcome.PerfectDodge) &&
                (!techniques.UsesShield || defense.Outcome == DefenseOutcome.None))
            {
                float incoming = DamageResolver.ResolvePlayerDamage(victim, hit,
                    defense.Outcome is not (DefenseOutcome.GuardBreak or DefenseOutcome.Block)).FinalDamage;
                defense = defense.WithWard(incoming, techniques.WardCapacity);
                if (incoming > 0) remaining -= defense.WardAbsorbed / incoming;
            }
            if (!defense.ShouldApplyDamage)
                return CombatResult.Build(hit, defense, default, ReactionDecision.None, ResourceChangeSet.Empty);

            // 방벽을 먼저 소모한 뒤 남은 피해만 줄인다. 표시와 실제 체력에 같은 값을 전달한다.
            if (victim != null && victim.ActorController?.CurrentState is State.PlayerChargeState charge)
                remaining *= 1f - charge.LoadResistance(hit.DefenseType);
            DamageResult damage = DamageResolver.ResolvePlayerDamage(
                victim,
                hit,
                includeCritical: defense.Outcome is not (DefenseOutcome.GuardBreak or DefenseOutcome.Block),
                damageScale: remaining * (defense.Outcome switch
                {
                    DefenseOutcome.Block => defenseQuery.Rules?.chip ?? 0f,
                    DefenseOutcome.GuardBreak => defenseQuery.Rules?.repeatChip ?? 1f,
                    _ => 1f
                }));
            return BuildDamageResult(hit, defense, damage);
        }

        public static CombatResult ResolveMonsterHit(
            MonsterActor victim,
            in HitRequest request,
            MonsterBreakGauge breakGauge)
        {
            HitContext hit = HitContext.Create(request, victim);
            DefenseResult defense = DefenseResolver.ResolveMonsterDefense(victim.BuildCombatDefenseQuery(), hit);
            if (!defense.ShouldApplyDamage)
                return CombatResult.Build(hit, defense, default, ReactionDecision.None, ResourceChangeSet.Empty);

            DamageResult damage = request.IsSpecialBreak
                ? DamageResolver.ResolveSpecialBreakDamage(
                    victim,
                    request.SpecialDamageByMaxHpRate,
                    request.SpecialFixedDamage,
                    request.SpecialMinReferenceHealth)
                : DamageResolver.ResolveMonsterDamage(victim, hit, breakGauge);
            return BuildDamageResult(hit, defense, damage);
        }

        public static CombatResult WithReaction(in CombatResult result, in ReactionDecision reaction)
        {
            return CombatResult.Build(
                result.Hit,
                result.Defense,
                result.Damage,
                reaction,
                result.Resources);
        }

        public static CombatResult WithReactionAndResources(
            in CombatResult result,
            in ReactionDecision reaction,
            in ResourceChangeSet resources)
        {
            return CombatResult.Build(
                result.Hit,
                result.Defense,
                result.Damage,
                reaction,
                resources);
        }

        public static CombatResult WithMonsterAppliedResources(
            in CombatResult result,
            in ReactionDecision reaction,
            float poiseDamageApplied,
            float breakDamageApplied)
        {
            return WithReactionAndResources(
                result,
                reaction,
                result.Resources.WithPoiseAndBreak(poiseDamageApplied, breakDamageApplied));
        }

        public static void RecordIfDamageApplied(in CombatResult result)
        {
            if (!result.DamageApplied || result.FinalDamage <= 0f)
                return;

            CombatLogRecorder.Record(result);
        }

        public static void RecordIfObservable(in CombatResult result)
        {
            if (result.DamageApplied)
            {
                if (result.FinalDamage > 0f)
                    CombatLogRecorder.Record(result);
                return;
            }

            if (result.DefenseOutcome != DefenseOutcome.None)
                CombatLogRecorder.Record(result);
        }

        private static CombatResult BuildDamageResult(
            in HitContext hit,
            in DefenseResult defense,
            in DamageResult damage)
        {
            return CombatResult.Build(
                hit,
                defense,
                damage,
                ReactionDecision.None,
                ResourceChangeSet.FromDamage(damage.FinalDamage));
        }
    }
}
