using System;
using System.Collections.Generic;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UnityEngine;
using UPlayGround.Data.Event;
using UPlayGround.Data.Quest;
using UPlayGround.Data.Save;
using UPlayGround.Data.UI;
using UPlayGround.InputDefine;
using UPlayGround.State;
using UPlayGround.UI;
using UPlayGround.UI.Guide;

namespace UPlayGround.Manager
{
    /// <summary>
    /// 게임 이정표 이벤트를 관측해 세이브 슬롯별 최초 가이드를 순차 출력한다.
    /// 이벤트 발행 시스템과 직접 결합하지 않고 IGameEventObservable 계약만 사용한다.
    /// </summary>
    public sealed class GameGuideManager : BaseManager<GameGuideManager>,
        IManager, ISaveable, IUpdatableManager, IGameEventObserver<GameMilestoneEvent>
    {
        private const string LegacyCombatGuideId = "Guide.Combat";
        private const string LegacyCompanionGuideId = "Guide.Companion";
        private const string LegacyEquipmentGuideId = "Guide.Equipment";

        private readonly List<FirstTimeGuideEntry> _pendingGuides = new();
        private readonly HashSet<string> _shownGuideIds =
            new(StringComparer.Ordinal);
        private readonly List<IDisposable> _subscriptions = new();
        private FirstTimeGuideConfigSO _config;
        private IGameEventObservable _events;
        private SceneManager _sceneManager;
        private PartyManager _party;
        private float _presentationIdleSeconds;
        private bool _isWaitingForPresentation;
        private Vector3 _guideTravelOrigin;
        private bool _hasGuideTravelOrigin;
        private FirstTimeGuideEntry _waitingEntry;
        private bool _hasShownPopup;
        private float _secondsSinceLastPopup;
        private float _hintIdleSeconds;
        private FirstTimeGuideEntry _hintCandidate;
        private FirstTimeGuideEntry _lastShownHint;
        private float _secondsSinceLastHint;
        private bool _hintCombatWasActive;
        private QuestManager _quests;
        private InventoryManager _inventory;
        private RecipeManager _recipes;
        private GameObjectManager _actors;
        private readonly Dictionary<int, (float NextCheck, bool Ready)> _recipeChecks = new();

        public void Init()
        {
            SaveManager.Instance.RegisterSaveable(this);
        }

        public void AfterInit()
        {
            _quests = QuestManager.Instance;
            _config = _quests.FirstTimeGuideConfig;
            _events = EventManager.Instance;
            _sceneManager = SceneManager.Instance;
            _party = PartyManager.Instance;
            _inventory = InventoryManager.Instance;
            _recipes = RecipeManager.Instance;
            _actors = GameObjectManager.Instance;
            if (_recipes != null) _recipes.OnCraftingCompleted += HandleCraftingCompleted;
            if (_sceneManager != null) _sceneManager.OnLoadStarted += HandleSceneLoadStarted;
            SubscribeConfiguredMilestones();
        }

        private void SubscribeConfiguredMilestones()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
                _subscriptions[i]?.Dispose();
            _subscriptions.Clear();

            if (_config?.Entries == null)
                return;

            var observed = new HashSet<GameMilestoneEvent>();
            for (int i = 0; i < _config.Entries.Count; i++)
            {
                FirstTimeGuideEntry entry = _config.Entries[i];
                if (entry?.IsValid != true) continue;
                if (entry.MilestoneEvent != GameMilestoneEvent.Unspecified && observed.Add(entry.MilestoneEvent))
                    Observe(entry.MilestoneEvent);
                if (entry.CompletedBy != GameMilestoneEvent.Unspecified && observed.Add(entry.CompletedBy))
                    Observe(entry.CompletedBy);
            }
        }

        public void Dispose()
        {
            GuidePopupRuntime.SetHint(null);
            if (_sceneManager != null) _sceneManager.OnLoadStarted -= HandleSceneLoadStarted;
            _sceneManager = null;
            _party = null;
            if (_recipes != null) _recipes.OnCraftingCompleted -= HandleCraftingCompleted;
            _recipes = null;
            _inventory = null;
            _quests = null;
            _actors = null;
            for (int i = 0; i < _subscriptions.Count; i++)
                _subscriptions[i]?.Dispose();

            _subscriptions.Clear();
            _pendingGuides.Clear();
            _hasGuideTravelOrigin = false;
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = false;
            _events = null;
            _config = null;
        }

        private void HandleSceneLoadStarted(string sceneName)
        {
            // 팝업은 영속 UI이므로 씬 파괴에 기대지 않고 자신이 소유한 영상·일시정지를 반환한다.
            GuidePopupRuntime.Close();
            ResetHint();
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = _pendingGuides.Count > 0;
            _hasGuideTravelOrigin = false;
        }

        private void Observe(GameMilestoneEvent eventType)
        {
            if (_events == null)
                return;

            _subscriptions.Add(_events.Observe(
                eventType,
                this,
                EventSubscriptionScope.Global));
        }

        public void OnEvent(GameMilestoneEvent eventType)
        {
            if (GuidePopupRuntime.IsSuppressed) return;
            // 실제 행동을 먼저 해낸 경우에는 표시를 받은 적이 없어도 세이브에 기록한다.
            if (_config?.Entries != null)
                foreach (var completed in _config.Entries)
                    if (completed?.IsValid == true && completed.CompletedBy == eventType)
                    {
                        _shownGuideIds.Add(completed.GuideId);
                        _pendingGuides.Remove(completed);
                        if (ReferenceEquals(completed, _hintCandidate))
                            ResetHint();
                    }
            if (_config != null
                && _config.TryGet(eventType, out FirstTimeGuideEntry entry, _sceneManager?.WorldMapRootId))
            {
                EnqueueOnce(entry);
            }
        }

        public void OnUpdate()
        {
            if (GuidePopupRuntime.IsSuppressed)
            {
                ResetHint();
                _presentationIdleSeconds = 0f;
                _isWaitingForPresentation = false;
                _hasGuideTravelOrigin = false;
                return;
            }
            AdvancePopupInterval(Time.unscaledDeltaTime);
            AdvanceHintInterval(Time.unscaledDeltaTime);
            UpdateContextGuides();
            int index = FindNextGuideIndex();
            if (index < 0)
            {
                UpdateHint();
                return;
            }

            FirstTimeGuideEntry entry = _pendingGuides[index];
            if (!ReferenceEquals(entry, _waitingEntry))
            {
                // 대기 대상이 바뀌면 이전 안내의 이동 거리 기준을 물려받지 않는다.
                _waitingEntry = entry;
                _hasGuideTravelOrigin = false;
            }
            bool teachesSkillPoints = entry.MilestoneEvent == GameMilestoneEvent.FirstSkillPointsReady;
            PartyManager party = _party;
            if (teachesSkillPoints && (party == null || party.ActiveCharacter == null))
                return;

            if (teachesSkillPoints)
            {
                SkillPointGuideDecision decision = DecideSkillPointGuide(party);
                if (decision == SkillPointGuideDecision.Consume)
                {
                    ConsumeGuide(entry);
                    return;
                }
                if (decision == SkillPointGuideDecision.Wait) return;
            }

            // 이정표는 대화·연출 도중에도 발행되므로, 연출이 끝날 때까지 출력을 미룬다.
            // (예: 영입 커밋은 필수 대화와 후속 대화 사이에서 CharacterUnlocked를 보낸다)
            bool waitsForCombatEnd = teachesSkillPoints || !entry.IgnoresMinimumInterval;
            if (IsPresentationBusy()
                || (waitsForCombatEnd && party != null && party.ActiveCharacter != null && party.ActiveCharacter.IsInCombat)
                || (teachesSkillPoints && !party.ActiveCharacter.IsAlive()))
            {
                _presentationIdleSeconds = 0f;
                _isWaitingForPresentation = true;
                _hasGuideTravelOrigin = false;
                UpdateHint();
                return;
            }

            if (!CanShowAfterPresentation(Time.unscaledDeltaTime, entry.SafeDelaySeconds))
            {
                UpdateHint();
                return;
            }

            if (!CanShowAfterTravel(entry))
            {
                UpdateHint();
                return;
            }
            GuidePopupDataSO data = entry?.Popup;
            if (data == null)
            {
                _pendingGuides.Remove(entry);
                _hasGuideTravelOrigin = false;
                return;
            }

            if (GuidePopupRuntime.Open(data) == null)
            {
                UpdateHint();
                return;
            }

            ResetHint();
            _hasShownPopup = true;
            _secondsSinceLastPopup = 0f;
            ConsumeGuide(entry);
        }

        /// <summary>연출과 일시정지를 제외한 플레이 시간만 안내 간격으로 센다.</summary>
        private void AdvancePopupInterval(float deltaTime)
        {
            float interval = _config != null ? _config.MinimumPopupIntervalSeconds : 0f;
            if (!_hasShownPopup || _secondsSinceLastPopup >= interval || IsPresentationBusy()) return;
            _secondsSinceLastPopup += deltaTime;
        }

        /// <summary>
        /// 대기 순서에서 지금 띄울 수 있는 첫 안내를 찾는다. 최소 간격에 걸린 안내는 건너뛰어
        /// 간격과 무관한 안내를 막지 않는다. 없으면 -1.
        /// </summary>
        private int FindNextGuideIndex()
        {
            float interval = _config != null ? _config.MinimumPopupIntervalSeconds : 0f;
            bool isIntervalOpen = !_hasShownPopup || _secondsSinceLastPopup >= interval;
            for (int i = 0; i < _pendingGuides.Count; i++)
                if (!_pendingGuides[i].IsHint
                    && MatchesWorld(_pendingGuides[i])
                    && (isIntervalOpen || _pendingGuides[i].IgnoresMinimumInterval)
                    && !IsWaitingForSkillPointHolder(_pendingGuides[i]))
                    return i;
            return -1;
        }

        private bool MatchesWorld(FirstTimeGuideEntry entry) =>
            string.IsNullOrEmpty(entry.WorldMapId) || entry.WorldMapId == _sceneManager?.WorldMapRootId;

        private void UpdateContextGuides()
        {
            var player = _party?.ActiveCharacter;
            if (player == null || _sceneManager?.IsLoading == true || _config?.Entries == null)
                return;

            foreach (var entry in _config.Entries)
            {
                if (entry?.IsValid != true || entry.MilestoneEvent != GameMilestoneEvent.Unspecified
                    || !MatchesWorld(entry) || _shownGuideIds.Contains(entry.GuideId))
                    continue;

                if (entry.EquipItemId > 0 && _inventory?.IsEquippedItem(entry.EquipItemId) == true)
                {
                    ConsumeGuide(entry);
                    continue;
                }

                if (IsGuideContextActive(entry, player.transform.position))
                    EnqueueOnce(entry);
                else
                    _pendingGuides.Remove(entry);
            }
        }

        private bool IsGuideContextActive(FirstTimeGuideEntry entry, Vector3 playerPosition)
        {
            var controller = _party?.ActiveCharacter?.PlayerController;
            if (entry.CompletedBy == GameMilestoneEvent.SwamFast && controller?.IsSwimming != true)
                return false;
            if (entry.MinimumDiveWaterDepth > 0f
                && (controller?.CurrentState is not PlayerSwimState swim
                    || !swim.CanPracticeDive(entry.MinimumDiveWaterDepth)))
                return false;
            if (!string.IsNullOrEmpty(entry.BlockedByFlag) && Svc.Flags?.GetFlag(entry.BlockedByFlag) == true)
                return false;
            if (!string.IsNullOrEmpty(entry.NearMarkerId)
                && (!MinimapMarkerRegistry.TryGet(entry.NearMarkerId, out var marker) || marker == null
                    || (marker.WorldPosition - playerPosition).sqrMagnitude > entry.NearMarkerRadius * entry.NearMarkerRadius))
                return false;
            if (entry.EquipItemId > 0 && (_inventory?.GetItemCount(entry.EquipItemId) ?? 0) < 1)
                return false;
            if (entry.ThreatMotion.IsValid && !HasApproachingAttack(entry, playerPosition))
                return false;
            if (entry.CompletedBy == GameMilestoneEvent.Guarded
                && _party?.ActiveCharacter?.CanPlayGuardMotion() != true)
                return false;
            if (entry.CompletedBy == GameMilestoneEvent.SwappedCharacter && _party?.BattleOrder?.Count < 2)
                return false;
            if (entry.CompletedBy == GameMilestoneEvent.FlewWithGlider
                && (Svc.Inventory?.EquippedGliderProfile?.HasValidValues != true
                    || _party?.ActiveCharacter?.PlayerController?.GliderBinding?.CanUse != true))
                return false;
            if (entry.Quest == null)
                return entry.EquipItemId > 0 || entry.MinimumDiveWaterDepth > 0f;

            string questId = entry.Quest.questId;
            if (entry.AfterQuestCompleted)
                return _quests.GetQuestStatus(questId) == QuestStatus.Completed;
            var runtime = _quests.GetActiveQuestRuntime(questId);
            if (runtime == null)
                return entry.RecipeId > 0 && _quests.GetQuestStatus(questId) != QuestStatus.Completed
                    && IsRecipeReady(entry.RecipeId);
            if (entry.RequiresTracking && _quests.TrackedQuestId != questId)
                return false;
            if (string.IsNullOrEmpty(entry.ActiveObjective))
                return true;
            foreach (var objective in runtime.QuestSO.objectives)
                if (objective.objectiveId == entry.ActiveObjective)
                    return runtime.IsObjectiveVisible(objective) && !runtime.IsObjectiveComplete(objective);
            return false;
        }

        private bool HasApproachingAttack(FirstTimeGuideEntry entry, Vector3 playerPosition)
        {
            if (_party?.ActiveCharacter is not ICombatAffiliationView player) return false;
            var actors = _actors?.AllActors;
            for (int i = 0; actors != null && i < actors.Count; i++)
                if (actors[i] is MonsterActor enemy && enemy != null && CombatRelationUtility.CanTarget(player, enemy)
                    && enemy.Combat is { CurrentSkill: { } attack } combat
                    && attack.motionKey.Equals(entry.ThreatMotion)
                    && combat.TryGetSwapEvadeThreat(playerPosition, entry.ThreatLeadSeconds, 0f, 0f, out var threat)
                    && !threat.IsCollisionActive)
                    return true;
            return false;
        }

        private bool IsRecipeReady(int recipeId)
        {
            // 재료 계산은 매 프레임 하지 않는다.
            float now = Time.unscaledTime;
            if (_recipeChecks.TryGetValue(recipeId, out var previous) && now < previous.NextCheck)
                return previous.Ready;
            bool ready = _recipes?.CanCraft(recipeId) == true;
            _recipeChecks[recipeId] = (now + 0.25f, ready);
            return ready;
        }

        private void HandleCraftingCompleted(int recipeId, int quantity)
        {
            if (_config?.Entries == null || quantity <= 0) return;
            foreach (var entry in _config.Entries)
                if (entry?.RecipeId > 0)
                    ConsumeGuide(entry);
        }

        private void UpdateHint()
        {
            var player = _party?.ActiveCharacter;
            if (player == null || !player.IsAlive() || IsPresentationBusy()
                || Svc.Input?.CurrentLayer != InputLayer.Level_0)
            {
                ResetHint();
                return;
            }

            for (int i = 0; i < _pendingGuides.Count; i++)
            {
                var entry = _pendingGuides[i];
                if (!entry.IsHint || !MatchesWorld(entry) || (player.IsInCombat && !entry.AllowHintInCombat))
                    continue;
                if (!CanShowHintAtInterval(entry))
                    continue;

                if (!ReferenceEquals(entry, _hintCandidate))
                {
                    ResetHint();
                    _hintCandidate = entry;
                }
                float delay = entry.ThreatMotion.IsValid
                    ? entry.SafeDelaySeconds
                    : Mathf.Max(SettleSeconds, entry.SafeDelaySeconds);
                if (_hintIdleSeconds < delay)
                    _hintIdleSeconds += Time.unscaledDeltaTime;
                if (_hintIdleSeconds >= delay && GuidePopupRuntime.SetHint(entry))
                {
                    if (!ReferenceEquals(entry, _lastShownHint))
                    {
                        _lastShownHint = entry;
                        _secondsSinceLastHint = 0f;
                    }
                }
                return;
            }
            ResetHint();
        }

        private bool CanShowHintAtInterval(FirstTimeGuideEntry entry) =>
            _lastShownHint == null || ReferenceEquals(entry, _lastShownHint)
            || _secondsSinceLastHint >= _config.MinimumNewHintIntervalSeconds
            || (entry.ThreatMotion.IsValid && entry.Priority > _lastShownHint.Priority);

        private void AdvanceHintInterval(float deltaTime)
        {
            if (_lastShownHint == null || _config == null || IsPresentationBusy()) return;
            bool inCombat = _party?.ActiveCharacter?.IsInCombat == true;
            if (_hintCombatWasActive && !inCombat)
                _secondsSinceLastHint = _config.MinimumNewHintIntervalSeconds;
            else if (_secondsSinceLastHint < _config.MinimumNewHintIntervalSeconds)
                _secondsSinceLastHint += deltaTime;
            _hintCombatWasActive = inCombat;
        }

        private void ResetHint()
        {
            _hintIdleSeconds = 0f;
            _hintCandidate = null;
            GuidePopupRuntime.SetHint(null);
        }

        // 포인트가 있는 동료로 바꾸기를 기다리는 안내가 뒤의 다른 안내를 막지 않게 한다.
        private bool IsWaitingForSkillPointHolder(FirstTimeGuideEntry entry) =>
            entry.MilestoneEvent == GameMilestoneEvent.FirstSkillPointsReady
            && _party != null && _party.ActiveCharacter != null
            && DecideSkillPointGuide(_party) == SkillPointGuideDecision.Wait;

        private static SkillPointGuideDecision DecideSkillPointGuide(PartyManager party)
        {
            s_skillPointMembers.Clear();
            IReadOnlyList<CharacterActorType> battle = party.BattleOrder;
            for (int i = 0; battle != null && i < battle.Count; i++)
                s_skillPointMembers.Add((party.GetAvailableSkillPoints(battle[i]), party.HasSpentSkillNodes(battle[i])));
            return SkillPointGuideRules.Decide(s_skillPointMembers,
                party.GetAvailableSkillPoints(party.ActiveCharacterType));
        }

        private static readonly List<(int availablePoints, bool hasSpent)> s_skillPointMembers = new();

        private void ResetPopupInterval()
        {
            _waitingEntry = null;
            _hasShownPopup = false;
            _secondsSinceLastPopup = 0f;
            _lastShownHint = null;
            _secondsSinceLastHint = 0f;
            _hintCombatWasActive = false;
        }

        private void ConsumeGuide(FirstTimeGuideEntry entry)
        {
            _pendingGuides.Remove(entry);
            _shownGuideIds.Add(entry.GuideId);
            _hasGuideTravelOrigin = false;
            _presentationIdleSeconds = 0f;
        }

        private bool CanShowAfterPresentation(float deltaTime, float safeDelaySeconds)
        {
            if (!_isWaitingForPresentation && safeDelaySeconds <= 0f) return true;

            // 연속 대화 사이의 빈 프레임만 보호하고, 일반 플레이에서 발생한 안내는 지연시키지 않는다.
            _presentationIdleSeconds += deltaTime;
            float delay = _isWaitingForPresentation ? Mathf.Max(SettleSeconds, safeDelaySeconds) : safeDelaySeconds;
            if (_presentationIdleSeconds < delay) return false;

            _isWaitingForPresentation = false;
            return true;
        }

        private bool CanShowAfterTravel(FirstTimeGuideEntry entry)
        {
            if (entry == null || entry.TravelDistanceBeforeShow <= 0f) return true;
            Transform player = Svc.ActorQuery?.PlayerTransform;
            if (player == null) return false;
            if (!_hasGuideTravelOrigin)
            {
                _guideTravelOrigin = player.position;
                _hasGuideTravelOrigin = true;
            }
            Vector3 offset = player.position - _guideTravelOrigin;
            offset.y = 0f;
            return offset.sqrMagnitude >= entry.TravelDistanceBeforeShow * entry.TravelDistanceBeforeShow;
        }

        private float SettleSeconds =>
            _config != null ? _config.PresentationSettleSeconds : 0f;

        /// <summary>가이드 팝업을 겹쳐 띄우면 안 되는 연출·정지 상태인지 판정한다.</summary>
        private static bool IsPresentationBusy()
        {
            if (SceneManager.Instance?.IsLoading == true)
                return true;
            if (GuidePopupRuntime.IsOpen())
                return true;
            if (Svc.Dialogue?.IsDialogueActive == true)
                return true;
            if (Svc.CinematicStage?.IsActive == true)
                return true;
            if (Svc.RecruitmentEncounters?.IsAnyEncounterInPresentation == true)
                return true;
            var input = Svc.Input;
            if (input != null && (input.CurrentLayer > InputLayer.Level_0 || input.IsPlayerActionInputSuppressed))
                return true;

            // 다른 팝업·메뉴가 이미 게임을 멈춘 상태라면 그 화면 위에 겹치지 않는다.
            return Svc.GameTime?.IsPaused == true;
        }

        public void OnFixedUpdate() { }
        public void OnLateUpdate() { }
        public void OnSceneChanged(string sceneType)
        {
            _hasGuideTravelOrigin = false;
            SubscribeConfiguredMilestones();
        }

        private void EnqueueOnce(FirstTimeGuideEntry entry)
        {
            if (entry?.IsValid != true
                || _shownGuideIds.Contains(entry.GuideId)
                || ContainsPending(entry.GuideId))
            {
                return;
            }

            int index = 0;
            while (index < _pendingGuides.Count && _pendingGuides[index].Priority >= entry.Priority)
                index++;
            _pendingGuides.Insert(index, entry);
            if (index == 0)
            {
                // 먼저 안내할 항목이 바뀌면 이전 항목의 이동 거리와 안정화 시간을 물려받지 않는다.
                _hasGuideTravelOrigin = false;
                _presentationIdleSeconds = 0f;
            }
        }

        private bool ContainsPending(string guideId)
        {
            foreach (FirstTimeGuideEntry pending in _pendingGuides)
            {
                if (string.Equals(
                        pending?.GuideId,
                        guideId,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public void ExportSaveData(GameSaveData saveData)
        {
            saveData.firstTimeGuide ??= new FirstTimeGuideSaveData();
            saveData.firstTimeGuide.shownGuideIds =
                new List<string>(_shownGuideIds);
            saveData.firstTimeGuide.pendingGuideIds = new List<string>();
            foreach (var entry in _pendingGuides)
                saveData.firstTimeGuide.pendingGuideIds.Add(entry.GuideId);
        }

        public void ImportSaveData(GameSaveData saveData)
        {
            ResetHint();
            _recipeChecks.Clear();
            _pendingGuides.Clear();
            _shownGuideIds.Clear();
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = false;
            _hasGuideTravelOrigin = false;
            ResetPopupInterval();
            FirstTimeGuideSaveData data = saveData?.firstTimeGuide;
            if (data?.shownGuideIds is { Count: > 0 })
            {
                for (int i = 0; i < data.shownGuideIds.Count; i++)
                {
                    string guideId = data.shownGuideIds[i]?.Trim();
                    if (!string.IsNullOrEmpty(guideId))
                        _shownGuideIds.Add(guideId);
                }
            }

            else
            {
                // 구 세이브의 개별 bool을 안정 ID 목록으로 1회 호환한다.
                if (data?.combatGuideShown == true)
                    _shownGuideIds.Add(LegacyCombatGuideId);
                if (data?.companionGuideShown == true)
                    _shownGuideIds.Add(LegacyCompanionGuideId);
                if (data?.equipmentGuideShown == true)
                    _shownGuideIds.Add(LegacyEquipmentGuideId);
            }
            if (data?.pendingGuideIds != null && _config?.Entries != null)
                foreach (string guideId in data.pendingGuideIds)
                    foreach (var entry in _config.Entries)
                        if (entry != null && entry.GuideId == guideId)
                        {
                            EnqueueOnce(entry);
                            break;
                        }
        }

        public void ResetForNewGame()
        {
            ResetHint();
            _recipeChecks.Clear();
            ResetPopupInterval();
            _pendingGuides.Clear();
            _shownGuideIds.Clear();
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = false;
            _hasGuideTravelOrigin = false;
        }
    }
}
