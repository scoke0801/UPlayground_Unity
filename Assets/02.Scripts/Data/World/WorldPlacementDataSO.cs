using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Item;

namespace UPlayGround.Data.World
{
    public enum WorldPlacementSourceKind
    {
        ActorDefinition = 0,
        DirectPrefab = 1,
        GatheringData = 2,
        DropItemData = 3,
    }

    [CreateAssetMenu(fileName = "WorldPlacementData", menuName = "UPlayGround/월드/Placement Data")]
    public sealed class WorldPlacementDataSO : ScriptableObject
    {
        [SerializeField]
        private List<WorldPlacementRecord> _records = new();

        [Tooltip("몬스터를 인접 구역에서 생성한다. 기존 데이터는 꺼진 상태로 호환된다.")]
        public bool spawnMonstersByProximity;
        [Min(10f)] public float monsterSpawnCellSize = 64f;
        [Min(1f)] public float monsterSpawnDistance = 100f;
        [Min(0.05f)] public float monsterSpawnInterval = 0.25f;
        [Min(1)] public int monsterSpawnsPerFrame = 2;
        [Min(0.1f)] public float monsterSpawnBudgetMilliseconds = 2f;

        [Tooltip("이 배치의 몬스터가 플레이어를 서서히 눈치채는 규칙. 비우면 보는 즉시 표적으로 삼는다.")]
        public UPlayGround.Data.Enemy.EnemyNoticeProfileSO monsterNotice;

        [SerializeField] private List<WorldPlacementSpawnArea> _monsterSpawnAreas = new();

        [Tooltip("씬에 그룹 오브젝트 없이 로더가 런타임에 만드는 몬스터 그룹. 레코드의 groupGuid가 이 GUID를 가리킨다.")]
        [SerializeField] private List<WorldPlacementGroup> _runtimeGroups = new();

        public IReadOnlyList<WorldPlacementRecord> Records => _records;
        public IReadOnlyList<WorldPlacementSpawnArea> MonsterSpawnAreas => _monsterSpawnAreas;
        public IReadOnlyList<WorldPlacementGroup> RuntimeGroups => _runtimeGroups;

        public void SetRuntimeGroups(IEnumerable<WorldPlacementGroup> groups)
        {
            _runtimeGroups = groups != null
                ? new List<WorldPlacementGroup>(groups)
                : new List<WorldPlacementGroup>();
        }

        public void SetRecords(IEnumerable<WorldPlacementRecord> records)
        {
            _records = records != null
                ? new List<WorldPlacementRecord>(records)
                : new List<WorldPlacementRecord>();
            RebuildMonsterSpawnAreas();
        }

        /// <summary>그룹을 보존하고 나머지 몬스터를 공간 셀로 묶어 스폰 구역을 굽는다.</summary>
        public void RebuildMonsterSpawnAreas()
        {
            _monsterSpawnAreas.Clear();
            var areasByKey = new Dictionary<string, WorldPlacementSpawnArea>();
            float cellSize = Mathf.Max(10f, monsterSpawnCellSize);
            for (int i = 0; i < _records.Count; i++)
            {
                var record = _records[i];
                if (record == null || !record.spawnWhenNearby) continue;
                string key = !string.IsNullOrEmpty(record.groupGuid)
                    ? "group:" + record.groupGuid
                    : $"cell:{Mathf.FloorToInt(record.position.x / cellSize)}:{Mathf.FloorToInt(record.position.z / cellSize)}";
                if (!areasByKey.TryGetValue(key, out var area))
                {
                    area = new WorldPlacementSpawnArea { bounds = new Bounds(record.position, Vector3.zero) };
                    areasByKey.Add(key, area);
                    _monsterSpawnAreas.Add(area);
                }
                area.bounds.Encapsulate(record.position);
                area.recordIndices.Add(i);
            }
        }
    }

    /// <summary>
    /// 런타임에 만드는 몬스터 그룹 하나. 그룹 컨트롤러가 공격 순번·진형·경보를 조율한다.
    /// 컨트롤러 설정은 컴포넌트 기본값을 쓴다. 씬에 같은 GUID의 그룹이 있으면 씬 그룹을 우선한다.
    /// </summary>
    [Serializable]
    public sealed class WorldPlacementGroup
    {
        [Tooltip("SceneEntityId로 쓰는 고정 GUID. 저장·재생성이 이 값으로 그룹을 다시 찾으므로 바꾸지 않는다.")]
        public string groupGuid;
        public string displayName;
        public Vector3 position;
    }

    /// <summary>몬스터 편대 또는 공간 셀 하나의 생성 경계와 원본 레코드 인덱스.</summary>
    [Serializable]
    public sealed class WorldPlacementSpawnArea
    {
        public Bounds bounds;
        public List<int> recordIndices = new();

        /// <summary>비행·지형 높이와 무관하게 수평 접근 거리를 판정한다.</summary>
        public float GetDistanceSquared(Vector3 position)
        {
            position.y = bounds.center.y;
            return bounds.SqrDistance(position);
        }
    }

    [Serializable]
    public sealed class WorldPlacementRecord
    {
        public string placementGuid;
        public string prefabId;
        public string sceneEntityGuid;
        public WorldPlacementSourceKind sourceKind;

        [Tooltip("ActorDatabase 스폰용 ID. 값이 있으면 prefab 대신 ActorSpawnManager로 스폰한다. " +
                 "프리팹 직접 참조를 끊어 씬 데이터와 Addressables 번들의 중복 포함을 막는다.")]
        public string actorId;

        [Tooltip("actorId가 없는 배치(직접 프리팹, 채집물 등)만 사용. actorId 배치는 비워 둔다.")]
        public GameObject prefab;

        [Tooltip("채집/벌목/채광/낚시터 RuntimeData 복원용 상호작용 데이터.")]
        public InteractableActorSO interactableData;

        [Tooltip("DropItem RuntimeData 복원용 아이템 데이터.")]
        public ItemSO itemData;

        [Tooltip("DropItem RuntimeData 복원용 아이템 수량.")]
        public int itemCount = 1;
        [Tooltip("배치한 지면 아이템을 가리킬 퀘스트 표식 ID. 비우면 표식을 추가하지 않는다.")]
        public string questMarkerLocationId;
        [Tooltip("수면 아래에서만 플레이어가 지면 아이템을 주울 수 있게 한다.")]
        public bool requiresSubmergedPickup;

        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 scale = Vector3.one;

        [Tooltip("스폰 시 소속시킬 씬의 MonsterGroupController 오브젝트 이름. groupGuid가 없을 때만 쓰는 폴백이다.")]
        public string groupName;

        [Tooltip("소속 그룹의 SceneEntityId GUID. 동명 그룹이 있어도 정확히 매칭하기 위한 1순위 키.")]
        public string groupGuid;

        [Tooltip("이 배치물이 유래한 MonsterGroupPresetSO의 PresetId. 추적용이며 복원에는 쓰이지 않는다.")]
        public string groupPresetId;

        public string cellId;
        public int randomSeed;
        public bool initiallyActive = true;
        [Tooltip("Bake에서 확인한 ActorID 기반 몬스터만 인접 생성 대상으로 저장한다.")]
        public bool spawnWhenNearby;
        [Tooltip("0은 영역 기준 유지. 양수면 영역 안에서도 개체까지의 수평 거리를 추가로 제한한다.")]
        [Min(0f)] public float monsterActivationRadius;
        [Tooltip("0은 층 구분 없음. 양수면 플레이어와 배치 지점의 최대 높이 차이다.")]
        [Min(0f)] public float monsterActivationHeight;
        [Tooltip("0은 액터 정의 유지. 재생성 성장의 기준이 되는 최초 배치 레벨.")]
        [Min(0)] public int monsterBaseLevel;

        public bool IsWithinActivationRange(Vector3 playerPosition)
        {
            Vector3 delta = playerPosition - position;
            if (monsterActivationHeight > 0f && Mathf.Abs(delta.y) > monsterActivationHeight)
                return false;
            return monsterActivationRadius <= 0f
                || delta.x * delta.x + delta.z * delta.z <= monsterActivationRadius * monsterActivationRadius;
        }

        [Tooltip("음수면 프리팹 기본값 사용. Bake한 개체의 추격 경계를 최초 생성과 재스폰에 유지한다.")]
        public float monsterChaseDistance = -1f;
        [Tooltip("이미 처치한 퀘스트 조우의 인접 생성을 막고, 처치 시 저장할 플래그.")]
        public string monsterDefeatedFlag;
        [Tooltip("퀘스트 조우 처치 시 전달할 스토리 이벤트 ID.")]
        public string monsterDefeatedQuestEventId;
        [Tooltip("같은 값을 갖는 조우 개체를 모두 처치하면 설정하는 플래그. 비어 있으면 개별 처치로 완료한다.")]
        public string monsterEncounterCompletedFlag;
        [Min(0)] public int monsterEncounterCompletionExp;
        public bool monsterEncounterTeachesSkillPoints;
    }
}
