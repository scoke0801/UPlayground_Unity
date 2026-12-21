using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.World;
using UPlayGround.Gameplay.Encounter;
using UPlayGround.UI;

namespace UPlayGround.Editor.Quest
{
    /// <summary>
    /// 퀘스트 마커 위치 ID → 월드 위치 색인. 런타임이 마커를 설치하는 경로를 Editor에서 그대로 따라간다.
    ///
    /// 런타임은 씬 마커 외에도 NPC 데이터, 영입 조우, 배치 레코드에서 마커를 설치한다(NpcQuestMarkerInstaller 등).
    /// 씬 마커만 보면 대부분의 NPC·조우 목표가 "위치 없음"으로 잘못 나오므로 네 경로를 모두 모은다.
    /// Play 중에는 실제로 등록된 레지스트리를 우선한다. 같은 ID가 여럿이면 먼저 찾은 위치를 쓴다.
    /// </summary>
    public static class QuestMarkerLocationIndex
    {
        public static Dictionary<string, Vector3> Build(IEnumerable<WorldPlacementRecord> placements)
        {
            var index = new Dictionary<string, Vector3>(System.StringComparer.Ordinal);

            if (EditorApplication.isPlaying)
                AddRuntimeRegistry(index);

            AddSceneMarkers(index);
            AddNpcDataMarkers(index);
            AddRecruitmentMarkers(index);
            AddPlacementMarkers(index, placements);
            return index;
        }

        /// <summary>
        /// 위치 없이 마커 ID만 모은다. 배선 검증처럼 프로젝트의 모든 배치 데이터를 볼 때 쓴다.
        /// 배치 데이터가 참조하는 프리팹을 전부 로드하면 주민 모델까지 끌려와 Editor가 수십 초 멈추므로,
        /// 의존성 정보로 마커 컴포넌트를 쓰는 프리팹만 골라 로드한다.
        /// </summary>
        public static HashSet<string> CollectLocationIds(IEnumerable<string> placementAssetPaths)
        {
            var ids = new HashSet<string>(Build(null).Keys, System.StringComparer.Ordinal);
            string registrarScriptPath = FindRegistrarScriptPath();
            var inspectedPrefabs = new HashSet<string>(System.StringComparer.Ordinal);

            foreach (string path in placementAssetPaths)
            {
                var data = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(path);
                if (data == null)
                    continue;

                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (record != null && !string.IsNullOrWhiteSpace(record.questMarkerLocationId))
                        ids.Add(record.questMarkerLocationId);
                }

                foreach (string dependency in AssetDatabase.GetDependencies(path, false))
                {
                    if (dependency.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)
                        && inspectedPrefabs.Add(dependency)
                        && UsesScript(dependency, registrarScriptPath))
                        AddPrefabMarkerIds(ids, dependency);
                }
            }

            return ids;
        }

        private static bool UsesScript(string prefabPath, string scriptPath)
            => scriptPath != null
               && System.Array.IndexOf(AssetDatabase.GetDependencies(prefabPath, true), scriptPath) >= 0;

        private static void AddPrefabMarkerIds(HashSet<string> ids, string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return;

            foreach (MinimapMarkerRegistrar marker in prefab.GetComponentsInChildren<MinimapMarkerRegistrar>(true))
            {
                if (!string.IsNullOrWhiteSpace(marker.LocationId))
                    ids.Add(marker.LocationId);
            }
        }

        private static string FindRegistrarScriptPath()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{nameof(MinimapMarkerRegistrar)} t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script != null && script.GetClass() == typeof(MinimapMarkerRegistrar))
                    return path;
            }

            return null;
        }

        private static void AddRuntimeRegistry(Dictionary<string, Vector3> index)
        {
            foreach (MinimapMarkerRegistrar registrar in MinimapMarkerRegistry.GetAll())
            {
                if (registrar != null)
                    TryAdd(index, registrar.LocationId, registrar.WorldPosition);
            }
        }

        private static void AddSceneMarkers(Dictionary<string, Vector3> index)
        {
            MinimapMarkerRegistrar[] markers = UnityEngine.Object.FindObjectsByType<MinimapMarkerRegistrar>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MinimapMarkerRegistrar marker in markers)
                TryAdd(index, marker.LocationId, marker.WorldPosition);
        }

        private static void AddNpcDataMarkers(Dictionary<string, Vector3> index)
        {
            NpcActor[] npcs = UnityEngine.Object.FindObjectsByType<NpcActor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (NpcActor npc in npcs)
            {
                if (npc != null && npc.GetData() is NpcActorSO data)
                    TryAdd(index, data.questMarkerLocationId, npc.transform.position);
            }
        }

        private static void AddRecruitmentMarkers(Dictionary<string, Vector3> index)
        {
            RecruitmentEncounterAnchor[] anchors = UnityEngine.Object.FindObjectsByType<RecruitmentEncounterAnchor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (RecruitmentEncounterAnchor anchor in anchors)
            {
                if (anchor != null && anchor.Definition != null)
                    TryAdd(index, anchor.Definition.QuestMarkerLocationId, anchor.transform.position);
            }
        }

        private static void AddPlacementMarkers(Dictionary<string, Vector3> index, IEnumerable<WorldPlacementRecord> placements)
        {
            if (placements == null)
                return;

            foreach (WorldPlacementRecord record in placements)
            {
                if (record == null)
                    continue;

                TryAdd(index, record.questMarkerLocationId, record.position);
                AddPrefabMarkers(index, record);
            }
        }

        /// <summary>
        /// 배치 로더가 런타임에 생성하는 프리팹 안의 마커. 씬에는 없으므로 프리팹의 지역 위치를 배치 변환으로 옮겨 계산한다.
        /// </summary>
        private static void AddPrefabMarkers(Dictionary<string, Vector3> index, WorldPlacementRecord record)
        {
            if (record.prefab == null)
                return;

            Transform root = record.prefab.transform;
            MinimapMarkerRegistrar[] markers = record.prefab.GetComponentsInChildren<MinimapMarkerRegistrar>(true);
            foreach (MinimapMarkerRegistrar marker in markers)
            {
                Vector3 local = root.InverseTransformPoint(marker.transform.position);
                Vector3 world = record.position + record.rotation * Vector3.Scale(record.scale, local);
                TryAdd(index, marker.LocationId, world);
            }
        }

        private static void TryAdd(Dictionary<string, Vector3> index, string locationId, Vector3 position)
        {
            if (!string.IsNullOrWhiteSpace(locationId) && !index.ContainsKey(locationId))
                index.Add(locationId, position);
        }
    }
}
