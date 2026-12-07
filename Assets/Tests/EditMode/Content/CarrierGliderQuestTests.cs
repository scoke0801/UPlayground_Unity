using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Data.Crafting;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;

namespace UPlayGround.Content.Tests
{
    /// <summary>마루 의뢰의 행글라이더 단계가 이미 해낸 일과 이전 저장에서 막히지 않는지 확인한다.</summary>
    public sealed class CarrierGliderQuestTests
    {
        [Test]
        public void 튼튼한_행글라이더_제작은_길드_보고를_마친_뒤_열린다()
        {
            var database = AssetDatabase.LoadAssetAtPath<RecipeDatabase>("Assets/10.Datas/Craft/RecipeDatabase.asset");
            var road = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/10.Datas/Quest/quest_main_river_basin_road.asset");

            var condition = database.AllUnlockConditions.Single(entry => entry.recipeID == 50);
            Assert.That(condition.conditionType, Is.EqualTo(UnlockConditionType.QuestCompleted));
            Assert.That(condition.conditionStringValue, Is.EqualTo(road.questId));
            Assert.That(database.AllIngredients.Any(entry => entry.recipeID == 50 && entry.ingredientItemID == 601), Is.True);
        }

        private static QuestRuntimeData Load(params string[] completed)
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>("Assets/10.Datas/Quest/quest_sub_river_basin_carrier.asset");
            Assert.That(quest, Is.Not.Null);
            var runtime = new QuestRuntimeData(quest);
            foreach (string id in completed) runtime.SetProgress(id, 1);
            return runtime;
        }

        private static string[] Apply(QuestRuntimeData runtime, bool isGliderEquipped)
        {
            QuestImpliedObjectives.Apply(runtime,
                objective => objective.satisfiedByFact == QuestWorldFact.PartyGliderEquipped && isGliderEquipped,
                new List<QuestObjectiveData>());
            return runtime.GetActiveObjectives().Select(objective => objective.objectiveId).ToArray();
        }

        [Test]
        public void 행글라이더가_없는_새플레이는_장착부터_안내한다() =>
            Assert.That(Apply(Load(), false), Is.EqualTo(new[] { "equip_glider" }));

        [Test]
        public void 이미_장착한_저장은_장착을_건너뛰고_전망자리를_안내한다() =>
            Assert.That(Apply(Load(), true), Is.EqualTo(new[] { "reach_lookout" }));

        [Test]
        public void 걸어서_단구에_먼저_닿으면_앞단계를_요구하지_않는다() =>
            Assert.That(Apply(Load("reach_ledge"), false), Is.EqualTo(new[] { "find_crate" }));

        [Test]
        public void 상자를_찾은_이전저장은_보고만_남는다() =>
            Assert.That(Apply(Load("find_crate"), false), Is.EqualTo(new[] { "return_carrier" }));

        [Test]
        public void 순서대로_진행하면_한번에_한목표만_열린다()
        {
            QuestRuntimeData runtime = Load();
            foreach (string id in new[] { "equip_glider", "reach_lookout", "reach_ledge", "find_crate", "return_carrier" })
            {
                Assert.That(Apply(runtime, false), Is.EqualTo(new[] { id }));
                runtime.SetProgress(id, 1);
            }
            Assert.That(runtime.AreAllObjectivesComplete(), Is.True);
        }
    }
}
