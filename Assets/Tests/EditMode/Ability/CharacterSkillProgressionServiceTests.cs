using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.Stat;
using UPlayGround.Data.UI;

namespace UPlayGround.Ability.Tests
{
    public sealed class CharacterSkillProgressionServiceTests
    {
        [Test]
        public void 동료_회복과_위기_속도는_출전_설정을_따른다()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<PartyConfigSO>("Assets/10.Datas/Party/PartyConfig.asset");
            var rules = config.companions;
            Assert.That(config.maxBattleSize, Is.EqualTo(4));
            Assert.That(rules.behaviorTree, Is.Not.Null);
            Assert.That(rules.RecoveryRate(0, false), Is.EqualTo(1f / 12));
            Assert.That(rules.RecoveryRate(0, true), Is.EqualTo(1f / 6));
            Assert.That(rules.RecoveryRate(1, false), Is.EqualTo(1f / 4));
            Assert.That(rules.RecoveryRate(2, false), Is.EqualTo(1f / 2.5f));
            Assert.That(rules.RecoveryRate(1, true), Is.EqualTo(1f / 3).Within(0.0001f));
            Assert.Greater(rules.RecoveryRate(2, true), rules.RecoveryRate(2, false));
            Assert.IsFalse(rules.ShouldDepart(5f, 0.6f, 4f, 3f));
            Assert.IsFalse(rules.ShouldDepart(5f, 3f, 4f, 0.05f));
            Assert.IsTrue(rules.ShouldDepart(5f, 3f, 4f, rules.followDelay));
            Assert.IsFalse(rules.ShouldDepart(5f, 3f, 6f, 1));
            Assert.IsTrue(rules.ShouldDepart(rules.exchangeRange, 0, 6f, 0));
            Assert.Less(rules.ApproachSpeed(1), rules.ApproachSpeed(4));
            Assert.That(rules.CrisisRate(0), Is.Zero);
            Assert.That(rules.CrisisRate(1), Is.EqualTo(1f / 25));
            Assert.That(rules.CrisisRate(5), Is.EqualTo(3f / 25));
        }

        [Test]
        public void 카타나_장착은_중복을_막고_저장_복원하며_라온_교체를_존중한다()
        {
            const CharacterActorType type = CharacterActorType.Arin;
            var set = AssetDatabase.LoadAssetAtPath<AbilitySetSO>("Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/AbilitySet_PlayerKatanaAttackData.asset");
            var raon = AssetDatabase.LoadAssetAtPath<AbilitySetSO>("Assets/10.Datas/Ability/Player/Raon/AbilitySet_Raon.asset");
            var service = new CharacterSkillProgressionService();
            var ids = new HashSet<string>();
            Assert.AreEqual(6, set.GetSkillPool().Count);
            for (int i = 0; i < 6; i++)
            {
                var skill = set.GetPoolSkill(i);
                Assert.IsTrue(ids.Add(skill.abilityId));
                Assert.AreEqual(2, skill.variants.Count);
                Assert.AreEqual(3, skill.variants[1].condition.minResource);
                Assert.AreEqual(AbilityCostPolicy.AllOrZero, skill.cost.policy);
            }
            Assert.AreEqual("Player.Raon.Ability", raon.GetPoolSkill(0).abilityId);
            Assert.IsFalse(service.TryEquipSkill(type, set, 2, 0));
            Assert.IsTrue(service.TryEquipSkill(type, set, 2, 3));
            var saved = service.ExportSaveState(type);
            var restored = new CharacterSkillProgressionService();
            restored.ImportSaveState(type, saved);
            Assert.AreSame(set.GetPoolSkill(3), restored.ResolveSkill(type, set, PlayerSkillSlot.Skill3));
            Assert.IsFalse(restored.TryEquipSkill(type, set, 3, 3));
            Assert.IsTrue(restored.SwapSkillSlots(type, set, 2, 3));
            Assert.IsNull(restored.ResolveSkill(type, set, PlayerSkillSlot.Skill3));
            Assert.AreSame(set.GetPoolSkill(3), restored.ResolveSkill(type, set, PlayerSkillSlot.Skill4));
        }

        private const string SkillTreeRoot =
            "Assets/10.Datas/Party/SkillTree";
        private const string RaonTreePath =
            SkillTreeRoot + "/CharacterSkillTree_Raon.asset";
        private const string PartyConfigPath =
            "Assets/10.Datas/Party/PartyConfig.asset";
        private static readonly CharacterActorType[] PlayableCharacters =
        {
            CharacterActorType.Raon,
            CharacterActorType.Hwarin,
            CharacterActorType.Reine,
            CharacterActorType.Lian,
            CharacterActorType.SeolA,
            CharacterActorType.Sera,
            CharacterActorType.YeonHoa,
            CharacterActorType.Yura,
            CharacterActorType.MyoRyeong,
            CharacterActorType.Myomyo,
            CharacterActorType.Lili,
            CharacterActorType.Arin,
            CharacterActorType.Mukhwa, CharacterActorType.Cheongun, CharacterActorType.Geumhwi,
            CharacterActorType.Woryeong, CharacterActorType.Danhong, CharacterActorType.Yeohwa,
            CharacterActorType.Bom, CharacterActorType.Eunseol,
        };

        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _objects.Count; i++)
                Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
        }

        [Test]
        public void TotalPointsAtLevel_레벨당_한_포인트만_누적한다()
        {
            var rule = new SkillPointRule();

            Assert.That(rule.TotalPointsAtLevel(1), Is.EqualTo(0));
            Assert.That(rule.TotalPointsAtLevel(5), Is.EqualTo(4));
            Assert.That(rule.TotalPointsAtLevel(10), Is.EqualTo(9));
        }

        [Test]
        public void 전원_일괄습득은_한점_부족하면_전부_보존하고_정확한_합계만_차감한다()
        {
            var config = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            foreach (var actor in PlayableCharacters)
            {
                var service = new CharacterSkillProgressionService();
                service.Configure(config.characterSkillTrees, config.skillPointRule, _ => 100);
                var tree = service.GetTree(actor);
                foreach (var node in tree.nodes)
                {
                    if (node.IsGrantedByDefault) continue;
                    string id = node.NormalizedId;
                    var plan = service.PlanPurchase(actor, id);
                    Assert.That(plan, Is.Not.Null, id);
                    var test = new CharacterSkillProgressionService();
                    test.Configure(new[] { tree }, new SkillPointRule { perLevel = 0 }, _ => 100);
                    if (plan.Cost > 1) test.GrantBonusPoints(actor, "budget", plan.Cost - 1);
                    Assert.That(test.TryTakePath(actor, id, plan), Is.False, id);
                    Assert.That(test.HasSpentNodes(actor), Is.False, id);
                    Assert.That(test.GetAvailablePoints(actor), Is.EqualTo(plan.Cost - 1), id);
                    test.GrantBonusPoints(actor, "last", 1);
                    Assert.That(test.TryTakePath(actor, id, plan), Is.True, id);
                    Assert.That(test.GetAvailablePoints(actor), Is.Zero, id);
                    Assert.That(test.GetNodeRank(actor, id), Is.EqualTo(1), id);
                    Assert.That(test.TryTakePath(actor, id, plan), Is.False, id);
                }
            }
        }

        [Test]
        public void 파쇄참_경로는_부족하면_변경없이_실패하고_정확히_4점이면_한번에_습득한다()
        {
            const CharacterActorType actor = CharacterActorType.Arin;
            const string target = "Arin.Special.StormEdge";
            var config = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            var service = new CharacterSkillProgressionService();
            int level = 4;
            service.Configure(config.characterSkillTrees, config.skillPointRule, _ => level);
            int changes = 0;
            service.OnSkillProgressChanged += _ => changes++;
            var plan = service.PlanPurchase(actor, target);
            Assert.That(plan.Cost, Is.EqualTo(4));
            Assert.That(plan.Steps.Count, Is.EqualTo(3));
            Assert.That(service.TryTakePath(actor, target, plan), Is.False);
            Assert.That(service.GetAvailablePoints(actor), Is.EqualTo(3));
            Assert.That(service.HasSpentNodes(actor), Is.False);
            Assert.That(changes, Is.Zero);
            level = 5;
            service.ReconcileLevel(actor);
            changes = 0;
            Assert.That(service.TryTakePath(actor, target, plan), Is.True);
            Assert.That(service.TryTakePath(actor, target, plan), Is.False);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(service.GetAvailablePoints(actor), Is.Zero);
            Assert.That(service.IsAbilityUnlocked(actor, "Player.Katana.Shatter"), Is.True);
            service.ImportSaveState(actor, service.ExportSaveState(actor));
            foreach (var step in plan.Steps)
                Assert.That(service.GetNodeRank(actor, step.NormalizedId), Is.EqualTo(1));
            Assert.That(service.TryRespec(actor), Is.True);
            Assert.That(service.GetAvailablePoints(actor), Is.EqualTo(4));
            Assert.That(service.TryTakeNode(actor, "Arin.Survival.Vitality"), Is.True);
            Assert.That(service.TryTakePath(actor, target, plan), Is.False);
            var reduced = service.PlanPurchase(actor, target);
            Assert.That(reduced.Cost, Is.EqualTo(3));
            Assert.That(service.TryTakePath(actor, target, reduced), Is.True);
        }

        [Test]
        public void 합류는_공통비용을_포함한_가능한_최저가를_고르고_순환과_레벨제한을_우회하지_않는다()
        {
            var tree = ScriptableObject.CreateInstance<CharacterSkillTreeSO>();
            try
            {
                const CharacterActorType actor = CharacterActorType.Arin;
                tree.characterType = actor;
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "a", cost = 2 });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "b", cost = 3 });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "merge", anyParent = true, requiredNodeIds = new() { "a", "b" } });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "goal", requiredNodeIds = new() { "merge", "b" },
                    additionalRequiredNodeIds = new() { "extra" } });
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "extra", requiredLevel = 20 });
                var service = new CharacterSkillProgressionService();
                service.Configure(new[] { tree }, new SkillPointRule(), _ => 10);
                var plan = service.PlanPurchase(actor, "goal");
                Assert.That(plan.Cost, Is.EqualTo(6));
                Assert.That(service.TryTakePath(actor, "goal", plan), Is.False);
                Assert.That(service.HasSpentNodes(actor), Is.False);
                tree.FindNode("a").requiredLevel = 20;
                Assert.That(service.PlanPurchase(actor, "merge").Cost, Is.EqualTo(4));
                tree.FindNode("extra").requiredLevel = 1;
                Assert.That(service.TryTakePath(actor, "goal", service.PlanPurchase(actor, "goal")), Is.True);
                Assert.That(service.GetNodeRank(actor, "a"), Is.Zero);
                Assert.That(service.GetNodeRank(actor, "b"), Is.EqualTo(1));
                Assert.That(service.GetAvailablePoints(actor), Is.EqualTo(3));
                tree.FindNode("a").requiredNodeIds.Add("a");
                Assert.That(service.PlanPurchase(actor, "a"), Is.Null);
                tree.FindNode("a").requiredNodeIds[0] = "missing";
                Assert.That(service.PlanPurchase(actor, "a"), Is.Null);
            }
            finally { Object.DestroyImmediate(tree); }
        }

        [Test]
        public void 전투도전은_매전투_한번씩_수행자에게_쌓이고_로드후_완료하면_한번만_지급한다()
        {
            var config = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            var service = new CharacterSkillProgressionService();
            var rule = new SkillPointRule { challengePoints = 3, challengeGoals = new[] { 2, 2, 1 } };
            service.Configure(config.characterSkillTrees, rule, _ => 1);
            const CharacterActorType actor = CharacterActorType.Arin;
            var combat = new GrowthCombatState(rule.traits, null, i => service.TryAdvanceChallenge(actor, i, out _));
            combat.Challenge(0);
            combat.Challenge(0);
            Assert.That(service.GetGrowthChallenge(actor, 0).Count, Is.EqualTo(1));
            Assert.That(service.GetGrowthChallenge(CharacterActorType.Raon, 0).Count, Is.Zero);
            Assert.That(service.GetAvailablePoints(actor), Is.Zero);
            service.ImportSaveState(actor, service.ExportSaveState(actor));
            combat.EndBattle();
            combat.Challenge(0);
            Assert.That(service.GetGrowthChallenge(actor, 0).Complete, Is.True);
            service.ImportSaveState(actor, service.ExportSaveState(actor));
            Assert.That(service.TryAdvanceChallenge(actor, 0, out _), Is.False);
            Assert.That(service.GetAvailablePoints(actor), Is.EqualTo(3));
            Assert.That(service.TryAdvanceChallenge(actor, 2, out _), Is.True);
            Assert.That(service.GetGrowthChallenge(actor, 1).Points, Is.Zero);
            Assert.That(service.TryAdvanceChallenge(actor, 1, out _), Is.False);
            Assert.That(service.GetAvailablePoints(actor), Is.EqualTo(6));
        }

        [Test]
        public void 모든_인물은_맵과_무관하게_궁극기를_무료로_사용하고_기술을_독립적으로_배운다()
        {
            var maps = AssetDatabase.LoadAssetAtPath<MapConfigDatabaseSO>("Assets/10.Datas/Map/MapConfigDatabase.asset");
            Assert.That(maps.GetNewGameStartingSkillNodeIds("RiverBasin4km"), Is.Null.Or.Empty);
            var config = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            var service = new CharacterSkillProgressionService();
            int level = 1;
            service.Configure(config.characterSkillTrees, config.skillPointRule, _ => level);
            foreach (var type in PlayableCharacters)
            {
                var set = LoadSet(type);
                var tree = service.GetTree(type);
                var ultimate = set.GetPlayerAbility(PlayerSkillSlot.Ultimate);
                Assert.That(service.ResolveSkill(type, set, PlayerSkillSlot.Ultimate), Is.SameAs(ultimate).And.Not.Null);
                Assert.That(FindUnlockEffect(tree, ultimate.abilityId)?.grantedByDefault, Is.True);
                Assert.That(service.GetAvailablePoints(type), Is.Zero);
                Assert.That(service.ExportSaveState(type).takenNodes, Is.Empty);
                Assert.That(set.GetSkillPool().Count, Is.GreaterThan(PlayerSkillLayout.EquippedCount));
                for (int i = 0; i < set.GetSkillPool().Count; i++)
                {
                    var skill = set.GetPoolSkill(i);
                    Assert.That(skill, Is.Not.Null, type.ToString());
                    var unlock = FindUnlockEffect(tree, skill.abilityId);
                    Assert.That(unlock, Is.Not.Null, skill.abilityId);
                    Assert.That(service.IsAbilityUnlocked(type, skill.abilityId), Is.EqualTo(unlock.grantedByDefault));
                    if (!unlock.grantedByDefault) Assert.IsFalse(service.TryEquipSkill(type, set, 2, i));
                }
            }
            level = 5;
            Assert.IsFalse(service.TryTakeNode(CharacterActorType.Raon, "Bokusei.Special.StormEdge"));
            Assert.IsTrue(service.TryTakeNode(CharacterActorType.Raon, "Bokusei.Survival.Endurance"));
            Assert.IsTrue(service.TryTakeNode(CharacterActorType.Raon, "Bokusei.Attack.KeenEye"));
            Assert.IsTrue(service.TryTakeNode(CharacterActorType.Raon, "Bokusei.Special.StormEdge"));
            Assert.IsTrue(service.IsAbilityUnlocked(CharacterActorType.Raon, "Player.Katana.Shatter"));
            Assert.IsFalse(service.IsAbilityUnlocked(CharacterActorType.Arin, "Player.Katana.Shatter"));
            Assert.AreEqual(4, service.GetAvailablePoints(CharacterActorType.Arin));
            Assert.AreEqual(0, service.GetAvailablePoints(CharacterActorType.Raon));
        }

        [Test]
        public void 전원_모든_출처로_129점을_투자하고_기술과_특성을_저장한_후_초기화한다()
        {
            foreach (var type in PlayableCharacters)
            {
                var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>($"{SkillTreeRoot}/CharacterSkillTree_{type}.asset");
                var set = LoadSet(type);
                int level = 100;
                var service = CreateService(tree, () => level);
                foreach (string source in new[] { "region", "personal", "challenge", "training" })
                {
                    int amount = source == "training" ? 12 : 6;
                    Assert.True(service.TryGrantGrowthReward(type, source, "1", amount));
                    Assert.False(service.TryGrantGrowthReward(type, source, "1", amount));
                }
                foreach (var n in tree.nodes)
                    if (!n.IsGrantedByDefault) Assert.True(service.TryTakeNode(type, n.nodeId), n.nodeId);
                var traits = tree.nodes.FindAll(n => n.effects.Exists(e => e is GrowthTraitEffect));
                Assert.AreEqual(6, traits.Count);
                Assert.True(service.TryToggleTrait(type, traits[0].nodeId));
                Assert.True(service.TryToggleTrait(type, traits[1].nodeId));
                Assert.False(service.TryToggleTrait(type, traits[2].nodeId));
                var learned = new List<string>();
                foreach (var node in tree.nodes)
                {
                    if (node.IsGrantedByDefault) continue;
                    var unlock = node.effects.Find(e => e is AbilityUnlockEffect) as AbilityUnlockEffect;
                    if (unlock == null) continue;
                    for (int i = 0; i < set.GetSkillPool().Count; i++)
                    {
                        if (set.GetPoolSkill(i).abilityId != unlock.abilityId) continue;
                        Assert.IsFalse(service.TryTakeNode(type, node.nodeId), node.nodeId);
                        Assert.IsTrue(service.TryEquipSkill(type, set, learned.Count, i), unlock.abilityId);
                        learned.Add(unlock.abilityId);
                    }
                }
                Assert.AreEqual(4, learned.Count, type.ToString());
                Assert.AreEqual(0, service.GetAvailablePoints(type));
                service.ImportSaveState(type, service.ExportSaveState(type));
                for (int i = 0; i < learned.Count; i++)
                    Assert.AreEqual(learned[i], service.ResolveSkill(type, set, PlayerSkillLayout.At(i)).abilityId);

                Assert.IsTrue(service.IsTraitEquipped(type, traits[1].nodeId));
                foreach (var node in tree.nodes)
                    Assert.AreEqual(node.maxRank, service.GetNodeRank(type, node.nodeId), node.nodeId);
                Assert.AreEqual(0, service.GetAvailablePoints(type));
                Assert.IsNotEmpty(service.GetStatModifiers(type));
                service.TryRespec(type);
                Assert.AreEqual(129, service.GetAvailablePoints(type));
                Assert.IsFalse(service.IsTraitEquipped(type, traits[0].nodeId));
                Assert.IsEmpty(service.GetStatModifiers(type));
                Assert.AreSame(set.GetPoolSkill(0), service.ResolveSkill(type, set, PlayerSkillSlot.Ability));
                foreach (var id in learned) Assert.IsFalse(service.IsAbilityUnlocked(type, id), id);
            }
        }

        [TestCase(9, "root")]
        [TestCase(1, "unknown")]
        public void 해석하지_못한_기록은_지출과_초기화를_막고_다시_저장한다(int version, string id)
        {
            const CharacterActorType type = CharacterActorType.Raon;
            var service = CreateService(CreateTree(), () => 10);
            var save = new CharacterSkillProgressSaveData { skillTreeVersion = version };
            save.takenNodes.Add(new SkillNodeRankEntry { nodeId = id, rank = 2 });
            save.equippedSkillIds.Add("unknown.skill");
            service.ImportSaveState(type, save);
            Assert.IsFalse(service.TryTakeNode(type, "root"));
            Assert.IsFalse(service.TryRespec(type));
            var copy = service.ExportSaveState(type);
            Assert.AreEqual(version, copy.skillTreeVersion);
            Assert.AreEqual(id, copy.takenNodes[0].nodeId);
            Assert.AreEqual(2, copy.takenNodes[0].rank);
            Assert.AreEqual("unknown.skill", copy.equippedSkillIds[0]);
        }

        private static AbilitySetSO LoadSet(CharacterActorType type) =>
            AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{type}.asset").abilitySet;

        [Test]
        public void 이전_궁극기_투자는_단독일_때만_환급하고_두번_불러와도_유지한다()
        {
            foreach (var type in PlayableCharacters)
            {
                var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>($"{SkillTreeRoot}/CharacterSkillTree_{type}.asset");
                var service = CreateService(tree, () => 40);
                var set = LoadSet(type);
                bool mixed = type is CharacterActorType.Arin or CharacterActorType.Raon;
                string ultimate = set.GetPlayerAbility(PlayerSkillSlot.Ultimate).abilityId;
                var previous = tree.nodes.Find(n => n.effects.Exists(e => e is AbilityUnlockEffect u &&
                    u.abilityId == (mixed ? "Player.Katana.Storm" : ultimate)));
                var save = new CharacterSkillProgressSaveData { skillTreeVersion = 1 };
                save.takenNodes.Add(new SkillNodeRankEntry { nodeId = previous.nodeId, rank = 1 });
                if (mixed) save.equippedSkillIds.Add("Player.Katana.Storm");
                for (int i = 0; i < 2; i++)
                {
                    service.ImportSaveState(type, save);
                    Assert.AreEqual(3, service.ExportSaveState(type).skillTreeVersion);
                    Assert.AreEqual(mixed ? 27 : 39, service.GetAvailablePoints(type), type.ToString());
                    Assert.IsTrue(service.IsAbilityUnlocked(type, ultimate));
                    if (mixed) Assert.AreEqual("Player.Katana.Storm", service.ResolveSkill(type, set, PlayerSkillSlot.Ability).abilityId);
                    save = service.ExportSaveState(type);
                }
                service.TryRespec(type);
                Assert.IsTrue(service.IsAbilityUnlocked(type, ultimate));
                Assert.AreEqual(39, service.GetAvailablePoints(type));
                if (mixed) Assert.IsFalse(service.IsAbilityUnlocked(type, "Player.Katana.Storm"));
            }
        }

        [Test]
        public void 구형_반복_투자는_새_상한까지만_소비하고_나머지는_환급한다()
        {
            var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(RaonTreePath);
            var service = CreateService(tree, () => 40);
            const CharacterActorType type = CharacterActorType.Raon;
            var state = new CharacterSkillProgressState { characterType = type, grantedUpToLevel = 40 };
            state.takenNodes.Add(new SkillNodeRankEntry { nodeId = "Bokusei.Special.StormEdge", rank = 10 });
            state.takenNodes.Add(new SkillNodeRankEntry { nodeId = "Bokusei.Survival.Vitality", rank = 20 });
            state.takenNodes.Add(new SkillNodeRankEntry { nodeId = "Bokusei.Special.HeavenlyBlade", rank = 1, grantedAtStart = true });
            service.Clear();
            service.ImportLegacyState(state);
            service.ImportSaveState(type, service.ExportSaveState(type));
            Assert.AreEqual(33, service.GetAvailablePoints(type));
            Assert.AreEqual(1, service.GetNodeRank(type, "Bokusei.Special.StormEdge"));
            Assert.AreEqual(0, service.GetNodeRank(type, "Bokusei.Special.StormEdgeMastery"));
            Assert.AreEqual(1, service.GetNodeRank(type, "Bokusei.Survival.Vitality"));
            service.TryRespec(type);
            Assert.AreEqual(39, service.GetAvailablePoints(type));
            Assert.IsTrue(service.IsAbilityUnlocked(type, "Player.Katana.Storm"));
            Assert.IsFalse(service.IsAbilityUnlocked(type, "Player.Katana.Shatter"));
        }

        [Test]
        public void TryTakeNode_선행과_비용을_결정적으로_검사한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            int level = 10;
            var service = CreateService(tree, () => level);

            Assert.That(
                service.CanTakeNode(
                    CharacterActorType.Raon,
                    "child",
                    out SkillNodeBlockReason reason),
                Is.False);
            Assert.That(reason, Is.EqualTo(SkillNodeBlockReason.MissingPrerequisite));

            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "root"), Is.True);
            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "child"), Is.True);
            Assert.That(service.GetNodeRank(CharacterActorType.Raon, "child"), Is.EqualTo(1));
            Assert.That(service.GetAvailablePoints(CharacterActorType.Raon), Is.EqualTo(6));
        }

        [Test]
        public void LegacyImport_결과값을_원인기반_저장으로_한번만_변환한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            int level = 10;
            var source = new CharacterSkillProgressState
            {
                characterType = CharacterActorType.Raon,
                grantedUpToLevel = 5,
                totalPoints = 4,
                spentPoints = 0,
            };
            var service = CreateService(tree, () => level);

            service.ImportLegacyStates(new[] { source });
            Assert.That(service.GetAvailablePoints(CharacterActorType.Raon), Is.EqualTo(9));

            CharacterSkillProgressSaveData saved =
                service.ExportSaveState(CharacterActorType.Raon);
            service.Clear();
            service.ImportSaveState(CharacterActorType.Raon, saved);
            Assert.That(service.GetAvailablePoints(CharacterActorType.Raon), Is.EqualTo(9));
        }

        [Test]
        public void CauseBasedSave_레벨포인트는_재계산하고_보너스와_노드만_복원한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            tree.skillTreeVersion = 3;
            int level = 10;
            CharacterSkillProgressionService service =
                CreateService(tree, () => level);
            service.GrantBonusPoints(CharacterActorType.Raon, "Test.Quest", 3);
            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "root"), Is.True);

            CharacterSkillProgressSaveData saved =
                service.ExportSaveState(CharacterActorType.Raon);

            Assert.That(saved.skillTreeVersion, Is.EqualTo(3));
            Assert.That(saved.bonusPointGrants, Has.Count.EqualTo(1));
            Assert.That(saved.bonusPointGrants[0].sourceId, Is.EqualTo("Test.Quest"));
            Assert.That(saved.bonusPointGrants[0].amount, Is.EqualTo(3));
            Assert.That(saved.takenNodes, Has.Count.EqualTo(1));

            level = 12;
            service.Clear();
            service.ImportSaveState(CharacterActorType.Raon, saved);

            Assert.That(service.GetTotalPoints(CharacterActorType.Raon), Is.EqualTo(14));
            Assert.That(service.GetAvailablePoints(CharacterActorType.Raon), Is.EqualTo(13));
            Assert.That(service.GetNodeRank(CharacterActorType.Raon, "root"), Is.EqualTo(1));
        }

        [Test]
        public void Respec_다른_포인트를_잃지_않고_노드만_초기화한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            var service = CreateService(tree, () => 10);
            service.GrantBonusPoints(CharacterActorType.Raon, "Test.Quest", 3);
            service.TryTakeNode(CharacterActorType.Raon, "root");

            Assert.That(service.TryRespec(CharacterActorType.Raon), Is.True);
            Assert.That(service.GetNodeRank(CharacterActorType.Raon, "root"), Is.Zero);
            Assert.That(service.GetAvailablePoints(CharacterActorType.Raon), Is.EqualTo(12));
        }

        [Test]
        public void 노드_취득과_리스펙은_메뉴_위치와_무관하게_허용한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            var service = CreateService(tree, () => 10);

            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "root"), Is.True);
            Assert.That(service.TryRespec(CharacterActorType.Raon), Is.True);
        }

        [Test]
        public void Ability_해금과_스칼라는_취득_노드에서만_적용된다()
        {
            const string abilityId = "Player.Raon.Test";
            CharacterSkillTreeSO tree = CreateTree();
            tree.nodes[0].effects.Add(new AbilityUnlockEffect { abilityId = abilityId });
            tree.nodes[0].effects.Add(new AbilityScalarEffect
            {
                abilityId = abilityId,
                kind = AbilityScalarKind.Damage,
                operation = ModifierType.Percent,
                valuePerRank = 0.2f,
            });
            var service = CreateService(tree, () => 10);

            Assert.That(service.IsAbilityUnlocked(CharacterActorType.Raon, abilityId), Is.False);
            Assert.That(
                service.GetAbilityScalar(
                    CharacterActorType.Raon,
                    abilityId,
                    AbilityScalarKind.Damage),
                Is.EqualTo(1f));

            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "root"), Is.True);
            Assert.That(service.IsAbilityUnlocked(CharacterActorType.Raon, abilityId), Is.True);
            Assert.That(
                service.GetAbilityScalar(
                    CharacterActorType.Raon,
                    abilityId,
                    AbilityScalarKind.Damage),
                Is.EqualTo(1.2f).Within(0.0001f));
        }

        [Test]
        public void ResolvedGrowth_취득전에는_캐시하고_취득후_해당캐릭터만_재생성한다()
        {
            const string abilityId = "Player.Raon.Test";
            CharacterSkillTreeSO tree = CreateTree();
            tree.nodes[0].effects.Add(new AbilityUnlockEffect { abilityId = abilityId });
            tree.nodes[0].effects.Add(new AbilityScalarEffect
            {
                abilityId = abilityId,
                kind = AbilityScalarKind.Damage,
                operation = ModifierType.Percent,
                valuePerRank = 0.2f,
            });
            CharacterSkillProgressionService service =
                CreateService(tree, () => 10);

            ResolvedCharacterGrowth before =
                service.GetResolvedGrowth(CharacterActorType.Raon);
            ResolvedCharacterGrowth cached =
                service.GetResolvedGrowth(CharacterActorType.Raon);

            Assert.That(cached, Is.SameAs(before));
            Assert.That(before.IsAbilityUnlocked(abilityId), Is.False);

            Assert.That(service.TryTakeNode(CharacterActorType.Raon, "root"), Is.True);
            ResolvedCharacterGrowth after =
                service.GetResolvedGrowth(CharacterActorType.Raon);

            Assert.That(after, Is.Not.SameAs(before));
            Assert.That(after.Version, Is.GreaterThan(before.Version));
            Assert.That(after.IsAbilityUnlocked(abilityId), Is.True);
            Assert.That(
                after.GetAbilityScalar(abilityId, AbilityScalarKind.Damage),
                Is.EqualTo(1.2f).Within(0.0001f));
        }

        [Test]
        public void CauseBasedSave_트리버전의_노드ID를_순서대로_이관한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            tree.skillTreeVersion = 2;
            tree.nodeIdMigrations.Add(new SkillNodeIdMigration
            {
                fromVersion = 1,
                oldNodeId = "old_root",
                newNodeId = "root",
            });
            CharacterSkillProgressionService service =
                CreateService(tree, () => 10);
            var saved = new CharacterSkillProgressSaveData
            {
                skillTreeVersion = 1,
                takenNodes = new List<SkillNodeRankEntry>
                {
                    new() { nodeId = "old_root", rank = 1 },
                },
            };

            service.ImportSaveState(CharacterActorType.Raon, saved);

            Assert.That(
                service.GetNodeRank(CharacterActorType.Raon, "root"),
                Is.EqualTo(1));
            Assert.That(
                service.GetAvailablePoints(CharacterActorType.Raon),
                Is.EqualTo(8));
        }

        [Test]
        public void 기본_전투해금은_포인트없이_적용되고_리스펙후에도_유지된다()
        {
            const string abilityId = "Player.Test.Ability";
            const string ultimateId = "Player.Test.Ultimate";
            const string extensionId = "Player.Test.Light.08";
            CharacterSkillTreeSO tree = CreateTree();
            tree.nodes = new List<SkillNodeDefinition>
            {
                new()
                {
                    nodeId = "ability",
                    cost = 2,
                    maxRank = 1,
                    effects = new List<SkillNodeEffect>
                    {
                        new AbilityUnlockEffect
                        {
                            abilityId = abilityId,
                            grantedByDefault = true,
                        },
                    },
                },
                new()
                {
                    nodeId = "extension",
                    cost = 2,
                    maxRank = 1,
                    requiredNodeIds = new List<string> { "ability" },
                    effects = new List<SkillNodeEffect>
                    {
                        new AbilityUnlockEffect
                        {
                            abilityId = extensionId,
                        },
                    },
                },
                new()
                {
                    nodeId = "ultimate",
                    cost = 3,
                    maxRank = 1,
                    effects = new List<SkillNodeEffect>
                    {
                        new AbilityUnlockEffect
                        {
                            abilityId = ultimateId,
                        },
                    },
                },
            };
            CharacterSkillProgressionService service =
                CreateService(tree, () => 10);
            var sequence = new List<GameplayAbilitySO>();
            for (int i = 0; i < 9; i++)
            {
                GameplayAbilitySO ability = CreateAbility(
                    i == 8 ? extensionId : $"Player.Test.Light.{i:00}");
                sequence.Add(ability);
            }

            Assert.That(service.GetNodeRank(
                CharacterActorType.Raon, "ability"), Is.EqualTo(1));
            Assert.That(service.GetAvailablePoints(
                CharacterActorType.Raon), Is.EqualTo(9));
            Assert.That(service.HasSpentNodes(
                CharacterActorType.Raon), Is.False);
            Assert.That(service.IsAbilityUnlocked(
                CharacterActorType.Raon, abilityId), Is.True);
            Assert.That(service.IsAbilityUnlocked(
                CharacterActorType.Raon, ultimateId), Is.False);
            Assert.That(
                service.GetUnlockedComboCount(
                    CharacterActorType.Raon,
                    PlayerCombatAbilitySlot.LightCombo,
                    sequence),
                Is.EqualTo(6));

            Assert.That(service.TryTakeNode(
                CharacterActorType.Raon, "extension"), Is.True);
            Assert.That(service.HasSpentNodes(
                CharacterActorType.Raon), Is.True);
            Assert.That(
                service.GetUnlockedComboCount(
                    CharacterActorType.Raon,
                    PlayerCombatAbilitySlot.LightCombo,
                    sequence),
                Is.EqualTo(9));

            Assert.That(service.TryRespec(CharacterActorType.Raon), Is.True);
            Assert.That(service.GetNodeRank(
                CharacterActorType.Raon, "ability"), Is.EqualTo(1));
            Assert.That(service.HasSpentNodes(
                CharacterActorType.Raon), Is.False);
            Assert.That(service.IsAbilityUnlocked(
                CharacterActorType.Raon, abilityId), Is.True);
        }

        [Test]
        public void DodgeCooldown_취득_랭크만큼_감소하고_최솟값을_보장한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            tree.nodes[0].effects.Add(new DodgeCooldownEffect
            {
                reductionPerRank = 0.6f,
            });
            var service = CreateService(tree, () => 10);

            Assert.That(
                service.GetDodgeCooldownMultiplier(CharacterActorType.Raon),
                Is.EqualTo(1f));

            service.TryTakeNode(CharacterActorType.Raon, "root");
            Assert.That(
                service.GetDodgeCooldownMultiplier(CharacterActorType.Raon),
                Is.EqualTo(0.4f).Within(0.0001f));

            service.TryTakeNode(CharacterActorType.Raon, "root");
            Assert.That(
                service.GetDodgeCooldownMultiplier(CharacterActorType.Raon),
                Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void 특성은_동작마다_한번_발동하고_재장착으로_대기를_줄이지_않는다()
        {
            var combat = new GrowthCombatState(new GrowthTraitRules(), null, null);
            combat.Equip(63);
            combat.Dodge(1);
            combat.Commit(false, 2);
            Assert.AreEqual(1.25f, combat.Strike(true,true,false,0,2,out _,out _));
            Assert.AreEqual(1f, combat.Strike(true,true,false,0,2,out _,out _));
            combat.Equip(0);
            combat.Equip(63);
            combat.Dodge(3);
            combat.Commit(false, 3);
            Assert.AreEqual(1f, combat.Strike(true,true,false,0,3,out _,out _));
            combat.Guard(4);
            Assert.AreEqual(.8f, combat.Cost(5));
            combat.Commit(true, 5);
            Assert.AreEqual(1f, combat.Cost(5));
            combat.Break(true, 6);
            Assert.AreEqual(1.1f, combat.Damage(7));
            combat.Hurt(.5f, .2f, 7);
            Assert.AreEqual(.85f, combat.Taken(8));
            combat.Hurt(.5f, .2f, 14);
            Assert.AreEqual(1f, combat.Taken(14));
        }

        [Test]
        public void 수련약_사용요청과_반복회차를_중복지급하지_않고_한도를_공유한다()
        {
            var tree = CreateTree();
            var type = tree.characterType;
            int level = 1;
            var s = CreateService(tree, () => level);
            Assert.False(s.TryGrantGrowthReward(type, "potion", "", 1));
            Assert.True(s.TryGrantGrowthReward(type, "potion", "use1", 1));
            Assert.False(s.TryGrantGrowthReward(type, "potion", "use1", 1));
            Assert.True(s.TryGrantGrowthReward(type, "training", "round1", 1));
            Assert.False(s.TryGrantGrowthReward(type, "training", "round2", 1));
            foreach (var (next, room) in new[] { (9,0), (10,3), (24,3), (25,6), (49,6), (50,10), (100,10) })
            {
                level = next;
                s.ReconcileLevel(type);
                Assert.AreEqual(room, s.GetGrowthRewardRoom(type, "potion"));
                Assert.AreEqual(room, s.GetGrowthRewardRoom(type, "training"));
            }
            Assert.True(s.TryGrantGrowthReward(type, "training", "round2", 1));
            Assert.False(s.TryGrantGrowthReward(type, "training", "round2", 1));
            s.GrantBonusPoints(type, "one", 1);
            s.GrantBonusPoints(type, "one", 1);
            Assert.AreEqual(103, s.GetTotalPoints(type));
        }

        [Test]
        public void 모든_부모와_추가_기술은_각각_필수다()
        {
            var tree = CreateTree();
            var type = tree.characterType;
            tree.nodes.Add(new SkillNodeDefinition { nodeId = "other" });
            tree.nodes.Add(new SkillNodeDefinition { nodeId = "skill" });
            tree.nodes[1].requiredNodeIds.Add("other");
            tree.nodes[1].additionalRequiredNodeIds.Add("skill");
            var s = CreateService(tree, () => 10);
            Assert.True(s.TryTakeNode(type, "root"));
            Assert.False(s.TryTakeNode(type, "child"));
            tree.nodes[1].anyParent = true;
            Assert.False(s.TryTakeNode(type, "child"));
            Assert.True(s.TryTakeNode(type, "skill"));
            Assert.True(s.CanTakeNode(type, "child", out _));
            tree.nodes[1].anyParent = false;
            Assert.False(s.TryTakeNode(type, "child"));
            Assert.True(s.TryTakeNode(type, "other"));
            Assert.True(s.TryTakeNode(type, "child"));
        }

        [Test]
        public void 첫_특성과_35레벨에_각각_장착칸을_연다()
        {
            var tree = CreateTree();
            var type = tree.characterType;
            for (int i = 0; i < 2; i++)
                tree.nodes.Add(new SkillNodeDefinition { nodeId = "t" + i, effects = new() { new GrowthTraitEffect { trait = i } } });
            int level = 34;
            var s = CreateService(tree, () => level);
            Assert.False(s.TryToggleTrait(type, "t0"));
            Assert.True(s.TryTakeNode(type, "t0"));
            Assert.True(s.TryTakeNode(type, "t1"));
            Assert.True(s.TryToggleTrait(type, "t0"));
            Assert.False(s.TryToggleTrait(type, "t1"));
            level = 35;
            Assert.True(s.TryToggleTrait(type, "t1"));
            Assert.True(s.TryRespec(type));
            Assert.False(s.IsTraitEquipped(type, "t1"));
            Assert.AreEqual(34, s.GetAvailablePoints(type));
        }

        [Test]
        public void 저레벨_구매_기술은_예산_부족시_원본을_유지하고_레벨업후_이관한다()
        {
            var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(RaonTreePath);
            var type = tree.characterType;
            int level = 2;
            var s = CreateService(tree, () => level);
            var save = new CharacterSkillProgressSaveData { skillTreeVersion = 2 };
            save.takenNodes.Add(new SkillNodeRankEntry { nodeId = "Bokusei.Special.StormEdge", rank = 1 });
            s.ImportSaveState(type, save);
            Assert.True(s.IsAbilityUnlocked(type, "Player.Katana.Shatter"));
            Assert.AreEqual(2, s.ExportSaveState(type).skillTreeVersion);
            level = 5;
            s.ReconcileLevel(type);
            Assert.AreEqual(3, s.ExportSaveState(type).skillTreeVersion);
            Assert.AreEqual(0, s.GetAvailablePoints(type));
        }

        [Test]
        public void 레벨과_의뢰와_약은_개별_기록하고_중복을_막는다()
        {
            var config = AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            var s = new CharacterSkillProgressionService();
            var type = CharacterActorType.Arin;
            int level = 1;
            s.Configure(config.characterSkillTrees, config.skillPointRule, _ => level,
                t => config.growthData.Find(g => g.characterType == t));
            s.GetResolvedGrowth(type);
            Assert.True(s.TryGrantGrowthReward(type, "region", "lake", 1));
            Assert.False(s.TryGrantGrowthReward(type, "region", "lake", 1));
            Assert.True(s.TryGrantGrowthReward(type, "training", "round1", 1));
            Assert.True(s.TryGrantGrowthReward(type, "potion", "bottle1", 1));
            Assert.False(s.TryGrantGrowthReward(type, "potion", "bottle1", 1));
            level = 13;
            s.ReconcileLevel(type);
            Assert.AreEqual(15, s.GetAvailablePoints(type));
            Assert.AreEqual(3, s.GetGrowthRewardRoom(type, "potion"));
            var mods = new List<SkillStatModifierEntry>(s.GetStatModifiers(type));
            Assert.AreEqual(24, mods.Find(m => m.AttributeId == GrowthAttributeCatalog.Health).Value);
            Assert.AreEqual(.12f, mods.Find(m => m.AttributeId == GrowthAttributeCatalog.AttackPower).Value, .0001f);
            s.ImportSaveState(type, s.ExportSaveState(type));
            Assert.False(s.TryGrantGrowthReward(type, "training", "round1", 1));
            Assert.AreEqual(3, s.GetGrowthRewardRoom(type, "training"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void 아린_세_갈래_각각에서_합류하고_한번만_구매한다(int path)
        {
            var type = CharacterActorType.Arin;
            var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>($"{SkillTreeRoot}/CharacterSkillTree_Arin.asset");
            var s = CreateService(tree, () => 35);
            var joint = tree.nodes.Find(n => n.anyParent && n.requiredNodeIds.Count == 3);
            void Buy(string id)
            {
                var node = tree.FindNode(id);
                foreach (string p in node.requiredNodeIds) Buy(p);
                Assert.True(s.TryTakeNode(type, id), id);
            }
            Buy(joint.requiredNodeIds[path]);
            Assert.True(s.TryTakeNode(type, joint.nodeId));
            Assert.False(s.TryTakeNode(type, joint.nodeId));
            foreach (var n in tree.nodes)
                if (n.requiredNodeIds.Contains(joint.nodeId)) Assert.True(s.TryTakeNode(type, n.nodeId));
        }

        [Test]
        public void 플레이어블_전원_통합_트리와_실제_Ability를_유지한다()
        {
            string[] treeGuids = AssetDatabase.FindAssets(
                "t:CharacterSkillTreeSO",
                new[] { SkillTreeRoot });
            var trees = new Dictionary<CharacterActorType, CharacterSkillTreeSO>();
            for (int i = 0; i < treeGuids.Length; i++)
            {
                CharacterSkillTreeSO tree =
                    AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(
                        AssetDatabase.GUIDToAssetPath(treeGuids[i]));
                Assert.That(tree, Is.Not.Null);
                Assert.That(
                    trees.TryAdd(tree.characterType, tree),
                    Is.True,
                    $"{tree.characterType} 트리가 중복되었습니다.");
            }

            Assert.That(trees.Count, Is.EqualTo(PlayableCharacters.Length));
            HashSet<string> existingAbilityIds = LoadAbilityIds();
            int levelCapPoints = new SkillPointRule().TotalPointsAtLevel(100);

            for (int i = 0; i < PlayableCharacters.Length; i++)
            {
                CharacterActorType type = PlayableCharacters[i];
                Assert.That(trees.TryGetValue(type, out CharacterSkillTreeSO tree), Is.True, type.ToString());
                Assert.That(tree.nodes.FindAll(n => !n.IsGrantedByDefault).Count, Is.EqualTo(31), type.ToString());

                int roots = 0;
                int totalCost = 0;
                var nodeIds = new HashSet<string>();
                var prerequisiteIds = new HashSet<string>();
                var targetAbilityIds = new HashSet<string>();
                for (int nodeIndex = 0; nodeIndex < tree.nodes.Count; nodeIndex++)
                {
                    SkillNodeDefinition node = tree.nodes[nodeIndex];
                    Assert.That(node, Is.Not.Null, $"{type}/{nodeIndex}");
                    Assert.That(nodeIds.Add(node.NormalizedId), Is.True, node.NormalizedId);
                    if (!node.IsGrantedByDefault) totalCost += Mathf.Max(1, node.cost) * Mathf.Max(1, node.maxRank);
                    if (!node.IsGrantedByDefault && node.requiredNodeIds.Count == 0)
                        roots++;
                    for (int effectIndex = 0;
                         effectIndex < (node.effects?.Count ?? 0);
                         effectIndex++)
                    {
                        switch (node.effects[effectIndex])
                        {
                            case AbilityUnlockEffect unlock:
                                targetAbilityIds.Add(unlock.abilityId);
                                break;
                            case AbilityScalarEffect scalar:
                                targetAbilityIds.Add(scalar.abilityId);
                                break;
                        }
                    }
                }

                for (int nodeIndex = 0; nodeIndex < tree.nodes.Count; nodeIndex++)
                {
                    SkillNodeDefinition node = tree.nodes[nodeIndex];
                    for (int requirementIndex = 0;
                         requirementIndex < (node.requiredNodeIds?.Count ?? 0);
                         requirementIndex++)
                    {
                        string requiredId = node.requiredNodeIds[requirementIndex];
                        Assert.That(nodeIds.Contains(requiredId), Is.True, $"{type}/{requiredId}");
                        prerequisiteIds.Add(requiredId);
                    }
                }

                int capstones = 0;
                for (int nodeIndex = 0; nodeIndex < tree.nodes.Count; nodeIndex++)
                {
                    SkillNodeDefinition node = tree.nodes[nodeIndex];
                    if (node.IsGrantedByDefault || prerequisiteIds.Contains(node.NormalizedId))
                        continue;
                    capstones++;
                    Assert.IsNotEmpty(node.effects);
                }

                Assert.That(roots, Is.EqualTo(2), type.ToString());
                Assert.That(capstones, Is.EqualTo(1), type.ToString());
                Assert.That(totalCost, Is.EqualTo(levelCapPoints + 30), type.ToString());
                Assert.That(
                    tree.initiallyUnlockedLightComboCount,
                    Is.EqualTo(6),
                    type.ToString());
                Assert.That(
                    tree.initiallyUnlockedHeavyComboCount,
                    Is.EqualTo(type is CharacterActorType.Raon or CharacterActorType.Arin or CharacterActorType.Mukhwa or CharacterActorType.Cheongun ? 3 : 2),
                    type.ToString());
                string skillAbilityId = LoadSet(type).GetPoolSkill(0).abilityId;
                Assert.That(targetAbilityIds.Contains(skillAbilityId), Is.True, type.ToString());
                string ultimateId = LoadSet(type).GetPlayerAbility(PlayerSkillSlot.Ultimate).abilityId;
                Assert.That(targetAbilityIds.Contains(ultimateId), Is.True, type.ToString());
                Assert.That(
                    FindUnlockEffect(tree, skillAbilityId)
                        ?.grantedByDefault,
                    Is.True,
                    type.ToString());
                Assert.That(
                    FindUnlockEffect(tree, ultimateId)
                        ?.grantedByDefault,
                    Is.True,
                    type.ToString());
                foreach (string abilityId in targetAbilityIds)
                    Assert.That(existingAbilityIds.Contains(abilityId), Is.True, $"{type}/{abilityId}");
            }
        }

        /// <summary>
        /// 성장 데이터가 빠진 캐릭터는 기본 Attribute로 고정되고, 트리가 빠진 캐릭터는
        /// 콤보·궁극기 잠금 없이 전부 열린 채 시작하므로 등록 누락을 데이터 단계에서 막는다.
        /// </summary>
        [Test]
        public void PartyConfig_플레이어블_전원의_성장과_스킬트리를_등록한다()
        {
            PartyConfigSO config =
                AssetDatabase.LoadAssetAtPath<PartyConfigSO>(PartyConfigPath);
            Assert.That(config, Is.Not.Null);

            for (int i = 0; i < PlayableCharacters.Length; i++)
            {
                CharacterActorType type = PlayableCharacters[i];
                int growthCount = 0;
                for (int j = 0; j < (config.growthData?.Count ?? 0); j++)
                {
                    PartyMemberGrowthSO growth = config.growthData[j];
                    if (growth == null || growth.characterType != type)
                        continue;
                    growthCount++;
                    Assert.That(growth.baseProfile, Is.Not.Null, $"{type} baseProfile");
                    Assert.That(growth.levelCurve, Is.Not.Null, $"{type} levelCurve");
                }

                int treeCount = 0;
                for (int j = 0; j < (config.characterSkillTrees?.Count ?? 0); j++)
                {
                    CharacterSkillTreeSO tree = config.characterSkillTrees[j];
                    if (tree != null && tree.characterType == type)
                        treeCount++;
                }

                Assert.That(growthCount, Is.EqualTo(1), $"{type} 성장 데이터");
                Assert.That(treeCount, Is.EqualTo(1), $"{type} 스킬 트리");
            }
        }

        [Test]
        public void StatModifiers_같은_연산을_노드_순서와_무관하게_합산한다()
        {
            CharacterSkillTreeSO tree = CreateTree();
            var service = CreateService(tree, () => 10);
            service.TryTakeNode(CharacterActorType.Raon, "root");
            service.TryTakeNode(CharacterActorType.Raon, "child");

            IReadOnlyList<SkillStatModifierEntry> modifiers =
                service.GetStatModifiers(CharacterActorType.Raon);

            Assert.That(modifiers.Count, Is.EqualTo(1));
            Assert.That(modifiers[0].AttributeId, Is.EqualTo(GrowthAttributeCatalog.Health));
            Assert.That(modifiers[0].Operation, Is.EqualTo(AttributeModifierOperation.Add));
            Assert.That(modifiers[0].Value, Is.EqualTo(30f));
        }

        private CharacterSkillProgressionService CreateService(
            CharacterSkillTreeSO tree,
            System.Func<int> level)
        {
            var service = new CharacterSkillProgressionService();
            service.Configure(
                new[] { tree },
                new SkillPointRule(),
                _ => level());
            return service;
        }

        private static HashSet<string> LoadAbilityIds()
        {
            var result = new HashSet<string>();
            string[] guids = AssetDatabase.FindAssets(
                "t:GameplayAbilitySO",
                new[] { "Assets/10.Datas/Ability" });
            for (int i = 0; i < guids.Length; i++)
            {
                var ability = AssetDatabase.LoadAssetAtPath<
                    global::UPlayGround.Data.Ability.GameplayAbilitySO>(
                    AssetDatabase.GUIDToAssetPath(guids[i]));
                if (ability != null && !string.IsNullOrWhiteSpace(ability.abilityId))
                    result.Add(ability.abilityId);
            }
            return result;
        }

        private static AbilityUnlockEffect FindUnlockEffect(
            CharacterSkillTreeSO tree,
            string abilityId)
        {
            for (int nodeIndex = 0;
                 nodeIndex < (tree?.nodes?.Count ?? 0);
                 nodeIndex++)
            {
                SkillNodeDefinition node = tree.nodes[nodeIndex];
                for (int effectIndex = 0;
                     effectIndex < (node?.effects?.Count ?? 0);
                     effectIndex++)
                {
                    if (node.effects[effectIndex] is AbilityUnlockEffect effect
                        && string.Equals(
                            effect.abilityId,
                            abilityId,
                            System.StringComparison.Ordinal))
                        return effect;
                }
            }
            return null;
        }

        private GameplayAbilitySO CreateAbility(string abilityId)
        {
            GameplayAbilitySO ability =
                ScriptableObject.CreateInstance<GameplayAbilitySO>();
            ability.abilityId = abilityId;
            _objects.Add(ability);
            return ability;
        }

        private CharacterSkillTreeSO CreateTree()
        {
            var tree = ScriptableObject.CreateInstance<CharacterSkillTreeSO>();
            _objects.Add(tree);
            tree.characterType = CharacterActorType.Raon;
            tree.nodes = new List<SkillNodeDefinition>
            {
                new()
                {
                    nodeId = "root",
                    cost = 1,
                    maxRank = 2,
                    effects = new List<SkillNodeEffect>
                    {
                        new StatDeltaEffect
                        {
                            attributeId = GrowthAttributeCatalog.HealthId,
                            operation = AttributeModifierOperation.Add,
                            valuePerRank = 10f,
                        },
                    },
                },
                new()
                {
                    nodeId = "child",
                    cost = 2,
                    maxRank = 1,
                    requiredNodeIds = new List<string> { "root" },
                    effects = new List<SkillNodeEffect>
                    {
                        new StatDeltaEffect
                        {
                            attributeId = GrowthAttributeCatalog.HealthId,
                            operation = AttributeModifierOperation.Add,
                            valuePerRank = 20f,
                        },
                    },
                },
            };
            return tree;
        }
    }
}
