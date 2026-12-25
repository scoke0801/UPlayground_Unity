using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Save;

namespace UPlayGround.Manager
{
    /// <summary>
    /// 맵별 월드 상태(처치된 몬스터, 소모된 채집 오브젝트 등)를 추적·영속화하는 매니저.
    ///
    /// 처치 기록은 두 갈래로 나뉜다:
    ///   - 영구 처치(permanent kill): 보스/합류 몬스터 등 재스폰 제외 대상.
    ///     씬 전환 시 해당 배치 몬스터를 제거한다(다시 살아나지 않음).
    ///   - 재스폰 상태(respawn state): 일반 필드 몬스터. 사망 시각/다음 재스폰 시각/횟수를 보관하며,
    ///     실제 재스폰 판정·스폰은 MonsterRespawnManager가 담당한다(이 매니저는 데이터 저장소).
    ///
    /// 분기 판정은 MonsterActor.NotifyWorldStateKill → MonsterRespawnManager.TryScheduleRespawn에서 한다.
    /// 구버전 세이브의 killedMonsters는 전부 영구 처치로 읽는다.
    /// </summary>
    public partial class WorldStateManager : BaseManager<WorldStateManager>, IManager, IUpdatableManager, IFixedUpdatableManager, ISaveable,
        IElementRandomSeedService, UPlayGround.Combat.IEnvironmentCellHitService, IEnvironmentLightningService,
        IResidentProgressService
    {
        private readonly Dictionary<(string map, string resident), ResidentProgress> _residents = new();
        public uint ResidentEpoch => StateEpoch;
        public float ResidentMinutesPerSecond => GameTimeManager.Instance?.Settings?.gameMinutesPerRealSecond ?? 1f;

        public ResidentProgress GetResident(string mapId, string residentId)
        {
            if (string.IsNullOrWhiteSpace(mapId) || string.IsNullOrWhiteSpace(residentId)) return null;
            var key = (mapId, residentId);
            if (!_residents.TryGetValue(key, out var entry))
                _residents.Add(key, entry = new ResidentProgress { mapId = mapId, residentId = residentId, day = -1 });
            return entry;
        }

        public int NewGameElementSeed { get; private set; }

        // mapId → 영구 처치된 SceneEntityId GUID 집합
        private readonly Dictionary<string, HashSet<string>> _permanentKilled = new();

        // mapId → (guid → 재스폰 상태)
        private readonly Dictionary<string, Dictionary<string, MonsterRespawnState>> _respawnStates = new();

        // mapId → 소모된 채집/파괴형 인터랙션 오브젝트 SceneEntityId GUID 집합
        private readonly Dictionary<string, HashSet<string>> _consumedInteractables = new();
        private readonly Dictionary<string, Dictionary<string, float>> _interactionConsumedMinutes = new();
        internal uint StateEpoch { get; private set; }

        // 씬 스캔 시 재사용해 GC 할당 방지
        private static readonly List<MonsterActor> _sceneMonsterBuffer = new();

        #region IManager

        public void Init()
        {
            EnsureElementRandomSeed();
            SaveManager.Instance.RegisterSaveable(this);
        }

        public void AfterInit() { }
        public void Dispose()
        {
            _residents.Clear();
            _debris.Clear();
            _environmentRain.Dispose(); _environmentRainCapacity = 0;
            _detailTerrains.Clear(); _environmentLookup.Clear(); _environmentActiveKeys.Clear();
            _environmentBindings.Clear(); _environmentStates.Clear();
            _environmentNeedsFixedTick = false;
            _environmentRewardsPending = false;
            _environmentDefinitions.Clear();
            _environmentEmitters.Clear(); _environmentSourceCells.Clear(); _environmentCellPool.Clear();
            OnEnvironmentStructureChanged = null;
            _lightningStates.Clear();
        }

        protected override void OnDestroy()
        {
            _debris.Clear();
            _environmentRain.Dispose();
            base.OnDestroy();
        }
        public void OnUpdate() => TickEnvironment(Time.deltaTime);
        public void OnFixedUpdate() => FixedTickEnvironment(Time.fixedDeltaTime);
        public void OnLateUpdate() { }

        public void OnSceneChanged(string sceneType)
        {
            // 씬 컨텍스트가 확정된 시점(CurrentMapID 유효). 영구 처치된 배치 몬스터 제거.
            // 재스폰 상태 몬스터의 제거/복원은 MonsterRespawnManager.OnSceneChanged가 처리한다.
            ApplyPermanentKilledToScene(SceneManager.Instance?.CurrentMapID);
        }

        #endregion

        // ── 영구 처치 기록 / 조회 ─────────────────────────────────────

        /// <summary> 지정 맵에서 GUID 몬스터를 영구 처치 상태로 기록한다(재스폰 없음). </summary>
        public void RecordPermanentKill(string mapId, string guid)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return;

            if (!_permanentKilled.TryGetValue(mapId, out var set))
            {
                set = new HashSet<string>();
                _permanentKilled[mapId] = set;
            }
            set.Add(guid);
        }

        /// <summary>소모 시각이 없는 이전 저장은 최초 복원 시점부터 재생 시간을 센다.</summary>
        public float GetInteractionConsumedMinute(string mapId, string guid)
        {
            if (_interactionConsumedMinutes.TryGetValue(mapId, out var minutes)
                && minutes.TryGetValue(guid, out float minute)) return minute;
            RecordConsumedInteractable(mapId, guid, trackRegrowth: true);
            return _interactionConsumedMinutes[mapId][guid];
        }

        /// <summary>개별 지점의 수확 기록과 재생 타이머를 함께 해제한다.</summary>
        public void RestoreConsumedInteractable(string mapId, string guid)
        {
            if (_consumedInteractables.TryGetValue(mapId, out var consumed)) consumed.Remove(guid);
            if (_interactionConsumedMinutes.TryGetValue(mapId, out var minutes)) minutes.Remove(guid);
        }

        /// <summary> 호환용 별칭. 내부적으로 RecordPermanentKill로 위임한다. </summary>
        public void RecordKill(string mapId, string guid) => RecordPermanentKill(mapId, guid);

        /// <summary> 지정 맵에서 GUID 몬스터가 영구 처치됐는지 여부. </summary>
        public bool IsPermanentlyKilled(string mapId, string guid)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return false;
            return _permanentKilled.TryGetValue(mapId, out var set) && set.Contains(guid);
        }

        /// <summary> 호환용 별칭. </summary>
        public bool IsKilled(string mapId, string guid) => IsPermanentlyKilled(mapId, guid);

        // ── 재스폰 상태 저장소 ────────────────────────────────────────

        /// <summary> 재스폰 상태를 기록/갱신한다(mapId+guid 키로 교체). </summary>
        public void SetRespawnState(MonsterRespawnState state)
        {
            if (state == null || string.IsNullOrEmpty(state.mapId) || string.IsNullOrEmpty(state.guid)) return;

            if (!_respawnStates.TryGetValue(state.mapId, out var map))
            {
                map = new Dictionary<string, MonsterRespawnState>();
                _respawnStates[state.mapId] = map;
            }
            map[state.guid] = state;
        }

        public bool TryGetRespawnState(string mapId, string guid, out MonsterRespawnState state)
        {
            state = null;
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return false;
            return _respawnStates.TryGetValue(mapId, out var map) && map.TryGetValue(guid, out state);
        }

        /// <summary> 지정 맵의 재스폰 상태 목록(없으면 null). 순회 중 수정 금지. </summary>
        public IReadOnlyCollection<MonsterRespawnState> GetRespawnStates(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            return _respawnStates.TryGetValue(mapId, out var map) ? map.Values : null;
        }

        public void RemoveRespawnState(string mapId, string guid)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return;
            if (_respawnStates.TryGetValue(mapId, out var map))
                map.Remove(guid);
        }

        // ── 인터랙션 오브젝트 소모 상태 ───────────────────────────────

        public void RecordConsumedInteractable(string mapId, string guid, bool trackRegrowth = false)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return;

            if (!_consumedInteractables.TryGetValue(mapId, out var set))
            {
                set = new HashSet<string>();
                _consumedInteractables[mapId] = set;
            }
            set.Add(guid);
            if (!trackRegrowth) return;
            if (!_interactionConsumedMinutes.TryGetValue(mapId, out var minutes))
                _interactionConsumedMinutes[mapId] = minutes = new Dictionary<string, float>();
            if (!minutes.ContainsKey(guid))
                minutes[guid] = GameTimeManager.Instance != null ? GameTimeManager.Instance.TotalGameMinutes : 0f;
        }

        /// <summary>현재 씬에 없는 시간제 채집물의 재생 기록도 보존한다.</summary>
        public bool HasInteractionRegrowth(string mapId, string guid) =>
            _interactionConsumedMinutes.TryGetValue(mapId, out var minutes) && minutes.ContainsKey(guid);

        public bool IsInteractableConsumed(string mapId, string guid)
        {
            if (string.IsNullOrEmpty(mapId) || string.IsNullOrEmpty(guid)) return false;
            return _consumedInteractables.TryGetValue(mapId, out var set) && set.Contains(guid);
        }

        /// <summary> 지정 맵의 소모된 인터랙션 GUID 목록(없으면 null). 순회 중 수정 금지. </summary>
        public IReadOnlyCollection<string> GetConsumedInteractables(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            return _consumedInteractables.TryGetValue(mapId, out var set) ? set : null;
        }

        public void ClearConsumedInteractables(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return;
            _consumedInteractables.Remove(mapId);
            _interactionConsumedMinutes.Remove(mapId);
        }

        // ── 씬 적용 ──────────────────────────────────────────────────

        /// <summary>
        /// 현재 씬의 배치 몬스터 중, 해당 맵에서 영구 처치된 GUID를 가진 것을 제거한다.
        /// SceneEntityId가 없는(동적 스폰 등) 몬스터는 추적 대상이 아니므로 건드리지 않는다.
        /// </summary>
        private void ApplyPermanentKilledToScene(string mapId)
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                ApplyPermanentKilledToRegion(scene, World.RegionOwnership.Resolve(scene));
            }
        }

        /// <summary>현재 플레이어 위치와 무관하게 소유 지역의 처치 상태를 적용한다.</summary>
        public void ApplyPermanentKilledToRegion(UnityEngine.SceneManagement.Scene scene, string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return;
            if (!_permanentKilled.TryGetValue(mapId, out var killedSet) || killedSet.Count == 0) return;

            _sceneMonsterBuffer.Clear();
            var monsters = UnityEngine.Object.FindObjectsByType<MonsterActor>(FindObjectsSortMode.None);
            foreach (var monster in monsters)
            {
                if (monster == null || monster.gameObject.scene != scene) continue;
                var entityId = monster.GetComponent<SceneEntityId>();
                if (entityId != null && entityId.HasGuid && killedSet.Contains(entityId.Guid))
                    _sceneMonsterBuffer.Add(monster);
            }

            foreach (var monster in _sceneMonsterBuffer)
            {
                monster.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(monster.gameObject);
            }

            if (_sceneMonsterBuffer.Count > 0)
                Debug.Log($"[WorldStateManager] 맵 '{mapId}' 영구 처치 몬스터 {_sceneMonsterBuffer.Count}개 제거");
            _sceneMonsterBuffer.Clear();
        }

        // ── 저장 / 복원 (ISaveable) ─────────────────────────────────

        public void ExportSaveData(GameSaveData saveData)
        {
            if (saveData == null) return;
            var world = saveData.world ??= new WorldStateSaveData();
            ExportEnvironment(world);
            world.residents = new List<ResidentProgress>(_residents.Count);
            foreach (var entry in _residents.Values) world.residents.Add(entry.Copy());
            world.elementRandomSeed = NewGameElementSeed;

            world.killedMonsters = new Dictionary<string, List<string>>(_permanentKilled.Count);
            foreach (var kv in _permanentKilled)
                world.killedMonsters[kv.Key] = new List<string>(kv.Value);

            world.respawnStates = new List<MonsterRespawnState>();
            foreach (var mapStates in _respawnStates.Values)
                world.respawnStates.AddRange(mapStates.Values);

            world.consumedInteractables = new Dictionary<string, List<string>>(_consumedInteractables.Count);
            foreach (var kv in _consumedInteractables)
                world.consumedInteractables[kv.Key] = new List<string>(kv.Value);
            world.interactionConsumedMinutes = new Dictionary<string, Dictionary<string, float>>();
            foreach (var kv in _interactionConsumedMinutes)
                world.interactionConsumedMinutes[kv.Key] = new Dictionary<string, float>(kv.Value);
        }

        public void ImportSaveData(GameSaveData saveData)
        {
            var world = saveData?.world;
            // 환경 호환 검증 실패가 기존 처치·채집·재생 기록까지 지우지 않도록 먼저 검사한다.
            ImportEnvironment(world);
            _residents.Clear();
            if (world?.residents != null)
                foreach (var entry in world.residents)
                    if (entry != null && !string.IsNullOrWhiteSpace(entry.mapId) && !string.IsNullOrWhiteSpace(entry.residentId))
                        _residents.TryAdd((entry.mapId, entry.residentId), entry.Copy());
            StateEpoch++;
            _interactionConsumedMinutes.Clear();
            _permanentKilled.Clear();
            _respawnStates.Clear();
            _consumedInteractables.Clear();

            NewGameElementSeed = world?.elementRandomSeed ?? 0;
            EnsureElementRandomSeed();
            if (world == null) return;

            if (world.interactionConsumedMinutes != null)
                foreach (var kv in world.interactionConsumedMinutes)
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        _interactionConsumedMinutes[kv.Key] = new Dictionary<string, float>(kv.Value);

            if (world.killedMonsters != null)
            {
                foreach (var kv in world.killedMonsters)
                {
                    if (string.IsNullOrEmpty(kv.Key)) continue;
                    _permanentKilled[kv.Key] = new HashSet<string>(kv.Value ?? new List<string>());
                }
            }

            if (world.respawnStates != null)
            {
                foreach (var state in world.respawnStates)
                    SetRespawnState(state);
            }

            if (world.consumedInteractables != null)
            {
                foreach (var kv in world.consumedInteractables)
                {
                    if (string.IsNullOrEmpty(kv.Key)) continue;
                    _consumedInteractables[kv.Key] = new HashSet<string>(kv.Value ?? new List<string>());
                }
            }

            // 현재 씬이 이미 로드돼 있다면(인게임에서 즉시 로드 등) 바로 적용.
            ApplyPermanentKilledToScene(SceneManager.Instance?.CurrentMapID);
            MonsterRespawnManager.Instance?.ApplyRespawnStatesToScene();
            InteractionRespawnManager.Instance?.ApplyConsumedStatesToScene();
        }

        public void ResetForNewGame()
        {
            _residents.Clear();
            StateEpoch++;
            ImportEnvironment(null);
            _interactionConsumedMinutes.Clear();
            // 처치/재스폰 기록을 모두 비운다. 이후 씬 전환 시 제거할 대상이 없으므로
            // 배치 몬스터가 전부 정상 스폰된다(새 게임 = 전 맵 몬스터 부활).
            _permanentKilled.Clear();
            _respawnStates.Clear();
            _consumedInteractables.Clear();
            NewGameElementSeed = CreateElementRandomSeed();
        }

        private void EnsureElementRandomSeed()
        {
            if (NewGameElementSeed == 0)
                NewGameElementSeed = CreateElementRandomSeed();
        }

        private static int CreateElementRandomSeed()
        {
            int seed;
            do
            {
                seed = System.Guid.NewGuid().GetHashCode();
            } while (seed == 0);
            return seed;
        }
    }
}
