using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Data.Quest.StoryMap;
using UPlayGround.Data.World;
using UPlayGround.Gameplay.Encounter;
using UPlayGround.Gameplay.Interaction;
using UPlayGround.Gameplay.World;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 열린 씬과 직접 배치 프리팹에서 IInteractable 컴포넌트를 찾아 진행 지도용 대상으로 바꾼다.
    /// 종류를 목록으로 고정하지 않고 인터페이스로 찾으므로 새 상호작용 컴포넌트도 '장치·이벤트'로 바로 나타난다.
    /// </summary>
    public static class StoryMapSceneObjectCollector
    {
        private const string DeviceCategory = "device";

        /// <summary>Play 중에는 런타임 생성물이 섞여 배치 원본과 겹치므로 Editor 상태의 씬만 읽는다.</summary>
        public static List<StoryMapSceneObject> Collect(IEnumerable<WorldPlacementRecord> placements)
        {
            var results = new List<StoryMapSceneObject>();
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded)
                        CollectScene(scene, results);
                }
            }

            if (placements != null)
            {
                foreach (WorldPlacementRecord record in placements)
                {
                    if (record != null && record.sourceKind == WorldPlacementSourceKind.DirectPrefab && record.prefab != null)
                        CollectPrefab(record, results);
                }
            }

            return results;
        }

        private static void CollectScene(Scene scene, List<StoryMapSceneObject> results)
        {
            var visited = new HashSet<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    // NPC 보조 컴포넌트를 먼저 걸러야 같은 오브젝트의 NpcActor가 방문 처리로 빠지지 않는다.
                    if (behaviour is not IInteractable interactable || IsPartOfNpc(behaviour) || !visited.Add(behaviour.gameObject))
                        continue;

                    StoryMapSceneObject entry = Describe(behaviour, interactable);
                    entry.Key = $"scene:{scene.name}/{HierarchyPath(behaviour.transform)}";
                    entry.Position = behaviour.transform.position;
                    entry.Source = $"월드 씬 · {scene.name}";
                    results.Add(entry);
                }
            }
        }

        private static void CollectPrefab(WorldPlacementRecord record, List<StoryMapSceneObject> results)
        {
            Transform root = record.prefab.transform;
            var visited = new HashSet<GameObject>();
            foreach (MonoBehaviour behaviour in record.prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour is not IInteractable interactable || !visited.Add(behaviour.gameObject))
                    continue;

                Vector3 local = root.InverseTransformPoint(behaviour.transform.position);
                StoryMapSceneObject entry = Describe(behaviour, interactable);
                entry.Key = $"prefab:{record.placementGuid}/{HierarchyPath(behaviour.transform)}";
                entry.Position = record.position + record.rotation * Vector3.Scale(record.scale, local);
                entry.Source = $"배치 프리팹 · {record.prefabId}";
                results.Add(entry);
            }
        }

        /// <summary>NPC에 붙은 생활 상호작용 같은 보조 컴포넌트는 NPC 한 명으로만 센다.</summary>
        private static bool IsPartOfNpc(MonoBehaviour behaviour)
            => behaviour is not NpcActor && behaviour.GetComponentInParent<NpcActor>(true) != null;

        private static StoryMapSceneObject Describe(MonoBehaviour behaviour, IInteractable interactable)
        {
            (string category, string label) = Classify(behaviour);
            return new StoryMapSceneObject
            {
                Kind = category == StoryMapPlacementBuilder.NpcCategory ? StoryMapPlacementKind.Npc : StoryMapPlacementKind.Interaction,
                Category = category,
                CategoryLabel = label,
                Name = ResolveName(behaviour, interactable),
            };
        }

        private static (string Category, string Label) Classify(MonoBehaviour behaviour) => behaviour switch
        {
            NpcActor => (StoryMapPlacementBuilder.NpcCategory, "NPC"),
            GatheringActor => (StoryMapPlacementBuilder.GatheringCategory, "채집"),
            DropItemActor => (StoryMapPlacementBuilder.ItemCategory, "지면 아이템"),
            DungeonTreasureChest => ("chest", "보물 상자"),
            RestPointActor => ("rest", "휴식처"),
            PortalActor => ("travel", "이동 지점"),
            WaterkeeperPuzzleSite => ("puzzle", "퍼즐"),
            FlowGraphInteractable or UPlayGround.Manager.MapTableInteractable =>("inspect", "조사·이벤트"),
            // 손을 뻗어 단발로 조작하는 레버·봉인·밸브·전이문. 던전 안에 수십 개씩 있어 다른 품목과 나눠 끈다.
            IGestureInteractable => ("control", "조작 장치"),
            _ => (DeviceCategory, "기타 장치"),
        };

        /// <summary>표시 이름은 상호작용 데이터, 아이템 이름, 오브젝트 이름 순으로 고른다.</summary>
        private static string ResolveName(MonoBehaviour behaviour, IInteractable interactable)
        {
            if (behaviour is DropItemActor drop && drop.ItemData != null && !string.IsNullOrWhiteSpace(drop.ItemData.itemName))
                return drop.ItemData.itemName;

            try
            {
                var data = interactable.GetData();
                if (data != null && !string.IsNullOrWhiteSpace(data.actorName))
                    return data.actorName;
            }
            catch (Exception)
            {
                // 런타임 초기화에 기대는 구현이 Editor 상태에서 실패해도 오브젝트 이름으로 대신한다.
            }

            return behaviour.gameObject.name;
        }

        private static string HierarchyPath(Transform transform)
        {
            string path = transform.name;
            for (Transform parent = transform.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            return path;
        }
    }
}
