using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.World;

namespace UPlayGround.Content.Tests
{
    /// <summary>
    /// 진행 지도가 실제 데이터 변화를 따라가는지 확인한다. 계획 항목은 퀘스트가 생기면 구현으로 바뀌고,
    /// 보스는 처치를 세는 목표가 있을 때만 연결로 보며, 위치를 못 찾은 목표를 조용히 버리지 않는다.
    /// </summary>
    public sealed class StoryQuestMapBuilderTests
    {
        private const string MapId = "TestMap";
        private readonly List<UnityEngine.Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object asset in _created)
                UnityEngine.Object.DestroyImmediate(asset);
            _created.Clear();
        }

        [Test]
        public void 계획_항목은_같은_ID의_퀘스트가_생기면_구현으로_바뀌고_목표_지점에_놓인다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            profile.entries.Add(Plan("quest_a", segment: 2, anchor: new Vector2(100f, 100f)));

            StoryQuestMapModel before = StoryQuestMapBuilder.Build(Input(profile));
            StoryMapQuestPoint planned = before.Quests.Single();
            Assert.That(planned.IsImplemented, Is.False);
            Assert.That(planned.TryGetRepresentativeXZ(out Vector2 anchor) && anchor == new Vector2(100f, 100f), Is.True);

            QuestSO quest = CreateQuest("quest_a", MapId, "loc_a");
            StoryQuestMapModel after = StoryQuestMapBuilder.Build(Input(profile, new[] { quest },
                markers: new Dictionary<string, Vector3> { ["loc_a"] = new(500f, 0f, 700f) }));

            StoryMapQuestPoint promoted = after.Quests.Single();
            Assert.That(promoted.IsImplemented, Is.True);
            Assert.That(promoted.Segment, Is.EqualTo(2));
            Assert.That(promoted.TryGetRepresentativeXZ(out Vector2 xz) && xz == new Vector2(500f, 700f), Is.True);
            Assert.That(after.Segments.Single(s => s.Number == 2).ImplementedQuests, Is.EqualTo(1));
        }

        [Test]
        public void 맵_ID를_명시하지_않은_퀘스트는_제외하고_계획에_없는_소속_퀘스트는_미분류로_표시한다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            QuestSO global = CreateQuest("quest_global", mapId: null, "loc");
            QuestSO otherMap = CreateQuest("quest_other", "OtherMap", "loc");
            QuestSO unplanned = CreateQuest("quest_unplanned", MapId, "loc");

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, new[] { global, otherMap, unplanned }));

            Assert.That(model.Quests.Select(q => q.QuestId), Is.EqualTo(new[] { "quest_unplanned" }));
            Assert.That(model.Quests[0].Segment, Is.EqualTo(0));
            Assert.That(model.Issues.Any(i => i.QuestId == "quest_unplanned" && i.Severity == StoryMapIssueSeverity.Info), Is.True);
        }

        [Test]
        public void 위치를_못_찾은_목표는_씬이_열려_있으면_퀘스트별로_경고하고_닫혀_있으면_한_번만_알린다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            QuestSO quest = CreateQuest("quest_a", MapId, "missing_loc");

            StoryQuestMapModel loaded = StoryQuestMapBuilder.Build(Input(profile, new[] { quest }));
            Assert.That(loaded.Quests.Single().UnresolvedLocationIds, Is.EqualTo(new[] { "missing_loc" }));
            Assert.That(loaded.Issues.Count(i => i.QuestId == "quest_a" && i.Severity == StoryMapIssueSeverity.Warning), Is.EqualTo(1));

            StoryQuestMapInput closedInput = Input(profile, new[] { quest });
            closedInput.IsWorldSceneLoaded = false;
            StoryQuestMapModel closed = StoryQuestMapBuilder.Build(closedInput);
            Assert.That(closed.Quests.Single().UnresolvedLocationIds, Is.EqualTo(new[] { "missing_loc" }));
            Assert.That(closed.Issues.Count(i => i.Severity == StoryMapIssueSeverity.Warning), Is.EqualTo(0));
            Assert.That(closed.Issues.Count(i => i.QuestId == null && i.Severity == StoryMapIssueSeverity.Info), Is.EqualTo(1));
        }

        [Test]
        public void 보스는_처치_이벤트를_받는_목표가_있을_때만_퀘스트_연결로_본다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            var wired = Boss("Boss_A", defeatEventId: "boss_a_defeated");
            var placedOnly = Boss("Boss_B", defeatEventId: null);
            var orphanEvent = Boss("Boss_C", defeatEventId: "boss_c_defeated");
            QuestSO quest = CreateQuest("quest_a", MapId, "loc");
            quest.objectives.Add(new QuestObjectiveData
            {
                objectiveId = "defeat",
                type = QuestObjectiveType.StoryEvent,
                targetStringId = "boss_a_defeated",
            });

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile, new[] { quest },
                placements: new[] { wired, placedOnly, orphanEvent },
                actors: BossActors("Boss_A", "Boss_B", "Boss_C")));

            Assert.That(model.Bosses.Single(b => b.ActorId == "Boss_A").WiredQuestId, Is.EqualTo("quest_a"));
            Assert.That(model.Bosses.Single(b => b.ActorId == "Boss_B").IsQuestWired, Is.False);
            Assert.That(model.Bosses.Single(b => b.ActorId == "Boss_C").IsQuestWired, Is.False);
            Assert.That(model.Issues.Any(i => i.ActorId == "Boss_C" && i.Severity == StoryMapIssueSeverity.Warning), Is.True);
        }

        [Test]
        public void 일반_몬스터는_보스_목록에_넣지_않는다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            var actors = new Dictionary<string, StoryMapActorInfo> { ["Slime"] = new("슬라임", isBoss: false) };

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile,
                placements: new[] { Boss("Slime", null) }, actors: actors));

            Assert.That(model.Bosses, Is.Empty);
        }

        [Test]
        public void 계획한_상대가_기준점에서_허용_거리보다_멀거나_없으면_경고한다()
        {
            StoryQuestMapProfileSO profile = CreateProfile();
            profile.mismatchDistance = 300f;
            // (0, 0)은 "기준점 없음"으로 취급하므로 기준점을 원점에서 띄운다.
            var anchor = new Vector2(10f, 10f);
            StoryMapPlanEntry near = Plan("quest_near", segment: 1, anchor: anchor);
            near.plannedBossActorId = "Boss_Near";
            StoryMapPlanEntry far = Plan("quest_far", segment: 1, anchor: anchor);
            far.plannedBossActorId = "Boss_Far";
            StoryMapPlanEntry missing = Plan("quest_missing", segment: 1, anchor: anchor);
            missing.plannedBossActorId = "Boss_Missing";
            profile.entries.AddRange(new[] { near, far, missing });

            WorldPlacementRecord nearRecord = Boss("Boss_Near", null);
            nearRecord.position = new Vector3(210f, 0f, 10f);
            WorldPlacementRecord farRecord = Boss("Boss_Far", null);
            farRecord.position = new Vector3(10f, 0f, 910f);

            StoryQuestMapModel model = StoryQuestMapBuilder.Build(Input(profile,
                placements: new[] { nearRecord, farRecord }, actors: BossActors("Boss_Near", "Boss_Far")));

            Assert.That(model.Issues.Any(i => i.QuestId == "quest_near"), Is.False);
            Assert.That(model.Issues.Any(i => i.QuestId == "quest_far" && i.Message.Contains("900m")), Is.True);
            Assert.That(model.Issues.Any(i => i.QuestId == "quest_missing"), Is.True);
            Assert.That(model.Bosses.Single(b => b.ActorId == "Boss_Far").Segment, Is.EqualTo(1));
        }

        private StoryQuestMapProfileSO CreateProfile()
        {
            var profile = ScriptableObject.CreateInstance<StoryQuestMapProfileSO>();
            profile.mapId = MapId;
            for (int i = 1; i <= 2; i++)
                profile.segments.Add(new StoryMapSegment { number = i, title = $"구간 {i}" });
            _created.Add(profile);
            return profile;
        }

        private QuestSO CreateQuest(string questId, string mapId, string markerLocationId)
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questId = questId;
            quest.questName = questId;
            if (mapId != null)
                quest.availableMapIds.Add(mapId);
            quest.objectives.Add(new QuestObjectiveData
            {
                objectiveId = "go",
                type = QuestObjectiveType.ReachLocation,
                targetStringId = markerLocationId,
            });
            _created.Add(quest);
            return quest;
        }

        private static StoryMapPlanEntry Plan(string questId, int segment, Vector2 anchor)
            => new() { questId = questId, title = questId, segment = segment, anchorXZ = anchor, design = StoryMapDesignState.SceneDraft };

        private static WorldPlacementRecord Boss(string actorId, string defeatEventId)
            => new() { actorId = actorId, cellId = "C01", monsterDefeatedQuestEventId = defeatEventId, initiallyActive = true };

        private static Dictionary<string, StoryMapActorInfo> BossActors(params string[] actorIds)
            => actorIds.ToDictionary(id => id, id => new StoryMapActorInfo(id, isBoss: true));

        private static StoryQuestMapInput Input(
            StoryQuestMapProfileSO profile,
            IReadOnlyList<QuestSO> quests = null,
            IReadOnlyList<WorldPlacementRecord> placements = null,
            IReadOnlyDictionary<string, StoryMapActorInfo> actors = null,
            IReadOnlyDictionary<string, Vector3> markers = null)
            => new()
            {
                Profile = profile,
                Quests = quests ?? new QuestSO[0],
                Placements = placements ?? new WorldPlacementRecord[0],
                Actors = actors ?? new Dictionary<string, StoryMapActorInfo>(),
                MarkerPositions = markers ?? new Dictionary<string, Vector3>(),
            };
    }
}
