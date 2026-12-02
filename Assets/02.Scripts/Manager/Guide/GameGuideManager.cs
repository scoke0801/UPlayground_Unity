using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Event;
using UPlayGround.Data.Save;
using UPlayGround.Data.UI;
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
        private float _presentationIdleSeconds;
        private bool _isWaitingForPresentation;
        private Vector3 _guideTravelOrigin;
        private bool _hasGuideTravelOrigin;

        public void Init()
        {
            SaveManager.Instance.RegisterSaveable(this);
        }

        public void AfterInit()
        {
            _config = QuestManager.Instance.FirstTimeGuideConfig;
            _events = EventManager.Instance;
            _sceneManager = SceneManager.Instance;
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
                if (entry?.IsValid == true
                    && observed.Add(entry.MilestoneEvent))
                {
                    Observe(entry.MilestoneEvent);
                }
            }
        }

        public void Dispose()
        {
            if (_sceneManager != null) _sceneManager.OnLoadStarted -= HandleSceneLoadStarted;
            _sceneManager = null;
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
                _presentationIdleSeconds = 0f;
                _isWaitingForPresentation = false;
                _hasGuideTravelOrigin = false;
                return;
            }
            if (_pendingGuides.Count == 0)
                return;

            FirstTimeGuideEntry entry = _pendingGuides[0];
            bool teachesSkillPoints = entry.MilestoneEvent == GameMilestoneEvent.FirstSkillPointsReady;
            PartyManager party = PartyManager.Instance;
            if (teachesSkillPoints && (party == null || party.ActiveCharacter == null))
                return;

            if (teachesSkillPoints && (party.HasSpentSkillNodes(party.ActiveCharacterType)
                || party.GetAvailableSkillPoints(party.ActiveCharacterType) == 0))
            {
                ConsumeGuide(entry);
                return;
            }

            // 이정표는 대화·연출 도중에도 발행되므로, 연출이 끝날 때까지 출력을 미룬다.
            // (예: 영입 커밋은 필수 대화와 후속 대화 사이에서 CharacterUnlocked를 보낸다)
            if (IsPresentationBusy() || (teachesSkillPoints &&
                (party.ActiveCharacter.IsInCombat || !party.ActiveCharacter.IsAlive())))
            {
                _presentationIdleSeconds = 0f;
                _isWaitingForPresentation = true;
                _hasGuideTravelOrigin = false;
                return;
            }

            if (!CanShowAfterPresentation(Time.unscaledDeltaTime, entry.SafeDelaySeconds))
                return;

            if (!CanShowAfterTravel(entry)) return;
            GuidePopupDataSO data = entry?.Popup;
            if (data == null)
            {
                _pendingGuides.RemoveAt(0);
                _hasGuideTravelOrigin = false;
                return;
            }

            if (GuidePopupRuntime.Open(data) == null)
                return;

            ConsumeGuide(entry);
        }

        private void ConsumeGuide(FirstTimeGuideEntry entry)
        {
            _pendingGuides.RemoveAt(0);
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
            _pendingGuides.Clear();
            _shownGuideIds.Clear();
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = false;
            _hasGuideTravelOrigin = false;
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
            _pendingGuides.Clear();
            _shownGuideIds.Clear();
            _presentationIdleSeconds = 0f;
            _isWaitingForPresentation = false;
            _hasGuideTravelOrigin = false;
        }
    }
}
