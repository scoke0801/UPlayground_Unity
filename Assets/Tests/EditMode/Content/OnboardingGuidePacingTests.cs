using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Item;
using UPlayGround.Data.Party;
using UPlayGround.Data.Path;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Save;
using UPlayGround.Data.UI;

namespace UPlayGround.Content.Tests
{
    /// <summary>시작 구간의 안내 겹침 방지와 본선 추적 복귀 규칙을 검사한다.</summary>
    public sealed class OnboardingGuidePacingTests
    {
        private const string ConfigPath = "Assets/10.Datas/Guide/FirstTimeGuideConfig.asset";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase("Raon")]
        [TestCase("Arin")]
        public void 첫_무기_보상과_착용_안내가_시작_캐릭터의_무기에_맞는다(string characterName)
        {
            var config = AssetDatabase.LoadAssetAtPath<FirstTimeGuideConfigSO>(ConfigPath);
            var guide = new List<FirstTimeGuideEntry>(config.Entries)
                .Find(entry => entry.GuideId == "Guide.RiverBasin.EquipSword");
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>(
                "Assets/10.Datas/Quest/quest_main_river_basin_prepare.asset");
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/10.Datas/Path/ItemDatabase.asset");
            var character = AssetDatabase.LoadAssetAtPath<PlayerCharacterDefinitionSO>(
                $"Assets/10.Datas/Party/PlayerCharacters/PlayerCharacterDefinition_{characterName}.asset");

            Assert.That(guide, Is.Not.Null);
            Assert.That(guide.Quest, Is.SameAs(quest));
            Assert.That(quest.reward.items.Exists(item => item.itemId == guide.EquipItemId && item.count == 1), Is.True);
            Assert.That(database.GetItemById(guide.EquipItemId), Is.TypeOf<EquipmentSO>());
            var weapon = (EquipmentSO)database.GetItemById(guide.EquipItemId);
            Assert.That(weapon.equipSlot, Is.EqualTo(EquipPosition.RightHand));
            Assert.That(weapon.HasUsableWeaponVisual, Is.True);
            Assert.That(character.defaultWeaponType.AcceptsMainWeaponItem(weapon.weaponType), Is.True);
        }

        [Test]
        public void 강유역은_장비_안내를_띄우지_않고_다른_월드는_공용_안내를_쓴다()
        {
            var config = AssetDatabase.LoadAssetAtPath<FirstTimeGuideConfigSO>(ConfigPath);
            Assert.IsFalse(config.TryGet(GameMilestoneEvent.EquipmentAcquired, out var suppressed, "RiverBasin4km"));
            Assert.IsNull(suppressed);
            Assert.IsTrue(config.TryGet(GameMilestoneEvent.EquipmentAcquired, out var shared, "LakeOfLifeScenario"));
            Assert.That(shared.GuideId, Is.EqualTo("Guide.Equipment"));
            Assert.IsTrue(config.TryGet(GameMilestoneEvent.EquipmentAcquired, out _));
        }

        [Test]
        public void 교전_시작과_동료_합류_안내는_간격과_교전_대기를_적용하지_않는다()
        {
            var config = AssetDatabase.LoadAssetAtPath<FirstTimeGuideConfigSO>(ConfigPath);
            foreach (var entry in config.Entries)
                if (entry.MilestoneEvent == GameMilestoneEvent.CombatStarted
                    || entry.MilestoneEvent == GameMilestoneEvent.CharacterUnlocked)
                    Assert.IsTrue(entry.IgnoresMinimumInterval, entry.GuideId);
        }

        [Test]
        public void 최소_간격은_일반_안내를_미루고_교전_안내는_통과시킨다()
        {
            Type type = Type.GetType("UPlayGround.Manager.GameGuideManager, Assembly-CSharp", true);
            var owner = new GameObject("GuideIntervalTest");
            owner.SetActive(false);
            try
            {
                var manager = owner.AddComponent(type);
                var config = AssetDatabase.LoadAssetAtPath<FirstTimeGuideConfigSO>(ConfigPath);
                type.GetField("_config", Private).SetValue(manager, config);
                var find = type.GetMethod("FindNextGuideIndex", Private);

                Import(type, manager, "Guide.RiverBasin.SkillPoints", "Guide.Companion");
                CollectionAssert.AreEqual(
                    new[] { "Guide.Companion", "Guide.RiverBasin.SkillPoints" }, Pending(type, manager),
                    "이동을 기다리는 스킬 포인트 안내가 동료 안내를 앞서지 않는다.");

                Import(type, manager, "Guide.RiverBasin.SkillPoints");
                Assert.That((int)find.Invoke(manager, null), Is.Zero, "첫 안내는 간격을 기다리지 않는다.");

                type.GetField("_hasShownPopup", Private).SetValue(manager, true);
                Assert.That(config.MinimumPopupIntervalSeconds, Is.EqualTo(90f));
                Assert.That((int)find.Invoke(manager, null), Is.EqualTo(-1));
                type.GetField("_secondsSinceLastPopup", Private).SetValue(manager, config.MinimumPopupIntervalSeconds);
                Assert.That((int)find.Invoke(manager, null), Is.Zero);

                Import(type, manager, "Guide.RiverBasin.SkillPoints", "Guide.Combat");
                int firstAfterLoad = (int)find.Invoke(manager, null);
                Assert.That(Pending(type, manager)[firstAfterLoad], Is.EqualTo("Guide.RiverBasin.SkillPoints"),
                    "불러오면 간격을 새로 센다.");
                type.GetField("_hasShownPopup", Private).SetValue(manager, true);
                int index = (int)find.Invoke(manager, null);
                Assert.That(Pending(type, manager)[index], Is.EqualTo("Guide.Combat"));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        [Test]
        public void 교대를_안내한_직후에도_석교_공격의_막기를_안내한다()
        {
            Type type = Type.GetType("UPlayGround.Manager.GameGuideManager, Assembly-CSharp", true);
            var owner = new GameObject("BridgeHintIntervalTest");
            owner.SetActive(false);
            try
            {
                var manager = owner.AddComponent(type);
                var config = AssetDatabase.LoadAssetAtPath<FirstTimeGuideConfigSO>(ConfigPath);
                type.GetField("_config", Private).SetValue(manager, config);
                var entryList = new List<FirstTimeGuideEntry>(config.Entries);
                var swap = entryList.Find(entry => entry.GuideId == "Guide.RiverBasin.BridgeSwap");
                var guard = entryList.Find(entry => entry.GuideId == "Guide.RiverBasin.BridgeGuard");
                var sword = entryList.Find(entry => entry.GuideId == "Guide.RiverBasin.EquipSword");
                Assert.That(swap, Is.Not.Null);
                Assert.That(guard, Is.Not.Null);
                Assert.That(sword, Is.Not.Null);
                type.GetField("_lastShownHint", Private).SetValue(manager, swap);
                var canShow = type.GetMethod("CanShowHintAtInterval", Private);
                Assert.That((bool)canShow.Invoke(manager, new object[] { guard }), Is.True);
                Assert.That((bool)canShow.Invoke(manager, new object[] { sword }), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        // 합류 직후 동료는 포인트가 없다. 그를 조종하는 동안 안내를 잃지 않아야 한다.
        [Test]
        public void 포인트없는_동료를_조종하는_동안_스킬안내를_버리지_않는다()
        {
            var party = new[] { (1, false), (0, false) };
            Assert.That(UPlayGround.Data.UI.SkillPointGuideRules.Decide(party, 0),
                Is.EqualTo(UPlayGround.Data.UI.SkillPointGuideDecision.Wait));
            Assert.That(UPlayGround.Data.UI.SkillPointGuideRules.Decide(party, 1),
                Is.EqualTo(UPlayGround.Data.UI.SkillPointGuideDecision.Show));
            Assert.That(UPlayGround.Data.UI.SkillPointGuideRules.Decide(new[] { (0, false), (0, false) }, 0),
                Is.EqualTo(UPlayGround.Data.UI.SkillPointGuideDecision.Consume));
            Assert.That(UPlayGround.Data.UI.SkillPointGuideRules.Decide(new[] { (1, false), (0, true) }, 1),
                Is.EqualTo(UPlayGround.Data.UI.SkillPointGuideDecision.Consume), "이미 써 본 파티에는 열지 않는다.");
        }

        [Test]
        public void 추적_대상이_사라지면_본선을_먼저_고른다()
        {
            var side = Quest(QuestType.Sub);
            var main = Quest(QuestType.Main);
            try
            {
                Assert.AreSame(main, QuestTrackingRules.SelectFallback(new[] { side, main }));
                Assert.AreSame(side, QuestTrackingRules.SelectFallback(new[] { null, side }));
                Assert.IsNull(QuestTrackingRules.SelectFallback(Array.Empty<QuestSO>()));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(side);
                UnityEngine.Object.DestroyImmediate(main);
            }
        }

        [Test]
        public void 새_본선은_자동_추적된_선택_의뢰만_밀어낸다()
        {
            var side = Quest(QuestType.Sub);
            var main = Quest(QuestType.Main);
            try
            {
                Assert.IsTrue(QuestTrackingRules.ShouldMainTakeTracking(main, side, true));
                Assert.IsFalse(QuestTrackingRules.ShouldMainTakeTracking(main, side, false), "직접 고른 추적은 유지한다.");
                Assert.IsFalse(QuestTrackingRules.ShouldMainTakeTracking(side, main, true));
                Assert.IsFalse(QuestTrackingRules.ShouldMainTakeTracking(main, main, true));
                Assert.IsFalse(QuestTrackingRules.ShouldMainTakeTracking(main, null, true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(side);
                UnityEngine.Object.DestroyImmediate(main);
            }
        }

        private static QuestSO Quest(QuestType type)
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questType = type;
            return quest;
        }

        private static void Import(Type type, Component manager, params string[] pending)
        {
            var data = new GameSaveData
            {
                firstTimeGuide = new FirstTimeGuideSaveData { pendingGuideIds = new List<string>(pending) }
            };
            type.GetMethod("ImportSaveData").Invoke(manager, new object[] { data });
        }

        private static List<string> Pending(Type type, Component manager)
        {
            var data = new GameSaveData();
            type.GetMethod("ExportSaveData").Invoke(manager, new object[] { data });
            return data.firstTimeGuide.pendingGuideIds;
        }
    }
}
