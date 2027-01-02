using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.AI.CombatDecision;
using UPlayGround.Components;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Group;
using UPlayGround.State;

namespace UPlayGround.AI.Tests
{
    /// <summary>의도 유지, 반응 지연, 무리 사기와 계열별 데이터 분리를 검증한다.</summary>
    public sealed class MonsterSquadTacticsTests
    {
        private const string JsonFolder = "Assets/10.Datas/AI/BehaviorTree/SourceJson";

        private static IntentCommitment Commit(CombatIntent intent, bool opening = false, bool ready = false)
            => new(intent, 10f, 10.5f, 12f, opening, ready, 7, GroupMorale.Steady);

        private static IntentCommitmentInput Input(float now) => new()
        {
            Now = now, Score = 0.5f, LastHitTime = -999f, LastActionTime = -999f, TargetId = 7, Morale = GroupMorale.Steady
        };

        [Test]
        public void 고른_의도는_시간이_끝날_때까지_유지된다()
        {
            var commitment = Commit(CombatIntent.Pressure);
            Assert.That(IntentCommitmentPolicy.CanKeep(commitment, Input(11.9f)), Is.True);
            Assert.That(IntentCommitmentPolicy.CanKeep(commitment, Input(12f)), Is.False);
        }

        [Test]
        public void 맞거나_자세가_무너지거나_상대가_바뀌면_즉시_다시_고른다()
        {
            var commitment = Commit(CombatIntent.Pressure);
            var hit = Input(10.1f); hit.LastHitTime = 10.05f;
            var broken = Input(10.1f); broken.IsPoiseBroken = true;
            var target = Input(10.1f); target.TargetId = 8;
            var morale = Input(10.1f); morale.Morale = GroupMorale.Shaken;
            var acted = Input(10.1f); acted.LastActionTime = 10.05f;
            foreach (var input in new[] { hit, broken, target, morale, acted })
                Assert.That(IntentCommitmentPolicy.CanKeep(commitment, input), Is.False);
        }

        [Test]
        public void 최소_시간이_지난_뒤_빈틈이_보이면_다시_고른다()
        {
            var commitment = Commit(CombatIntent.Pressure);
            var early = Input(10.2f); early.HasOpening = true;
            var late = Input(10.8f); late.HasOpening = true;
            Assert.That(IntentCommitmentPolicy.CanKeep(commitment, early), Is.True);
            Assert.That(IntentCommitmentPolicy.CanKeep(commitment, late), Is.False);
            Assert.That(IntentCommitmentPolicy.CanKeep(Commit(CombatIntent.Pressure, opening: true), late), Is.True);
        }

        [Test]
        public void 반응은_정해진_시간만큼_늦고_짧은_행동도_빠뜨리지_않는다()
        {
            var delay = new EnemyPerceptionDelay();
            delay.Reset();
            delay.Observe(PlayerReadFlags.Attacking, 1f, 0.3f);
            Assert.That(delay.Perceived, Is.EqualTo(PlayerReadFlags.None));
            delay.Observe(PlayerReadFlags.None, 1.1f, 0.3f);
            delay.Observe(PlayerReadFlags.None, 1.31f, 0.3f);
            Assert.That(delay.Perceived, Is.EqualTo(PlayerReadFlags.Attacking));
            delay.Observe(PlayerReadFlags.None, 1.41f, 0.3f);
            Assert.That(delay.Perceived, Is.EqualTo(PlayerReadFlags.None));
        }

        [Test]
        public void 반응_시간이_없으면_즉시_알아차린다()
        {
            var delay = new EnemyPerceptionDelay();
            delay.Reset();
            delay.Observe(PlayerReadFlags.Recovering, 1f, 0f);
            Assert.That(delay.Perceived, Is.EqualTo(PlayerReadFlags.Recovering));
        }

        [TestCase(GroupMoraleReaction.Flee, GroupMorale.Broken)]
        [TestCase(GroupMoraleReaction.Enrage, GroupMorale.Enraged)]
        [TestCase(GroupMoraleReaction.Regroup, GroupMorale.Regroup)]
        [TestCase(GroupMoraleReaction.None, GroupMorale.Steady)]
        public void 대장을_잃으면_움찔한_뒤_계열의_반응으로_넘어간다(GroupMoraleReaction reaction, GroupMorale expected)
        {
            var shock = new GroupMoraleShock(1f, 3f, 8f, reaction);
            Assert.That(MonsterGroupMoralePolicy.Resolve(true, shock, 0.5f, 3, 4, 0), Is.EqualTo(GroupMorale.Steady));
            Assert.That(MonsterGroupMoralePolicy.Resolve(true, shock, 2f, 3, 4, 0), Is.EqualTo(GroupMorale.Shaken));
            Assert.That(MonsterGroupMoralePolicy.Resolve(true, shock, 5f, 3, 4, 0), Is.EqualTo(expected));
            Assert.That(MonsterGroupMoralePolicy.Resolve(true, shock, 9f, 3, 4, 0), Is.EqualTo(GroupMorale.Steady));
        }

        [Test]
        public void 무리였다가_홀로_남은_적만_혼자라고_느낀다()
        {
            Assert.That(MonsterGroupMoralePolicy.Resolve(false, default, 0f, 1, 3, 1), Is.EqualTo(GroupMorale.Alone));
            Assert.That(MonsterGroupMoralePolicy.Resolve(false, default, 0f, 1, 1, 1), Is.EqualTo(GroupMorale.Steady));
            Assert.That(MonsterGroupMoralePolicy.Resolve(false, default, 0f, 1, 3, 0), Is.EqualTo(GroupMorale.Steady));
        }

        [Test]
        public void 방금_공격한_구성원은_다음_공격_역할에서_밀린다()
        {
            float rested = MonsterGroupMoralePolicy.ScoreAttacker(0.5f, false, 5f, 0.6f);
            float justAttacked = MonsterGroupMoralePolicy.ScoreAttacker(0.5f, true, 0.2f, 0.6f);
            Assert.That(rested, Is.GreaterThan(justAttacked));
        }

        [TestCase(true, false, EnemyAIRole.Melee, AttackType.Ranged)]
        [TestCase(true, true, EnemyAIRole.RangedMain, AttackType.Ranged)]
        [TestCase(true, true, EnemyAIRole.Melee, AttackType.Melee)]
        [TestCase(false, true, EnemyAIRole.RangedMain, AttackType.Melee)]
        public void 근접_견제기를_가진_궁수도_원거리_순번을_쓴다(bool ranged, bool melee, EnemyAIRole role, AttackType expected)
            => Assert.That(MonsterGroupSlotPolicy.ResolveAttackType(ranged, melee, role), Is.EqualTo(expected));

        [Test]
        public void 계열_트리의_반격은_플레이어가_공격할_때만_나온다()
        {
            var problems = new List<string>();
            int checkedRules = 0;
            foreach (string path in Directory.GetFiles(JsonFolder, "*.json", SearchOption.AllDirectories))
            {
                var root = JObject.Parse(File.ReadAllText(path));
                string source = (string)root["sourceBehaviorSo"];
                var behavior = string.IsNullOrEmpty(source) ? null : AssetDatabase.LoadAssetAtPath<EnemyBehaviorSO>(source);
                if (behavior == null || behavior.combatStrategy == null || behavior.combatStrategy.groupTactics == null) continue;
                foreach (var rule in root.SelectTokens("groups[*].rules[*]"))
                {
                    bool counters = false, reads = false;
                    foreach (var condition in rule["when"] ?? new JArray())
                    {
                        counters |= (string)condition["condition"] == "SelectedIntent" && (string)condition["value"] == "Counter";
                        reads |= (string)condition["condition"] == "IsPlayerAttacking";
                    }
                    // 반격 의도를 물러서기 같은 다른 행동으로 푸는 계열은 대상이 아니다.
                    if (!counters || !rule.SelectTokens("do[*].intent").Concat(rule.SelectTokens("choices[*].intent"))
                            .Any(intent => (string)intent == "Counter")) continue;
                    checkedRules++;
                    if (!reads) problems.Add($"{Path.GetFileName(path)}: {(string)rule["name"]}");
                }
            }
            Assert.That(checkedRules, Is.GreaterThan(0));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void 측면_기동은_가까운_쪽으로_돌고_플레이어를_가로지르지_않는다()
        {
            Vector3 goal = EnemyFlankPolicy.ResolveGoalDirection(Vector3.forward, new Vector3(1f, 0f, 2f), 120f, -1f);
            Assert.That(goal.x, Is.GreaterThan(0f));
            Vector3 self = new(0.5f, 0f, 3f);
            for (int i = 0; i < 40; i++)
            {
                Vector3 point = EnemyFlankPolicy.ResolveArcPoint(Vector3.zero, self, goal, 3f, 1.5f, out float remaining);
                self = Vector3.MoveTowards(self, point, 0.25f);
                Assert.That(self.magnitude, Is.GreaterThan(1f));
                if (remaining <= 20f) return;
            }
            Assert.Fail("목표 측면에 도착하지 못했다.");
        }

        [Test]
        public void 행동_트리가_비교하는_역할과_사기_이름은_실제_값이다()
        {
            var problems = new List<string>();
            int compared = 0;
            foreach (string path in Directory.GetFiles(JsonFolder, "*.json", SearchOption.AllDirectories))
                foreach (JObject node in JObject.Parse(File.ReadAllText(path)).Descendants().OfType<JObject>())
                {
                    string key = (string)node["key"];
                    Type names = key == EnemyBlackboardKeys.GroupRole ? typeof(GroupCombatRole)
                        : key == EnemyBlackboardKeys.GroupMorale ? typeof(GroupMorale) : null;
                    if (names == null) continue;
                    compared++;
                    if (!Enum.GetNames(names).Contains((string)node["value"])) problems.Add($"{path}: {key}={node["value"]}");
                }
            Assert.That(compared, Is.GreaterThan(0));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void 계열마다_다른_행동_트리와_전략을_쓴다()
        {
            const string enemy = "Assets/10.Datas/Actor/Enemy/";
            const string data = enemy + "BehaviorData/";
            var families = new Dictionary<string, string>
            {
                ["퍼글린"] = enemy + "Puglin/BehaviorData_Puglin.asset",
                ["임프"] = enemy + "Imp/BehaviorData_Imp.asset",
                ["월식나방"] = enemy + "MoonMoth/BehaviorData_MoonMoth.asset",
                ["해골 병사"] = data + "BehaviorData_skeleton_common.asset",
                ["해골 검사"] = data + "BehaviorData_skeleton_sword.asset",
                ["해골 궁수"] = data + "BehaviorData_skeleton_bow.asset",
                ["거미 새끼"] = data + "BehaviorData_spider_minion.asset",
                ["거미 여왕"] = data + "BehaviorData_spider_queen.asset",
                ["엔트"] = data + "BehaviorData_ent.asset",
                ["그루터기 괴목"] = enemy + "StumpTreant/BehaviorData_StumpTreant.asset",
                ["리치"] = data + "BehaviorData_lich.asset",
                ["P09 대검"] = data + "Enemy_Random_M_GreatSword_001_Behavior.asset",
                ["P09 도끼"] = data + "Enemy_Random_M_DualAxe_001_Behavior.asset",
                ["P09 쌍검"] = data + "Enemy_Random_M_DualSword_002_Behavior.asset",
                ["P09 방패"] = data + "Enemy_Random_M_SwordShield_002_Behavior.asset",
                ["P09 활"] = data + "Enemy_Random_F_Bow_001_Behavior.asset",
                ["P09 창"] = "Assets/10.Datas/Actor/HumanoidSpear/Behavior.asset",
                ["P09 지팡이"] = data + "BehaviorData_P09Staff.asset",
                ["갈대도롱뇽"] = enemy + "DitchDog/BehaviorData_DitchDog.asset",
                ["가면 파수꾼"] = enemy + "FoeCreature/BehaviorData_FoeCreature.asset",
                ["거대 달팽이"] = enemy + "GiantSnail/BehaviorData_GiantSnail.asset",
                ["용암 뿔마수"] = enemy + "LavaBrute/BehaviorData_LavaBrute.asset",
                ["벚꽃 용"] = enemy + "SakuraDragon/BehaviorData_SakuraDragon.asset",
                ["강변 슬라임"] = enemy + "Slime/BehaviorData_Slime.asset",
                ["부식의 악마"] = enemy + "RottenDemon/BehaviorData_RottenDemon.asset",
                ["골렘"] = data + "BehaviorData_golem.asset",
                ["드라이어드"] = data + "BehaviorData_dryad.asset",
                ["식인 식물"] = data + "BehaviorData_MainPlant.asset",
                ["식인 식물 줄기"] = data + "BehaviorData_PlantRoot.asset",
                ["새끼 식인 식물"] = data + "BehaviorData_ChildPlant.asset"
            };
            var trees = new Dictionary<ScriptableObject, string>();
            var strategies = new Dictionary<EnemyCombatStrategySO, string>();
            foreach (var (name, path) in families)
            {
                var behavior = AssetDatabase.LoadAssetAtPath<EnemyBehaviorSO>(path);
                Assert.That(behavior, Is.Not.Null, path);
                Assert.That(behavior.behaviorTree, Is.Not.Null, name);
                Assert.That(behavior.combatStrategy, Is.Not.Null, name);
                Assert.That(trees.TryAdd(behavior.behaviorTree, name), Is.True, $"{name}이(가) 다른 계열과 행동 트리를 함께 쓴다.");
                Assert.That(strategies.TryAdd(behavior.combatStrategy, name), Is.True, $"{name}이(가) 다른 계열과 전략을 함께 쓴다.");
                Assert.That(behavior.combatStrategy.groupTactics, Is.Not.Null, name);
                Assert.That(behavior.combatStrategy.maximumCommitmentSeconds, Is.GreaterThan(0f), name);
                Assert.That(behavior.combatStrategy.reactionDelayMin, Is.GreaterThanOrEqualTo(0.2f), name);
            }
        }

        [Test]
        public void 달려드는_공격은_대형_자리를_기본_공격_밖으로_밀어내지_않는다()
        {
            const float arrivalTolerance = 0.65f, entryMargin = 0.05f;
            var problems = new HashSet<string>();
            int checkedCount = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ActorDefinitionSO"))
            {
                var definition = AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                EnemyBehaviorSO behavior = definition == null ? null : definition.EffectiveBehaviorData;
                if (behavior == null || behavior.aiRole != EnemyAIRole.Melee || definition.EffectiveAbilitySet == null
                    || behavior.combatStrategy == null || behavior.combatStrategy.groupTactics == null)
                    continue;

                float stand = Mathf.Max(behavior.chaseStopDistance, behavior.minCombatDistance);
                float reach = EnemyAttackRangePolicy.ResolveStandingMeleeRange(
                    definition.EffectiveAbilitySet, stand, 1, behavior.personalSpaceDistance);
                if (reach <= 0f) continue;
                checkedCount++;
                MonsterGroupSlotPolicy.ClampFormationToAttackRange(
                    stand, arrivalTolerance, reach, entryMargin, behavior.personalSpaceDistance,
                    out float radius, out float tolerance);
                if (!EnemyAttackRangePolicy.HasAttackInRange(
                        definition.EffectiveAbilitySet, radius + tolerance, 1, useMeleeApproachRange: true,
                        personalSpaceDistance: behavior.personalSpaceDistance))
                    problems.Add($"{behavior.name}: 대형 끝 {radius + tolerance:0.00}m, 서서 쓰는 공격 {reach:0.00}m");
            }
            Assert.That(checkedCount, Is.GreaterThan(20));
            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void 행동_트리의_교전_거리는_행동_데이터와_같다()
        {
            var problems = new List<string>();
            foreach (string path in Directory.GetFiles(JsonFolder, "*.json", SearchOption.AllDirectories))
            {
                var root = JObject.Parse(File.ReadAllText(path));
                string source = (string)root["sourceBehaviorSo"];
                var behavior = string.IsNullOrEmpty(source) ? null : AssetDatabase.LoadAssetAtPath<EnemyBehaviorSO>(source);
                if (behavior == null || behavior.combatStrategy == null || behavior.combatStrategy.groupTactics == null) continue;
                float tree = (float?)root["blackboard"]?["optimalCombatDistance"] ?? behavior.optimalCombatDistance;
                if (Mathf.Abs(tree - behavior.optimalCombatDistance) > 0.21f)
                    problems.Add($"{Path.GetFileName(path)}: 트리 {tree}, 데이터 {behavior.optimalCombatDistance}");
            }
            Assert.That(problems, Is.Empty);
        }
    }
}
