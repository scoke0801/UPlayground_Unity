using System.Collections;
using System.Collections.Generic;
using UPlayGround.Components;
using UPlayGround.Data.World;
using UPlayGround.Gameplay.Quest;
using UPlayGround.Group;
using UPlayGround.UI;
using UnityEngine;

namespace UPlayGround.Manager.World
{
    /// <summary>
    /// WorldPlacementDataSO에 저장된 RuntimeData 배치 레코드를 런타임에 실제 오브젝트로 생성한다.
    /// actorId 레코드는 ActorSpawnManager로 스폰해 매니저 등록/그룹 소속까지 처리하고,
    /// 프리팹 직접 참조가 없어 씬 데이터-Addressables 번들 중복 포함을 막는다.
    /// actorId가 없는 레코드(직접 프리팹, 채집물 등)만 prefab 직접 생성으로 폴백한다.
    /// </summary>
    public sealed partial class RuntimePlacementLoader : MonoBehaviour
    {
        private const float DatabaseWaitTimeoutSeconds = 10f;

        [SerializeField]
        private WorldPlacementDataSO _placementData;

        [SerializeField]
        private bool _spawnOnStart = true;

        [SerializeField]
        private bool _clearBeforeSpawn = true;

        private readonly List<GameObject> _instances = new();
        private readonly List<GameObject> _runtimeGroupObjects = new();
        private Dictionary<string, MonsterGroupController> _groupLookupByName;
        private Dictionary<string, MonsterGroupController> _groupLookupByGuid;
        private HashSet<string> _ambiguousGroupNames;
        private HashSet<string> _ambiguousGroupGuids;
        private bool _isSpawning;
        private bool _hasSpawnCompleted;
        public event System.Action<string, NpcActor> NpcSpawned;
        public event System.Action SpawnedCleared;

        public WorldPlacementDataSO PlacementData => _placementData;
        public IReadOnlyList<GameObject> Instances => _instances;
        public bool IsSpawnComplete => !_isSpawning && !HasSpawnFailed && (!_spawnOnStart || _hasSpawnCompleted);
        public bool IsSpawning => _isSpawning;
        public string SpawnFailure { get; private set; }
        public bool HasSpawnFailed => !string.IsNullOrEmpty(SpawnFailure);

        private void Start()
        {
            if (_hasSpawnCompleted) return;
            if (_spawnOnStart)
                StartCoroutine(SpawnAllWhenReady());
            else
                _hasSpawnCompleted = true;
        }

        /// <summary>
        /// actorId 레코드가 있으면 ActorDatabase 로드(비동기 매니저 초기화)를 기다린 뒤 스폰한다.
        /// </summary>
        public IEnumerator SpawnAllWhenReady()
        {
            if (_isSpawning)
                yield break;

            _isSpawning = true;
            _hasSpawnCompleted = false;
            SpawnFailure = null;

            try
            {
                if (HasActorIdRecords())
                {
                    float timeoutAt = Time.realtimeSinceStartup + DatabaseWaitTimeoutSeconds;
                    while (!IsSpawnManagerReady() && Time.realtimeSinceStartup < timeoutAt)
                        yield return null;

                    if (!IsSpawnManagerReady())
                    {
                        SpawnFailure = "[RuntimePlacementLoader] ActorDatabase 준비 시간 초과로 지역 배치를 중단했습니다.";
                        Debug.LogError(SpawnFailure, this);
                        yield break;
                    }
                }

                SpawnAllRecords();
            }
            finally
            {
                _isSpawning = false;
            }
        }

        /// <summary>배치를 생성하고 누락·실패를 준비 상태에 남긴다. 진행 중인 요청과 중복 실행하지 않는다.</summary>
        public void SpawnAll()
        {
            if (_isSpawning)
                throw new System.InvalidOperationException("진행 중인 배치 요청이 있습니다.");

            _isSpawning = true;
            SpawnFailure = null;
            try
            {
                SpawnAllRecords();
            }
            finally
            {
                _isSpawning = false;
            }
        }

        private void SpawnAllRecords()
        {
            try
            {
                SpawnRecords();
            }
            catch (System.Exception exception)
            {
                ClearProximitySpawning();
                SpawnFailure = $"[RuntimePlacementLoader] 배치 생성 실패: {exception.Message}";
                throw;
            }
        }

        private void SpawnRecords()
        {
            _hasSpawnCompleted = false;

            if (_clearBeforeSpawn)
                ClearSpawned();

            if (_placementData == null)
            {
                _hasSpawnCompleted = true;
                return;
            }

            _groupLookupByName = null;
            _groupLookupByGuid = null;
            _ambiguousGroupNames = null;
            _ambiguousGroupGuids = null;
            // 인접 생성이 나중에 그룹을 조회하므로 레코드 생성 전에 런타임 그룹을 조회표에 넣어 둔다.
            CreateRuntimeGroups();

            // 이미 존재하는 PlayerActor(선행 확보된 플레이어)는 레코드마다 재탐색하지 않고 루프 밖에서 1회만 캐싱한다.
            var existingPlayer = FindFirstObjectByType<PlayerActor>();

            PrepareProximitySpawning();

            int failedCount = 0;
            foreach (var record in _placementData.Records)
            {
                if (record == null)
                    continue;

                if (_placementData.spawnMonstersByProximity && record.spawnWhenNearby)
                    continue;

                if (existingPlayer != null
                    && !string.IsNullOrEmpty(record.actorId)
                    && PlayerMatchesActorId(existingPlayer, record.actorId))
                    continue;

                GameObject instance = !string.IsNullOrEmpty(record.actorId)
                    ? SpawnViaActorManager(record)
                    : SpawnViaPrefab(record);

                if (instance == null)
                {
                    failedCount++;
                    continue;
                }

                instance.transform.localScale = record.scale;
                instance.SetActive(record.initiallyActive);
                SetupRuntimeState(record, instance);
                _instances.Add(instance);
                var npc = instance.GetComponent<NpcActor>();
                if (npc != null) NpcSpawned?.Invoke(GetRecordGuid(record), npc);
            }

            if (failedCount > 0)
            {
                SpawnFailure = $"[RuntimePlacementLoader] '{gameObject.scene.name}' 배치 {failedCount}개 생성 실패. 지역 준비를 완료하지 않습니다.";
                Debug.LogError(SpawnFailure, this);
            }
            _hasSpawnCompleted = !HasSpawnFailed;
            if (_hasSpawnCompleted)
                StartProximitySpawning();
        }

        private void OnDisable()
        {
            StopProximitySpawning();
            if (!_isSpawning)
                return;

            StopAllCoroutines();
            _isSpawning = false;
            _hasSpawnCompleted = false;
            SpawnFailure = "[RuntimePlacementLoader] 지역 비활성화로 배치 준비가 중단되었습니다.";
        }

        /// <summary>
        /// 씬에 PlayerActor가 없을 때 PartyManager가 호출한다.
        /// 전체 배치 스폰보다 먼저 Player만 확보하기 위한 경로이므로 _instances 소유로 넣지 않는다.
        /// </summary>
        public bool TrySpawnPlayerActor(string actorId, out PlayerActor player)
        {
            player = FindExistingPlayerActor(actorId);
            if (player != null)
                return true;

            if (_placementData == null || string.IsNullOrWhiteSpace(actorId))
                return false;

            foreach (var record in _placementData.Records)
            {
                if (record == null || record.actorId != actorId)
                    continue;

                GameObject instance = SpawnViaActorManager(record);
                if (instance == null)
                    return false;

                instance.transform.localScale = record.scale;

                string guid = GetRecordGuid(record);
                EnsureSceneEntityId(instance, guid);

                player = instance.GetComponent<PlayerActor>();
                if (player != null)
                {
                    // 플레이어는 파티 구성에 필수이므로 배치의 initiallyActive와 무관하게 활성 상태로 확보한다.
                    instance.SetActive(true);
                    return true;
                }

                instance.SetActive(record.initiallyActive);
                Debug.LogWarning($"[RuntimePlacementLoader] '{actorId}' 레코드가 PlayerActor를 생성하지 않았습니다.", this);
                return false;
            }

            return false;
        }

        private GameObject SpawnViaActorManager(WorldPlacementRecord record)
        {
            if (!IsSpawnManagerReady())
            {
                Debug.LogWarning($"[RuntimePlacementLoader] ActorSpawnManager가 준비되지 않아 '{record.actorId}' 스폰을 건너뜁니다.", this);
                return null;
            }

            MonsterGroupController group = ResolveGroup(record);
            Transform parent = group != null ? group.transform : transform;

            var actor = ActorSpawnManager.Instance.SpawnActor(record.actorId, record.position, record.rotation, group, parent);
            if (actor != null)
            {
                string guid = GetRecordGuid(record);
                EnsureSceneEntityId(actor.gameObject, guid);
            }

            if (actor is MonsterActor monster)
            {
                // 재생성 관리자가 최초 레벨을 기록하기 전에 배치별 성장 기준을 적용한다.
                if (record.monsterBaseLevel > 0)
                    monster.ApplyRuntimeLevel(record.monsterBaseLevel);
                if (record.monsterChaseDistance >= 0f)
                    monster.GetComponent<EnemyDetection>()?.SetChaseDistanceFromAnchor(record.monsterChaseDistance);
                if (_placementData.monsterNotice != null)
                    monster.GetComponent<EnemyDetection>()?.SetNoticeProfile(_placementData.monsterNotice);
                if (!string.IsNullOrEmpty(record.monsterDefeatedFlag))
                {
                    if (!monster.TryGetComponent<QuestEncounterKillReporter>(out var reporter))
                        reporter = monster.gameObject.AddComponent<QuestEncounterKillReporter>();
                    reporter.Configure(record.monsterDefeatedFlag, record.monsterDefeatedQuestEventId,
                        record.monsterEncounterCompletedFlag, GetEncounterMemberFlags(record.monsterEncounterCompletedFlag),
                        record.monsterEncounterCompletionExp, record.monsterEncounterTeachesSkillPoints);
                }
                string guid = GetRecordGuid(record);
                MonsterRespawnManager.Instance?.RegisterRuntimePlacement(
                    monster,
                    guid,
                    record.actorId,
                    record.position,
                    record.rotation,
                    group);
            }

            return actor != null ? actor.gameObject : null;
        }

        private List<string> GetEncounterMemberFlags(string completionFlag)
        {
            if (string.IsNullOrEmpty(completionFlag)) return null;

            var memberFlags = new List<string>();
            foreach (var record in _placementData.Records)
                if (record != null && record.monsterEncounterCompletedFlag == completionFlag)
                    memberFlags.Add(record.monsterDefeatedFlag);
            return memberFlags;
        }

        private GameObject SpawnViaPrefab(WorldPlacementRecord record)
        {
            var group = ResolveGroup(record);
            Transform parent = group != null ? group.transform : transform;
            GameObject instance;
            if (record.prefab != null)
            {
                instance = Instantiate(record.prefab, record.position, record.rotation, parent);
            }
            else
            {
                instance = CreateDefaultInstance(record);
                if (instance == null)
                    return null;

                instance.transform.SetParent(parent);
                instance.transform.SetPositionAndRotation(record.position, record.rotation);
            }

            ApplyRecordData(record, instance);
            return instance;
        }

        private static GameObject CreateDefaultInstance(WorldPlacementRecord record)
        {
            return record.sourceKind switch
            {
                WorldPlacementSourceKind.GatheringData => new GameObject(BuildDefaultName("Gathering", record.interactableData)),
                WorldPlacementSourceKind.DropItemData => new GameObject(BuildDefaultName("DropItem", record.itemData)),
                _ => null,
            };
        }

        private static string BuildDefaultName(string prefix, UnityEngine.Object data)
        {
            return data != null ? $"{prefix}_{data.name}" : prefix;
        }

        private void ApplyRecordData(WorldPlacementRecord record, GameObject instance)
        {
            string guid = GetRecordGuid(record);
            EnsureSceneEntityId(instance, guid);

            if (record.sourceKind == WorldPlacementSourceKind.GatheringData)
            {
                var gatheringActor = instance.GetComponent<GatheringActor>();
                if (gatheringActor == null)
                    gatheringActor = instance.AddComponent<GatheringActor>();

                gatheringActor.Init(record.interactableData);
                InteractionRespawnManager.Instance?.RegisterRuntimePlacement(gatheringActor, guid);
                return;
            }

            if (record.sourceKind == WorldPlacementSourceKind.DropItemData)
            {
                var dropItemActor = instance.GetComponent<DropItemActor>();
                if (dropItemActor == null)
                    dropItemActor = instance.AddComponent<DropItemActor>();

                dropItemActor.Init(record.itemData, Mathf.Max(1, record.itemCount), record.interactableData);
                dropItemActor.RequiresSubmergedPickup = record.requiresSubmergedPickup;
                if (!string.IsNullOrWhiteSpace(record.questMarkerLocationId))
                    MinimapMarkerRegistrar.Install(instance, record.questMarkerLocationId, MinimapMarkerType.QuestTarget);
                InteractionRespawnManager.Instance?.RegisterRuntimePlacement(dropItemActor, guid);
            }
        }

        private void SetupRuntimeState(WorldPlacementRecord record, GameObject instance)
        {
            if (!string.IsNullOrEmpty(record.actorId)
                || record.sourceKind is WorldPlacementSourceKind.GatheringData or WorldPlacementSourceKind.DropItemData)
                return;

            string guid = GetRecordGuid(record);
            EnsureSceneEntityId(instance, guid);

            var monster = instance.GetComponent<MonsterActor>();
            if (monster != null && !string.IsNullOrEmpty(monster.ActorId))
            {
                MonsterRespawnManager.Instance?.RegisterRuntimePlacement(
                    monster,
                    guid,
                    monster.ActorId,
                    record.position,
                    record.rotation,
                    ResolveGroup(record));
                return;
            }

            var gatheringActor = instance.GetComponent<GatheringActor>();
            if (gatheringActor != null)
            {
                InteractionRespawnManager.Instance?.RegisterRuntimePlacement(gatheringActor, guid);
                return;
            }

            var dropItemActor = instance.GetComponent<DropItemActor>();
            if (dropItemActor != null)
                InteractionRespawnManager.Instance?.RegisterRuntimePlacement(dropItemActor, guid);
        }

        private static void EnsureSceneEntityId(GameObject instance, string guid)
        {
            if (instance == null || string.IsNullOrEmpty(guid))
                return;

            var entityId = instance.GetComponent<SceneEntityId>();
            if (entityId == null)
                entityId = instance.AddComponent<SceneEntityId>();

            entityId.RuntimeSetGuid(guid);
        }

        private static string GetRecordGuid(WorldPlacementRecord record)
        {
            return !string.IsNullOrEmpty(record.sceneEntityGuid)
                ? record.sceneEntityGuid
                : record.placementGuid;
        }

        public void ClearSpawned()
        {
            SpawnedCleared?.Invoke();
            ClearProximitySpawning();
            for (int i = _instances.Count - 1; i >= 0; i--)
            {
                GameObject instance = _instances[i];
                if (instance != null)
                {
                    instance.SetActive(false);
                    Destroy(instance);
                }
            }

            _instances.Clear();
            DestroyRuntimeGroups();
        }

        /// <summary>
        /// 배치 데이터의 런타임 그룹을 만들어 GUID 조회표에 등록한다. 씬에 같은 GUID의 그룹이 있으면 씬 그룹을 쓴다.
        /// 그룹은 배치와 함께 지우고 다시 만들어 재생성 관리자가 사라진 그룹을 붙잡지 않게 한다.
        /// </summary>
        private void CreateRuntimeGroups()
        {
            if (_placementData == null || _placementData.RuntimeGroups.Count == 0)
                return;

            // 배치를 지우지 않고 다시 생성하면 기존 런타임 그룹이 씬 조회에서 그대로 잡혀 재사용된다.
            EnsureGroupLookup();
            foreach (WorldPlacementGroup definition in _placementData.RuntimeGroups)
            {
                if (definition == null || string.IsNullOrEmpty(definition.groupGuid))
                    continue;
                if (_groupLookupByGuid.ContainsKey(definition.groupGuid) || _ambiguousGroupGuids.Contains(definition.groupGuid))
                    continue;

                MonsterGroupController group = CreateRuntimeGroup(transform, definition);
                _runtimeGroupObjects.Add(group.gameObject);
                _groupLookupByGuid.Add(definition.groupGuid, group);
            }
        }

        internal static MonsterGroupController CreateRuntimeGroup(Transform parent, WorldPlacementGroup definition)
        {
            var groupObject = new GameObject(string.IsNullOrEmpty(definition.displayName)
                ? $"RuntimeGroup_{definition.groupGuid}"
                : $"RuntimeGroup_{definition.displayName}");
            groupObject.transform.SetParent(parent, false);
            groupObject.transform.position = definition.position;
            groupObject.AddComponent<SceneEntityId>().RuntimeSetGuid(definition.groupGuid);
            return groupObject.AddComponent<MonsterGroupController>();
        }

        private void DestroyRuntimeGroups()
        {
            foreach (GameObject groupObject in _runtimeGroupObjects)
            {
                if (groupObject == null)
                    continue;

                // Destroy는 프레임 끝에 처리되므로 같은 프레임의 그룹 조회가 사라질 그룹을 다시 잡지 않게 GUID부터 즉시 뗀다.
                if (groupObject.TryGetComponent(out SceneEntityId entityId))
                    DestroyImmediate(entityId);
                groupObject.SetActive(false);
                if (Application.isPlaying)
                    Destroy(groupObject);
                else
                    DestroyImmediate(groupObject);
            }

            _runtimeGroupObjects.Clear();
            _groupLookupByName = null;
            _groupLookupByGuid = null;
            _ambiguousGroupNames = null;
            _ambiguousGroupGuids = null;
        }

        private bool HasActorIdRecords()
        {
            if (_placementData == null)
                return false;

            foreach (var record in _placementData.Records)
            {
                if (record != null && !string.IsNullOrEmpty(record.actorId))
                    return true;
            }

            return false;
        }

        private static PlayerActor FindExistingPlayerActor(string actorId)
        {
            var player = FindFirstObjectByType<PlayerActor>();
            return PlayerMatchesActorId(player, actorId) ? player : null;
        }

        private static bool PlayerMatchesActorId(PlayerActor player, string actorId)
        {
            if (player == null)
                return false;

            if (string.IsNullOrEmpty(actorId))
                return true;

            return player.ActorId == actorId || (player.Definition != null && player.Definition.actorId == actorId);
        }

        private static bool IsSpawnManagerReady()
        {
            return ActorSpawnManager.Instance != null && ActorSpawnManager.Instance.IsDBLoaded;
        }

        private MonsterGroupController ResolveGroup(WorldPlacementRecord record)
        {
            if (record == null)
                return null;

            EnsureGroupLookup();

            if (!string.IsNullOrEmpty(record.groupGuid))
            {
                if (!_ambiguousGroupGuids.Contains(record.groupGuid)
                    && _groupLookupByGuid.TryGetValue(record.groupGuid, out var foundByGuid)
                    && foundByGuid != null)
                {
                    return foundByGuid;
                }

                Debug.LogWarning(
                    $"[RuntimePlacementLoader] 그룹 GUID '{record.groupGuid}'를 정확히 해석하지 못했습니다. " +
                    "잘못된 동명 그룹에 연결하지 않도록 이름 폴백 없이 스폰합니다.",
                    this);
                return null;
            }

            if (string.IsNullOrEmpty(record.groupName))
                return null;

            if (_ambiguousGroupNames.Contains(record.groupName))
            {
                Debug.LogWarning(
                    $"[RuntimePlacementLoader] 이름이 '{record.groupName}'인 그룹이 여러 개라 대상을 특정할 수 없습니다. " +
                    "그룹에 SceneEntityId를 추가하고 다시 Bake 하세요.",
                    this);
                return null;
            }

            if (_groupLookupByName.TryGetValue(record.groupName, out var foundByName) && foundByName != null)
                return foundByName;

            Debug.LogWarning($"[RuntimePlacementLoader] 그룹 '{record.groupName}'을 씬에서 찾지 못했습니다. 그룹 없이 스폰합니다.", this);
            return null;
        }

        private void EnsureGroupLookup()
        {
            if (_groupLookupByName != null)
                return;

            _groupLookupByName = new Dictionary<string, MonsterGroupController>();
            _groupLookupByGuid = new Dictionary<string, MonsterGroupController>();
            _ambiguousGroupNames = new HashSet<string>();
            _ambiguousGroupGuids = new HashSet<string>();

            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var group in root.GetComponentsInChildren<MonsterGroupController>(true))
            {
                if (group == null || group.gameObject.scene != gameObject.scene)
                    continue;

                AddUniqueGroupKey(group.name, group, _groupLookupByName, _ambiguousGroupNames);

                var entityId = group.GetComponent<SceneEntityId>();
                if (entityId != null && entityId.HasGuid)
                    AddUniqueGroupKey(entityId.Guid, group, _groupLookupByGuid, _ambiguousGroupGuids);
            }
        }

        private static void AddUniqueGroupKey(
            string key,
            MonsterGroupController group,
            Dictionary<string, MonsterGroupController> lookup,
            HashSet<string> ambiguousKeys)
        {
            if (string.IsNullOrEmpty(key) || ambiguousKeys.Contains(key))
                return;

            if (lookup.ContainsKey(key))
            {
                lookup.Remove(key);
                ambiguousKeys.Add(key);
                return;
            }

            lookup[key] = group;
        }

#if UNITY_EDITOR
        public void EditorSetPlacementData(WorldPlacementDataSO placementData)
        {
            _placementData = placementData;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
