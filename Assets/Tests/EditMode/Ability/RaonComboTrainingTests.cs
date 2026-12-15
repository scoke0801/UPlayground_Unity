using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Event;
using UPlayGround.Data.Party;
using UPlayGround.Gameplay.Ability;

namespace UPlayGround.Ability.Tests
{
    /// <summary>훈련 안내와 Raon의 실제 연계 데이터가 같은 분기·모션을 사용하는지 검사한다.</summary>
    public sealed class RaonComboTrainingTests
    {
        private const string SetPath = "Assets/10.Datas/Ability/Player/Raon/AbilitySet_Raon.asset";
        private AbilitySetSO Set => AssetDatabase.LoadAssetAtPath<AbilitySetSO>(SetPath);

        [Test]
        public void 난무_두_변형은_중간_카메라와_전체감속을_생략하고_끝에만_강세를_준다()
        {
            const string path = "Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/GA_PlayerKatanaAttackData_Flurry.asset";
            var variants = AssetDatabase.LoadAllAssetsAtPath(path).OfType<UPlayGroundMotionAbilityPayloadSO>().ToArray();
            Assert.That(variants.Length, Is.EqualTo(2));
            var policy = AssetDatabase.LoadAssetAtPath<PlayerExecutionPolicySO>("Assets/10.Datas/Combat/Policy/PlayerExecutionPolicy.asset");
            foreach (var variant in variants)
            {
                var phases = variant.attackInfo.baseInfo.hitPhases;
                Assert.That(phases.Count, Is.GreaterThan(1));
                for (int i = 0; i < phases.Count; i++)
                {
                    bool last = i == phases.Count - 1;
                    Assert.That(phases[i].impactRole, Is.EqualTo(last ? PlayerImpactRole.Heavy : PlayerImpactRole.Flurry));
                    var tier = policy.ResolveContact(global::UPlayGround.Data.EnumType.AttackKind.SkillAttack, false,
                        phases[i].impactRole, false);
                    Assert.That(tier.skipCamera, Is.EqualTo(!last));
                    Assert.That(tier.pulse, Is.Zero);
                    Assert.That(tier.duration, Is.InRange(tier.minDuration, tier.maxDuration));
                }
            }
            Assert.That(policy.flurry.maxDuration, Is.LessThan(policy.contact.minDuration));
            Assert.That(policy.accent.maxDuration, Is.LessThan(policy.finisher.minDuration));
            Assert.That(policy.finisher.duration, Is.LessThan(policy.exposure.duration));
        }

        [Test]
        public void 회피_복귀는_적중한_약공격에서만_기존_마무리로_연결한다()
        {
            var view = PlayerCombatAbilityDataView.Build(Set);
            var routes = view.comboRoutes.Where(r => r.dodgeResumeSeconds > 0).ToArray();
            Assert.That(routes.Length, Is.EqualTo(4));
            Assert.That(routes.All(r => r.HasSourceCondition && r.perfectUnlockAbility != null), Is.True);
            var context = new ComboRouteContext(new MotionKey("Katana.Light.01"), true);
            var route = ComboRouteResolver.Resolve(new[] { ComboInputToken.Dodge, ComboInputToken.HeavyAttack },
                view.comboRoutes, null, true, context: context);
            Assert.That(route, Is.Not.Null);
            Assert.That(route.dodgeResumeSeconds, Is.EqualTo(0.3f));
            Assert.That(route.attackInfo.motionKey, Is.EqualTo(new MotionKey("Katana.Light.07")));
            Assert.That(view.liteComboAttackList[2].baseInfo.GetHitPhase(0).impactRole, Is.EqualTo(PlayerImpactRole.Accent));
            Assert.That(view.liteComboAttackList[3].baseInfo.GetHitPhase(0).impactRole, Is.EqualTo(PlayerImpactRole.Flurry));
            Assert.That(view.liteComboAttackList[3].baseInfo.GetHitPhase(1).impactRole, Is.EqualTo(PlayerImpactRole.Accent));
        }

        [TestCase("Arin")]
        [TestCase("Raon")]
        public void 약_3타는_공유_모션을_보존하고_마지막_판정_안에서_연계를_받는다(string actor)
        {
            const string folder = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/";
            var map = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(folder + actor + "_WeaponMotions.asset");
            var key = new MotionKey("Katana.Light.02");
            var part = map.GetAbilityMotionAsset(key).motionSet.motions.Single();
            var original = map.fallbackMotionSet.GetAbilityMotionAsset(key).motionSet.motions.Single();
            var window = part.events.OfType<ComboWindowEvent>().Single();
            var baseline = original.events.OfType<ComboWindowEvent>().Single();
            var hit = part.events.OfType<BeginCollisionEvent>().OrderBy(e => e.endTime).Last();
            Assert.That(part.motionClip, Is.SameAs(original.motionClip));
            Assert.That(baseline.startTime, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(window.startTime, Is.InRange(hit.startTime, hit.endTime));
            Assert.That(window.endTime, Is.EqualTo(baseline.endTime));
            Assert.That(hit.endTime, Is.EqualTo(original.events.OfType<BeginCollisionEvent>().Max(e => e.endTime)));
        }

        [Test]
        public void 강공격은_세_타를_유지하고_갑옷_가르기만_해금한다()
        {
            var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>("Assets/10.Datas/Party/SkillTree/CharacterSkillTree_Raon.asset");
            var service = new CharacterSkillProgressionService();
            var type = global::UPlayGround.Data.EnumType.CharacterActorType.Raon;
            service.Configure(new[] { tree }, new SkillPointRule(), _ => 50);
            var sequence = Set.GetCombatSequence(PlayerCombatAbilitySlot.HeavyCombo);
            Assert.That(service.GetUnlockedComboCount(type, PlayerCombatAbilitySlot.HeavyCombo, sequence), Is.EqualTo(3));
            Assert.That(service.IsAbilityUnlocked(type, "Player.Katana.Heavy.05"), Is.False);
            foreach (string node in new[] { "SharpenedEdge", "KeenEye", "FlowingNinth", "Accuracy", "Tempo", "Edge", "Pressure" })
                Assert.That(service.TryTakeNode(type, "Bokusei.Attack." + node), Is.True, node);
            Assert.That(service.IsAbilityUnlocked(type, "Player.Katana.Heavy.05"), Is.False);
            Assert.That(service.TryTakeNode(type, "Bokusei.Attack.HeavyFinisher"), Is.True);
            Assert.That(service.GetUnlockedComboCount(type, PlayerCombatAbilitySlot.HeavyCombo, sequence), Is.EqualTo(3));
            Assert.That(service.IsAbilityUnlocked(type, "Player.Katana.Heavy.05"), Is.True);
            Assert.That(service.TryRespec(type), Is.True);
            Assert.That(service.GetUnlockedComboCount(type, PlayerCombatAbilitySlot.HeavyCombo, sequence), Is.EqualTo(3));
            Assert.That(service.IsAbilityUnlocked(type, "Player.Katana.Heavy.05"), Is.False);
        }

        [Test]
        public void 교체공격은_서로_다른_클립과_전체_타격_및_후속분기를_가진다()
        {
            var mapping = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Bokusei_KatanaAnimationSet.asset");
            var clips = new HashSet<UnityEngine.AnimationClip>();
            clips.Add(mapping.GetAbilityMotionAsset(new MotionKey("Katana.Light.00")).motionSet.motions[0].motionClip);
            var view = PlayerCombatAbilityDataView.Build(Set);
            foreach (string key in new[] { "Katana.Entry", "Katana.EntryGroggy", "Katana.EntryAirborne", "Katana.SwapEvade", "Katana.SwapSpecial" })
            {
                var part = mapping.GetAbilityMotionAsset(new MotionKey(key)).motionSet.motions.Single();
                Assert.That(clips.Add(part.motionClip), Is.True, key);
                var hits = part.events.OfType<BeginCollisionEvent>().ToArray();
                CollectionAssert.AreEquivalent(Enumerable.Range(0, key == "Katana.SwapSpecial" ? 4 : 1), hits.Select(h => h.hitPhaseIndex));
                var window = part.events.OfType<ComboWindowEvent>().Single();
                Assert.That(window.startTime, Is.GreaterThanOrEqualTo(hits.Max(h => h.endTime)));
                Assert.That(window.endTime, Is.InRange(window.startTime, part.Duration));
                foreach (var token in new[] { ComboInputToken.LightAttack, ComboInputToken.HeavyAttack })
                    Assert.That(ComboRouteResolver.Resolve(new[] { token }, view.comboRoutes, null, true,
                        context: new ComboRouteContext(new MotionKey(key))), Is.Not.Null, key);
            }
            Assert.That(mapping.GetAbilityMotionAsset(new MotionKey("Katana.Light.09")).motionSet.motions[0].motionClip,
                Is.Not.SameAs(mapping.GetAbilityMotionAsset(new MotionKey("Katana.Light.00")).motionSet.motions[0].motionClip));
        }

        [TestCase(0, "Katana.Rising")]
        [TestCase(1, "Katana.Sweep")]
        [TestCase(2, "Katana.Armor")]
        [TestCase(3, "Katana.Cut")]
        [TestCase(4, "Katana.Cut")]
        [TestCase(5, "Katana.Cut")]
        public void 무기_마무리는_적중과_무관하게_현재_모션을_따른다(int index, string expected)
        {
            var view = PlayerCombatAbilityDataView.Build(Set);
            var input = new[] { ComboInputToken.HeavyAttack };
            foreach (bool hit in new[] { false, true })
            {
                var context = new ComboRouteContext(new MotionKey($"Katana.Light.{index:00}"), hit);
                var route = ComboRouteResolver.Resolve(input, view.comboRoutes, null, true, context: context);
                Assert.That(route?.routeName, Is.EqualTo(expected));
                Assert.That(ComboRouteResolver.Resolve(input, view.comboRoutes, null, true, _ => false, context), Is.Null);
                Assert.That(ComboRouteResolver.Resolve(input, view.comboRoutes, null, false, context: context), Is.Null);
            }
        }

        [TestCase(ComboInputToken.LightAttack, "Raon.Flow.SkillLight")]
        [TestCase(ComboInputToken.HeavyAttack, "Raon.Flow.SkillHeavy")]
        public void 스킬_후속은_장착_슬롯과_무관하게_모션으로_구별한다(ComboInputToken token, string expected)
        {
            var view = PlayerCombatAbilityDataView.Build(Set);
            var route = ComboRouteResolver.Resolve(new[] { token }, view.comboRoutes, null, true,
                context: new ComboRouteContext(new MotionKey("Raon.Ability")));
            Assert.That(route?.routeName, Is.EqualTo(expected));
        }

        [Test]
        public void 라온_체인과_궁극기_및_성장_해금을_보존한다()
        {
            Assert.That(Set.baseSet, Is.Not.Null);
            foreach (PlayerCombatAbilitySlot slot in System.Enum.GetValues(typeof(PlayerCombatAbilitySlot)))
            {
                if (slot is PlayerCombatAbilitySlot.LightCombo or PlayerCombatAbilitySlot.HeavyCombo or PlayerCombatAbilitySlot.JumpCombo)
                {
                    var sequence = Set.GetCombatSequence(slot);
                    CollectionAssert.AreEqual(Set.baseSet.GetCombatSequence(slot), sequence);
                    Assert.That(sequence.Count, Is.EqualTo(slot == PlayerCombatAbilitySlot.LightCombo ? 6 :
                        slot == PlayerCombatAbilitySlot.HeavyCombo ? 3 : 4));
                }
                else if (slot == PlayerCombatAbilitySlot.DashAttack)
                {
                    Assert.That(Set.GetCombatAbility(slot).abilityId, Is.EqualTo("Player.Raon.DashEntry"));
                    Assert.That(Set.GetCombatAbility(slot, 1), Is.SameAs(Set.baseSet.GetCombatAbility(slot, 1)));
                }
                else
                    CollectionAssert.AreEqual(Set.baseSet.GetCombatSequence(slot), Set.GetCombatSequence(slot));
            }
            Assert.That(Set.GetPlayerAbility(PlayerSkillSlot.Ultimate), Is.SameAs(Set.baseSet.GetPlayerAbility(PlayerSkillSlot.Ultimate)));
            var definition = AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>("Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_Raon.asset");
            Assert.That(definition.abilitySet, Is.SameAs(Set));
            var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>("Assets/10.Datas/Party/SkillTree/CharacterSkillTree_Raon.asset");
            string json = UnityEngine.JsonUtility.ToJson(tree);
            StringAssert.DoesNotContain("Player.Katana.Ability\"", json);
            StringAssert.Contains("Player.Raon.Ability", json);
            StringAssert.Contains("Bokusei.Special.StormEdge", json);
        }

        [Test]
        public void 연계로_기록을_소비한_뒤에도_현재공격의_후속힌트를_표시한다()
        {
            var view = PlayerCombatAbilityDataView.Build(Set);
            var hints = new List<ComboRouteResolver.ComboRouteHint>();
            ComboRouteResolver.CollectHints(new ComboInputToken[0], view.comboRoutes, null, true, null, hints,
                context: new ComboRouteContext(new MotionKey("Katana.Light.05"), true));
            Assert.That(hints.Any(h => h.NextToken == ComboInputToken.LightAttack), Is.True);
            Assert.That(hints.Any(h => h.NextToken == ComboInputToken.HeavyAttack), Is.True);
            Assert.That(hints.All(h => h.Route.HasSourceCondition), Is.True);
        }

        [Test]
        public void 모든_약강_체인은_후속창이_있고_난무는_네번째로_돌아간다()
        {
            var mapping = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Bokusei_KatanaAnimationSet.asset");
            var view = PlayerCombatAbilityDataView.Build(Set);
            foreach (var slot in new[] { PlayerCombatAbilitySlot.LightCombo, PlayerCombatAbilitySlot.HeavyCombo })
            {
                var sequence = Set.GetCombatSequence(slot);
                for (int i = 0; i < sequence.Count; i++)
                {
                    var ability = sequence[i];
                    var payload = (UPlayGroundMotionAbilityPayloadSO)ability.variants[0].executionPayload;
                    var motion = mapping.GetAbilityMotionAsset(payload.attackInfo.motionKey);
                    StringAssert.Contains("/Raon/", AssetDatabase.GetAssetPath(motion));
                    foreach (var part in motion.motionSet.motions)
                    {
                        var hits = part.events.OfType<BeginCollisionEvent>().ToArray();
                        var window = part.events.OfType<ComboWindowEvent>().Single();
                        Assert.That(window.startTime, Is.GreaterThanOrEqualTo(hits.Max(h => h.endTime)), ability.name);
                        Assert.That(window.endTime, Is.GreaterThan(window.startTime), ability.name);
                        Assert.That(window.endTime, Is.LessThanOrEqualTo(part.Duration), ability.name);
                        Assert.That(hits.All(h => h.hitPhaseIndex < payload.attackInfo.baseInfo.hitPhases.Count), Is.True);
                    }
                    if (slot == PlayerCombatAbilitySlot.LightCombo && i == sequence.Count - 1)
                    {
                        var loop = ComboRouteResolver.Resolve(new[] { ComboInputToken.LightAttack }, view.comboRoutes,
                            null, true, context: new ComboRouteContext(payload.attackInfo.motionKey));
                        Assert.That(loop?.ability, Is.SameAs(sequence[3]));
                    }
                }
            }
        }

        [Test]
        public void 스킬_후속창은_마지막_타격_뒤에_열리고_원본_모션은_유지한다()
        {
            var skill = Set.GetPlayerAbility(PlayerSkillSlot.Ability);
            Assert.That(skill.variants.Count, Is.EqualTo(2));
            Assert.That(skill.variants[1].condition.minResource, Is.EqualTo(3f));
            Assert.That(skill.cooldown.durationSeconds, Is.EqualTo(Set.baseSet.GetPlayerAbility(PlayerSkillSlot.Ability).cooldown.durationSeconds));
            var payload = (UPlayGroundMotionAbilityPayloadSO)skill.variants[0].executionPayload;
            var mapping = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Bokusei_KatanaAnimationSet.asset");
            var motion = mapping.GetAbilityMotionAsset(payload.attackInfo.motionKey);
            var events = motion.motionSet.motions[0].events;
            float lastHit = events.OfType<BeginCollisionEvent>().Max(e => e.endTime);
            var window = events.OfType<ComboWindowEvent>().Single();
            Assert.That(window.startTime, Is.GreaterThanOrEqualTo(lastHit));
            Assert.That(window.endTime, Is.GreaterThan(window.startTime));
            Assert.That(Set.GetEffectiveComboLinkWindow(), Is.GreaterThan(motion.motionSet.TotalDuration));
            var original = mapping.GetAbilityMotionAsset(new MotionKey("Katana.Ability"));
            Assert.That(original, Is.Not.SameAs(motion));
            Assert.That(original.motionSet.motions[0].events.OfType<ComboWindowEvent>(), Is.Empty);
            foreach (var route in PlayerCombatAbilityDataView.Build(Set).comboRoutes)
                Assert.That(mapping.GetAbilityMotionAsset(route.attackInfo.motionKey), Is.Not.Null, route.routeName);
        }
    }
}
