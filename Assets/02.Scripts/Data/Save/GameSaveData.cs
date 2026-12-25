using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Item;
using UPlayGround.Data.Party;
using UPlayGround.Data.Story;

namespace UPlayGround.Data.Save
{
    [Serializable]
    public class GameSaveData
    {
        public string saveVersion = "3.8";
        public string saveDateTime;
        public InventorySaveData inventory = new InventorySaveData();
        public MerchantSaveData merchant = new MerchantSaveData();
        public StorySaveData story = new StorySaveData();
        public FlagSaveData flags = new FlagSaveData();
        public RecipeSaveData recipe = new RecipeSaveData();
        public QuestSaveData quest = new QuestSaveData();
        public FirstTimeGuideSaveData firstTimeGuide = new FirstTimeGuideSaveData();
        public PartySaveData party = new PartySaveData();
        public WorldStateSaveData world = new WorldStateSaveData();
        public TimeSaveData time = new TimeSaveData();
        public FlowProgressSaveData flow = new FlowProgressSaveData();
        public List<MonsterCodexEntrySave> monsterCodex = new List<MonsterCodexEntrySave>();
        public Pet.PetSaveData pet;
        public List<GroundDropRecord> groundDrops = new();
        public MapExplorationSaveData mapExploration = new MapExplorationSaveData();
    }

    // ──────────────────────────────────────────────────────────
    // Map Exploration (지도 탐험 안개)

    [Serializable]
    public sealed class MapExplorationSaveData
    {
        public List<MapExplorationLayerSaveData> layers = new();
    }

    /// <summary>지도 한 장의 탐험 격자.</summary>
    [Serializable]
    public sealed class MapExplorationLayerSaveData
    {
        public string key;
        public float cellSize;
        public List<MapExplorationChunkSaveData> chunks = new();
    }

    [Serializable]
    public sealed class MapExplorationChunkSaveData
    {
        public int x;
        public int y;
        /// <summary>32×32 칸 비트마스크(128바이트)의 Base64.</summary>
        public string bits;
    }

    /// <summary>현재 새 게임 범위에서 누적한 몬스터 종별 도감 기록.</summary>
    [Serializable]
    public sealed class MonsterCodexEntrySave
    {
        public string actorId;
        public long killCount;
        public bool discovered;
        public int discoveredElement;
    }

    // ──────────────────────────────────────────────────────────
    // Time (플레이 시간 + 인게임 시계)

    [Serializable]
    public class TimeSaveData
    {
        public float totalPlaySeconds;

        /// <summary> 누적 인게임 분. 음수면 미기록(구버전 세이브)으로 간주한다. </summary>
        public float totalGameMinutes = -1f;
    }

    // ──────────────────────────────────────────────────────────
    // 직렬화용 벡터/회전 (Unity Vector3/Quaternion은 Newtonsoft 직렬화 시
    // 부가 프로퍼티 순환참조 문제가 있어 x/y/z/w만 보관한다.)

    [Serializable]
    public struct SerializableVector3
    {
        public float x, y, z;

        public SerializableVector3(Vector3 v) { x = v.x; y = v.y; z = v.z; }
        public Vector3 ToVector3() => new Vector3(x, y, z);
    }

    [Serializable]
    public struct SerializableQuaternion
    {
        public float x, y, z, w;

        public SerializableQuaternion(Quaternion q) { x = q.x; y = q.y; z = q.z; w = q.w; }
        public Quaternion ToQuaternion() => new Quaternion(x, y, z, w);
    }

    // ──────────────────────────────────────────────────────────
    // World (맵별 처치된 몬스터 GUID 집합)

    [Serializable]
    public sealed class ResidentProgress
    {
        public string mapId, residentId, pointId, previousPointId;
        public int day, period, minute;
        public float workedSeconds;
        public bool takingBreak;

        public ResidentProgress Copy() => (ResidentProgress)MemberwiseClone();
    }

    [Serializable]
    public class WorldStateSaveData
    {
        public List<ResidentProgress> residents = new();
        public List<ReactiveEnvironmentSaveEntry> reactiveEnvironment = new();
        public float reactiveEnvironmentRemainder;
        public List<EnvironmentLightningSaveState> environmentLightning = new();
        /// <summary>Humanoid 속성을 새 게임 단위로 결정하는 저장 시드.</summary>
        public int elementRandomSeed;

        // mapId → 영구 처치된 SceneEntityId GUID 목록 (보스/합류 몬스터 등 재스폰 제외 대상).
        // 구버전 세이브의 killedMonsters는 전부 영구 처치로 읽는다(호환).
        public Dictionary<string, List<string>> killedMonsters = new Dictionary<string, List<string>>();

        /// <summary> 일반 필드 몬스터의 재스폰 상태 목록. </summary>
        public List<MonsterRespawnState> respawnStates = new List<MonsterRespawnState>();

        /// <summary> 맵별 소모된 채집/파괴형 인터랙션 오브젝트 GUID 목록. </summary>
        public Dictionary<string, List<string>> consumedInteractables = new Dictionary<string, List<string>>();

        /// <summary>맵별 채집 지점의 소모 시각. 구버전 저장은 빈 목록으로 복원한다.</summary>
        public Dictionary<string, Dictionary<string, float>> interactionConsumedMinutes = new();
    }

    /// <summary>
    /// 배치 몬스터 1개의 재스폰 상태. 런타임(WorldStateManager)과 세이브에서 같은 타입을 사용한다.
    /// </summary>
    [Serializable]
    public class MonsterRespawnState
    {
        public string mapId;
        /// <summary> SceneEntityId GUID. 재스폰 상태의 키. </summary>
        public string guid;
        public string actorId;
        public SerializableVector3 position;
        public SerializableQuaternion rotation;
        /// <summary> MonsterActorGrade 이름 문자열. </summary>
        public string grade;
        public int baseLevel = 1;

        /// <summary> true=사망 후 재스폰 대기 중, false=재스폰되어 생존 중. </summary>
        public bool waitingRespawn;
        public int respawnCount;
        public float firstKilledGameMinute;
        public float nextRespawnGameMinute;
    }

    // ──────────────────────────────────────────────────────────
    // Party (보유/출전 + 캐릭터별 레벨·경험치)

    [Serializable]
    public class PartySaveData
    {
        public List<PartyMemberSaveEntry> members = new List<PartyMemberSaveEntry>();
        public List<string> roster = new List<string>();
        public List<string> battleOrder = new List<string>();
        public int activeIndex;

        /// <summary>새 게임에서 실제 적용된 서사 주인공. CharacterActorType 이름 문자열.</summary>
        public string storyProtagonistType;

        /// <summary>3.3 이하 세이브 호환 전용. 새 저장은 members.skillTree를 사용한다.</summary>
        public List<CharacterSkillProgressState> skillProgress =
            new List<CharacterSkillProgressState>();

        /// <summary> 캐릭터별 Attribute·쿨다운·지속 Effect ASC 스냅샷. </summary>
        public List<CharacterAbilitySystemSaveEntry> abilitySystems =
            new List<CharacterAbilitySystemSaveEntry>();

        // ── 위치/씬 정보 ──
        /// <summary> 로드 시 진입할 씬 에셋명 (SceneName). </summary>
        public string loadSceneName;
        /// <summary> 저장 당시 맵 식별자 (SceneContext.MapID). 슬롯 표시·월드 상태 키. </summary>
        public string mapId;
        public SerializableVector3 playerPos;
        public SerializableQuaternion playerRot;
        /// <summary> 위치/씬 정보가 유효한지(인게임에서 저장됐는지). </summary>
        public bool hasLocation;
    }

    [Serializable]
    public class PartyMemberSaveEntry
    {
        public string type;
        public int level;
        public long exp;

        /// <summary>레벨에서 파생되는 총 포인트를 제외한 스킬 트리 원인 데이터.</summary>
        public CharacterSkillProgressSaveData skillTree;
    }

    [Serializable]
    public sealed class CharacterAbilitySystemSaveEntry
    {
        public string type;
        public AbilitySystemSaveData abilitySystem = new AbilitySystemSaveData();
    }

    [Serializable]
    public class InventorySaveData
    {
        public int gold;
        public List<ItemSaveEntry> items = new List<ItemSaveEntry>();

        /// <summary> 캐릭터별 장착 장비 (활성/벤치 공통). </summary>
        public List<CharacterEquipmentSaveEntry> equipment = new List<CharacterEquipmentSaveEntry>();

        /// <summary>파티가 장착한 행글라이더의 인벤토리 슬롯 키. -1은 장착 안 함.</summary>
        public int partyGliderSlotKey = -1;

        /// <summary>행글라이더 지급 여부가 정해진 저장. 3.7 이하 저장에는 없어 false로 읽히고 한 번 지급한다.</summary>
        public bool gliderGrantResolved;
    }

    [Serializable]
    public sealed class MerchantSaveData
    {
        public List<MerchantStockSaveEntry> limitedStocks = new();
    }

    [Serializable]
    public sealed class MerchantStockSaveEntry
    {
        public string merchantId;
        public int itemId;
        public int remainingStock;
    }

    [Serializable]
    public class CharacterEquipmentSaveEntry
    {
        public string type;
        public int rightHand = -1;
        public int leftHand  = -1;
        public int head      = -1;
        public int chest     = -1;
        public int pants     = -1;
        public int shoes     = -1;
        public int gloves    = -1;
    }

    [Serializable]
    public class ItemSaveEntry
    {
        public int itemId;
        public int count;
        public int slotKey;
        public int enhancementLevel;
        public List<EquipmentGrowthAttributeRoll> growthAttributeRolls = new List<EquipmentGrowthAttributeRoll>();
    }

    [Serializable]
    public class StorySaveData
    {
        public int progress;
        public List<string> completedStories = new List<string>();
        public List<RecruitmentEncounterSaveEntry> recruitmentEncounters = new();
    }

    [Serializable]
    public class FlagSaveData
    {
        // Dictionary<string, bool>를 그대로 직렬화 (Newtonsoft 지원)
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
    }

    [Serializable]
    public class RecipeSaveData
    {
        public List<int> unlockedRecipeIDs = new List<int>();
        // recipeID → 제작 횟수
        public Dictionary<int, int> craftCounts = new Dictionary<int, int>();
        // monsterID(레거시 숫자 ID) → 처치 횟수
        public Dictionary<int, int> monsterKills = new Dictionary<int, int>();
        // ActorId(문자열) → 처치 횟수
        public Dictionary<string, int> monsterKillsByActorId = new Dictionary<string, int>();
        // itemID → 누적 획득 수량
        public Dictionary<int, int> itemCollectCounts = new Dictionary<int, int>();
    }

    // ──────────────────────────────────────────────────────────
    // Quest

    [Serializable]
    public class QuestSaveData
    {
        /// <summary> 완료된 퀘스트 ID 목록 </summary>
        public List<string> completedQuestIds = new List<string>();

        /// <summary> 실패한 퀘스트 ID 목록 </summary>
        public List<string> failedQuestIds = new List<string>();

        /// <summary> 현재 진행 중인 퀘스트 상태 목록 </summary>
        public List<ActiveQuestSaveEntry> activeQuests = new List<ActiveQuestSaveEntry>();

        /// <summary> HUD에 추적 중인 퀘스트 ID </summary>
        public string trackedQuestId;

        /// <summary> 플레이어가 HUD 퀘스트 추적을 수동 해제했는지 여부 </summary>
        public bool questTrackingSuppressed;
    }

    [Serializable]
    public class ActiveQuestSaveEntry
    {
        public string questId;
        /// <summary> objectiveId → 현재 진행 카운트 </summary>
        public Dictionary<string, int> objectiveProgress = new Dictionary<string, int>();
    }

    [Serializable]
    public class FirstTimeGuideSaveData
    {
        public List<string> shownGuideIds = new List<string>();
        public List<string> pendingGuideIds = new List<string>();

        // 3.0 이하 세이브 호환용. 신규 저장에서는 사용하지 않는다.
        public bool combatGuideShown;
        public bool companionGuideShown;
        public bool equipmentGuideShown;
    }
}
