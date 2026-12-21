using System;
using System.Collections.Generic;
using UnityEditor;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.World;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 진행 지도 입력을 에셋과 열린 씬에서 모은다. 에셋을 수정하지 않는다.
    /// 액터 정의는 읽는 비용이 커서(참조 프리팹까지 로드) 한 번 읽은 결과를 정의가 바뀔 때까지 재사용한다.
    /// </summary>
    public static class StoryQuestMapDataLoader
    {
        private static readonly Dictionary<string, StoryMapActorInfo> s_actorCache = new(StringComparer.Ordinal);
        private static readonly HashSet<string> s_missingActorIds = new(StringComparer.Ordinal);

        public static StoryQuestMapInput Load(StoryQuestMapProfileSO profile)
        {
            List<WorldPlacementRecord> placements = CollectPlacements(profile);
            bool isSceneLoaded = IsWorldSceneLoaded(profile);
            return new StoryQuestMapInput
            {
                Profile = profile,
                Quests = LoadAll<QuestSO>(),
                Placements = placements,
                Actors = ResolveActors(placements),
                MarkerPositions = QuestMarkerLocationIndex.Build(placements),
                SceneObjects = StoryMapSceneObjectCollector.Collect(placements),
                AreSceneObjectsCollected = isSceneLoaded && !EditorApplication.isPlayingOrWillChangePlaymode,
                IsWorldSceneLoaded = isSceneLoaded,
            };
        }

        /// <summary>프로필의 월드 씬이 Editor에 열려 있는지. 경로가 비어 있으면 확인할 수 없으므로 열려 있다고 본다.</summary>
        public static bool IsWorldSceneLoaded(StoryQuestMapProfileSO profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.worldScenePath))
                return true;

            UnityEngine.SceneManagement.Scene scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneByPath(profile.worldScenePath);
            return scene.IsValid() && scene.isLoaded;
        }

        /// <summary>액터 정의가 바뀌면 다음 갱신에서 다시 읽도록 캐시를 버린다.</summary>
        public static void InvalidateActorCache()
        {
            s_actorCache.Clear();
            s_missingActorIds.Clear();
        }

        public static List<StoryQuestMapProfileSO> FindProfiles() => LoadAll<StoryQuestMapProfileSO>();

        private static List<WorldPlacementRecord> CollectPlacements(StoryQuestMapProfileSO profile)
        {
            var records = new List<WorldPlacementRecord>();
            if (profile?.placementSource == null)
                return records;

            foreach (WorldPlacementDataSO data in profile.placementSource.placementData)
            {
                if (data == null)
                    continue;
                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (record != null && record.initiallyActive)
                        records.Add(record);
                }
            }

            return records;
        }

        private static Dictionary<string, StoryMapActorInfo> ResolveActors(List<WorldPlacementRecord> placements)
        {
            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldPlacementRecord record in placements)
            {
                if (!string.IsNullOrWhiteSpace(record.actorId)
                    && !s_actorCache.ContainsKey(record.actorId)
                    && !s_missingActorIds.Contains(record.actorId))
                    wanted.Add(record.actorId);
            }

            if (wanted.Count > 0)
                LoadDefinitions(wanted);

            return new Dictionary<string, StoryMapActorInfo>(s_actorCache, StringComparer.Ordinal);
        }

        /// <summary>파일명이 actorId로 시작하는 후보를 먼저 읽고, 못 찾은 ID만 나머지에서 찾는다.</summary>
        private static void LoadDefinitions(HashSet<string> wanted)
        {
            string[] paths = Array.ConvertAll(AssetDatabase.FindAssets("t:ActorDefinitionSO"), AssetDatabase.GUIDToAssetPath);
            var visited = new HashSet<string>(StringComparer.Ordinal);

            foreach (string path in paths)
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                foreach (string actorId in wanted)
                {
                    if (!fileName.StartsWith(actorId, StringComparison.Ordinal))
                        continue;
                    TryRegister(path, wanted);
                    visited.Add(path);
                    break;
                }
            }

            foreach (string path in paths)
            {
                if (AllResolved(wanted))
                    break;
                if (visited.Add(path))
                    TryRegister(path, wanted);
            }

            foreach (string actorId in wanted)
            {
                if (!s_actorCache.ContainsKey(actorId))
                    s_missingActorIds.Add(actorId);
            }
        }

        private static bool AllResolved(HashSet<string> wanted)
        {
            foreach (string actorId in wanted)
            {
                if (!s_actorCache.ContainsKey(actorId))
                    return false;
            }

            return true;
        }

        private static void TryRegister(string path, HashSet<string> wanted)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>(path);
            if (definition == null || !wanted.Contains(definition.actorId) || s_actorCache.ContainsKey(definition.actorId))
                return;

            s_actorCache.Add(definition.actorId, new StoryMapActorInfo(
                definition.displayName,
                definition.EffectiveGrade,
                definition.EffectiveLevel,
                (definition.actorType & ActorType.Monster) != 0));
        }

        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            var results = new List<T>(guids.Length);
            foreach (string guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                    results.Add(asset);
            }

            return results;
        }
    }
}
