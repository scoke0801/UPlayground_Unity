using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Item;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;

namespace UPlayGround.EditorTools.Tests
{
    /// <summary>길가 쉼터의 의뢰·채집·조리 데이터가 재료 끊김과 진행 막힘을 만들지 않는지 확인한다.</summary>
    public sealed class CampRestStopDataTests
    {
        private static QuestRuntimeData Load(params string[] completed)
        {
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>(
                "Assets/10.Datas/Quest/quest_sub_river_basin_camp_medicine.asset");
            Assert.That(quest, Is.Not.Null);
            var runtime = new QuestRuntimeData(quest);
            foreach (string id in completed) runtime.SetProgress(id, 1);
            return runtime;
        }

        private static string[] Apply(QuestRuntimeData runtime)
        {
            QuestImpliedObjectives.Apply(runtime, null, new List<QuestObjectiveData>());
            return runtime.GetActiveObjectives().Select(objective => objective.objectiveId).ToArray();
        }

        [Test]
        public void 약의뢰는_잎을_구한_뒤_달이기를_안내한다()
        {
            // 화덕 곁의 길손에게 받으므로 도착 목표를 두지 않는다.
            Assert.That(Apply(Load()), Is.EqualTo(new[] { "gather_leaf" }));
            Assert.That(Apply(Load("gather_leaf")), Is.EqualTo(new[] { "craft_potion" }));
        }

        // 달이면 잎이 소모되고, 먼저 가진 잎으로 바로 만들 수도 있다.
        [Test]
        public void 약을_만들면_앞단계가_남지_않고_의뢰가_끝난다()
        {
            QuestRuntimeData runtime = Load("craft_potion");
            Assert.That(Apply(runtime), Is.Empty);
            Assert.That(runtime.AreAllObjectivesComplete(), Is.True);
            Assert.That(runtime.QuestSO.autoComplete, Is.True);
            // 어디서나 만들 수 있어 알림이 없으면 끝난 줄 모른다.
            Assert.That(runtime.QuestSO.suppressCompletionPresentation, Is.False);
            var reward = new SerializedObject(runtime.QuestSO);
            Assert.That(reward.FindProperty("reward.items").arraySize, Is.Zero, "복사 원본의 보상이 남지 않는다.");
            Assert.That(runtime.QuestSO.objectives.Single(o => o.objectiveId == "craft_potion").targetId,
                Is.EqualTo(1), "저급 회복물약 레시피 ID");
        }

        [Test]
        public void 의뢰와_새음식은_데이터베이스에_등록되어_있다()
        {
            var quests = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(
                "Assets/10.Datas/Quest/QuestDatabase.asset")).FindProperty("_quests");
            Assert.That(Enumerable.Range(0, quests.arraySize)
                .Count(i => quests.GetArrayElementAtIndex(i).objectReferenceValue == Load().QuestSO), Is.EqualTo(1));
            var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/10.Datas/Path/ItemDatabase.asset");
            Assert.That(items.AllItems.Count(item => item != null && item.itemId == 200008), Is.EqualTo(1));
        }

        [Test]
        public void 쉼터_나뭇잎은_다시_자란다()
        {
            var data = AssetDatabase.LoadAssetAtPath<InteractableActorSO>(
                "Assets/10.Datas/Map/RiverBasin4km/GatheringZone_RiverBasinCampLeaf.asset");
            var serialized = new SerializedObject(data);
            Assert.That(serialized.FindProperty("regrowGameMinutes").floatValue, Is.GreaterThan(0f));
            var drop = serialized.FindProperty("dropItems").GetArrayElementAtIndex(0);
            Assert.That(((ItemSO)drop.FindPropertyRelative("itemData").objectReferenceValue).itemId, Is.EqualTo(100007));
        }

        [Test]
        public void 약초와_물고기는_조리해_쓸_수_있다()
        {
            var database = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(
                "Assets/10.Datas/Craft/RecipeDatabase.asset"));
            SerializedProperty ingredients = database.FindProperty("ingredients");
            int[] used = Enumerable.Range(0, ingredients.arraySize)
                .Select(i => ingredients.GetArrayElementAtIndex(i))
                .Where(entry => entry.FindPropertyRelative("recipeID").intValue == 51)
                .Select(entry => entry.FindPropertyRelative("ingredientItemID").intValue).ToArray();
            Assert.That(used, Is.EquivalentTo(new[] { 100008, 100012 }));
        }
    }
}
