using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    /// <summary>
    /// 진행 지도의 배치 보기가 몬스터를 등급·난이도 구간으로 바르게 나누는지 확인한다.
    /// 권역 귀속과 레벨 결정은 성장 시뮬레이터와 같은 규칙이어야 두 도구의 판정이 어긋나지 않는다.
    /// </summary>
    public sealed class StoryMapPlacementBuilderTests
    {
        private readonly List<UnityEngine.Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object asset in _created)
                UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void 몬스터는_cellId_접두로_권역에_귀속되고_등급과_구간별로_센다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            var actors = new Dictionary<string, StoryMapActorInfo>
            {
                ["Boss_A"] = new("보스", MonsterActorGrade.Boss, 12, true),
                ["Elite_A"] = new("정예", MonsterActorGrade.Elite, 6, true),
                ["Slime"] = new("슬라임", MonsterActorGrade.Normal, 2, true),
            };

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, actors,
                Record("Boss_A", "H01", new Vector3(900f, 0f, 900f), level: 12),
                Record("Elite_A", "E01", new Vector3(100f, 0f, 100f), level: 6),
                Record("Slime", "E02", new Vector3(110f, 0f, 100f), level: 0)));

            StoryMapTierSummary easy = model.Tiers.Single(t => t.Tier == 0);
            StoryMapTierSummary hard = model.Tiers.Single(t => t.Tier == 2);
            Assert.That(easy.MonstersByGrade[(int)MonsterActorGrade.Elite], Is.EqualTo(1));
            Assert.That(easy.MonstersByGrade[(int)MonsterActorGrade.Normal], Is.EqualTo(1));
            Assert.That(hard.MonstersByGrade[(int)MonsterActorGrade.Boss], Is.EqualTo(1));
            Assert.That(model.Placements.Single(p => p.ActorId == "Boss_A").RegionId, Is.EqualTo("H"));
        }

        [Test]
        public void 레벨이_비어_대체값을_쓴_개체는_목표_판정과_레벨_범위에서_빼고_따로_센다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            var actors = new Dictionary<string, StoryMapActorInfo>
            {
                ["Slime"] = new("슬라임", MonsterActorGrade.Normal, 1, true),
                ["Elite_A"] = new("정예", MonsterActorGrade.Elite, 6, true),
            };

            // 슬라임은 레코드 레벨이 없어 정의 레벨 1로 표시되지만, 목표 Lv.5–6 밖으로 판정하면 데이터 누락이 밸런스 문제처럼 보인다.
            profile.placementSource.regions[0].targetLevelMin = 5;
            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, actors,
                Record("Slime", "E01", Vector3.zero, level: 0),
                Record("Elite_A", "E01", Vector3.zero, level: 9)));

            StoryMapPlacementPoint slime = model.Placements.Single(p => p.ActorId == "Slime");
            StoryMapPlacementPoint elite = model.Placements.Single(p => p.ActorId == "Elite_A");
            Assert.That(slime.Level, Is.EqualTo(1));
            Assert.That(slime.IsLevelFallback, Is.True);
            Assert.That(slime.IsOutsideTargetBand, Is.False);
            Assert.That(elite.IsOutsideTargetBand, Is.True);

            StoryMapRegionSummary region = model.Tiers.Single(t => t.Tier == 0).Regions.Single();
            Assert.That((region.PlacedLevelMin, region.PlacedLevelMax, region.OutsideBand, region.LevelUnset), Is.EqualTo((9, 9, 1, 1)));
            Assert.That(model.Tiers.Single(t => t.Tier == 0).LevelUnset, Is.EqualTo(1));
        }

        [Test]
        public void 레코드_레벨이_없으면_권역_기본값을_먼저_쓴다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            profile.placementSource.regions[0].defaultPlacementLevel = 3;
            var actors = new Dictionary<string, StoryMapActorInfo> { ["Slime"] = new("슬라임", MonsterActorGrade.Normal, 1, true) };

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, actors, Record("Slime", "E01", Vector3.zero, level: 0)));

            Assert.That(model.Placements.Single().Level, Is.EqualTo(3));
        }

        [Test]
        public void 씬_대상은_난이도_구간에_넣지_않고_씬을_못_읽었으면_알린다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            StoryQuestMapInput input = Input(profile, new Dictionary<string, StoryMapActorInfo>());
            input.SceneObjects = new[]
            {
                new StoryMapSceneObject { Key = "npc", Kind = StoryMapPlacementKind.Npc, Category = "npc", Name = "주민", Position = new Vector3(120f, 0f, 90f) },
                new StoryMapSceneObject { Key = "rest", Kind = StoryMapPlacementKind.Interaction, Category = "rest", Name = "휴식처", Position = new Vector3(880f, 0f, 910f) },
            };

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(input);
            Assert.That(model.Placements.All(p => !p.HasTier), Is.True);
            Assert.That(model.Tiers.Sum(t => t.MonsterTotal), Is.EqualTo(0));
            Assert.That(model.Issues.Any(i => i.Severity == StoryMapIssueSeverity.Info), Is.False);

            input.AreSceneObjectsCollected = false;
            StoryQuestMapModel skipped = StoryQuestMapBuilder.Build(input);
            Assert.That(skipped.Issues.Count(i => i.Severity == StoryMapIssueSeverity.Info), Is.EqualTo(1));
        }

        [Test]
        public void 정의가_없는_액터는_일반_몬스터로_보고_경고하며_직접_배치_프리팹_레코드는_건너뛴다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            WorldPlacementRecord directPrefab = Record(null, "E01", Vector3.zero, level: 0);
            directPrefab.sourceKind = WorldPlacementSourceKind.DirectPrefab;

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, new Dictionary<string, StoryMapActorInfo>(),
                Record("Unknown", "E01", Vector3.zero, level: 2), directPrefab));

            Assert.That(model.Placements.Single().Grade, Is.EqualTo(MonsterActorGrade.Normal));
            Assert.That(model.Issues.Any(i => i.Severity == StoryMapIssueSeverity.Warning && i.Message.Contains("Unknown")), Is.True);
        }

        private StoryQuestMapProfileSO CreateProfile()
        {
            var regions = ScriptableObject.CreateInstance<RegionProgressionProfileSO>();
            regions.regions.Add(new RegionProgressionRegion
            {
                regionId = "E", displayName = "첫길", tier = 0, targetLevelMin = 1, targetLevelMax = 6,
                cellIdPrefixes = new List<string> { "E" }, anchorXZ = new Vector2(100f, 100f),
            });
            regions.regions.Add(new RegionProgressionRegion
            {
                regionId = "H", displayName = "고지", tier = 2, targetLevelMin = 10, targetLevelMax = 16,
                cellIdPrefixes = new List<string> { "H" }, anchorXZ = new Vector2(900f, 900f),
            });
            _created.Add(regions);

            var profile = ScriptableObject.CreateInstance<StoryQuestMapProfileSO>();
            profile.mapId = "TestMap";
            profile.placementSource = regions;
            _created.Add(profile);
            return profile;
        }

        private static WorldPlacementRecord Record(string actorId, string cellId, Vector3 position, int level)
            => new() { actorId = actorId, cellId = cellId, position = position, monsterBaseLevel = level, initiallyActive = true, placementGuid = System.Guid.NewGuid().ToString("N") };

        private static StoryQuestMapInput Input(
            StoryQuestMapProfileSO profile,
            IReadOnlyDictionary<string, StoryMapActorInfo> actors,
            params WorldPlacementRecord[] placements)
            => new()
            {
                Profile = profile,
                Placements = placements,
                Actors = actors,
            };
    }
}
