using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.World;

namespace UPlayGround.Data.Quest.StoryMap
{
    /// <summary>퀘스트 목표 하나가 지도 위에서 가리키는 지점.</summary>
    public sealed class StoryMapObjectiveLocation
    {
        public string ObjectiveId;
        public string LocationId;
        public string Description;
        public Vector3 Position;
    }

    /// <summary>
    /// 지도의 퀘스트 항목. 같은 ID의 QuestSO가 있으면 구현 항목, 없으면 계획 기준점에 놓인 예정 항목이다.
    /// </summary>
    public sealed class StoryMapQuestPoint
    {
        public string QuestId;
        public string Title;
        public QuestSO Quest;
        public StoryMapPlanEntry Plan;
        public int Segment;
        public readonly List<StoryMapObjectiveLocation> Locations = new();
        public readonly List<string> UnresolvedLocationIds = new();

        public bool IsImplemented => Quest != null;
        public bool IsPlanned => Plan != null;

        /// <summary>지도에 대표로 찍을 위치. 구현 항목은 첫 목표 지점, 없으면 계획 기준점이다.</summary>
        public bool TryGetRepresentativeXZ(out Vector2 xz)
        {
            if (Locations.Count > 0)
            {
                xz = new Vector2(Locations[0].Position.x, Locations[0].Position.z);
                return true;
            }

            if (Plan != null && Plan.anchorXZ != Vector2.zero)
            {
                xz = Plan.anchorXZ;
                return true;
            }

            xz = default;
            return false;
        }
    }

    /// <summary>배치 데이터에 있는 보스급 몬스터와 퀘스트 연결 상태.</summary>
    public sealed class StoryMapBossPoint
    {
        public string ActorId;
        public string DisplayName;
        public string CellId;
        public int Level;
        public Vector3 Position;
        public int Segment;

        /// <summary>처치가 퀘스트 진행으로 이어지는 경로가 데이터에 있으면 그 퀘스트 ID. 없으면 null.</summary>
        public string WiredQuestId;
        public readonly List<StoryMapPlanEntry> PlannedBy = new();

        public bool IsQuestWired => !string.IsNullOrEmpty(WiredQuestId);
    }

    public enum StoryMapIssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2,
    }

    public sealed class StoryMapIssue
    {
        public StoryMapIssueSeverity Severity;
        public string Message;
        public string QuestId;
        public string ActorId;
    }

    public sealed class StoryMapSegmentSummary
    {
        public int Number;
        public string Title;
        public string Regions;
        public int ImplementedQuests;
        public int PlannedQuestsWithoutData;
        public int BossesPlaced;
        public int BossesWired;
    }

    /// <summary>지도 하나를 그리는 데 필요한 계산 결과. 입력이 같으면 항상 같은 결과를 낸다.</summary>
    public sealed class StoryQuestMapModel
    {
        public readonly List<StoryMapQuestPoint> Quests = new();
        public readonly List<StoryMapBossPoint> Bosses = new();
        public readonly List<StoryMapIssue> Issues = new();
        public readonly List<StoryMapSegmentSummary> Segments = new();

        /// <summary>몬스터·NPC·상호작용 품목 배치. 난이도 구간 보기에서 쓴다.</summary>
        public readonly List<StoryMapPlacementPoint> Placements = new();
        public readonly List<StoryMapTierSummary> Tiers = new();
    }

    public readonly struct StoryMapActorInfo
    {
        public readonly string DisplayName;
        public readonly MonsterActorGrade Grade;
        public readonly int Level;
        public readonly bool IsMonster;

        public bool IsBoss => IsMonster && Grade == MonsterActorGrade.Boss;

        public StoryMapActorInfo(string displayName, bool isBoss)
            : this(displayName, isBoss ? MonsterActorGrade.Boss : MonsterActorGrade.Normal, 1, true)
        {
        }

        public StoryMapActorInfo(string displayName, MonsterActorGrade grade, int level, bool isMonster)
        {
            DisplayName = displayName;
            Grade = grade;
            Level = level;
            IsMonster = isMonster;
        }
    }

    /// <summary>빌더 입력. 에셋·씬 탐색은 Editor 로더가 하고, 빌더는 주어진 값만 계산한다.</summary>
    public sealed class StoryQuestMapInput
    {
        public StoryQuestMapProfileSO Profile;
        public IReadOnlyList<QuestSO> Quests = Array.Empty<QuestSO>();
        public IReadOnlyList<WorldPlacementRecord> Placements = Array.Empty<WorldPlacementRecord>();
        public IReadOnlyDictionary<string, StoryMapActorInfo> Actors = new Dictionary<string, StoryMapActorInfo>();
        public IReadOnlyDictionary<string, Vector3> MarkerPositions = new Dictionary<string, Vector3>();

        /// <summary>월드 씬과 직접 배치 프리팹에서 찾은 NPC·상호작용 대상. Editor 로더가 채운다.</summary>
        public IReadOnlyList<StoryMapSceneObject> SceneObjects = Array.Empty<StoryMapSceneObject>();

        /// <summary>월드 씬의 NPC·상호작용 대상을 읽었는지. Play 중이거나 씬이 닫혀 있으면 false라 목록이 비어 보이는 이유를 알린다.</summary>
        public bool AreSceneObjectsCollected = true;

        /// <summary>
        /// 마커가 저장된 월드 씬이 열려 있는지. 닫혀 있으면 위치 없는 마커가 결함이 아니라 미확인이므로
        /// 퀘스트마다 경고하지 않고 한 줄로 알린다.
        /// </summary>
        public bool IsWorldSceneLoaded = true;
    }

    /// <summary>
    /// 계획(프로필)과 실제 데이터(퀘스트·마커·배치)를 합쳐 진행 지도 모델을 만든다.
    /// 계획 항목은 같은 ID의 퀘스트가 생기는 순간 구현 항목으로 승격되므로, 데이터를 만들면 지도가 따로 손대지 않아도 바뀐다.
    /// </summary>
    public static class StoryQuestMapBuilder
    {
        public static StoryQuestMapModel Build(StoryQuestMapInput input)
        {
            var model = new StoryQuestMapModel();
            if (input?.Profile == null)
                return model;

            Dictionary<string, StoryMapQuestPoint> pointsById = BuildQuestPoints(input, model);
            BuildBosses(input, model, pointsById);
            CheckPlannedBosses(input, model);
            BuildSegmentSummaries(input.Profile, model);
            StoryMapPlacementBuilder.Build(input, model);
            return model;
        }

        /// <summary>
        /// 맵 ID를 명시한 퀘스트만 이 월드 소속으로 본다. availableMapIds가 비면 전체 월드 노출이라 소속을 판단할 수 없다.
        /// </summary>
        public static bool BelongsToMap(QuestSO quest, string mapId)
            => quest != null
               && quest.isContentEnabled
               && !string.IsNullOrWhiteSpace(mapId)
               && quest.availableMapIds != null
               && quest.availableMapIds.Contains(mapId);

        private static Dictionary<string, StoryMapQuestPoint> BuildQuestPoints(StoryQuestMapInput input, StoryQuestMapModel model)
        {
            var points = new Dictionary<string, StoryMapQuestPoint>(StringComparer.Ordinal);
            var questsById = new Dictionary<string, QuestSO>(StringComparer.Ordinal);
            foreach (QuestSO quest in input.Quests)
            {
                if (quest == null || string.IsNullOrWhiteSpace(quest.questId) || questsById.ContainsKey(quest.questId))
                    continue;
                questsById.Add(quest.questId, quest);
            }

            foreach (StoryMapPlanEntry entry in input.Profile.entries)
            {
                if (entry == null)
                    continue;

                string key = string.IsNullOrWhiteSpace(entry.questId) ? $"plan:{entry.title}" : entry.questId;
                if (points.ContainsKey(key))
                {
                    AddIssue(model, StoryMapIssueSeverity.Warning, $"계획 항목 ID '{key}'가 중복입니다. 첫 항목만 지도에 씁니다.", key);
                    continue;
                }

                questsById.TryGetValue(entry.questId ?? string.Empty, out QuestSO quest);
                if (quest != null && !BelongsToMap(quest, input.Profile.mapId))
                {
                    AddIssue(model, StoryMapIssueSeverity.Warning,
                        $"'{entry.questId}'는 퀘스트 데이터가 있지만 availableMapIds에 '{input.Profile.mapId}'가 없어 이 지도 소속으로 보지 않습니다.", entry.questId);
                    quest = null;
                }

                var point = new StoryMapQuestPoint
                {
                    QuestId = key,
                    Title = string.IsNullOrWhiteSpace(entry.title) && quest != null ? quest.questName : entry.title,
                    Quest = quest,
                    Plan = entry,
                    Segment = entry.segment,
                };
                points.Add(key, point);
            }

            foreach (QuestSO quest in questsById.Values)
            {
                if (!BelongsToMap(quest, input.Profile.mapId) || points.ContainsKey(quest.questId))
                    continue;

                points.Add(quest.questId, new StoryMapQuestPoint
                {
                    QuestId = quest.questId,
                    Title = quest.questName,
                    Quest = quest,
                });
                AddIssue(model, StoryMapIssueSeverity.Info,
                    $"'{quest.questName}'({quest.questId})는 계획에 없어 '미분류'에 표시합니다. 구간을 정하려면 프로필에 항목을 추가하세요.", quest.questId);
            }

            if (!input.IsWorldSceneLoaded)
            {
                AddIssue(model, StoryMapIssueSeverity.Info,
                    "월드 씬이 열려 있지 않아 씬에 놓인 목표 지점을 확인하지 못했습니다. 위치를 찾지 못한 퀘스트는 지도에 나오지 않습니다.");
            }

            foreach (StoryMapQuestPoint point in points.Values)
            {
                if (point.IsImplemented)
                    ResolveLocations(point, input.MarkerPositions, input.IsWorldSceneLoaded, model);
                else if (point.Plan.anchorXZ == Vector2.zero)
                    AddIssue(model, StoryMapIssueSeverity.Warning, $"예정 항목 '{point.Title}'에 지역 기준점이 없어 지도에 표시할 수 없습니다.", point.QuestId);

                model.Quests.Add(point);
            }

            return points;
        }

        private static void ResolveLocations(
            StoryMapQuestPoint point,
            IReadOnlyDictionary<string, Vector3> markerPositions,
            bool isWorldSceneLoaded,
            StoryQuestMapModel model)
        {
            foreach (QuestObjectiveData objective in point.Quest.objectives)
            {
                string locationId = QuestObjectiveMarker.ResolveLocationId(objective);
                if (string.IsNullOrWhiteSpace(locationId))
                    continue;

                if (markerPositions.TryGetValue(locationId, out Vector3 position))
                {
                    point.Locations.Add(new StoryMapObjectiveLocation
                    {
                        ObjectiveId = objective.objectiveId,
                        LocationId = locationId,
                        Description = objective.description,
                        Position = position,
                    });
                }
                else if (!point.UnresolvedLocationIds.Contains(locationId))
                {
                    point.UnresolvedLocationIds.Add(locationId);
                }
            }

            if (point.UnresolvedLocationIds.Count > 0 && isWorldSceneLoaded)
            {
                AddIssue(model, StoryMapIssueSeverity.Warning,
                    $"'{point.Title}'의 마커 지점 {string.Join(", ", point.UnresolvedLocationIds)}을(를) 월드 씬에서 찾지 못했습니다. 지점이 없으면 지도·미니맵 표식도 뜨지 않습니다.",
                    point.QuestId);
            }
        }

        private static void BuildBosses(
            StoryQuestMapInput input,
            StoryQuestMapModel model,
            Dictionary<string, StoryMapQuestPoint> pointsById)
        {
            foreach (WorldPlacementRecord record in input.Placements)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.actorId))
                    continue;
                if (!input.Actors.TryGetValue(record.actorId, out StoryMapActorInfo actor) || !actor.IsBoss)
                    continue;

                var boss = new StoryMapBossPoint
                {
                    ActorId = record.actorId,
                    DisplayName = string.IsNullOrWhiteSpace(actor.DisplayName) ? record.actorId : actor.DisplayName,
                    CellId = record.cellId,
                    Level = record.monsterBaseLevel,
                    Position = record.position,
                    WiredQuestId = FindWiredQuest(record, input),
                };

                foreach (StoryMapPlanEntry entry in input.Profile.entries)
                {
                    if (entry != null && entry.plannedBossActorId == record.actorId)
                    {
                        boss.PlannedBy.Add(entry);
                        if (boss.Segment == 0)
                            boss.Segment = entry.segment;
                    }
                }

                if (!string.IsNullOrWhiteSpace(record.monsterDefeatedQuestEventId) && !boss.IsQuestWired)
                {
                    AddIssue(model, StoryMapIssueSeverity.Warning,
                        $"{boss.DisplayName}({record.cellId})의 처치 이벤트 '{record.monsterDefeatedQuestEventId}'를 받는 퀘스트 목표가 없습니다.",
                        actorId: record.actorId);
                }

                model.Bosses.Add(boss);
            }
        }

        /// <summary>처치가 퀘스트 목표를 진행시키는 세 경로(처치 이벤트, 처치 대상, 처치 플래그 사실)를 찾는다.</summary>
        private static string FindWiredQuest(WorldPlacementRecord record, StoryQuestMapInput input)
        {
            foreach (QuestSO quest in input.Quests)
            {
                if (!BelongsToMap(quest, input.Profile.mapId))
                    continue;

                foreach (QuestObjectiveData objective in quest.objectives)
                {
                    if (IsDefeatEventObjective(objective, record)
                        || (objective.type == QuestObjectiveType.MonsterKill && objective.targetStringId == record.actorId)
                        || IsDefeatFlagFact(objective, record))
                        return quest.questId;
                }
            }

            return null;
        }

        private static bool IsDefeatEventObjective(QuestObjectiveData objective, WorldPlacementRecord record)
            => !string.IsNullOrWhiteSpace(record.monsterDefeatedQuestEventId)
               && objective.type == QuestObjectiveType.StoryEvent
               && objective.targetStringId == record.monsterDefeatedQuestEventId;

        private static bool IsDefeatFlagFact(QuestObjectiveData objective, WorldPlacementRecord record)
            => !string.IsNullOrWhiteSpace(record.monsterDefeatedFlag)
               && objective.satisfiedByFact == QuestWorldFact.GlobalFlagSet
               && objective.factArgument == record.monsterDefeatedFlag;

        private static void CheckPlannedBosses(StoryQuestMapInput input, StoryQuestMapModel model)
        {
            float limit = input.Profile.mismatchDistance;
            foreach (StoryMapPlanEntry entry in input.Profile.entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.plannedBossActorId))
                    continue;

                float nearest = float.MaxValue;
                foreach (StoryMapBossPoint boss in model.Bosses)
                {
                    if (boss.ActorId != entry.plannedBossActorId)
                        continue;
                    nearest = Mathf.Min(nearest, Vector2.Distance(entry.anchorXZ, new Vector2(boss.Position.x, boss.Position.z)));
                }

                if (nearest == float.MaxValue)
                {
                    AddIssue(model, StoryMapIssueSeverity.Warning,
                        $"'{entry.title}'에서 계획한 상대 {entry.plannedBossActorId}가 배치 데이터에 없습니다.", entry.questId, entry.plannedBossActorId);
                }
                else if (limit > 0f && nearest > limit)
                {
                    AddIssue(model, StoryMapIssueSeverity.Warning,
                        $"'{entry.title}'의 기준점과 실제 {entry.plannedBossActorId} 배치가 {nearest:0}m 떨어져 있습니다(허용 {limit:0}m).",
                        entry.questId, entry.plannedBossActorId);
                }
            }
        }

        private static void BuildSegmentSummaries(StoryQuestMapProfileSO profile, StoryQuestMapModel model)
        {
            foreach (StoryMapSegment segment in profile.segments)
            {
                if (segment == null)
                    continue;

                var summary = new StoryMapSegmentSummary
                {
                    Number = segment.number,
                    Title = segment.title,
                    Regions = segment.regions,
                };

                foreach (StoryMapQuestPoint point in model.Quests)
                {
                    if (point.Segment != segment.number)
                        continue;
                    if (point.IsImplemented)
                        summary.ImplementedQuests++;
                    else
                        summary.PlannedQuestsWithoutData++;
                }

                foreach (StoryMapBossPoint boss in model.Bosses)
                {
                    if (boss.Segment != segment.number)
                        continue;
                    summary.BossesPlaced++;
                    if (boss.IsQuestWired)
                        summary.BossesWired++;
                }

                model.Segments.Add(summary);
            }
        }

        internal static void AddIssue(
            StoryQuestMapModel model,
            StoryMapIssueSeverity severity,
            string message,
            string questId = null,
            string actorId = null)
        {
            model.Issues.Add(new StoryMapIssue
            {
                Severity = severity,
                Message = message,
                QuestId = questId,
                ActorId = actorId,
            });
        }
    }
}
