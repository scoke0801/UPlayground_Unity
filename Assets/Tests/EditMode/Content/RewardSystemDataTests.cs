using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Reward;

namespace UPlayGround.Content.Tests
{
    public sealed class RewardSystemDataTests
    {
        private const string PotionPath =
            "Assets/10.Datas/Item/Consume/companion_exp_potion.asset";
        private const string ItemDatabasePath =
            "Assets/10.Datas/Path/ItemDatabase.asset";
        private const string StartingInventoryPath =
            "Assets/10.Datas/Item/StartingInventory.asset";

        [Test]
        public void 성장_의뢰는_전원_여섯_번과_동료별_세_번으로_한도를_채운다()
        {
            var db = AssetDatabase.LoadAssetAtPath<QuestDatabase>("Assets/10.Datas/Quest/QuestDatabase.asset");
            var quests = db.GetAllQuests().Where(q => q.reward?.growthPoints > 0).ToArray();
            var regional = quests.Where(q => q.reward.growthSource == "region").ToArray();
            Assert.AreEqual(6, regional.Length);
            Assert.IsTrue(regional.All(q => !q.isRepeatable && q.reward.growthPoints == 1));
            var stories = quests.Where(q => q.reward.growthSource == "personal")
                .GroupBy(q => q.reward.growthTarget).ToArray();
            Assert.AreEqual(20, stories.Length);
            foreach (var story in stories)
            {
                Assert.AreNotEqual(CharacterActorType.None, story.Key);
                Assert.AreEqual(3, story.Count(), story.Key.ToString());
                Assert.IsTrue(story.All(q => !q.isRepeatable && q.reward.growthPoints == 2));
                Assert.AreEqual(2, story.Count(q => q.requiredQuestIds.Any(id => story.Any(p => p.questId == id))));
            }
            var training = quests.Single(q => q.reward.growthSource == "training");
            Assert.IsTrue(training.isRepeatable);
            Assert.IsFalse(training.autoComplete);
            Assert.AreEqual(100011, training.reward.alternativeItemId);
            Assert.AreEqual(2, training.reward.alternativeCount);
        }

        [Test]
        public void 수련약은_물가_약초와_시련의_파편으로_한_병씩_제작한다()
        {
            var potion = AssetDatabase.LoadAssetAtPath<ConsumableSO>("Assets/10.Datas/Item/Consume/training_potion.asset");
            var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            var recipes = AssetDatabase.LoadAssetAtPath<RecipeDatabase>("Assets/10.Datas/Craft/RecipeDatabase.asset");
            Assert.IsNotNull(potion);
            Assert.AreEqual(200006, potion.itemId);
            Assert.AreEqual(1, items.AllItems.Count(i => i == potion));
            Assert.AreEqual(ConsumableEffectType.GrowthPoint, potion.effectType);
            Assert.IsTrue(potion.RequiresCharacterTarget);
            Assert.IsFalse(potion.IsQuickSlotCompatible);
            Assert.AreEqual(1f, potion.amount);
            var recipe = recipes.AllRecipes.Single(r => r.resultItemID == potion.itemId);
            Assert.AreEqual(1, recipe.resultQuantity);
            Assert.AreEqual(2f, recipe.castTimeSeconds);
            Assert.AreEqual(0, recipe.costAmount);
            var ingredients = recipes.AllIngredients.Where(i => i.recipeID == recipe.recipeID).ToArray();
            CollectionAssert.AreEquivalent(new[] { 100011, 100012 }, ingredients.Select(i => i.ingredientItemID));
            Assert.IsTrue(ingredients.All(i => i.requiredQuantity == 2));
        }

        [Test]
        public void 성장_보상은_공용_묶음에_대상과_대체_물품을_보존한다()
        {
            var original = new QuestRewardData
            {
                growthPoints = 1, growthSource = "training", growthTarget = CharacterActorType.Arin,
                alternativeItemId = 100011, alternativeCount = 2,
            };
            var reward = original.ToRewardData();
            Assert.IsFalse(original.IsEmpty);
            Assert.IsFalse(reward.IsEmpty);
            Assert.AreEqual(original.growthSource, reward.growthSource);
            Assert.AreEqual(original.growthTarget, reward.growthTarget);
            Assert.AreEqual(original.alternativeItemId, reward.alternativeItemId);
            Assert.AreEqual(original.alternativeCount, reward.alternativeCount);
        }

        [Test]
        public void 퀘스트_보상은_공용_보상_묶음으로_변환된다()
        {
            var questReward = new QuestRewardData
            {
                gold = 10,
                exp = 20,
                items =
                {
                    new QuestItemReward { itemId = 30, count = 2 },
                },
            };

            RewardData reward = questReward.ToRewardData();

            Assert.AreEqual(10, reward.gold);
            Assert.AreEqual(20, reward.exp);
            Assert.AreEqual(30, reward.items[0].itemId);
            Assert.AreEqual(2, reward.items[0].count);
        }

        [Test]
        public void 보상_데이터는_중복_아이템을_거부한다()
        {
            var reward = new RewardData
            {
                items =
                {
                    new ItemRewardData { itemId = 10, count = 1 },
                    new ItemRewardData { itemId = 10, count = 2 },
                },
            };

            Assert.AreEqual(
                RewardDataValidationResult.DuplicateItem,
                reward.Validate());
        }

        [Test]
        public void 회복물약과_음식은_각_계열에서만_대기시간을_공유한다()
        {
            ConsumableSO Load(string name) => AssetDatabase.LoadAssetAtPath<ConsumableSO>(
                $"Assets/10.Datas/Item/Consume/{name}.asset");
            var cooldowns = new ConsumableCooldowns();
            var common = Load("common_hp_potion");
            var food = Load("GrilledMeat");
            var fish = Load("HerbGrilledFish");
            Assert.NotNull(common.cooldownGroup);
            Assert.NotNull(food.cooldownGroup);
            cooldowns.Start(common, 10f);
            Assert.False(cooldowns.TryGet(food, 11f, out _, out _));
            cooldowns.Start(food, 11f);
            foreach (string grade in new[] { "common", "uncommon", "rare", "unique", "legendary" })
            {
                var potion = Load(grade + "_hp_potion");
                Assert.True(cooldowns.TryGet(potion, 12f, out float left, out float duration), grade);
                Assert.AreEqual(3f, left);
                Assert.AreEqual(5f, duration);
            }

            Assert.False(cooldowns.TryGet(common, 15f, out _, out _));
            Assert.True(cooldowns.TryGet(fish, 15f, out float foodLeft, out float foodDuration));
            Assert.AreEqual(6f, foodLeft);
            Assert.AreEqual(10f, foodDuration);
            Assert.False(cooldowns.TryGet(food, 21f, out _, out _));
            cooldowns.Start(fish, 22f);
            Assert.True(cooldowns.TryGet(food, 23f, out _, out _));
            cooldowns.Clear();
            Assert.False(cooldowns.TryGet(fish, 23f, out _, out _));
        }

        [Test]
        public void 경험의_물약은_동료_성장용으로_등록된다()
        {
            ConsumableSO potion = AssetDatabase.LoadAssetAtPath<ConsumableSO>(PotionPath);
            ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
            StartingInventorySO startingInventory =
                AssetDatabase.LoadAssetAtPath<StartingInventorySO>(StartingInventoryPath);

            Assert.IsNotNull(potion);
            Assert.IsNotNull(database);
            Assert.IsNotNull(startingInventory);
            Assert.AreEqual(50000, potion.itemId);
            Assert.AreEqual(ItemType.CONSUMABLE, potion.itemType);
            Assert.AreEqual(ConsumableEffectType.CompanionExperience, potion.effectType);
            Assert.Greater(potion.experienceAmount, 0);
            Assert.IsTrue(potion.RequiresCharacterTarget);
            Assert.IsFalse(potion.IsQuickSlotCompatible);
            Assert.IsNull(potion.cooldownGroup);
            Assert.AreEqual(0f, potion.cooldownDuration);
            Assert.AreEqual(1, database.AllItems.Count(item => item == potion));
            Assert.IsTrue(startingInventory.items.Any(
                entry => entry.item == potion && entry.count > 0));
        }
    }
}
