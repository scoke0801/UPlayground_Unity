using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.World;

namespace UPlayGround.Data.Quest.StoryMap
{
    public enum StoryMapPlacementKind
    {
        Monster = 0,
        Npc = 1,
        Interaction = 2,
    }

    /// <summary>
    /// 월드 씬이나 직접 배치 프리팹에서 찾은 NPC·상호작용 대상 하나. Editor 로더가 컴포넌트 종류를 분류해 넘긴다.
    /// 분류 키는 표식 모양·필터에 쓰고, 표시 이름은 사람이 읽는 값이다.
    /// </summary>
    public sealed class StoryMapSceneObject
    {
        public string Key;
        public StoryMapPlacementKind Kind;
        public string Category;
        public string CategoryLabel;
        public string Name;
        public Vector3 Position;
        public string Source;
    }

    /// <summary>지도에 찍는 배치 하나와 그 배치가 속한 난이도 구간.</summary>
    public sealed class StoryMapPlacementPoint
    {
        public string Key;
        public StoryMapPlacementKind Kind;
        public MonsterActorGrade Grade;
        public string Category;
        public string CategoryLabel;
        public string Name;
        public string ActorId;
        public string CellId;
        public string Source;
        public Vector3 Position;

        public int Level;
        /// <summary>레코드 레벨이 비어 권역 기본값이나 정의 레벨로 채웠다.</summary>
        public bool IsLevelFallback;

        public string RegionId;
        public string RegionName;
        /// <summary>권역 단계. 권역을 못 정하면 -1.</summary>
        public int Tier = -1;
        public int TargetLevelMin;
        public int TargetLevelMax;

        /// <summary>처치 플래그·스토리 이벤트가 걸린 조우라 퀘스트 진행과 맞물린다.</summary>
        public bool IsStoryEncounter;

        public bool HasTier => Tier >= 0;

        /// <summary>
        /// 레벨이 비어 대체값을 쓴 개체는 판정하지 않는다. 성장 시뮬레이터도 이런 개체를 레벨 통계에서 뺀다.
        /// 대체값으로 판정하면 데이터 누락이 밸런스 문제처럼 보인다.
        /// </summary>
        public bool IsOutsideTargetBand
            => Kind == StoryMapPlacementKind.Monster
               && HasTier
               && !IsLevelFallback
               && TargetLevelMax > 0
               && (Level < TargetLevelMin || Level > TargetLevelMax);
    }

    /// <summary>난이도 구간 안 권역 하나의 목표 레벨과 실제 배치 레벨.</summary>
    public sealed class StoryMapRegionSummary
    {
        public string RegionId;
        public string DisplayName;
        public int TargetLevelMin;
        public int TargetLevelMax;
        public Vector2 AnchorXZ;
        public int MonsterCount;
        /// <summary>레벨이 지정된 개체의 범위. LeveledCount가 0이면 의미가 없다.</summary>
        public int PlacedLevelMin;
        public int PlacedLevelMax;
        public int LeveledCount;
        public int LevelUnset;
        public int OutsideBand;
    }

    /// <summary>
    /// 난이도 구간(권역 단계) 하나의 등급별 몬스터 수. NPC·상호작용 품목은 cellId가 없어
    /// 기준점 거리로만 권역을 정할 수 있고 층이 겹치는 던전에서 어긋나므로 구간 수에 넣지 않는다.
    /// </summary>
    public sealed class StoryMapTierSummary
    {
        public int Tier;
        public int TargetLevelMin;
        public int TargetLevelMax;
        public readonly List<StoryMapRegionSummary> Regions = new();
        /// <summary>MonsterActorGrade 값을 인덱스로 쓴다.</summary>
        public readonly int[] MonstersByGrade = new int[StoryMapPlacementBuilder.GradeCount];
        public int OutsideBand;
        public int LevelUnset;

        public int MonsterTotal
        {
            get
            {
                int total = 0;
                foreach (int count in MonstersByGrade)
                    total += count;
                return total;
            }
        }
    }

    /// <summary>
    /// 배치 데이터와 씬 대상을 지도 배치 점으로 바꾸고 난이도 구간별로 센다.
    /// 권역 귀속과 레벨 결정은 성장 시뮬레이터(RegionProgressionSimulator)와 같은 규칙을 쓴다.
    /// </summary>
    public static class StoryMapPlacementBuilder
    {
        public const int GradeCount = 4;
        public const string GatheringCategory = "gathering";
        public const string ItemCategory = "item";
        public const string NpcCategory = "npc";

        public static void Build(StoryQuestMapInput input, StoryQuestMapModel model)
        {
            RegionProgressionProfileSO regions = input.Profile.placementSource;
            var missingActors = new HashSet<string>(StringComparer.Ordinal);

            foreach (WorldPlacementRecord record in input.Placements)
            {
                StoryMapPlacementPoint point = FromRecord(record, input, missingActors);
                if (point == null)
                    continue;
                if (point.Kind == StoryMapPlacementKind.Monster)
                    AssignRegion(point, regions, record.cellId, record.monsterBaseLevel);
                model.Placements.Add(point);
            }

            foreach (StoryMapSceneObject sceneObject in input.SceneObjects)
            {
                if (sceneObject == null)
                    continue;
                var point = new StoryMapPlacementPoint
                {
                    Key = sceneObject.Key,
                    Kind = sceneObject.Kind,
                    Category = sceneObject.Category,
                    CategoryLabel = sceneObject.CategoryLabel,
                    Name = sceneObject.Name,
                    Source = sceneObject.Source,
                    Position = sceneObject.Position,
                };
                model.Placements.Add(point);
            }

            if (!input.AreSceneObjectsCollected)
            {
                StoryQuestMapBuilder.AddIssue(model, StoryMapIssueSeverity.Info,
                    "Play 중이거나 월드 씬이 닫혀 있어 씬에 놓인 NPC·상호작용 품목을 읽지 않았습니다. 배치 데이터와 배치 프리팹에 있는 것만 표시합니다.");
            }

            if (missingActors.Count > 0)
            {
                StoryQuestMapBuilder.AddIssue(model, StoryMapIssueSeverity.Warning,
                    $"배치 데이터의 액터 정의를 찾지 못해 일반 몬스터로 표시합니다: {string.Join(", ", missingActors)}");
            }

            BuildTiers(regions, model);
        }

        private static StoryMapPlacementPoint FromRecord(WorldPlacementRecord record, StoryQuestMapInput input, HashSet<string> missingActors)
        {
            if (record == null)
                return null;

            var point = new StoryMapPlacementPoint
            {
                Key = string.IsNullOrEmpty(record.placementGuid) ? $"record:{record.actorId}@{record.position}" : record.placementGuid,
                ActorId = record.actorId,
                CellId = record.cellId,
                Position = record.position,
                Source = "배치 데이터",
                IsStoryEncounter = !string.IsNullOrWhiteSpace(record.monsterDefeatedFlag)
                                   || !string.IsNullOrWhiteSpace(record.monsterDefeatedQuestEventId),
            };

            if (!string.IsNullOrWhiteSpace(record.actorId))
            {
                if (!input.Actors.TryGetValue(record.actorId, out StoryMapActorInfo actor))
                {
                    missingActors.Add(record.actorId);
                    actor = new StoryMapActorInfo(record.actorId, MonsterActorGrade.Normal, 1, true);
                }

                point.Kind = actor.IsMonster ? StoryMapPlacementKind.Monster : StoryMapPlacementKind.Npc;
                point.Grade = actor.Grade;
                point.Name = string.IsNullOrWhiteSpace(actor.DisplayName) ? record.actorId : actor.DisplayName;
                point.Level = actor.Level;
                if (!actor.IsMonster)
                {
                    point.Category = NpcCategory;
                    point.CategoryLabel = "NPC";
                }
                return point;
            }

            switch (record.sourceKind)
            {
                case WorldPlacementSourceKind.GatheringData:
                    point.Kind = StoryMapPlacementKind.Interaction;
                    point.Category = GatheringCategory;
                    point.CategoryLabel = "채집";
                    point.Name = record.interactableData != null ? record.interactableData.actorName : record.prefabId;
                    return point;
                case WorldPlacementSourceKind.DropItemData:
                    point.Kind = StoryMapPlacementKind.Interaction;
                    point.Category = ItemCategory;
                    point.CategoryLabel = "지면 아이템";
                    point.Name = record.itemData != null ? record.itemData.itemName : record.prefabId;
                    return point;
                default:
                    // 직접 배치 프리팹은 안에 든 상호작용 컴포넌트를 Editor 로더가 씬 대상으로 넘긴다.
                    return null;
            }
        }

        private static void AssignRegion(StoryMapPlacementPoint point, RegionProgressionProfileSO regions, string cellId, int recordLevel)
        {
            RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(regions, cellId, point.Position.x, point.Position.z);
            point.Level = RegionProgressionSimulator.ResolvePlacementLevel(region, recordLevel, point.Level, out point.IsLevelFallback);
            if (region == null)
                return;

            point.RegionId = region.regionId;
            point.RegionName = region.displayName;
            point.Tier = region.tier;
            point.TargetLevelMin = region.targetLevelMin;
            point.TargetLevelMax = region.targetLevelMax;
        }

        private static void BuildTiers(RegionProgressionProfileSO regions, StoryQuestMapModel model)
        {
            if (regions == null || regions.regions == null)
                return;

            var tiers = new SortedDictionary<int, StoryMapTierSummary>();
            var regionSummaries = new Dictionary<string, StoryMapRegionSummary>(StringComparer.Ordinal);
            foreach (RegionProgressionRegion region in regions.regions)
            {
                if (region == null || string.IsNullOrEmpty(region.regionId) || regionSummaries.ContainsKey(region.regionId))
                    continue;

                if (!tiers.TryGetValue(region.tier, out StoryMapTierSummary tier))
                {
                    tier = new StoryMapTierSummary
                    {
                        Tier = region.tier,
                        TargetLevelMin = region.targetLevelMin,
                        TargetLevelMax = region.targetLevelMax,
                    };
                    tiers.Add(region.tier, tier);
                }

                tier.TargetLevelMin = Mathf.Min(tier.TargetLevelMin, region.targetLevelMin);
                tier.TargetLevelMax = Mathf.Max(tier.TargetLevelMax, region.targetLevelMax);
                var summary = new StoryMapRegionSummary
                {
                    RegionId = region.regionId,
                    DisplayName = region.displayName,
                    TargetLevelMin = region.targetLevelMin,
                    TargetLevelMax = region.targetLevelMax,
                    AnchorXZ = region.anchorXZ,
                };
                tier.Regions.Add(summary);
                regionSummaries.Add(region.regionId, summary);
            }

            foreach (StoryMapPlacementPoint point in model.Placements)
            {
                if (point.Kind != StoryMapPlacementKind.Monster || !point.HasTier || !tiers.TryGetValue(point.Tier, out StoryMapTierSummary tier))
                    continue;
                CountMonster(tier, point);
                if (regionSummaries.TryGetValue(point.RegionId, out StoryMapRegionSummary region))
                    CountRegionLevel(region, point);
            }

            model.Tiers.AddRange(tiers.Values);
        }

        private static void CountMonster(StoryMapTierSummary tier, StoryMapPlacementPoint point)
        {
            int grade = (int)point.Grade;
            if (grade >= 0 && grade < GradeCount)
                tier.MonstersByGrade[grade]++;
            if (point.IsOutsideTargetBand)
                tier.OutsideBand++;
            if (point.IsLevelFallback)
                tier.LevelUnset++;
        }

        private static void CountRegionLevel(StoryMapRegionSummary region, StoryMapPlacementPoint point)
        {
            region.MonsterCount++;
            if (point.IsLevelFallback)
            {
                region.LevelUnset++;
                return;
            }

            if (region.LeveledCount == 0)
            {
                region.PlacedLevelMin = point.Level;
                region.PlacedLevelMax = point.Level;
            }
            else
            {
                region.PlacedLevelMin = Mathf.Min(region.PlacedLevelMin, point.Level);
                region.PlacedLevelMax = Mathf.Max(region.PlacedLevelMax, point.Level);
            }

            region.LeveledCount++;
            if (point.IsOutsideTargetBand)
                region.OutsideBand++;
        }
    }
}
