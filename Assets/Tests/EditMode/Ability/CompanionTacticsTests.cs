using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Party;
using Use = UPlayGround.Data.Party.CompanionSkillUse;
using Priority = UPlayGround.CompanionOpportunity.Priority;

namespace UPlayGround.Ability.Tests
{
    public sealed class CompanionTacticsTests
    {
        private static PartyConfigSO.CompanionSettings Rules => AssetDatabase.LoadAssetAtPath<PartyConfigSO>(
            "Assets/10.Datas/Party/PartyConfig.asset").companions;

        [Test]
        public void SkillRulesReferenceDistinctPlayableAbilities()
        {
            var rules = Rules;
            var seen = new HashSet<string>();
            Use supported = Use.Normal;
            foreach (var rule in rules.skillRules)
            {
                Assert.IsNotNull(rule.ability);
                Assert.IsTrue(seen.Add(rule.ability.abilityId), rule.ability.name);
                Assert.IsNotEmpty(rule.ability.variants, rule.ability.name);
                Assert.AreEqual(rule.use, rules.SkillUse(rule.ability));
                supported |= rule.use;
            }
            foreach (Use use in System.Enum.GetValues(typeof(Use)))
                Assert.AreEqual(use, supported & use);
            Assert.AreEqual(Use.Normal, rules.SkillUse(null));
        }

        [Test]
        public void ProtectsActualAttackAndReleasesAfterSwitch()
        {
            var situation = new CompanionOpportunity { protectAim = true, clustered = true };
            const Use pull = Use.Gather | Use.Displace;
            Assert.AreEqual(Priority.Skip, situation.Rank(pull, false, true));
            Assert.AreEqual(Priority.Opportunity, situation.Rank(Use.Area, true, true));
            situation.protectAim = false;
            Assert.AreEqual(Priority.Opportunity, situation.Rank(pull, false, true));
            situation.clustered = false;
            Assert.AreEqual(Priority.Skip, situation.Rank(pull, false, true));
        }

        [Test]
        public void DoesNotStackCareOrSpendEmptyShield()
        {
            var situation = new CompanionOpportunity();
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Heal, true, true));
            situation.injured = situation.threatened = true;
            Assert.AreEqual(Priority.Heal, situation.Rank(Use.Heal, true, true));
            situation.covered = Use.Heal;
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Heal, true, true));
            const Use cover = Use.Ward | Use.SpendCells;
            Assert.AreEqual(Priority.Skip, situation.Rank(cover, true, true));
            situation.hasCells = true;
            Assert.AreEqual(Priority.Ward, situation.Rank(cover, true, true));
        }

        [Test]
        public void SavesLongSkillsUntilOpeningAndRejectsLateImpact()
        {
            var situation = new CompanionOpportunity();
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Punish, true, true));
            Assert.AreEqual(Priority.Routine, situation.Rank(Use.Normal, false, true));
            situation.guarded = true;
            Assert.AreEqual(Priority.Interrupt, situation.Rank(Use.OpenGuard, true, true));
            situation.guarded = false;
            situation.channel = true;
            Assert.AreEqual(Priority.Interrupt, situation.Rank(Use.Punish, true, true));
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Punish, true, false));
            situation.channel = false;
            situation.opening = true;
            Assert.AreEqual(Priority.Opportunity, situation.Rank(Use.Punish, true, true));
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Displace, false, true));
            situation.covered = Use.Punish;
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Punish, true, true));
        }

        [Test]
        public void ReversalRequiresIncomingHit()
        {
            var situation = new CompanionOpportunity();
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Counter, false, true));
            situation.responding = true;
            Assert.AreEqual(Priority.Counter, situation.Rank(Use.Counter, false, true));
            Assert.AreEqual(Priority.Skip, situation.Rank(Use.Normal, false, true));
        }

        [Test]
        public void EscapeChecksImpactAndDestinationIncludingSecondWarning()
        {
            var center = Vector3.zero;
            var end = Vector3.right * 5f;
            var warning = new EnemyAttackThreat(null, null, center, 2, 1, false, 0);
            Assert.IsTrue(CompanionBattlefield.ClearsWarning(warning, center, end, 3, .3f));
            Assert.IsFalse(CompanionBattlefield.ClearsWarning(warning, center, end, 2, .3f));
            Assert.IsFalse(CompanionBattlefield.ClearsWarning(warning, -end, end, 5, .3f));
            Assert.IsFalse(CompanionBattlefield.ClearsWarning(warning, end, center, 1, .3f));
            var second = new EnemyAttackThreat(null, null, end, 1, 2, false, 0);
            Assert.IsFalse(CompanionBattlefield.ClearsWarning(second, center, end, 3, .3f));
        }

        [Test]
        public void LateHelperSavesNoTimeEvenWhenFirstHadToTravel()
        {
            var rules = Rules;
            float saving = CompanionActor.RescueTimeSaved(rules, 1, 0, 0, false);
            Assert.AreEqual(rules.rescueSeconds - rules.groupSeconds, saving, .0001f);
            Assert.Greater(saving, rules.rescueMinGain);
            Assert.Less(CompanionActor.RescueTimeSaved(rules, 1, 1, 1, false), saving);
            Assert.Less(CompanionActor.RescueTimeSaved(rules, 1, 0, 0, true), saving);
            Assert.AreEqual(0, CompanionActor.RescueTimeSaved(rules, .1f, 0, rules.rescueSeconds, false));
        }
    }
}
