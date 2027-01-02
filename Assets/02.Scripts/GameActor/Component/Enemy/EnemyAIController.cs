using UnityEngine;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.AI.Debugging;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Group;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.State;
using Random = UnityEngine.Random;

namespace UPlayGround.Components
{
    /// <summary>
    /// 적 행동 결정자
    /// 플레이어 상태를 관찰하여 반응형으로 행동을 결정한다.
    /// 공격적 접근 + 불확실한 전환 + 빠른 리듬이 핵심.
    /// </summary>
    public class EnemyAIController : EnemyAIContext, IEnemyAIController, IManagedTick
    {
        [HideInInspector, SerializeField] private EnemyBehaviorSO _behaviorData;

        [Header("References")]
        [SerializeField] private EnemyDetection          _detection;
        [SerializeField] private ActorMovementController _movementController;
        [SerializeField] private EnemyCombat             _combat;
        [SerializeField] private EnemyTacticalMemory     _memory;
        [SerializeField] private BehaviorTreeRunner      _behaviorTreeRunner;

#if UNITY_EDITOR
        [Header("에디터 진단")]
        [Tooltip("활성화하면 전투 의도 타임라인과 인카운터 리플레이 기록 컴포넌트를 런타임에 추가합니다.")]
        [SerializeField] private bool _enableEditorCombatDiagnostics;
#endif

        private Vector3       _spawnPosition;
        private float         _maxAttackRange;
        private float         _maxMeleeAttackRange;
        private float         _effectiveOptimalCombatDistance;
        private bool          _hasGuardMotion;
        protected BehaviorPhase _currentPhase;

        // 전투 리듬 제어
        /// <summary> 다음 공격까지 기다리는 '의도적 지연 시간'. 매번 랜덤으로 변한다. </summary>
        private float _nextActionDelay;
        /// <summary> 현재 전투 행동 후 경과 타이머 </summary>
        private float _actionCooldownTimer;
        /// <summary> 연속 후퇴 방지 카운터 </summary>
        protected int _consecutiveDefensiveCount;

        // BehaviorData가 없을 때만 쓰는 폴백. 템포 조정은 EnemyBehaviorSO에서 한다.
        private const float FALLBACK_ACTION_DELAY_MIN      = 0.5f;
        private const float FALLBACK_ACTION_DELAY_MAX      = 1.5f;
        private const float FALLBACK_MISS_PENALTY_MIN      = 0.6f;
        private const float FALLBACK_MISS_PENALTY_MAX      = 1.2f;
        private const float FALLBACK_COMBO_DELAY_MIN       = 0.12f;
        private const float FALLBACK_COMBO_DELAY_MAX       = 0.38f;
        // 그룹 연동
        private MonsterGroupController _groupController;
        private MemberPriority         _memberPriority;
        private MonsterActor           _monster;
        private AttackType             _myAttackType; // Start()에서 1회 결정, 런타임 불변
        private AgentTickManager        _tickManager;

        // SO 값 접근
        private EnemyBehaviorSO data => _behaviorData;

        public override EnemyBehaviorSO BehaviorData => _behaviorData;
        public override BehaviorPhase CurrentPhase => _currentPhase;
        public override float HealthPercent => _monster != null ? _monster.GetHealthPercent() : 1f;
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        private bool FilmPatrol => _detection && _detection.FilmPatrolOnly;
#else
        private const bool FilmPatrol = false;
#endif
        public override float PatrolRadius    => FilmPatrol ? 1.2f : data?.patrolRadius ?? 5f;
        public override float PatrolWaitTime  => data?.patrolWaitTime  ?? 2f;
        public override Vector3 SpawnPosition => _detection != null ? _detection.AggroAnchorPosition : _spawnPosition;
        public override bool EnablePatrol     => FilmPatrol || (data?.enablePatrol ?? true);
        public override bool IsInvestigating => _detection != null && _detection.IsInvestigating && !(data && data.stationary);
        public override bool FaceTargetWhileIdle       => data?.faceTargetWhileIdle       ?? false;
        public override float IdleFaceTargetSharpness  => data?.idleFaceTargetSharpness   ?? 6f;
        public override float GuardDuration   => data?.guardDuration   ?? 1.5f;
        public override float RetreatDistance => Mathf.Max(data?.retreatDistance ?? 3f,
            _groupController != null ? _groupController.GetFleeDistance(_monster) : 0f);
        public override float CircleDuration  => data?.circleDuration  ?? 2.5f;
        public override bool HasGuardMotion   => _hasGuardMotion;
        public MonsterGroupController Group => _groupController;
        /// <summary> 현재 플레이어(타겟)를 인식하고 추적 중인지 여부 </summary>
        public bool HasAggroTarget   => _detection != null && _detection.HasTarget;

        public float ContinueAttackChance => _currentPhase?.continueAttackChance ?? data?.continueAttackChance ?? 0.3f;
        public float GuardChance          => _currentPhase?.guardChance          ?? data?.guardChance          ?? 0.25f;
        public float RetreatChance        => _currentPhase?.retreatChance        ?? data?.retreatChance        ?? 0.2f;
        public override float ChaseSpeedMultiplier => data && data.stationary ? 0f :
            _currentPhase?.chaseSpeedMultiplier ?? data?.chaseSpeedMultiplier ?? 1.2f;

        public override float OptimalCombatDistance  => _effectiveOptimalCombatDistance;
        public override float MinCombatDistance      => data?.minCombatDistance      ?? 1.5f;
        public bool  MaintainDistance       => data?.maintainDistance       ?? true;
        public override float ChaseStopDistance      => data?.chaseStopDistance      ?? 2.0f;
        public override float PersonalSpaceDistance  => data?.personalSpaceDistance  ?? 0.8f;
        public override GroupIntentBias CurrentGroupIntentBias
            => _groupController != null && _monster != null
                ? _groupController.GetIntentBias(_monster, _myAttackType)
                : GroupIntentBias.Neutral;
        public override GroupCombatRole GroupRole => _groupController != null ? _groupController.GetRole(_monster) : GroupCombatRole.None;
        public override GroupMorale GroupMorale => _groupController != null ? _groupController.GetMorale(_monster) : GroupMorale.Steady;
        public override bool IsActionDelayElapsed => _actionCooldownTimer >= _nextActionDelay;
        public override MonsterGroupMemory CurrentGroupMemory => _groupController != null ? _groupController.Memory : null;

        #region Mono & Init
        public void Init(EnemyBehaviorSO data)
        {
            _behaviorData = data;
            EnsureBehaviorTreeRunner();
        }

        public void Init(ActorDefinitionSO definition)
        {
            if (definition?.EffectiveBehaviorData == null) return;
            Init(definition.EffectiveBehaviorData);
        }

        protected virtual void Awake()
        {
            _detection          ??= GetComponent<EnemyDetection>();
            _movementController ??= GetComponent<ActorMovementController>();
            _combat             ??= GetComponent<EnemyCombat>();
            // 전술 기억은 프리팹 저작이 아니라 지상 AI의 필수 런타임 의존성이다.
            // 이 컴포넌트가 없으면 ConsecutiveAttackCountNode와 Memory.Player.* 조건이
            // 전부 실패로 고정돼 BT의 공격 분기가 통째로 죽는다(보스 BT는 폴백조차 없다).
            // 부착을 프리팹 저작에 맡기지 말 것.
            _memory             ??= gameObject.GetOrAddComponent<EnemyTacticalMemory>();
            if (_movementController is EnemyMovementController movement) movement.SetCombatMemory(_memory);
            _behaviorTreeRunner ??= GetComponent<BehaviorTreeRunner>();
#if UNITY_EDITOR
            if (_enableEditorCombatDiagnostics)
            {
                if (GetComponent<IntentScoreTimeline>() == null)
                    gameObject.AddComponent<IntentScoreTimeline>();
                if (GetComponent<EncounterReplayRecorder>() == null)
                    gameObject.AddComponent<EncounterReplayRecorder>();
            }
#endif
            _monster             = GetComponent<MonsterActor>();
            if (_monster?.Definition != null)
                Init(_monster.Definition);
            _spawnPosition       = transform.position;
            if (_detection != null)
            {
                _detection.OnTargetAcquiredExternally += HandleTargetAcquired;
                _detection.OnTargetLost += HandleTargetLost;
            }
            EnsureBehaviorTreeRunner();

        }

        protected virtual void Start()
        {
            _effectiveOptimalCombatDistance = data?.optimalCombatDistance ?? 2.5f;

            if (_combat?.AbilitySet != null)
            {
                _maxAttackRange = _combat.GetMaxAttackRange();
                _maxMeleeAttackRange = _combat.GetMaxMeleeAttackRange();
                if (_effectiveOptimalCombatDistance > _maxAttackRange)
                    _effectiveOptimalCombatDistance = _maxAttackRange * 0.8f;
            }
            else
            {
                _maxAttackRange = 2.5f;
            }

            _myAttackType = MonsterGroupSlotPolicy.ResolveAttackType(
                _combat != null && _combat.HasAttackType(AttackType.Ranged),
                _combat == null || _combat.HasAttackType(AttackType.Melee),
                data != null ? data.aiRole : EnemyAIRole.Melee);

            var actor = GetComponent<GameActor>();
            _hasGuardMotion = actor?.Animator?.HasMotion(UPlayGround.Data.Actor.Animation.MotionTags.Guard) ?? false;

            RollNextActionDelay();
            EnsureBehaviorTreeRunner();
        }

        protected virtual void OnEnable()
        {
            if (!Application.isPlaying)
                return;

            _tickManager = AgentTickManager.Instance;
            _tickManager?.Register(_monster, this);
        }

        protected virtual void OnDisable()
        {
            _tickManager?.Unregister(GetComponent<GameActor>(), this);
            _tickManager = null;
        }

        protected virtual void OnDestroy()
        {
            if (_detection != null)
            {
                _detection.OnTargetAcquiredExternally -= HandleTargetAcquired;
                _detection.OnTargetLost -= HandleTargetLost;
            }
        }

        public virtual void ManagedTick(float deltaTime)
        {
            _actionCooldownTimer += deltaTime;

            if (_detection != null)
            {
                if(_detection.HasTarget && _memory != null)
                    _memory.SetPlayerTarget(_detection.CurrentTarget);
                if (_detection.HasTarget)
                    _groupController?.Memory?.SetPlayerTarget(_detection.CurrentTarget);
            }
        }

        #endregion

        private void EnsureBehaviorTreeRunner()
        {
            if (_behaviorData?.behaviorTree == null)
                return;

            _behaviorTreeRunner ??= GetComponent<BehaviorTreeRunner>();
            _behaviorTreeRunner ??= gameObject.AddComponent<BehaviorTreeRunner>();
            _behaviorTreeRunner.SetTreeAsset(
                _behaviorData.behaviorTree as BehaviorTreeAsset,
                // Runner.OnEnable이 프리팹에 직렬화된 구형 BT를 먼저 시작했더라도
                // ActorDefinition/BehaviorData가 지정한 BT가 런타임의 단일 소스가 되어야 한다.
                // 실행 중 재시작을 막으면 SourceTree만 교체되고 RuntimeTree는 구형 복제본으로 남는다.
                restartIfRunning: true);

            if (isActiveAndEnabled && !_behaviorTreeRunner.IsRunning && !_behaviorTreeRunner.IsPaused)
                _behaviorTreeRunner.StartTree();
        }

        private void HandleTargetAcquired()
        {
            if (_movementController == null || _detection == null || !_detection.HasTarget)
                return;

            // 대화 연출 홀드 중에는 추격 전환도 경보 전파도 하지 않는다.
            // 이 경로는 BT를 거치지 않으므로, BT를 멈춰도 여기서 세워둔 액터가 다시 움직인다.
            if (_monster != null && _monster.IsDialogueStaged)
                return;

            ActorStateId? stateId = _movementController.CurrentState?.StateId;
            if (stateId is not (ActorStateId.Idle or ActorStateId.Patrol))
                return;

            _groupController?.AlertGroup(_detection.CurrentTarget, _monster);
            if (data && data.stationary) return;
            if (_movementController.CurrentState?.BlocksBehaviorTree == true)
                return;

            _movementController.TransitionToState(
                ActorStateId.Chase,
                EnemyChaseContext.Default);
        }

        #region 페이즈
        public override void UpdatePhase(float hpPercent)
        {
            if (data?.phases == null || data.phases.Length == 0) return;

            foreach (var phase in data.phases)
            {
                if (hpPercent <= phase.hpThreshold)
                {
                    if (_currentPhase == phase) return;
                    _currentPhase = phase;
                    OnPhaseEntered(phase);
                    return;
                }
            }
        }

        private void OnPhaseEntered(BehaviorPhase phase)
        {
            Debug.Log($"[EnemyAIController] {gameObject.name} 페이즈 전환 → {phase.phaseName}");
            if (phase.abilitySetOverride != null && _combat != null)
            {
                _combat.Init(phase.abilitySetOverride);
                _maxAttackRange = _combat.GetMaxAttackRange();
                _maxMeleeAttackRange = _combat.GetMaxMeleeAttackRange();
                if (_maxAttackRange > 0f)
                    _effectiveOptimalCombatDistance =
                        Mathf.Min(data?.optimalCombatDistance ?? 2.5f, _maxAttackRange);
            }
            _memory?.ResetAttackCount();
            _consecutiveDefensiveCount = 0;
            RollNextActionDelay(); // 페이즈 전환 시 즉시 행동 템포 리셋
        }

        #endregion

        #region BT 콜백

        public override void DecidePostAttack(bool attackHit)
        {
            // 수비 자세나 검 충전에는 명중·헛침 기록을 남기지 않는다.
            if (_combat != null && _combat.ActivePattern?.IsPreparation == true)
            {
                RollNextActionDelay();
                _behaviorTreeRunner?.Context?.Blackboard?.SetFloat(EnemyBlackboardKeys.NextActionAllowedTime,
                    Time.time + _nextActionDelay);
                _movementController.TransitionToState(ActorStateId.Idle);
                return;
            }
            if (attackHit) _memory?.NotifyAttackLanded();
            else           _memory?.NotifyAttackMissed();
            if (attackHit) _groupController?.Memory?.NotifyAttackLanded();
            else           _groupController?.Memory?.NotifyAttackMissed();

            _actionCooldownTimer = 0f;
            RollNextActionDelay();

            if (!attackHit)
            {
                _nextActionDelay += RollRange(
                    data?.missActionDelayPenaltyMin ?? FALLBACK_MISS_PENALTY_MIN,
                    data?.missActionDelayPenaltyMax ?? FALLBACK_MISS_PENALTY_MAX);
            }
            else
            {
                var maxComboPressure = 2;
                var blackboard = _behaviorTreeRunner?.Context?.Blackboard;
                if (blackboard != null
                    && blackboard.TryGetInt(EnemyBlackboardKeys.AIMaxComboPressureCount, out var configuredMax))
                {
                    maxComboPressure = Mathf.Max(1, configuredMax);
                }

                if (_memory != null && _memory.ConsecutiveAttackCount < maxComboPressure)
                    _nextActionDelay = RollRange(
                        data?.comboPressureDelayMin ?? FALLBACK_COMBO_DELAY_MIN,
                        data?.comboPressureDelayMax ?? FALLBACK_COMBO_DELAY_MAX)
                        * ResolveLevelActionDelayScale();
            }

            _behaviorTreeRunner?.Context?.Blackboard?.SetFloat(
                EnemyBlackboardKeys.NextActionAllowedTime,
                Time.time + _nextActionDelay);

            _movementController.TransitionToState(ActorStateId.Idle);
        }

        #endregion

        #region 기타
        
        public override bool CanUseSkill()
        {
            return _combat != null
                   && _detection != null
                   && _detection.HasTarget
                   && _combat.HasAvailableSkillAtDistance(_detection.DistanceToTarget);
        }

        public override bool TryRequestAttackSlot()
        {
            if (_groupController == null || _monster == null)
                return true;

            return _groupController.RequestAttackSlot(_monster, _myAttackType);
        }

        public override bool CanRequestAttackSlot()
            => _groupController == null || _monster == null || _groupController.CanRequestAttackSlot(_monster, _myAttackType);

        public override Vector3 GetGroupSeparation(float radius)
        {
            if (_groupController == null || _monster == null)
                return Vector3.zero;

            return _groupController.ComputeSeparation(_monster, radius);
        }

        public override bool TryGetFormationSlotPosition(float radius, out Vector3 position)
        {
            position = default;
            if (_groupController == null || _monster == null || _detection == null || !_detection.HasTarget)
                return false;

            return _groupController.TryGetFormationSlotPosition(
                _monster,
                _detection.CurrentTarget.position,
                _detection.CurrentTarget.forward,
                radius,
                out position);
        }

        public override bool TryGetChaseFormationPosition(
            float targetDistance,
            out Vector3 position,
            out float arrivalTolerance)
        {
            position = default;
            arrivalTolerance = 0f;
            if (_groupController == null || _monster == null || _detection == null || !_detection.HasTarget)
                return false;

            return _groupController.TryGetChaseFormationPosition(
                _monster,
                _detection.CurrentTarget.position,
                _detection.CurrentTarget.forward,
                targetDistance,
                out position,
                out arrivalTolerance);
        }

        private void HandleTargetLost()
        {
            _memory?.SetPlayerTarget(null);
            if (_monster == null)
                return;

            // 공격 모션이 끝날 때까지 슬롯 소유권을 유지해야 그룹 동시 공격 제한이 깨지지 않는다.
            // Chase 등에서 미리 확보한 예약만 타겟 상실 시 즉시 정리한다.
            if (_movementController?.CurrentState?.StateId is not (ActorStateId.Attack or ActorStateId.Counter))
            {
                _groupController?.ReleaseAttackSlot(_monster);
                _behaviorTreeRunner?.Context?.Blackboard?.SetBool(
                    EnemyBlackboardKeys.HasAttackSlot,
                    false);
            }

            _groupController?.ReleaseFormationSlot(_monster);
        }

        public override void NotifyBTAttackStarted()
        {
            _actionCooldownTimer = 0f;
            _consecutiveDefensiveCount = 0;
            _memory?.NotifyCombatAction();

            if (_detection != null && _detection.HasTarget)
                _groupController?.AlertGroup(_detection.CurrentTarget, _monster);
        }

        /// <summary> 다음 행동까지의 대기 시간을 랜덤으로 결정 </summary>
        private void RollNextActionDelay()
        {
            _nextActionDelay = RollRange(
                data?.actionDelayMin ?? FALLBACK_ACTION_DELAY_MIN,
                data?.actionDelayMax ?? FALLBACK_ACTION_DELAY_MAX)
                * ResolveLevelActionDelayScale();
            _actionCooldownTimer = 0f;
        }

        /// <summary>레벨 성향과 무리의 분노가 만드는 템포 배율. 둘 다 없으면 1.</summary>
        private float ResolveLevelActionDelayScale()
        {
            var band = data?.levelTendency != null && _monster != null
                ? data.levelTendency.ResolveBand(_monster.Level)
                : null;
            return (band?.actionDelayScale ?? 1f)
                * (_groupController != null ? _groupController.GetActionDelayMultiplier(_monster) : 1f);
        }

        /// <summary>저작 실수로 min &gt; max가 되어도 Random.Range가 뒤집히지 않도록 정렬해서 뽑는다.</summary>
        private static float RollRange(float min, float max)
        {
            return Random.Range(Mathf.Min(min, max), Mathf.Max(min, max));
        }

        /// <summary>
        /// 플레이어 패리로 공격이 무효화됐을 때 호출.
        /// 다음 행동까지 대기 시간을 늘려 플레이어에게 반격 창을 열어준다.
        /// </summary>
        public void OnParried()
        {
            _actionCooldownTimer = 0f;
            _nextActionDelay     = Mathf.Max(_nextActionDelay, UnityEngine.Random.Range(1.0f, 2.0f));
            _memory?.NotifyAttackMissed();
            Debug.Log($"[EnemyAIController] {gameObject.name} 패리 처리 - 다음 행동까지 {_nextActionDelay:F2}초 대기");
        }

        public float GetMaxAttackRange() => _maxAttackRange;
        public float GetMaxMeleeAttackRange() => _maxMeleeAttackRange;

        public override Vector3 GetRandomPatrolPoint()
        {
            Vector2 c = Random.insideUnitCircle * PatrolRadius;
            return SpawnPosition + new Vector3(c.x, 0, c.y);
        }

        /// <summary>
        /// MonsterGroupController가 Awake 또는 동적 소환 시 주입한다.
        /// </summary>
        public void SetGroup(MonsterGroupController group, MemberPriority priority)
        {
            _groupController = group;
            _memberPriority  = priority;
        }

        /// <summary> EnemyAttackState.OnExit에서 호출. 점유한 슬롯을 반환한다. </summary>
        public override void ReleaseGroupSlot()
        {
            if (_monster != null)
                _groupController?.NotifyMemberAttackEnded(_monster);

            _behaviorTreeRunner?.Context?.Blackboard?.SetBool(
                EnemyBlackboardKeys.HasAttackSlot,
                false);
        }

        public override void ReleaseFormationSlot()
        {
            if (_monster != null)
                _groupController?.ReleaseFormationSlot(_monster);
        }

        /// <summary> AerialBehaviorLayer가 페이즈 오버라이드 접근에 사용 </summary>
        public EnemyBehaviorSO GetBehaviorSO() => _behaviorData;

        public void Freeze()
        {
            if (this == null) return;
            if (_movementController == null || _movementController.CurrentState?.StateId == ActorStateId.Death) return;
            _behaviorTreeRunner?.DisableBehavior(pause: true);
            enabled = false;
            _movementController.TransitionToState(ActorStateId.Idle);
        }

        public void Unfreeze()
        {
            if (this == null) return;
            enabled = true;
            _behaviorTreeRunner?.EnableBehavior();
        }
        #endregion
    }
}
