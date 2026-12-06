using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Data.Quest;

namespace UPlayGround.Content.Tests
{
    /// <summary>큰길 의뢰에 끼워 넣은 동굴 단계가 이전 저장과 먼저 해낸 플레이를 막지 않는지 확인한다.</summary>
    public sealed class RoadQuestCaveStepTests
    {
        private static QuestRuntimeData Load(params string[] completed)
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/10.Datas/Quest/quest_main_river_basin_road.asset");
            Assert.That(quest, Is.Not.Null);
            var runtime = new QuestRuntimeData(quest);
            foreach (string id in completed) runtime.SetProgress(id, 1);
            return runtime;
        }

        private static string[] Apply(QuestRuntimeData runtime, bool hasCompanion = false,
            bool hasClearedRoad = false)
        {
            QuestImpliedObjectives.Apply(runtime,
                objective => objective.satisfiedByFact == QuestWorldFact.CharacterInRoster
                        && objective.factArgument == "Lili" && hasCompanion
                    || objective.satisfiedByFact == QuestWorldFact.GlobalFlagSet
                        && objective.factArgument == "rb_road_pair_cleared" && hasClearedRoad,
                new List<QuestObjectiveData>());
            return runtime.GetActiveObjectives().Select(objective => objective.objectiveId).ToArray();
        }

        [Test]
        public void 새플레이는_길정리_뒤_동굴로_안내한다()
        {
            Assert.That(Apply(Load()), Is.EqualTo(new[] { "clear_road" }));
            Assert.That(Apply(Load("clear_road")), Is.EqualTo(new[] { "cave_voice" }));
            Assert.That(Apply(Load("clear_road", "cave_voice")), Is.EqualTo(new[] { "cave_rescue" }));
            Assert.That(Apply(Load("clear_road", "cave_voice", "cave_rescue")), Is.EqualTo(new[] { "road_pair" }));
        }

        [Test]
        public void 동료가_이미_합류했으면_동굴단계를_건너뛴다() =>
            Assert.That(Apply(Load("clear_road"), hasCompanion: true), Is.EqualTo(new[] { "road_pair" }));

        [Test]
        public void 길목을_먼저_정리했으면_보고로_넘어간다() =>
            Assert.That(Apply(Load("clear_road"), hasCompanion: true, hasClearedRoad: true),
                Is.EqualTo(new[] { "tell_guild" }));

        // 길드는 동료만 확인한다. 길목을 지나친 보고도 의뢰를 마친다.
        [Test]
        public void 길목을_지나치고_보고해도_의뢰를_마친다()
        {
            QuestRuntimeData runtime = Load("clear_road", "cave_voice", "cave_rescue", "tell_guild");
            Assert.That(Apply(runtime, hasCompanion: true), Is.Empty);
            Assert.That(runtime.AreAllObjectivesComplete(), Is.True);
        }

        [Test]
        public void 길목조우는_전원처치에_이벤트를_보내고_스킬안내_계기가_된다()
        {
            var data = AssetDatabase.LoadAssetAtPath<UPlayGround.Data.World.WorldPlacementDataSO>(
                "Assets/10.Datas/Map/Placement/PlacementData_RiverBasin4km_OpeningEncounter.asset");
            var pair = data.Records.Where(record => record.monsterEncounterCompletedFlag == "rb_road_pair_cleared").ToArray();
            Assert.That(pair.Length, Is.EqualTo(3));
            Assert.That(pair.Select(record => record.monsterDefeatedFlag).Distinct().Count(), Is.EqualTo(3));
            Assert.That(pair.All(record => record.monsterDefeatedQuestEventId == "rb_road_pair_cleared"
                && record.spawnWhenNearby && record.monsterEncounterTeachesSkillPoints), Is.True);
            Assert.That(pair.All(record => record.monsterEncounterCompletionExp == 0), Is.True, "설계에 없는 보너스 경험치를 더하지 않는다.");
            Assert.That(data.Records.Where(record => record.monsterEncounterCompletedFlag == "rb_opening_road_monster_defeated")
                .Any(record => record.monsterEncounterTeachesSkillPoints), Is.False, "첫 굽이는 안내를 미룬다.");
            Assert.That(data.Records.Where(record => record.monsterEncounterCompletedFlag == "rb_stone_bridge_encounter_cleared")
                .All(record => record.monsterEncounterTeachesSkillPoints), Is.True, "길목을 지나쳐도 다음 기회가 있다.");
            int first = data.Records.ToList().FindIndex(record => record.monsterEncounterCompletedFlag == "rb_road_pair_cleared");
            Assert.That(data.MonsterSpawnAreas.Any(area => area.recordIndices.Contains(first)), Is.True, "인접 생성 구역");
        }

        [Test]
        public void 동굴단계가_생기기전에_보고한_저장은_의뢰를_마칠수_있다()
        {
            QuestRuntimeData runtime = Load("clear_road", "tell_guild");
            Assert.That(Apply(runtime), Is.Empty);
            Assert.That(runtime.AreAllObjectivesComplete(), Is.True);
        }

        // 본선의 동료 합류는 확정 사항이라 접수 대화가 합류 전에는 보고를 받지 않는다.
        [Test]
        public void 길드접수는_동료가_합류해야_보고를_받는다()
        {
            const string path = "Assets/10.Datas/Dialogue/RiverBasinOpening/DLG_RiverBasinOpening_Guild.asset";
            var nodes = AssetDatabase.LoadAllAssetsAtPath(path).Where(asset => asset != null).ToArray();
            var incoming = nodes.Where(node => node.GetType().Name == "DialogueNodeSO")
                .Select(node => (node.name, serialized: new SerializedObject(node)))
                .ToDictionary(entry => entry.name, entry => entry.serialized);
            Assert.That(incoming["kill"].FindProperty("trueNextNodeId").stringValue, Is.EqualTo("companion"));
            Assert.That(incoming["companion"].FindProperty("condition").objectReferenceValue.GetType().Name,
                Is.EqualTo("CompanionUnlockedConditionSO"));
            Assert.That(incoming["companion"].FindProperty("trueNextNodeId").stringValue, Is.EqualTo("offer_report"));
            Assert.That(incoming["companion"].FindProperty("falseNextNodeId").stringValue, Is.EqualTo("need_companion"));
            Assert.That(incoming.Values.Count(node => node.FindProperty("trueNextNodeId").stringValue == "offer_report"
                || node.FindProperty("nextNodeId").stringValue == "offer_report"), Is.EqualTo(1), "우회 경로 금지");
        }

        [Test]
        public void 길드보상은_시작에_없는_방어구를_하나_준다()
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/10.Datas/Quest/quest_main_river_basin_road.asset");
            Assert.That(quest.reward.ToRewardData(), Is.Not.Null);
            var serialized = new SerializedObject(quest);
            var items = serialized.FindProperty("reward.items");
            Assert.That(items.arraySize, Is.EqualTo(1));
            Assert.That(items.GetArrayElementAtIndex(0).FindPropertyRelative("itemId").intValue, Is.EqualTo(501), "시작 지급에 없는 부위여야 착용 차이가 보인다.");
        }
    }
}
