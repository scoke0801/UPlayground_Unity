using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.Ability.Core;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Path;
using UPlayGround.Data.Party;
using UPlayGround.Data.Save;
using UPlayGround.Data.Stat;
using UPlayGround.InputDefine;
using UPlayGround.Core.Party;
using UPlayGround.Manager.World;

namespace UPlayGround.Manager
{
    /// <summary>
    /// 파티 캐릭터 교체 시스템 매니저 (단일 PlayerActor + Model 교체 방식).
    ///
    /// 보유(Roster)와 출전(BattleOrder) 분리 — docs/party-formation-system.md 참조.
    /// - Roster: 보유 전체 (상한 없음). 처치 보상으로 추가됨.
    /// - BattleOrder: 출전 슬롯 (최대 maxBattleSize). Swap 입력의 대상.
    /// - ActiveIndex: BattleOrder 기준.
    ///
    /// 교체 규칙
    /// - 쿨다운 중 입력 버퍼에 보관, 쿨다운 해제 즉시 실행
    /// - 대기 캐릭터 HP 0이면 교체 불가
    /// - Death / Grabbed 상태에서는 교체 불가
    /// - 교체 어시스트: PerfectDodgeWindow 중 교체 성공 시 incoming 캐릭터 공격 자동 발동
    /// </summary>
    public partial class PartyManager : BaseManager<PartyManager>, IManager, ISaveable, IAsyncInitializableManager,
        UPlayGround.UI.IUIPartyService,
        IUpdatableManager, IPartyService, IPassiveModifierReader
    {
        private PartyConfigSO          _config;
        private PlayerActor            _player;
        private PlayerSwapBehaviour    _playerSwap;
        private readonly PartyRosterService<CharacterActorType> _rosterService = new();
        private List<CharacterActorType> _roster => _rosterService.MutableRoster;
        private List<CharacterActorType> _battleOrder => _rosterService.MutableBattleOrder;
        private readonly Dictionary<CharacterActorType, PartyMemberGrowthSO> _growthLookup = new();
        private readonly Dictionary<CharacterActorType, int> _levels = new();
        // 현재 레벨 내 누적 경험치 (다음 레벨까지의 진행분). 레벨업 시 차감 후 캐리오버.
        private readonly Dictionary<CharacterActorType, long> _exp = new();
        // growth.levelCurve가 없을 때 사용하는 폴백 곡선 파라미터.
        private const int   DefaultCurveBaseExp  = 100;
        private const float DefaultCurveExponent = 1.5f;
        // 파티 구성(BuildPartyFromScene → _player 준비) 전에 LoadGame()이 호출되면 보관했다가
        // 구성 완료 후 적용한다. (InventoryManager/RecipeManager/QuestManager와 동일 패턴)
        private PartySaveData _pendingPartyLoad;
        private readonly Dictionary<CharacterActorType, float> _swapCooldownEndTimes = new();
        // 타이틀 캐릭터 선택 결과. Loading 씬을 지나 실제 PlayerActor가 준비될 때까지 유지한다.
        private CharacterActorType _newGameStartingCharacter = CharacterActorType.None;
        private IReadOnlyList<string> _newGameStartingSkillNodeIds;
        // 새 게임에서 실제 적용된 캐릭터. 활성 캐릭터 교체와 무관한 서사 시점 식별자다.
        private CharacterActorType _storyProtagonistType = CharacterActorType.None;
        private int _storyProtagonistPresentationHolds;
        private CharacterActorType _storyProtagonistRestoreType = CharacterActorType.None;
        private PlayerSwapBehaviour _storyProtagonistPresentationSwap;
        // 최초 새 게임 선택 또는 세이브 복원 이후에는 씬 전환 시 PartyConfig로 재시딩하지 않는다.
        private bool _hasRuntimePartyComposition;
        private int                    _activeIndex  = 0;
        private int                    _maxBattleSize = 4;
        private bool                   _isSwapping   = false;
        private PlayerCombat           _subscribedCombat;
        private readonly Collider[]    _swapEvadeOverlapBuffer = new Collider[128];
        private readonly HashSet<MonsterActor> _swapEvadeEvaluatedMonsters = new();

        [SerializeField] private float _swapCooldown = 0.5f;
        [SerializeField] private float _partySkillGaugeChargePerPlayerHit = 5f;
        
        // 교대 키는 조작 캐릭터를 포함한 편성 순서다.
        private static readonly (string Action, int BattleIndex)[] SwapInputs =
        {
            (PlayerAction.CharacterSwap_1, 0),
            (PlayerAction.CharacterSwap_2, 1),
            (PlayerAction.CharacterSwap_3, 2),
            (PlayerAction.CharacterSwap_4, 3),
        };
        
        public event Action<PlayerActor, PlayerActor> OnSwapStarted;
        public event Action<PlayerActor>              OnSwapCompleted;
        public event Action<CharacterActorType>       OnCharacterUnlocked;
        public event Action                           OnRosterChanged;
        public event Action                           OnBattleOrderChanged;
        public event Action<CharacterActorType>       OnPartyProgressionChanged;
        public event Action<CharacterActorType, long, long> OnExpChanged;  // (type, currentExp, requiredExp)
        public event Action<CharacterActorType, int>        OnLevelUp;     // (type, newLevel)
        public event Action<CharacterActorType, float, float> OnPartySkillGaugeChanged;
        public event Action<CharacterActorType, float, float> OnConcertoChanged;
        public event Action<CharacterActorType, float, float> OnSwapCooldownChanged;
        public event Action                           OnPartyHealthRefreshed;   // HUD 벤치 엔트리 일괄 갱신 신호

        public PlayerActor               ActiveCharacter     => _player;
        public bool                      HasPendingSceneRestore => _pendingPartyLoad != null;
        public CharacterActorType        ActiveCharacterType => _player != null
            ? _playerSwap != null ? _playerSwap.ActiveCharacterType : _player.CharacterType
            : CharacterActorType.None;
        public float EnemyHealthScale => 1f + Mathf.Max(0, _battleOrder.Count - 1)
            * (_config?.companions?.enemyHealthPerMember ?? 0f);
        public int SpreadFromMonsterCount => _config?.companions?.spreadFrom ?? 0;
        public float TargetSpreadPenalty => _config?.companions?.spreadPenalty ?? 0f;
        public CharacterActorType        StoryProtagonistType =>
            _storyProtagonistType != CharacterActorType.None
                ? _storyProtagonistType
                : _newGameStartingCharacter;
        public int                       ActiveIndex         => _activeIndex;
        public int                       MaxBattleSize       => _maxBattleSize;
        public IReadOnlyList<CharacterActorType> Roster      => _roster;
        public IReadOnlyList<CharacterActorType> BattleOrder => _battleOrder;
        public float                     SwapCooldownDuration => Mathf.Max(0f, _swapCooldown);
        public float                     SwapCooldownRemaining => GetSwapCooldownRemaining(ActiveCharacterType);
        public float                     SwapCooldownRatio => SwapCooldownDuration > 0f ? SwapCooldownRemaining / SwapCooldownDuration : 0f;
        public bool                      IsSwapOnCooldown => HasAnySwapCooldown();
        public bool                      EnableSwapEvade => _config == null || _config.enableSwapEvade;
        public float                     SwapEvadeWindowBeforeHit => _config != null ? Mathf.Max(0f, _config.swapEvadeWindowBeforeHit) : 0.25f;
        public float                     SwapEvadeGraceAfterHitStart => _config != null ? Mathf.Max(0f, _config.swapEvadeGraceAfterHitStart) : 0.08f;
        public float                     SwapEvadeIFrameDuration => _config != null ? Mathf.Max(0f, _config.swapEvadeIFrameDuration) : 0.35f;
        public float                     SwapEvadeCounterInputWindow => _config != null ? Mathf.Max(0f, _config.swapEvadeCounterInputWindow) : 0.45f;
        public float                     SwapEvadeThreatSearchRange => _config != null && _config.swapEvadeThreatSearchRange > 0f
            ? _config.swapEvadeThreatSearchRange
            : (_config != null ? Mathf.Max(0f, _config.defaultEntryAttackRange) : 6f);
        public float                     SwapEvadeThreatRadiusPadding => _config != null ? Mathf.Max(0f, _config.swapEvadeThreatRadiusPadding) : 0.5f;
        public LayerMask                 SwapEvadeThreatLayer => _config != null ? _config.swapEvadeThreatLayer : ~0;
        public bool                      SwapEvadeEnableHitStop => _config == null || _config.swapEvadeEnableHitStop;
        public float                     SwapEvadeHitStopDuration => _config != null ? Mathf.Max(0f, _config.swapEvadeHitStopDuration) : 0.06f;
        public float                     SwapEvadeHitStopTimeScale => _config != null ? Mathf.Clamp(_config.swapEvadeHitStopTimeScale, 0.01f, 1f) : 0.08f;
        public CameraShakeIdType         SwapEvadeCameraShakeKey => _config != null ? _config.swapEvadeCameraShakeKey : CameraShakeIdType.LiteHit;
        public string                    SwapEvadeFxKey => _config != null ? _config.swapEvadeFxKey : string.Empty;
        public ActorSocketType           SwapEvadeFxSocket => _config != null ? _config.swapEvadeFxSocket : ActorSocketType.Center;
        public Vector3                   SwapEvadeFxOffset => _config != null ? _config.swapEvadeFxOffset : Vector3.zero;
        public bool                      SwapEvadeCompleteDangerRing => _config == null || _config.swapEvadeCompleteDangerRing;
        public bool                      SwapEvadeSpawnDodgeVitalOrb => _config != null && _config.swapEvadeSpawnDodgeVitalOrb;
        public bool                      EnableResidualAttackOnSwap => _config == null || _config.enableResidualAttackOnSwap;
        public float                     ResidualAttackMaxLifetime => _config != null ? Mathf.Max(0.1f, _config.residualAttackMaxLifetime) : 2.4f;
        public float                     ResidualAttackMinVisibleLifetime => _config != null ? Mathf.Max(0f, _config.residualAttackMinVisibleLifetime) : 0.45f;
        public float                     ResidualAttackFadeOutDuration => _config != null ? Mathf.Max(0f, _config.residualAttackFadeOutDuration) : 0.55f;
        public Color                     ResidualAttackDissolveColor => _config != null ? _config.residualAttackDissolveColor : Color.white;
        public Texture                   ResidualAttackDissolveNoiseMask => _config != null ? _config.residualAttackDissolveNoiseMask : null;
        public float                     ResidualAttackDissolveNoiseStrength => _config != null ? Mathf.Max(0f, _config.residualAttackDissolveNoiseStrength) : 0.1f;
        public Vector4                   ResidualAttackDissolveNoiseScrollRotate => _config != null ? _config.residualAttackDissolveNoiseScrollRotate : Vector4.zero;
        public bool                      ResidualAttackAllowHitStop => _config == null || _config.residualAttackAllowHitStop;
        public bool                      ResidualAttackUseRootMotion => _config != null && _config.residualAttackUseRootMotion;
        public float                     ResidualAttackRootMotionMaxDistance => _config != null ? Mathf.Max(0f, _config.residualAttackRootMotionMaxDistance) : 2.5f;
        public LayerMask                 ResidualAttackRootMotionBlocker => _config != null ? _config.residualAttackRootMotionBlocker : 0;
        public int                       ResidualAttackMaxCount => _config != null ? Mathf.Max(1, _config.residualAttackMaxCount) : 1;
        public bool                      ResidualAttackReturnToSameCharacterRunner => _config == null || _config.residualAttackReturnToSameCharacterRunner;
        public float                     ResidualAttackReturnPositionMaxAge => _config != null ? Mathf.Max(0f, _config.residualAttackReturnPositionMaxAge) : 2.4f;
        public float                     ResidualAttackFeedbackMinInterval => _config != null ? Mathf.Max(0f, _config.residualAttackFeedbackMinInterval) : 0.08f;
        public float                     ResidualAttackHitStopDuration => _config != null ? Mathf.Max(0f, _config.residualAttackHitStopDuration) : 0.04f;
        public float                     ResidualAttackHitStopTimeScale => _config != null ? Mathf.Clamp(_config.residualAttackHitStopTimeScale, 0.01f, 1f) : 0.2f;
        public bool                      ResidualAttackShowCharacterOnDamageFloater => _config != null && _config.residualAttackShowCharacterOnDamageFloater;
        public bool                      PreserveComboStatePerCharacter => _config == null || _config.preserveComboStatePerCharacter;
        public UPlayGround.Data.Combat.PlayerExecutionPolicySO ExecutionPolicy => _config?.executionPolicy;
        public float                     ComboStateMaxCarryTime => _config != null ? Mathf.Max(0f, _config.comboStateMaxCarryTime) : 1.8f;

        public PartyMemberDataSO PartyMemberDataSO => _config?.partyMemberData;
        public CombatElement GetCombatElement(CharacterActorType type) =>
            _config?.partyMemberData != null
                ? _config.partyMemberData.GetCombatElement(type)
                : CombatElement.None;
        public GameplayAbilitySO GetElementalImbueAbility(CharacterActorType type) =>
            _config?.GetElementalImbueAbility(GetCombatElement(type));

        public CharacterPassiveSetSO GetPassiveSet(CharacterActorType type)
            => _config?.characterPassiveDatabase != null
                ? _config.characterPassiveDatabase.Get(type)
                : null;

        public float GetActiveMultiplier(PassiveModifierType type)
            => GetCharacterMultiplier(ActiveCharacterType, type);

        public float GetActiveSkillCooldownMultiplier(PlayerSkillSlot slot)
            => PassiveModifierCalculator.CalculateMultiplier(
                GetAllPassives(ActiveCharacterType),
                PassiveModifierType.SkillCooldownDuration,
                slot,
                PassiveScope.ActiveCharacter,
                PassiveScope.OwnerCharacter);

        public float GetCharacterMultiplier(
            CharacterActorType characterType,
            PassiveModifierType type)
            => PassiveModifierCalculator.CalculateMultiplier(
                GetAllPassives(characterType),
                type,
                null,
                PassiveScope.ActiveCharacter,
                PassiveScope.OwnerCharacter);

        public float GetBattlePartyMultiplier(PassiveModifierType type)
        {
            float resolved = 1f;
            bool preferLower = type == PassiveModifierType.CraftIngredientCost;
            for (int i = 0; i < _battleOrder.Count; i++)
            {
                float candidate = PassiveModifierCalculator.CalculateMultiplier(
                    GetAllPassives(_battleOrder[i]),
                    type,
                    null,
                    PassiveScope.BattlePartyHighest);
                resolved = preferLower
                    ? Mathf.Min(resolved, candidate)
                    : Mathf.Max(resolved, candidate);
            }
            return Mathf.Max(0f, resolved);
        }
        
        private const string AddressableKey = "PartyConfig";

        // ─── IManager 구현 ────────────────────────────────────────────────

        public void Init()
        {
            UPlayGround.Components.MonsterBreakSignals.Exposed -= OnPartyBreak;
            UPlayGround.Components.MonsterBreakSignals.Exposed += OnPartyBreak;
            RegisterSwapInputs();
            _skillProgression.OnSkillProgressChanged += HandleSkillProgressChanged;
            SaveManager.Instance.RegisterSaveable(this);
        }

        public UniTask InitializeAsync(CancellationToken cancellationToken) =>
            LoadPartyConfigurationAsync(cancellationToken);

        private async UniTask LoadConfigSOAsync(CancellationToken cancellationToken)
        {
            try
            {
                _config = await AssetManager.Instance.LoadGlobalAsync<PartyConfigSO>(
                    AddressableKey,
                    nameof(PartyManager),
                    cancellationToken);

                _swapCooldown = Mathf.Max(0f, _config.swapCooldown);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogError($"[PartyManager] ConfigSO 로드 실패: {e.Message}");
                throw;
            }
        }

        public void AfterInit()
        {
            BeginScenePlayerPreparation();
        }

        public void Dispose()
        {
            UPlayGround.Components.MonsterBreakSignals.Exposed -= OnPartyBreak;
            ClearCompanions();
            DisposePlayerCharacterStreaming();
            ClearStoryProtagonistPresentationState();
            SwapResidualAttackRunner.CancelAll();
            UnsubscribeCombatEvents();
            UnregisterSwapInputs();
            _roster.Clear();
            _battleOrder.Clear();
            _growthLookup.Clear();
            _levels.Clear();
            _exp.Clear();
            _swapCooldownEndTimes.Clear();
            _pendingPartyLoad = null;
            _newGameStartingCharacter = CharacterActorType.None;
            _newGameStartingSkillNodeIds = null;
            _storyProtagonistType = CharacterActorType.None;
            _hasRuntimePartyComposition = false;
            _skillProgression.OnSkillProgressChanged -= HandleSkillProgressChanged;
            _skillProgression.Clear();
            _passiveCalculationBuffer.Clear();
            _passiveCalculationSeen.Clear();

            _config = null;
        }

        public void OnUpdate()
        {
            UpdateCompanions();
            UpdateRecovery();
            AdvanceUltimateChain();
            if (!CanSwap()) return;

            var buffer = InputManager.Instance?.InputBuffer;
            if (buffer == null) return;
            
            foreach (var input in SwapInputs)
            {
                if (!buffer.HasInput(input.Action))
                    continue;

                buffer.ConsumeInput(input.Action);
                RequestSwapTo(input.BattleIndex);
                break;
            }
        }

        public void OnFixedUpdate() { }
        public void OnLateUpdate()  { }

        public void OnSceneChanged(string sceneType)
        {
            ClearCompanions();
            ClearStoryProtagonistPresentationState();
            SwapResidualAttackRunner.CancelAll();
            UnsubscribeCombatEvents();
            BeginScenePlayerPreparation();
        }

        // ─── 교체 요청 ────────────────────────────────────────────────────

        public bool RequestSwapTo(int targetIndex)
        {
            if (!CanSwapTo(targetIndex))                               return false;
            if (targetIndex == _activeIndex)                           return false;
            if (targetIndex < 0 || targetIndex >= _battleOrder.Count) return false;

            var targetType = _battleOrder[targetIndex];
            var previousType = ActiveCharacterType;

            if (_player.GetHealthForCharacter(targetType) <= 0f)      return false;

            bool wasDown = !_player.IsAlive();
            EnemyAttackThreat swapEvadeThreat = default;
            bool isSwapEvade = !wasDown && TryEvaluateSwapEvade(out swapEvadeThreat);
            _companions.TryGetValue(targetType, out var incoming);
            bool exchange = incoming != null && incoming.CanExchange();
            var outgoing = new Pose(_player.transform.position, _player.transform.rotation);
            bool isAssist = !wasDown && exchange && !isSwapEvade && _player.GetCombat()?.IsPerfectDodgeWindow == true;

            var swap = _player.GetComponent<PlayerSwapBehaviour>();
            if (swap == null) return false;
            CharacterModelData targetModel = swap.GetModelData(targetType);
            bool hasSwapSpecialAbility = _player.HasSwapSpecialAbilityForCharacter(targetType);
            bool isSwapSpecialReady = PartyConcertoPolicy.CanTriggerSwapSpecial(
                _player.GetConcertoForCharacter(targetType),
                _player.GetMaxConcertoForCharacter(targetType),
                hasSwapSpecialAbility,
                isSwapEvade || isAssist);

            _isSwapping = true;
            OnSwapStarted?.Invoke(_player, _player);

            if (incoming != null) incoming.StoreForSwap();
            if (!swap.SwapTo(targetType, !wasDown, !wasDown))
            {
                _isSwapping = false;
                return false;
            }

            if (exchange)
            {
                var into = incoming.transform;
                var motor = _player.ActorController?.Motor;
                if (motor != null) motor.SetPositionAndRotation(into.position, into.rotation);
                else _player.transform.SetPositionAndRotation(into.position, into.rotation);
            }
            ReleaseCompanion(targetType);
            _handoffs[previousType] = outgoing;
            bool isSwapSpecial = false;
            bool isEntryAttack = false;
            if (wasDown)
            {
                SwapResidualAttackRunner.CancelRunnersForCharacter(targetType);
                _player.PlayerController.TransitionToState(UPlayGround.State.ActorStateId.Idle);
            }
            else if (isSwapEvade)
            {
                _player.BeginSwapEvadeIFrame(SwapEvadeIFrameDuration);
                _player.QueueSwapEvade(swapEvadeThreat.Source, SwapEvadeCounterInputWindow);
                if (SwapEvadeCompleteDangerRing)
                    swapEvadeThreat.Combat?.CompleteDangerRing();
            }
            else if (isAssist)
            {
                // §4.3 어시스트 스왑 → 패리 윈도우 우선. 창 내 적 공격은 패리로 처리되고,
                // 비소비 만료 시 기존 어시스트 즉시공격으로 폴백한다.
                _player.OpenAssistParryAndQueueFallback();
            }
            else
            {
                if (isSwapSpecialReady)
                {
                    isSwapSpecial = _player.TryStartSwapSpecialAttack();
                    if (isSwapSpecial)
                    {
                        if (!_player.ConsumeFullConcertoForCharacter(targetType))
                        {
                            Debug.LogError(
                                $"[PartyManager] {targetType} 교체 특수 공격은 시작됐지만 협주 게이지 소모에 실패했습니다.");
                        }
                        OnConcertoChanged?.Invoke(
                            targetType,
                            _player.GetConcertoForCharacter(targetType),
                            _player.GetMaxConcertoForCharacter(targetType));
                    }
                }

                if (!isSwapSpecial
                    && TryFindEntryAttackTarget(targetModel, out var entryTarget))
                {
                    _player.QueueEntryAttack(entryTarget);
                    isEntryAttack = true;
                }
            }

            _activeIndex  = targetIndex;
            RecordSwapCooldown(previousType);
            _isSwapping   = false;

            Svc.EventPublisher?.Send(GameMilestoneEvent.SwappedCharacter);
            NotifyActivePlayerChanged();
            OnSwapCompleted?.Invoke(_player);

            string tag = isSwapSpecial ? " [특수공격]" : (isSwapEvade ? " [스왑회피]" : (isAssist ? " [어시스트]" : (isEntryAttack ? " [등장공격]" : "")));
            Debug.Log($"[PartyManager] 교체 → {targetType}{tag}");
            return true;
        }

        private bool TryEvaluateSwapEvade(out EnemyAttackThreat bestThreat)
        {
            bestThreat = default;
            if (!EnableSwapEvade || _player == null) return false;

            // 위협 탐색 규칙은 대시 회피(PlayerDashState)와 공유한다.
            return EnemyThreatScanner.TryFindBestThreat(
                _player.transform.position,
                SwapEvadeThreatSearchRange,
                SwapEvadeThreatLayer,
                SwapEvadeWindowBeforeHit,
                SwapEvadeGraceAfterHitStart,
                SwapEvadeThreatRadiusPadding,
                _swapEvadeOverlapBuffer,
                _swapEvadeEvaluatedMonsters,
                out bestThreat);
        }

        /// <summary>
        /// 교체 직후 incoming 위치 반경 내에 살아있는 MonsterActor가 있는지 검사.
        /// CharacterModelData 우선, 없으면 PartyConfigSO 글로벌 폴백 사용.
        /// </summary>
        private bool TryFindEntryAttackTarget(CharacterModelData modelData, out MonsterActor nearest)
        {
            nearest = null;
            if (_player == null) return false;

            float     range  = _config != null ? _config.defaultEntryAttackRange : 6f;
            LayerMask layer  = _config != null ? _config.entryAttackTargetLayer  : ~0;
            LayerMask losBlk = _config != null ? _config.entryAttackLineOfSightBlocker : 0;
            bool      requireLos = false;

            PlayerCharacterDefinitionSO characterDefinition =
                modelData?.Definition
                ?? GetCharacterDefinition(modelData != null
                    ? modelData.characterType
                    : CharacterActorType.None);
            if (characterDefinition != null)
            {
                if (characterDefinition.entryAttackRange > 0f)
                    range = characterDefinition.entryAttackRange;
                requireLos =
                    characterDefinition.requireEntryAttackLineOfSight;
            }

            if (range <= 0f) return false;

            Vector3 origin = _player.transform.position;
            Collider[] hits = Physics.OverlapSphere(origin, range, layer);
            float bestSqr = float.MaxValue;

            for (int i = 0; i < hits.Length; ++i)
            {
                var monster = hits[i].GetComponentInParent<MonsterActor>();
                if (monster == null || !monster.IsAlive()) continue;

                if (requireLos && losBlk != 0)
                {
                    Vector3 to = monster.transform.position - origin;
                    if (Physics.Raycast(origin, to.normalized, to.magnitude, losBlk))
                        continue;
                }

                float sqr = (monster.transform.position - origin).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; nearest = monster; }
            }

            return nearest != null;
        }

        /// <summary>
        /// 처치 보상으로 보유(Roster)에 추가한다.
        /// BattleOrder가 가득 차지 않았으면 자동 편입.
        /// 이미 보유 중이거나 PlayerSwapBehaviour에 모델이 없으면 무시.
        /// </summary>
        /// <returns>BattleOrder 에 자동 편입되었는지 여부.</returns>
        public bool UnlockCharacter(CharacterActorType type)
        {
            CharacterUnlockResult result = EnsureCharacterUnlocked(type);
            return result is CharacterUnlockResult.AddedToBattle
                or CharacterUnlockResult.PreparingBattle
                or CharacterUnlockResult.AddedToRoster;
        }

        public bool IsCharacterUnlocked(CharacterActorType type) =>
            type != CharacterActorType.None && _roster.Contains(type);

        /// <summary>로스터 영입과 출전 편입 결과를 분리해 멱등 영입 커밋에 사용한다.</summary>
        public CharacterUnlockResult EnsureCharacterUnlocked(CharacterActorType type)
        {
            if (type == CharacterActorType.None)
                return CharacterUnlockResult.InvalidCharacter;
            if (_roster.Contains(type))
                return CharacterUnlockResult.AlreadyOwned;
            if (_player == null || _characterCatalog == null)
                return CharacterUnlockResult.ServiceNotReady;
            if (!_characterCatalog.TryGetDefinitionAddress(type, out _))
            {
                Debug.LogWarning(
                    $"[PartyManager] UnlockCharacter: {type} 정의가 카탈로그에 없습니다.");
                return CharacterUnlockResult.MissingModel;
            }

            _rosterService.AddToRoster(type);
            InitializeLevelIfMissing(type);
            // 출전 합류 의도를 먼저 확정해야 모델 로딩 중 저장·씬 전환에도 편성이 보존된다.
            bool prepareForBattle = _rosterService.AddToBattle(type, _maxBattleSize);
            OnRosterChanged?.Invoke();
            OnCharacterUnlocked?.Invoke(type);
            EventManager.Instance?.Send(GameMilestoneEvent.CharacterUnlocked);
            OnPartyProgressionChanged?.Invoke(type);
            Debug.Log($"[PartyManager] {type} 보유 합류!");

            CompleteCharacterUnlockAsync(type, prepareForBattle)
                .Forget(HandlePlayerPreparationException);
            if (prepareForBattle)
            {
                return CharacterUnlockResult.PreparingBattle;
            }

            return CharacterUnlockResult.AddedToRoster;
        }

        /// <summary>
        /// 파티 전원(액티브 + 벤치)을 풀 회복한다. 휴식지점(REST_POINT) 인터렉션 진입점.
        /// _roster 전체를 돌며, 액티브 타입은 HealCharacterToFull 내부 분기로 자동 처리된다.
        /// </summary>
        public void HealAllParty(bool reviveDowned)
        {
            if (_player == null) return;
            ResetRecovery();
            foreach (var type in _roster)              // Roster 전체 (출전+대기 보유 전원)
                _player.HealCharacterToFull(type, reviveDowned);
            OnPartyHealthRefreshed?.Invoke();
        }

        /// <summary>
        /// 보유한 캐릭터를 BattleOrder 빈 슬롯에 추가한다.
        /// </summary>
        public bool AddToBattle(CharacterActorType type)
        {
            if (type == CharacterActorType.None) return false;
            var requested = new[] { type };
            if (!ArePlayerModelsResident(requested)) return false;
            if (!_rosterService.AddToBattle(type, _maxBattleSize)) return false;
            OnBattleOrderChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// BattleOrder 에서 제거한다. 활성 캐릭터를 빼는 경우 살아있는 다른 출전 멤버로 활성 자동 보정.
        /// 마지막 살아있는 출전 슬롯은 빼지 못한다 (전투 가능 멤버가 남아있어야 함).
        /// </summary>
        public bool RemoveFromBattle(CharacterActorType type)
        {
            int slotIndex = _battleOrder.IndexOf(type);
            if (slotIndex < 0) return false;

            bool removingActive = (slotIndex == _activeIndex);

            if (removingActive)
            {
                int nextActive = FindNearestAliveBattleIndex(slotIndex, excludeIndex: slotIndex);
                if (nextActive < 0) return false;

                CharacterActorType nextType = _battleOrder[nextActive];
                if (!ApplyActiveSwitchInternal(nextType))
                {
                    return false;
                }

                _rosterService.RemoveFromBattle(type, out _);
                _activeIndex = _battleOrder.IndexOf(nextType);
            }
            else
            {
                _rosterService.RemoveFromBattle(type, out _);
                if (slotIndex < _activeIndex) _activeIndex--;
            }

            OnBattleOrderChanged?.Invoke();
            ReconcileResidentPlayerModels();
            return true;
        }

        /// <summary>
        /// BattleOrder 의 특정 슬롯을 다른 보유 캐릭터로 교체한다.
        /// 슬롯에 있던 캐릭터는 BattleOrder 에서만 빠지고 Roster 에는 유지된다.
        /// 활성 슬롯을 바꾸는 경우, 새 타입이 살아있어야만 허용된다.
        /// </summary>
        public bool ReplaceBattleSlot(int slotIndex, CharacterActorType type)
        {
            if (slotIndex < 0 || slotIndex >= _battleOrder.Count) return false;
            if (type == CharacterActorType.None)                  return false;
            if (!_roster.Contains(type))                          return false;
            if (_battleOrder[slotIndex] == type)                  return false;
            var requested = new[] { type };
            if (!ArePlayerModelsResident(requested))              return false;

            bool replacingActive = (slotIndex == _activeIndex);
            if (replacingActive && _player.GetHealthForCharacter(type) <= 0f) return false;

            if (!_rosterService.ReplaceBattleSlot(slotIndex, type, out int existingIndex))
                return false;

            if (!replacingActive && existingIndex == _activeIndex)
                _activeIndex = slotIndex;

            // 활성 슬롯의 캐릭터가 바뀐 경우 실제 모델 전환
            if (replacingActive)
            {
                ApplyActiveSwitchInternal(type);
            }

            OnBattleOrderChanged?.Invoke();
            ReconcileResidentPlayerModels();
            return true;
        }

        /// <summary>
        /// 편성 화면에서 BattleOrder 전체를 교체한다.
        /// 활성 캐릭터가 newOrder에 없으면 newOrder[0]으로 전환.
        /// </summary>
        public bool SetBattleOrder(IReadOnlyList<CharacterActorType> newOrder)
        {
            if (newOrder == null || newOrder.Count == 0) return false;
            if (!ArePlayerModelsResident(newOrder)) return false;

            CharacterActorType prevActive = ActiveCharacterType;
            if (!_rosterService.SetBattleOrder(newOrder, _maxBattleSize))
                return false;

            int newActiveIdx = _battleOrder.IndexOf(prevActive);
            if (newActiveIdx >= 0)
            {
                _activeIndex = newActiveIdx;
            }
            else
            {
                _activeIndex = 0;
                ApplyActiveSwitchInternal(_battleOrder[0]);
            }

            OnBattleOrderChanged?.Invoke();
            ReconcileResidentPlayerModels();
            return true;
        }

        /// <summary>
        /// 타이틀에서 선택한 캐릭터를 다음 새 게임 파티의 리더로 예약한다.
        /// 실제 PlayerActor 모델 검증과 파티 반영은 게임플레이 씬의 BuildPartyFromScene에서 수행한다.
        /// </summary>
        public void PrepareNewGameStartingCharacter(
            CharacterActorType type, IReadOnlyList<string> startingSkillNodeIds = null)
        {
            _newGameStartingCharacter = type;
            _newGameStartingSkillNodeIds = startingSkillNodeIds;
            if (type != CharacterActorType.None)
                Debug.Log($"[PartyManager] 새 게임 시작 캐릭터 예약: {type}");

            // 캐릭터 선택 화면 프리페치는 여기서만 해제한다: 취소 후 타이틀로
            // 돌아가면 재선택 시 재사용하도록 유지, 실제 게임 시작 확정 시에만 반환.
            ReleasePrefetchedCharacterPreviewModels();
        }

        /// <summary>
        /// Main 대화 동안 선택한 서사 주인공 외형을 표시하고, 마지막 임대 해제 시 원래 조작 외형을 복구한다.
        /// </summary>
        public IDisposable BeginStoryProtagonistPresentation()
        {
            if (_storyProtagonistPresentationHolds > 0)
            {
                _storyProtagonistPresentationHolds++;
                return new ActorRuntimeLease(ReleaseStoryProtagonistPresentation);
            }

            if (_player == null || _storyProtagonistType == CharacterActorType.None)
                return null;

            PlayerSwapBehaviour swap = _player.GetComponent<PlayerSwapBehaviour>();
            if (swap == null || swap.GetModelData(_storyProtagonistType) == null)
            {
                Debug.LogWarning(
                    $"[PartyManager] 대화 주인공 모델을 찾지 못해 현재 캐릭터로 연출합니다: {_storyProtagonistType}");
                return null;
            }

            CharacterActorType restoreType = swap.ActiveCharacterType;
            if (restoreType == CharacterActorType.None)
                return null;

            _storyProtagonistPresentationSwap = swap;
            _storyProtagonistRestoreType = restoreType;
            _storyProtagonistPresentationHolds = 1;

            if (restoreType != _storyProtagonistType
                && !swap.ShowForDialogue(_storyProtagonistType))
            {
                ClearStoryProtagonistPresentationState();
                return null;
            }

            return new ActorRuntimeLease(ReleaseStoryProtagonistPresentation);
        }

        private void ReleaseStoryProtagonistPresentation()
        {
            if (_storyProtagonistPresentationHolds <= 0)
                return;

            _storyProtagonistPresentationHolds--;
            if (_storyProtagonistPresentationHolds > 0)
                return;

            PlayerSwapBehaviour swap = _storyProtagonistPresentationSwap;
            CharacterActorType restoreType = _storyProtagonistRestoreType;
            ClearStoryProtagonistPresentationState();

            if (swap == null
                || restoreType == CharacterActorType.None
                || swap.ActiveCharacterType == restoreType)
            {
                return;
            }

            if (!swap.ShowForDialogue(restoreType))
            {
                Debug.LogWarning(
                    $"[PartyManager] 대화 종료 후 조작 캐릭터 외형 복구에 실패했습니다: {restoreType}");
            }
        }

        private void ClearStoryProtagonistPresentationState()
        {
            _storyProtagonistPresentationHolds = 0;
            _storyProtagonistRestoreType = CharacterActorType.None;
            _storyProtagonistPresentationSwap = null;
        }

        public bool HasAliveBattleMemberExceptActive()
            => _player != null
               && _battleOrder.Count >= 2
               && FindNearestAliveBattleIndex(_activeIndex, excludeIndex: _activeIndex) >= 0;

        public int GetLevel(CharacterActorType type)
        {
            if (type == CharacterActorType.None) return 0;
            if (_levels.TryGetValue(type, out int level)) return level;

            InitializeLevelIfMissing(type);
            return _levels.TryGetValue(type, out level) ? level : 1;
        }

        /// <summary>장착 변경으로 실효 Attribute가 바뀌었음을 UI와 런타임에 알린다.</summary>
        public void NotifyEquipmentStatsChanged(CharacterActorType type)
        {
            if (type != CharacterActorType.None)
                OnPartyProgressionChanged?.Invoke(type);
        }

        public bool SetLevelForDebug(CharacterActorType type, int level)
        {
            if (type == CharacterActorType.None) return false;

            int clamped = Mathf.Clamp(level, 1, LevelCapOf(type));
            _levels[type] = clamped;
            _exp[type]    = 0;
            _skillProgression.ReconcileLevel(type);

            OnExpChanged?.Invoke(type, 0, RequiredExpOf(type, clamped));
            OnLevelUp?.Invoke(type, clamped);
            OnPartyProgressionChanged?.Invoke(type);
            return true;
        }

        // ── 경험치 / 레벨업 ───────────────────────────────────────

        /// <summary>현재 레벨 내 누적 경험치(다음 레벨까지의 진행분).</summary>
        public long GetExp(CharacterActorType type)
            => _exp.TryGetValue(type, out long exp) ? exp : 0;

        /// <summary>현재 레벨 경험치만 차감하고 실제 차감량을 반환한다. 레벨은 낮추지 않는다.</summary>
        public long RemoveCurrentLevelExp(CharacterActorType type, long amount)
        {
            if (type == CharacterActorType.None || amount <= 0) return 0;
            long current = GetExp(type);
            long removed = Math.Min(current, amount);
            if (removed <= 0) return 0;
            _exp[type] = current - removed;
            OnExpChanged?.Invoke(type, _exp[type], GetRequiredExp(type));
            OnPartyProgressionChanged?.Invoke(type);
            return removed;
        }

        /// <summary>유해 회수 전용. 레벨업 없이 현재 레벨 경험치 범위 안에서 복구한다.</summary>
        public void RestoreCurrentLevelExp(CharacterActorType type, long amount)
        {
            if (type == CharacterActorType.None || amount <= 0) return;
            InitializeLevelIfMissing(type);
            long required = Math.Max(0, GetRequiredExp(type));
            _exp[type] = Math.Min(required > 0 ? required - 1 : long.MaxValue, GetExp(type) + amount);
            OnExpChanged?.Invoke(type, _exp[type], required);
            OnPartyProgressionChanged?.Invoke(type);
        }

        /// <summary>현재 레벨에서 다음 레벨로 가는 데 필요한 총 경험치.</summary>
        public long GetRequiredExp(CharacterActorType type)
            => RequiredExpOf(type, GetLevel(type));

        /// <summary>해당 캐릭터가 만렙인지 여부.</summary>
        public bool IsMaxLevel(CharacterActorType type)
            => GetLevel(type) >= LevelCapOf(type);

        /// <summary>출전과 벤치 비율을 적용해 보유 캐릭터 각각에게 전투 경험치를 지급한다.</summary>
        public void GrantBattleExpToRoster(long amount)
            => GrantBattleExpToRoster(amount, 0);

        /// <summary>출전·벤치 비율과 캐릭터별 레벨 차 보정(성장 곡선 소유)을 적용해 경험치를 지급한다.</summary>
        public void GrantBattleExpToRoster(long amount, int sourceLevel)
        {
            if (amount <= 0) return;
            float battleRate = Mathf.Clamp01(_config?.battleMemberExpRate ?? 1f);
            float reserveRate = Mathf.Clamp01(_config?.reserveMemberExpRate ?? 0.5f);
            // 지급 도중 레벨업으로 기준이 바뀌지 않도록 지급 전 최고 레벨로 고정한다.
            int rosterTopLevel = GetRosterTopLevel();
            for (int i = 0; i < _roster.Count; i++)
            {
                CharacterActorType type = _roster[i];
                if (type == CharacterActorType.None) continue;
                float memberRate = _battleOrder.Contains(type)
                    ? battleRate
                    : reserveRate;
                if (memberRate <= 0f) continue;
                long granted = PassiveModifierCalculator.CalculateExperience(
                    amount,
                    memberRate
                    * GetLevelGapExpMultiplier(type, sourceLevel, rosterTopLevel)
                    * GetCharacterMultiplier(type, PassiveModifierType.ExperienceGain));
                AddExp(type, granted);
            }
        }

        /// <summary>
        /// 단일 캐릭터에 경험치 누적 + 레벨업 처리. 디버그/치트/아이템 보상에도 재사용.
        /// 레벨이 올랐으면 true.
        /// </summary>
        public bool AddExp(CharacterActorType type, long amount)
        {
            if (type == CharacterActorType.None || amount <= 0) return false;
            InitializeLevelIfMissing(type);

            int level = _levels[type];
            int cap   = LevelCapOf(type);
            if (level >= cap) return false;                 // 만렙: 경험치 무시

            long exp     = GetExp(type) + amount;
            bool leveled = false;

            while (level < cap)
            {
                long required = RequiredExpOf(type, level);
                if (exp < required) break;
                exp -= required;
                level++;
                leveled = true;
                OnLevelUp?.Invoke(type, level);
            }
            if (level >= cap) exp = 0;                       // 만렙 도달 시 잉여 버림

            _levels[type] = level;
            _exp[type]    = exp;
            _skillProgression.ReconcileLevel(type);

            OnExpChanged?.Invoke(type, exp, RequiredExpOf(type, level));
            if (leveled)
            {
                OnPartyProgressionChanged?.Invoke(type);
            }
            return leveled;
        }

        private float GetLevelGapExpMultiplier(CharacterActorType type, int sourceLevel, int rosterTopLevel)
        {
            if (sourceLevel <= 0)
                return 1f;
            InitializeLevelIfMissing(type);
            LevelCurveSO curve = _growthLookup.TryGetValue(type, out var growth) && growth != null ? growth.levelCurve : null;
            return curve != null ? curve.GetLevelGapMultiplier(sourceLevel, GetLevel(type), rosterTopLevel) : 1f;
        }

        /// <summary>보유 캐릭터 중 최고 레벨. 레벨 차 보너스 상한의 기준이다.</summary>
        private int GetRosterTopLevel()
        {
            int top = 1;
            for (int i = 0; i < _roster.Count; i++)
            {
                if (_roster[i] != CharacterActorType.None && _levels.TryGetValue(_roster[i], out int level))
                    top = Mathf.Max(top, level);
            }

            return top;
        }

        private int LevelCapOf(CharacterActorType type)
            => _growthLookup.TryGetValue(type, out var growth) && growth != null
                ? Mathf.Max(1, growth.levelCap)
                : 100;

        private long RequiredExpOf(CharacterActorType type, int level)
        {
            if (_growthLookup.TryGetValue(type, out var growth) && growth != null && growth.levelCurve != null)
                return growth.levelCurve.GetRequiredExp(level);

            // 폴백 곡선: required(L) = round(baseExp * pow(L, exponent))
            double required = DefaultCurveBaseExp * System.Math.Pow(Mathf.Max(1, level), DefaultCurveExponent);
            return (long)System.Math.Max(1.0, System.Math.Round(required, System.MidpointRounding.AwayFromZero));
        }

        // ── 저장 / 복원 (ISaveable) ───────────────────────────────

        public void ExportSaveData(GameSaveData saveData)
        {
            if (saveData == null) return;
            foreach (var ally in _companions.Values) ally.StoreForSwap();
            var party = saveData.party ??= new PartySaveData();

            party.roster = new List<string>(_roster.Count);
            for (int i = 0; i < _roster.Count; i++)
                party.roster.Add(_roster[i].ToString());

            party.battleOrder = new List<string>(_battleOrder.Count);
            for (int i = 0; i < _battleOrder.Count; i++)
                party.battleOrder.Add(_battleOrder[i].ToString());

            party.activeIndex = _activeIndex;
            party.storyProtagonistType = _storyProtagonistType != CharacterActorType.None
                ? _storyProtagonistType.ToString()
                : string.Empty;
            // 3.4부터 총/소비 포인트 결과는 저장하지 않는다. 레벨과 원인 데이터로 로드 시 재계산한다.
            party.skillProgress = new List<CharacterSkillProgressState>();

            party.members = new List<PartyMemberSaveEntry>(_levels.Count);
            foreach (var kv in _levels)
            {
                party.members.Add(new PartyMemberSaveEntry
                {
                    type  = kv.Key.ToString(),
                    level = kv.Value,
                    exp   = GetExp(kv.Key),
                    skillTree = _skillProgression.ExportSaveState(kv.Key),
                });
            }

            party.abilitySystems =
                new List<CharacterAbilitySystemSaveEntry>(_roster.Count);
            if (_player != null)
            {
                foreach (CharacterActorType type in _roster)
                {
                    AbilitySystemSaveData abilitySystem =
                        _player.GetAbilitySystemForCharacter(type);
                    if (abilitySystem == null)
                        continue;
                    party.abilitySystems.Add(new CharacterAbilitySystemSaveEntry
                    {
                        type = type.ToString(),
                        abilitySystem = abilitySystem,
                    });
                }
            }

            // 위치/씬 정보 (인게임에서 _player가 존재할 때만 유효).
            if (_player != null)
            {
                var world = World.ContinuousWorldController.Active;
                if (world != null && !world.CanSave)
                    throw new System.InvalidOperationException("지역 준비 또는 이동 중에는 위치를 저장할 수 없습니다.");
                party.loadSceneName = world != null ? world.EntrySceneName
                    : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                party.mapId         = SceneManager.Instance?.CurrentMapID ?? string.Empty;
                party.playerPos     = new SerializableVector3(_player.transform.position);
                party.playerRot     = new SerializableQuaternion(_player.transform.rotation);
                party.hasLocation   = true;
            }
            else
            {
                party.hasLocation = false;
            }
        }

        public void ImportSaveData(GameSaveData saveData)
        {
            _newGameStartingCharacter = CharacterActorType.None;
            _newGameStartingSkillNodeIds = null;
            _hasRuntimePartyComposition = false;
            ResetRecovery();
            var party = saveData?.party;
            if (party == null) return;

            // 파티 구성(_player)이 끝나기 전에 호출될 수 있으므로 보관 후 적용 시도.
            // AfterInit/OnSceneChanged에서 구성이 끝나면 TryApplyPendingPartyLoad가 마저 적용한다.
            _pendingPartyLoad = party;

            // 저장된 씬으로 이동하는 로드는 현재 씬에 플레이어가 있더라도 적용하지 않는다.
            // 대상 씬의 PlayerActor가 준비된 뒤 OnSceneChanged/SceneManager 안정화 단계에서 적용한다.
            if (SaveManager.Instance?.IsPreparingSceneLoad == true)
                return;

            TryApplyPendingPartyLoad();
        }

        public void ResetForNewGame()
        {
            // 보류 중인 로드 데이터와 누적된 성장/쿨다운 상태를 비운다.
            // _roster/_battleOrder/_growthLookup은 다음 씬 진입 시 BuildPartyFromScene이
            // _config(PartyConfigSO)에서 재시딩하며, InitializeLevelIfMissing은 _levels가
            // 비어 있어야 초기 레벨을 다시 부여하므로 여기서 반드시 비워야 한다.
            // (캐릭터별 HP/스킬게이지는 PlayerActor에 있어 새 씬의 신규 플레이어에서 초기화됨)
            ClearStoryProtagonistPresentationState();
            ResetPlayerCharacterStreamingForNewGame();
            _pendingPartyLoad = null;
            _newGameStartingCharacter = CharacterActorType.None;
            _newGameStartingSkillNodeIds = null;
            _storyProtagonistType = CharacterActorType.None;
            _hasRuntimePartyComposition = false;
            _roster.Clear();
            _battleOrder.Clear();
            _levels.Clear();
            _exp.Clear();
            _skillProgression.Clear();
            _swapCooldownEndTimes.Clear();
        }

        /// <summary>파티 복원을 소비하지 않고 선행 로딩에 필요한 저장 위치를 조회한다.</summary>
        public bool TryGetPendingSceneLocation(out string mapId, out Vector3 position)
        {
            mapId = _pendingPartyLoad?.mapId;
            position = _pendingPartyLoad?.playerPos.ToVector3() ?? Vector3.zero;
            return _pendingPartyLoad != null && _pendingPartyLoad.hasLocation;
        }

        /// <summary>
        /// 대상 씬의 플레이어에 보류 중인 파티/위치 데이터를 적용한다.
        /// SceneManager가 카메라 준비 전에 호출해 최종 복원 위치를 보장한다.
        /// </summary>
        public bool EnsurePendingSceneRestoreApplied(PlayerActor scenePlayer)
        {
            if (scenePlayer == null)
                return false;
            BeginScenePlayerPreparation(scenePlayer);
            return _preparedPlayer == scenePlayer
                   && _isPlayerPreparationReady
                   && _pendingPartyLoad == null;
        }

        /// <summary>
        /// 보관된 세이브 데이터를 파티에 적용한다. BuildPartyFromScene이 _roster/_battleOrder/_activeIndex를
        /// 매번 재구성·덮어쓰므로, 반드시 그 이후(=_player 준비)에 적용해야 손실되지 않는다.
        /// </summary>
        private void TryApplyPendingPartyLoad()
        {
            var party = _pendingPartyLoad;
            if (party == null) return;
            if (_player == null) return;       // 아직 BuildPartyFromScene 전 → 보관 유지

            _pendingPartyLoad = null;

            _roster.Clear();
            if (party.roster != null)
                foreach (var s in party.roster)
                    if (TryParseCharacter(s, out var t) && !_roster.Contains(t)) _roster.Add(t);

            _battleOrder.Clear();
            if (party.battleOrder != null)
                foreach (var s in party.battleOrder)
                    if (TryParseCharacter(s, out var t) && !_battleOrder.Contains(t)) _battleOrder.Add(t);

            _levels.Clear();
            _exp.Clear();
            if (party.members != null)
            {
                foreach (var m in party.members)
                {
                    if (!TryParseCharacter(m.type, out var t)) continue;
                    int cap = LevelCapOf(t);
                    _levels[t] = Mathf.Clamp(m.level, 1, cap);
                    _exp[t]    = m.level >= cap ? 0 : System.Math.Max(0, m.exp);
                }
            }

            // 로스터에 있는데 레벨 기록이 없는 캐릭터는 초기 레벨로 보정.
            InitializeRosterLevels();
            _skillProgression.Clear();
            var importedSkillProgressTypes = new HashSet<CharacterActorType>();
            if (party.members != null)
            {
                foreach (PartyMemberSaveEntry member in party.members)
                {
                    if (member?.skillTree == null
                        || !TryParseCharacter(member.type, out CharacterActorType type))
                    {
                        continue;
                    }

                    _skillProgression.ImportSaveState(type, member.skillTree);
                    importedSkillProgressTypes.Add(type);
                }
            }
            if (party.skillProgress != null)
            {
                foreach (CharacterSkillProgressState legacy in party.skillProgress)
                {
                    if (legacy == null
                        || importedSkillProgressTypes.Contains(legacy.characterType))
                    {
                        continue;
                    }
                    _skillProgression.ImportLegacyState(legacy);
                }
            }

            _activeIndex = _rosterService.NormalizeLoadedOrder(party.activeIndex, _maxBattleSize);
            _hasRuntimePartyComposition = _roster.Count > 0 && _battleOrder.Count > 0;
            _storyProtagonistType = ResolveLoadedStoryProtagonist(party);

            OnRosterChanged?.Invoke();
            OnBattleOrderChanged?.Invoke();

            // ActiveCharacterType은 PlayerSwapBehaviour에서 파생되므로 복원된 _activeIndex를
            // 실제 스왑 상태에 동기화한다.
            if (_battleOrder.Count > 0)
            {
                InitializePartyStates();
                NotifyActivePlayerChanged();
            }

            foreach (var kv in _levels)
                OnPartyProgressionChanged?.Invoke(kv.Key);

            // 플레이어 위치/회전 복원 (저장 당시 위치). Respawn이 KCC motor 위치 설정 +
            // Idle 전환 + 카메라 스냅을 처리한다. ASC 스냅샷은 아래에서 마지막으로 복원한다.
            if (party.hasLocation && _player != null)
            {
                Vector3 restored = party.playerPos.ToVector3();
                var chunked = World.WorldBuilderRuntimeBridge.Active;
                if (chunked != null && chunked.IsPrepared)
                {
                    if (!chunked.TryResolveSupport(restored, out restored)) restored = _player.transform.position;
                    chunked.TrackPlayer(_player, restored, party.playerRot.ToQuaternion());
                }
                _player.Respawn(restored, party.playerRot.ToQuaternion(), 1f);
                World.ContinuousWorldController.Active?.RestoreLocation(party.mapId, _player);
            }

            // 반드시 마지막 단계: Respawn 이후 ASC 스냅샷을 복원해야
            // Health, UltimateEnergy, Cooldown, Active Effect가 손실되지 않는다.
            if (party.abilitySystems != null && _player != null)
            {
                foreach (CharacterAbilitySystemSaveEntry entry in party.abilitySystems)
                {
                    if (entry == null
                        || !TryParseCharacter(
                            entry.type, out CharacterActorType type))
                        continue;
                    _player.RestoreCharacterAbilitySystem(
                        type, entry.abilitySystem);
                    if (_player.GetHealthForCharacter(type) <= 0f) Revive(type);
                }
                OnPartyHealthRefreshed?.Invoke();
            }
        }

        private static bool TryParseCharacter(string s, out CharacterActorType type)
        {
            return CharacterActorTypeUtility.TryParsePersistentName(
                s,
                out type);
        }

        private CharacterActorType ResolveLoadedStoryProtagonist(PartySaveData party)
        {
            PlayerSwapBehaviour swap = _player?.GetComponent<PlayerSwapBehaviour>();

            bool HasModel(CharacterActorType type) =>
                type != CharacterActorType.None && swap?.GetModelData(type) != null;

            if (TryParseCharacter(party.storyProtagonistType, out CharacterActorType saved)
                && HasModel(saved))
                return saved;

            CharacterActorType fallback = _battleOrder.FirstOrDefault(HasModel);
            if (fallback == CharacterActorType.None)
                fallback = _roster.FirstOrDefault(HasModel);
            if (fallback == CharacterActorType.None && HasModel(CharacterActorType.Raon))
                fallback = CharacterActorType.Raon;

            if (fallback == CharacterActorType.None)
            {
                Debug.LogError("[PartyManager] 세이브에서 유효한 서사 주인공을 복원하지 못했습니다.");
                return CharacterActorType.None;
            }

            Debug.LogWarning($"[PartyManager] 누락되거나 잘못된 서사 주인공 값을 {fallback}(으)로 보정했습니다.");
            return fallback;
        }

        public PartyCombatPowerResult GetCombatPower(CharacterActorType type)
        {
            int level = GetLevel(type);
            _growthLookup.TryGetValue(type, out var growth);
            return PartyPowerCalculator.Calculate(type, growth, level);
        }

        public PartyMemberGrowthSO GetGrowthData(CharacterActorType type)
        {
            _growthLookup.TryGetValue(type, out var growth);
            return growth;
        }

        public PartyCombatPowerResult GetEffectiveCombatPower(CharacterActorType type)
        {
            int level = GetLevel(type);
            var stats = CharacterEffectiveStatCalculator.Calculate(type, GetGrowthData(type));
            long combatPower = PartyPowerCalculator.CalculateCombatPower(stats);
            return new PartyCombatPowerResult(type, Mathf.Max(1, level), combatPower, stats);
        }

        public IReadOnlyDictionary<AttributeId, float> GetBaseStats(CharacterActorType type)
            => GetCombatPower(type).Stats;

        public long GetPartyCombatPower(IReadOnlyList<CharacterActorType> order = null)
        {
            IReadOnlyList<CharacterActorType> targetOrder = order ?? _battleOrder;
            if (targetOrder == null) return 0L;

            long total = 0L;
            for (int i = 0; i < targetOrder.Count; i++)
            {
                CharacterActorType type = targetOrder[i];
                if (type == CharacterActorType.None) continue;
                total += GetEffectiveCombatPower(type).CombatPower;
            }

            return total;
        }

        public IReadOnlyList<PartyCombatPowerResult> GetBattleOrderCombatPowers()
        {
            var results = new List<PartyCombatPowerResult>(_battleOrder.Count);
            for (int i = 0; i < _battleOrder.Count; i++)
                results.Add(GetEffectiveCombatPower(_battleOrder[i]));
            return results;
        }

        public bool CanSwap()
        {
            if (_ultimateOrder.Count != 0) return false;
            if (_player?.PlayerController?.IsTraversing == true) return false;
            if (_storyProtagonistPresentationHolds > 0) return false;
            if (_isSwapping)             return false;
            if (_battleOrder.Count < 2) return false;

            var currentState = _player?.PlayerController?.CurrentState;
            if (currentState is UPlayGround.State.PlayerSpecialBreakAttackState { IsDashing: true }) return false;
            if (currentState is UPlayGround.State.PlayerFinishAttackState { IsTransitionLocked: true })
                return false;

            var state = currentState?.StateName;
            if (_player == null || _player.PartyDefeated) return false;
            if (state == "Grabbed") return false;

            return true;
        }

        public bool CanSwapTo(int targetIndex)
        {
            if (!CanSwap()) return false;
            if (targetIndex == _activeIndex) return false;
            if (targetIndex < 0 || targetIndex >= _battleOrder.Count) return false;

            CharacterActorType targetType = _battleOrder[targetIndex];
            if (_playerSwap == null || _playerSwap.GetModelData(targetType) == null) return false;
            if (IsSwapCooldownActive(targetType)) return false;
            if (_player != null && _player.GetHealthForCharacter(targetType) <= 0f) return false;

            return true;
        }

        public bool IsSwapCooldownActive(CharacterActorType type) => GetSwapCooldownRemaining(type) > 0f;

        public float GetSwapCooldownRemaining(CharacterActorType type)
        {
            if (type == CharacterActorType.None) return 0f;
            if (!_swapCooldownEndTimes.TryGetValue(type, out float endTime)) return 0f;
            return Mathf.Clamp(endTime - Time.time, 0f, SwapCooldownDuration);
        }

        public float GetSwapCooldownRatio(CharacterActorType type)
        {
            float duration = SwapCooldownDuration;
            return duration > 0f ? GetSwapCooldownRemaining(type) / duration : 0f;
        }

        private bool HasAnySwapCooldown()
        {
            if (SwapCooldownDuration <= 0f) return false;
            if (_swapCooldownEndTimes.Count == 0) return false;

            foreach (var pair in _swapCooldownEndTimes)
            {
                if (pair.Value > Time.time)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 활성 캐릭터를 강제로 다른 BattleOrder 멤버로 전환한다 (편성 변경에 의한 보정 용).
        /// 쿨다운/PerfectDodge/EntryAttack 검사는 우회한다.
        /// </summary>
        private bool ApplyActiveSwitchInternal(
            CharacterActorType targetType,
            bool recordCooldown = true,
            bool preserveAnimation = true,
            bool spawnResidualAttack = true)
        {
            if (_player == null) return false;

            CharacterActorType previousType = ActiveCharacterType;
            var swap = _player.GetComponent<PlayerSwapBehaviour>();
            if (swap == null || !swap.SwapTo(targetType, preserveAnimation, spawnResidualAttack)) return false;

            if (recordCooldown)
                RecordSwapCooldown(previousType);
            NotifyActivePlayerChanged();
            OnSwapCompleted?.Invoke(_player);
            return true;
        }

        private void RecordSwapCooldown(CharacterActorType type)
        {
            float duration = SwapCooldownDuration;
            if (type == CharacterActorType.None || duration <= 0f) return;

            _swapCooldownEndTimes[type] = Time.time + duration;
            OnSwapCooldownChanged?.Invoke(type, duration, duration);
        }

        /// <summary> 모든 캐릭터의 스왑 쿨다운을 즉시 해제한다(치트/디버그용). </summary>
        public void ClearAllSwapCooldowns()
        {
            if (_swapCooldownEndTimes.Count == 0) return;

            var types = new List<CharacterActorType>(_swapCooldownEndTimes.Keys);
            _swapCooldownEndTimes.Clear();

            float duration = SwapCooldownDuration;
            foreach (var type in types)
                OnSwapCooldownChanged?.Invoke(type, 0f, duration);
        }

        /// <summary>
        /// from 인덱스에 가까운 BattleOrder 살아있는 슬롯을 탐색.
        /// </summary>
        private int FindNearestAliveBattleIndex(int from, int excludeIndex)
        {
            int count = _battleOrder.Count;
            if (count == 0 || _player == null) return -1;

            for (int offset = 1; offset < count; ++offset)
            {
                int idx = ((from + offset) % count + count) % count;
                if (idx == excludeIndex) continue;
                if (_player.GetHealthForCharacter(_battleOrder[idx]) > 0f) return idx;
            }
            return -1;
        }

        // ─── 내부: 파티 구성 ──────────────────────────────────────────────

        private void BuildPartyFromScene()
        {
            _player = ResolvePlayerActor();
            _playerSwap = _player != null ? _player.GetComponent<PlayerSwapBehaviour>() : null;
            _swapCooldownEndTimes.Clear();

            _maxBattleSize = _config != null ? Mathf.Max(1, _config.maxBattleSize) : 4;
            _swapCooldown = _config != null ? Mathf.Max(0f, _config.swapCooldown) : Mathf.Max(0f, _swapCooldown);
            BuildGrowthLookup();

            // 새 게임 최초 구성이나 세이브 복원 이후의 씬 전환에서는 현재 런타임 편성을 유지한다.
            // 씬별 PlayerActor 모델만 다시 바인딩하고 PartyConfig 시작 명단은 재적용하지 않는다.
            if (_hasRuntimePartyComposition && _roster.Count > 0 && _battleOrder.Count > 0)
            {
                _activeIndex = Mathf.Clamp(_activeIndex, 0, _battleOrder.Count - 1);
                InitializeRosterLevels();
                OnRosterChanged?.Invoke();
                OnBattleOrderChanged?.Invoke();
                return;
            }

            _roster.Clear();
            _battleOrder.Clear();

            // Loading 씬에는 PlayerActor가 없으므로 선택 결과를 소비하지도,
            // PartyConfig 기본 명단을 임시 파티로 노출하지도 않는다.
            if (_newGameStartingCharacter != CharacterActorType.None && _player == null)
            {
                _activeIndex = 0;
                OnRosterChanged?.Invoke();
                OnBattleOrderChanged?.Invoke();
                return;
            }

            // 에디터에서 게임플레이 씬을 직접 실행할 때는 경량 카탈로그 전체를 폴백 로스터로 사용한다.
            // 실제 모델은 아래 출전 명단에 포함된 캐릭터만 이미 스트리밍되어 있다.
            if (_characterCatalog?.entries != null)
            {
                for (int i = 0; i < _characterCatalog.entries.Count; i++)
                {
                    CharacterActorType type =
                        _characterCatalog.entries[i]?.characterType
                        ?? CharacterActorType.None;
                    if (type != CharacterActorType.None
                        && !_roster.Contains(type))
                    {
                        _roster.Add(type);
                    }
                }
            }

            int take = Mathf.Min(_maxBattleSize, _roster.Count);
            for (int i = 0; i < take; ++i) _battleOrder.Add(_roster[i]);

            ApplyNewGameStartingCharacter();
            if (_newGameStartingSkillNodeIds != null && _newGameStartingCharacter == CharacterActorType.None)
            {
                _skillProgression.GrantStartingNodes(_storyProtagonistType, _newGameStartingSkillNodeIds);
                _newGameStartingSkillNodeIds = null;
            }

            _activeIndex = 0;
            if (_player != null && _battleOrder.Count > 0)
                _hasRuntimePartyComposition = true;

            InitializeRosterLevels();
            OnRosterChanged?.Invoke();
            OnBattleOrderChanged?.Invoke();
        }

        private void ApplyNewGameStartingCharacter()
        {
            CharacterActorType selected = _newGameStartingCharacter;
            if (selected == CharacterActorType.None || _player == null)
                return;

            PlayerSwapBehaviour swap = _player.GetComponent<PlayerSwapBehaviour>();
            if (swap == null || GetCharacterDefinition(selected) == null)
            {
                CharacterActorType fallback =
                    GetCharacterDefinition(CharacterActorType.Raon) != null
                    ? CharacterActorType.Raon
                    : _roster.FirstOrDefault(type =>
                        GetCharacterDefinition(type) != null);

                _newGameStartingCharacter = CharacterActorType.None;
                if (fallback == CharacterActorType.None)
                {
                    _roster.Clear();
                    _battleOrder.Clear();
                    Debug.LogError($"[PartyManager] 선택한 시작 캐릭터 {selected}와 대체 캐릭터 모델을 찾지 못했습니다.");
                    return;
                }

                _roster.Clear();
                _roster.Add(fallback);
                _battleOrder.Clear();
                _battleOrder.Add(fallback);
                _storyProtagonistType = fallback;
                Debug.LogError($"[PartyManager] 선택한 시작 캐릭터 {selected}의 모델이 없어 {fallback}(으)로 대체합니다.");
                return;
            }

            _roster.Clear();
            _roster.Add(selected);

            _battleOrder.Clear();
            _battleOrder.Add(selected);

            _storyProtagonistType = selected;
            _newGameStartingCharacter = CharacterActorType.None;
            Debug.Log($"[PartyManager] 선택 캐릭터를 새 게임 파티 리더로 적용: {selected}");
        }

        private PlayerActor ResolvePlayerActor()
        {
            var scenePlayer = UnityEngine.Object.FindFirstObjectByType<PlayerActor>();
            if (scenePlayer != null)
                return scenePlayer;

            if (_config == null || string.IsNullOrWhiteSpace(_config.playerActorId))
                return null;

            var loaders = UnityEngine.Object.FindObjectsByType<RuntimePlacementLoader>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (var loader in loaders)
            {
                if (loader != null && loader.TrySpawnPlayerActor(_config.playerActorId, out var spawned))
                {
                    Debug.Log($"[PartyManager] Bake 배치에서 PlayerActor 스폰: {_config.playerActorId}");
                    return spawned;
                }
            }

            return null;
        }

        private void BuildGrowthLookup()
        {
            _growthLookup.Clear();
            if (_config == null) return;

            if (_config.growthData != null)
            for (int i = 0; i < _config.growthData.Count; i++)
            {
                var growth = _config.growthData[i];
                if (growth == null || growth.characterType == CharacterActorType.None) continue;
                if (_growthLookup.ContainsKey(growth.characterType))
                {
                    Debug.LogWarning($"[PartyManager] 중복 성장 데이터가 있습니다: {growth.characterType}");
                    continue;
                }

                _growthLookup.Add(growth.characterType, growth);
            }

            ConfigureSkillProgression();
        }

        private void InitializeRosterLevels()
        {
            for (int i = 0; i < _roster.Count; i++)
                InitializeLevelIfMissing(_roster[i]);
        }

        private void InitializeLevelIfMissing(CharacterActorType type)
        {
            if (type == CharacterActorType.None) return;
            if (_levels.ContainsKey(type)) return;

            int initialLevel = _growthLookup.TryGetValue(type, out var growth) && growth != null
                ? Mathf.Clamp(growth.initialLevel, 1, Mathf.Max(1, growth.levelCap))
                : 1;
            // 이 시점에 type은 아직 _levels에 없어 로스터 최고 레벨은 기존 보유자만 반영한다.
            _levels[type] = PartyJoinLevelPolicy.ResolveJoinLevel(
                initialLevel, LevelCapOf(type), GetRosterTopLevel(), _config?.joinLevelBelowTop ?? 0);
        }

        private void InitializePartyStates()
        {
            var swap = _player?.GetComponent<PlayerSwapBehaviour>();
            if (swap == null)
            {
                Debug.LogWarning("[PartyManager] PlayerActor에 PlayerSwapBehaviour가 없습니다.");
                return;
            }

            var initialType = _battleOrder.Count > _activeIndex
                ? _battleOrder[_activeIndex]
                : _battleOrder[0];

            if (!swap.InitializeTo(initialType))
                Debug.LogError(
                    $"[PartyManager] 초기 캐릭터 모델 활성화 실패: {initialType}");
        }

        private void NotifyActivePlayerChanged()
        {
            GameObjectManager.Instance?.SetActivePartyPlayer(_player);
            CameraManager.Instance?.SetTarget(_player?.transform);
        }

        // 캐릭터 교체 시 동료 액터가 교체되므로 순서는 캐릭터 ID로 보관한다.
        private readonly List<CharacterActorType> _ultimateOrder = new(4);
        private enum ChainPhase { None, Casting, Completed, Waiting, Starting, Interrupted, Finale }
        private ChainPhase _chainPhase;
        private readonly UltimateGameplayLockContext _chainLock = new();
        private readonly UltimateGameplayLockSettings _chainSettings = new()
        {
            lockPlayerInput = false, lockCameraInput = false, ignoreCasterDamage = false
        };
        private int _pendingUltimateFrame;
        private int _chainSlow = -1;
        private bool _followupPressed;
        private Vector3 _burstCenter;
        private float _finaleClock;
        private float _finaleLead;
        private int _finaleStrikes;
        private bool _finaleBlasted;
        private int _finaleSlow = -1;
        private long _chainStripToken;

        private void OnUltimateStarted()
        {
            if (_config?.companions == null || !_player) return;
            // 늦게 시작된 합류 시전이 마무리를 덮으면 마무리를 거두고 연쇄를 이어 간다.
            if (_chainPhase == ChainPhase.Finale) CancelChainFinale();
            if (_chainPhase == ChainPhase.None)
            {
                _player.SetUltimateChainActive(true);
                _chainSettings.enemyFreezeRadius = _config.companions.chainFreezeRadius;
                _chainLock.Acquire(_player, _subscribedCombat, null, _chainSettings, null);
            }
            _ultimateOrder.Add(ActiveCharacterType);
            _chainPhase = ChainPhase.Casting;
            _burstCenter = _subscribedCombat.FindUltimateTarget()?.position ?? _player.transform.position;
            if (_ultimateOrder.Count >= 2) ShowChainLinkStrip();
        }

        private Sprite ChainFace(int slot) => slot < _ultimateOrder.Count
            ? GetCharacterDefinition(_ultimateOrder[slot])?.ultimateFaceSprite : null;

        // 합류한 동료의 단독 초상 대신 앞선 얼굴 옆에 새 얼굴을 붙인다. 띠가 보이는 동안 단독 요청은 무시된다.
        private void ShowChainLinkStrip()
        {
            var rules = _config.companions;
            int count = _ultimateOrder.Count;
            _chainStripToken = Svc.FaceStrip?.Show(new FaceStripRequest(ChainFace(0), rules.jointAccent,
                rules.jointEntry, rules.linkStripHold, rules.jointExit, rules.jointEntry, 0f, rules.jointFlash,
                ChainFace(1), ChainFace(2), ChainFace(3), count - 1)) ?? 0;
        }

        private void OnUltimateEnded(bool completed)
        {
            if (_chainPhase != ChainPhase.Casting) return;
            _chainPhase = completed ? ChainPhase.Completed : ChainPhase.Interrupted;
        }

        private CharacterActorType NextUltimateCaster()
        {
            if (_ultimateOrder.Count < 4 && _playerSwap)
                foreach (var type in _battleOrder)
                    if (!_ultimateOrder.Contains(type) && _player.GetHealthForCharacter(type) > 0
                        && _player.IsUltimateReadyForCharacter(type) && _playerSwap.GetModelData(type) != null)
                        return type;
            return CharacterActorType.None;
        }

        private void OnFollowupPressed()
        {
            if (_chainPhase == ChainPhase.Waiting) _followupPressed = true;
        }

        private void CloseUltimateWindow()
        {
            if (_chainSlow >= 0) GameTimeManager.Instance?.Release(_chainSlow);
            _chainSlow = -1;
            if (_player)
            {
                _player.UltimateWindowRemaining = 0f;
                _player.UltimateChainNextFace = null;
            }
            _followupPressed = false;
        }

        private void ReleaseFinaleSlow()
        {
            if (_finaleSlow >= 0) GameTimeManager.Instance?.Release(_finaleSlow);
            _finaleSlow = -1;
        }

        private void ResetUltimateChain()
        {
            CloseUltimateWindow();
            // 폭발 전에 끊긴 마무리는 얼굴만 남지 않도록 띠를 거둔다.
            if (_chainPhase == ChainPhase.Finale) CancelChainFinale();
            ReleaseFinaleSlow();
            _chainStripToken = 0;
            _chainLock.Release();
            if (_player && _player.UltimateChainActive) _player.SetUltimateChainActive(false);
            _ultimateOrder.Clear();
            _chainPhase = ChainPhase.None;
        }

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        public void EndFilmChain()
        {
            if (_player && _player.UltimateChainActive) FinishUltimateChain(false);
        }
#endif

        private void FinishUltimateChain(bool reward)
        {
            CloseUltimateWindow();
            if (reward && _ultimateOrder.Count >= 2 && _chainPhase != ChainPhase.Finale)
            {
                BeginChainFinale();
                return;
            }
            try
            {
                if (_player && _player.IsAlive() && _ultimateOrder.Count > 0)
                {
                    if (ActiveCharacterType != _ultimateOrder[0] &&
                        SwitchUltimateCaster(_ultimateOrder[0], transferControl: true))
                        CameraManager.Instance?.BlendToGameplay(_config.companions.finaleReturnBlend);
                }
            }
            finally { ResetUltimateChain(); }
        }

        // 연쇄 보호와 적 정지를 유지한 채 참여자 일격 → 폭발 → 복귀를 실시간으로 연출한다.
        private void CancelChainFinale()
        {
            ReleaseFinaleSlow();
            if (!_finaleBlasted) Svc.FaceStrip?.Hide(_chainStripToken);
            _chainStripToken = 0;
        }

        private void BeginChainFinale()
        {
            ReleaseFinaleSlow();
            _chainPhase = ChainPhase.Finale;
            _finaleClock = 0f;
            _finaleStrikes = 0;
            _finaleBlasted = false;
            _finaleSlow = GameTimeManager.Instance?.Request(_config.companions.finaleTimeScale) ?? -1;
            var target = _subscribedCombat?.FindUltimateTarget();
            if (target) _burstCenter = target.position;
            _finaleLead = _config.companions.finaleLead;
            TurnCameraToFinale(_config.companions);
        }

        // 대기 만료처럼 대상이 화면 밖에 있을 때 일격과 폭발이 보이도록 플레이어 뒤에서 대상 쪽을 보게 한다.
        private void TurnCameraToFinale(PartyConfigSO.CompanionSettings rules)
        {
            var camera = CameraManager.Instance;
            if (camera == null || rules.finaleCameraTurn <= 0f) return;
            Vector3 toward = _burstCenter - _player.transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude < 1f) return;
            float yaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(camera.GetCurrentYaw(), yaw)) < rules.finaleCameraMinAngle) return;
            // 화면 밖에서 첫 일격을 소모하지 않도록 회전과 준비 시간을 겹친다.
            var lens = camera.GetMainCamera();
            if (lens)
            {
                Vector3 point = lens.WorldToViewportPoint(_burstCenter + Vector3.up);
                if (point.z <= 0f || point.x < 0f || point.x > 1f)
                    _finaleLead = Mathf.Max(_finaleLead, rules.finaleCameraTurn);
            }
            // 카메라 회전은 전투 시간으로 흐르므로 느려진 배율만큼 줄여 실시간 길이를 맞춘다.
            camera.SetRotationSmooth(yaw, camera.GetCurrentPitch(), rules.finaleCameraTurn * rules.finaleTimeScale);
        }

        private float FinaleBlastTime(PartyConfigSO.CompanionSettings rules) =>
            _finaleLead + (_ultimateOrder.Count - 1) * rules.finaleStrikeInterval + rules.finaleBlastDelay;

        private void AdvanceChainFinale()
        {
            var rules = _config.companions;
            _finaleClock += Time.unscaledDeltaTime;
            while (_finaleStrikes < _ultimateOrder.Count
                   && _finaleClock >= _finaleLead + _finaleStrikes * rules.finaleStrikeInterval)
            {
                if (_finaleStrikes == 0) ShowChainFinaleStrip(rules);
                SpawnFinaleStrike(rules, _finaleStrikes++);
            }

            float blastTime = FinaleBlastTime(rules);
            if (!_finaleBlasted && _finaleClock >= blastTime) DetonateChainFinale(rules);
            if (_finaleBlasted && _finaleClock >= blastTime + rules.finaleRecover) FinishUltimateChain(false);
        }

        // 얼굴이 일격과 같은 박자로 들어오고, 모두 모인 띠의 섬광이 폭발과 겹치도록 유지 시간을 맞춘다.
        private void ShowChainFinaleStrip(PartyConfigSO.CompanionSettings rules)
        {
            float entry = Mathf.Max(rules.jointEntry, rules.finaleStrikeInterval);
            float flash = Mathf.Max(rules.jointFlash, .01f);
            float hold = Mathf.Max(flash, rules.finaleBlastDelay + flash - entry);
            _chainStripToken = Svc.FaceStrip?.Show(new FaceStripRequest(ChainFace(0), rules.jointAccent,
                entry, hold, rules.jointExit, rules.finaleStrikeInterval, 0f, flash,
                ChainFace(1), ChainFace(2), ChainFace(3))) ?? 0;
        }

        private float FinaleViewHeight(UnityEngine.Camera lens)
        {
            if (!lens) return 0f;
            if (lens.orthographic) return 2f * lens.orthographicSize;
            float depth = Vector3.Dot(_burstCenter - lens.transform.position, lens.transform.forward);
            return 2f * depth * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * .5f);
        }

        private void SpawnFinaleStrike(PartyConfigSO.CompanionSettings rules, int slot)
        {
            var type = _ultimateOrder[slot];
            Vector3 origin = _companions.TryGetValue(type, out var ally) && ally ? ally.transform.position
                : _player.transform.position;
            var lens = CameraManager.Instance?.GetMainCamera();
            float scale = rules.FinaleScale(FinaleViewHeight(lens), false);
            // 화면 좌우에서 번갈아 좁혀 온다. 마지막 일격과 지면 폭발의 중심을 맞춘다.
            Vector3 right = lens ? Vector3.ProjectOnPlane(lens.transform.right, Vector3.up).normalized : Vector3.right;
            float remaining = 1f - (float)slot / (_ultimateOrder.Count - 1);
            float spread = Mathf.Min(rules.burstRadius, rules.finaleStrikeSpread * scale);
            Vector3 offset = right * ((slot % 2 == 0 ? -1f : 1f) * remaining * spread);
            Vector3 position = _burstCenter + offset + Vector3.up;
            Vector3 toward = _burstCenter - origin;
            toward.y = 0f;
            var rotation = toward.sqrMagnitude > .01f ? Quaternion.LookRotation(toward) : Quaternion.identity;
            var tint = GetCharacterDefinition(type)?.gaugeVisualProfile;
            SpawnFinaleVfx(rules.finaleStrikeVfx, position, rotation, rules.finaleVfxLifetime,
                tint ? tint.energyColor : (Color?)null, scale);
        }

        private void DetonateChainFinale(PartyConfigSO.CompanionSettings rules)
        {
            _finaleBlasted = true;
            ReleaseFinaleSlow();
            float scale = rules.FinaleScale(FinaleViewHeight(CameraManager.Instance?.GetMainCamera()), true);
            SpawnFinaleVfx(rules.finaleBlastVfx, _burstCenter, Quaternion.identity, rules.finaleVfxLifetime, null, scale);
            // 처음 캐릭터 복귀는 폭발이 끝난 뒤(finaleRecover)로 미룬다. 교체 순간의 카메라 이동이 폭발을 화면 밖으로 밀어낸다.
            _subscribedCombat?.ApplyUltimateBurst(_burstCenter, rules.burstRadius,
                rules.BurstMultiplier(_ultimateOrder.Count));
        }

        // 마무리는 연쇄당 한 번이므로 풀 대신 생성 후 수명 만료로 정리한다. 전투 시간이 느려도 효과는 실시간으로 흐른다.
        private static void SpawnFinaleVfx(GameObject prefab, Vector3 position, Quaternion rotation,
            float lifetime, Color? tint, float scale)
        {
            if (!prefab) return;
            var instance = UnityEngine.Object.Instantiate(prefab, position, rotation);
            instance.transform.localScale *= scale;
            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                // 구매 효과의 Local 입자는 루트 확대를 무시하므로 생성본만 계층 배율을 따른다.
                if (scale > 1f && main.scalingMode == ParticleSystemScalingMode.Local)
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.useUnscaledTime = true;
                // 단색 입자만 곱해 물들인다. 그라데이션 층은 원래 색 대비를 유지한다.
                if (tint.HasValue && main.startColor.mode == ParticleSystemGradientMode.Color)
                {
                    var color = main.startColor.color;
                    var target = tint.Value;
                    main.startColor = new Color(color.r * target.r, color.g * target.g, color.b * target.b, color.a);
                }
            }
            UnityEngine.Object.Destroy(instance, Mathf.Max(.1f, lifetime));
        }

        private void AdvanceUltimateChain()
        {
            if (_chainPhase == ChainPhase.None) return;
            if (!_player || !_player.IsAlive() || _chainPhase == ChainPhase.Interrupted)
            {
                FinishUltimateChain(false);
                return;
            }
            if (Time.timeScale <= 0f) return;
            if (_chainPhase == ChainPhase.Finale)
            {
                AdvanceChainFinale();
                return;
            }
            // 합류가 시작되지 못한 것(대상 소멸 등)은 시전 중단이 아니다. 이미 완주한 인원의 마무리는 지킨다.
            if (_chainPhase == ChainPhase.Starting)
            {
                if (Time.frameCount > _pendingUltimateFrame) FinishUltimateChain(true);
                return;
            }
            if (ActiveCharacterType != _ultimateOrder[^1])
            {
                FinishUltimateChain(false);
                return;
            }
            if (_chainPhase == ChainPhase.Casting) return;
            var next = NextUltimateCaster();
            var target = _subscribedCombat.FindUltimateTarget();
            if (target) _burstCenter = target.position;
            if (!target || next == CharacterActorType.None || _player.PlayerController.CurrentState?.StateId is not
                (UPlayGround.State.ActorStateId.Idle or UPlayGround.State.ActorStateId.GroundMove))
            {
                FinishUltimateChain(true);
                return;
            }

            var rules = _config.companions;
            if (_chainPhase == ChainPhase.Completed)
            {
                _chainPhase = ChainPhase.Waiting;
                _chainSlow = GameTimeManager.Instance.Request(rules.chainTimeScale);
                _player.UltimateChainNextFace = GetCharacterDefinition(next)?.ultimateFaceSprite;
                _player.UltimateWindowRemaining = 1f;
                return;
            }
            if (!_followupPressed)
            {
                _player.UltimateWindowRemaining -= Time.unscaledDeltaTime / Mathf.Max(.01f, rules.chainWindowSeconds);
                if (_player.UltimateWindowRemaining <= 0f) FinishUltimateChain(true);
                return;
            }

            CloseUltimateWindow();
            _chainPhase = ChainPhase.Starting;
            _pendingUltimateFrame = Time.frameCount + 4;
            if (!SwitchUltimateCaster(next) || !_player.RequestPartyUltimate())
                FinishUltimateChain(true);
        }

        private bool SwitchUltimateCaster(CharacterActorType type, bool transferControl = false)
        {
            int index = _battleOrder.IndexOf(type);
            if (index < 0 || _player.GetHealthForCharacter(type) <= 0 || !_playerSwap
                || _playerSwap.GetModelData(type) == null) return false;
            if (type == ActiveCharacterType) return true;
            var previous = ActiveCharacterType;
            _companions.TryGetValue(type, out var incoming);
            // 복귀는 각자의 자리에서 조작권만 넘긴다. 안전하게 설 수 없으면 마지막 시전자를 유지한다.
            if (transferControl && (!incoming || !incoming.CanExchange(requireApproach: false))) return false;
            var place = incoming ? new Pose(incoming.transform.position, incoming.transform.rotation)
                : new Pose(_player.transform.position, _player.transform.rotation);
            if (incoming) incoming.StoreForSwap();
            if (transferControl)
            {
                var outgoing = new Pose(_player.transform.position, _player.transform.rotation);
                if (!_playerSwap.TakeControl(type)) return false;
                var motor = _player.ActorController?.Motor;
                if (motor != null) motor.SetPositionAndRotation(place.position, place.rotation);
                else _player.transform.SetPositionAndRotation(place.position, place.rotation);
                place = outgoing;
            }
            else if (!_playerSwap.SwapTo(type, false, false)) return false;
            ReleaseCompanion(type);
            _handoffs[previous] = place;
            _activeIndex = index;
            // 이번 프레임의 동료 갱신은 이미 끝났으므로 마지막 시전자를 바로 복원한다.
            if (transferControl && _residentPlayerModels.TryGetValue(previous, out var resident)
                && resident.ModelData != null && resident.AssetLease?.Asset != null)
            {
                var lastCaster = PrepareCompanion(previous, resident);
                lastCaster.SetParty(_companions);
                lastCaster.ShowHandoffPose();
            }
            NotifyActivePlayerChanged();
            OnSwapCompleted?.Invoke(_player);
            return true;
        }

        private void SubscribeCombatEvents()
        {
            UnsubscribeCombatEvents();
            _player?.BindFieldCompanions(_companions);
            _subscribedCombat = _player?.GetCombat();
            if (_subscribedCombat != null)
            {
                _subscribedCombat.OnAttackHit += OnPlayerAttackHit;
                _player.UltimateFollowupPressed += OnFollowupPressed;
                _subscribedCombat.UltimateStarted += OnUltimateStarted;
                _subscribedCombat.UltimateEnded += OnUltimateEnded;
                _subscribedCombat.OnDefenseSucceeded += OnPlayerDefenseSucceeded;
            }
        }

        private void UnsubscribeCombatEvents()
        {
            ResetUltimateChain();
            if (_player) _player.UltimateFollowupPressed -= OnFollowupPressed;
            if (_player) _player.BindFieldCompanions(null);
            if (_subscribedCombat != null)
            {
                _subscribedCombat.OnAttackHit -= OnPlayerAttackHit;
                _subscribedCombat.UltimateStarted -= OnUltimateStarted;
                _subscribedCombat.UltimateEnded -= OnUltimateEnded;
                _subscribedCombat.OnDefenseSucceeded -= OnPlayerDefenseSucceeded;
            }
            _subscribedCombat = null;
        }

        private void OnPlayerAttackHit(AttackData attackData)
        {
            if (_player == null) return;

            CharacterActorType activeType = ActiveCharacterType;
            for (int i = 0; i < _battleOrder.Count; i++)
            {
                CharacterActorType type = _battleOrder[i];
                if (type == CharacterActorType.None || type == activeType) continue;

                if (_partySkillGaugeChargePerPlayerHit > 0f && !_ultimateOrder.Contains(type))
                {
                    float before = _player.GetSkillGaugeForCharacter(type);
                    _player.AddSkillGaugeForCharacter(type, _partySkillGaugeChargePerPlayerHit);
                    float current = _player.GetSkillGaugeForCharacter(type);
                    if (!Mathf.Approximately(before, current))
                        OnPartySkillGaugeChanged?.Invoke(type, current, _player.GetMaxSkillGaugeForCharacter(type));
                }
            }

            ChargeBenchConcerto(
                _config != null
                    ? Mathf.Max(0f, _config.concertoChargePerAttackHit)
                    : 6f);
        }

        private void OnPlayerDefenseSucceeded(DefenseOutcome outcome)
        {
            float amount = outcome switch
            {
                DefenseOutcome.PerfectGuard => _config != null
                    ? _config.concertoChargeOnPerfectGuard
                    : 20f,
                DefenseOutcome.AttackClash => _config != null
                    ? _config.concertoChargeOnParry
                    : 25f,
                DefenseOutcome.PerfectDodge => _config != null
                    ? _config.concertoChargeOnPerfectDodge
                    : 25f,
                _ => 0f,
            };
            ChargeBenchConcerto(Mathf.Max(0f, amount));
        }

        private void ChargeBenchConcerto(float amount)
        {
            if (_player == null || amount <= 0f) return;

            CharacterActorType activeType = ActiveCharacterType;
            for (int i = 0; i < _battleOrder.Count; i++)
            {
                CharacterActorType type = _battleOrder[i];
                if (type == CharacterActorType.None || type == activeType) continue;

                float before = _player.GetConcertoForCharacter(type);
                _player.AddConcertoForCharacter(type, amount);
                float current = _player.GetConcertoForCharacter(type);
                if (!Mathf.Approximately(before, current))
                {
                    OnConcertoChanged?.Invoke(
                        type,
                        current,
                        _player.GetMaxConcertoForCharacter(type));
                }
            }
        }

        // ─── 입력 등록 ────────────────────────────────────────────────────

        // Register/Unregister가 동일 델리게이트 참조를 써야 하므로 슬롯별 핸들러를 캐싱한다.
        private readonly Dictionary<string, Action<InputAction.CallbackContext>> _swapHandlers = new();

        private void RegisterSwapInputs()
        {
            if (!InputManager.Instance) return;

            foreach (var input in SwapInputs)
            {
                var handler = GetOrCreateSwapHandler(input.Action, input.BattleIndex);
                InputManager.Instance.RegisterInputEvent(
                    InputMapNames.PlayerAction, input.Action,
                    null, handler, null, null, null, InputLayer.Level_0);
            }
        }

        private void UnregisterSwapInputs()
        {
            if (!InputManager.Instance) return;

            foreach (var input in SwapInputs)
            {
                if (!_swapHandlers.TryGetValue(input.Action, out var handler)) continue;
                InputManager.Instance.UnRegisterInputEvent(
                    InputMapNames.PlayerAction, input.Action,
                    null, handler, null);
            }
        }

        private Action<InputAction.CallbackContext> GetOrCreateSwapHandler(string action, int battleIndex)
        {
            if (_swapHandlers.TryGetValue(action, out var existing))
                return existing;

            Action<InputAction.CallbackContext> handler = _ =>
            {
                if (RequestSwapTo(battleIndex))
                    InputManager.Instance?.InputBuffer.ConsumeInput(action);
            };
            _swapHandlers[action] = handler;
            return handler;
        }
    }
}
