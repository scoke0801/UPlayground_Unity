using System;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Balance;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.UI;
using UPlayGround.Data.World;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 진행 지도 입력이 되는 에셋·씬이 바뀌었음을 알린다. 열린 지도 창이 이 신호로 다시 계산한다.
    /// 판정만 하고 무거운 계산은 하지 않으므로 창이 닫혀 있어도 비용이 거의 없다.
    /// </summary>
    public sealed class StoryQuestMapChangeWatcher : AssetPostprocessor
    {
        /// <summary>지도 입력이 바뀌었을 수 있다. 여러 번 연달아 올 수 있으므로 받는 쪽이 모아서 처리한다.</summary>
        public static event Action Changed;

        private static readonly Type[] s_watchedTypes =
        {
            typeof(QuestSO),
            typeof(WorldPlacementDataSO),
            typeof(StoryQuestMapProfileSO),
            typeof(RegionProgressionProfileSO),
            typeof(MinimapIconConfigSO),
            typeof(ActorDefinitionSO),
            typeof(MonsterActorProfileSO),
        };

        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool relevant = false;
            relevant |= InspectPaths(importedAssets);
            relevant |= InspectPaths(movedAssets);
            // 삭제된 에셋은 형식을 알 수 없다. 퀘스트·배치가 지워졌을 수 있으므로 .asset이면 다시 계산한다.
            relevant |= ContainsDataAsset(deletedAssets);

            if (relevant)
                Raise();
        }

        /// <summary>창이 직접 일으키는 갱신(씬 저장·열기, Play 전환, 저장 전 편집)에도 같은 신호를 쓴다.</summary>
        public static void Raise() => Changed?.Invoke();

        private static bool InspectPaths(string[] paths)
        {
            bool relevant = false;
            foreach (string path in paths)
            {
                if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                {
                    relevant = true;
                    continue;
                }

                if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    continue;

                Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
                if (type == null || !IsWatched(type))
                    continue;

                // 보스 판정(EffectiveGrade)은 액터 정의 또는 연결된 몬스터 프로필에서 온다. 둘 중 하나가 바뀌면 캐시를 버린다.
                if (typeof(ActorDefinitionSO).IsAssignableFrom(type) || typeof(MonsterActorProfileSO).IsAssignableFrom(type))
                    StoryQuestMapDataLoader.InvalidateActorCache();
                relevant = true;
            }

            return relevant;
        }

        private static bool ContainsDataAsset(string[] paths)
        {
            foreach (string path in paths)
            {
                if (path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool IsWatched(Type type)
        {
            foreach (Type watched in s_watchedTypes)
            {
                if (watched.IsAssignableFrom(type))
                    return true;
            }

            return false;
        }
    }
}
