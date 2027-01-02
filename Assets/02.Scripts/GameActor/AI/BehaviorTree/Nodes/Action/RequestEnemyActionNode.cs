using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;
using UPlayGround.State;
using UnityEngine;

namespace UPlayGround.AI.BehaviorTree
{
    public class RequestEnemyActionNode : BTActionNode
    {
        [SerializeField] private EnemyActionIntent _intent = EnemyActionIntent.None;
        [SerializeField] private EnemyActionStyle _style = EnemyActionStyle.None;
        [SerializeField] private AbilityAttackCategory _attackCategory = AbilityAttackCategory.None;
        [SerializeField] private AbilityAIRole _abilityRole = AbilityAIRole.None;
        [SerializeField] private bool _skipIfAlreadyInState = true;
        [SerializeField] private string _cooldownId;
        [SerializeField] private float _cooldownDuration;

        private readonly EnemyAttackTriggerRequest _triggerRequest = new();
        private bool _attackStarted;

        public EnemyActionIntent Intent
        {
            get => _intent;
            set => _intent = value;
        }

        public EnemyActionStyle Style
        {
            get => _style;
            set => _style = value;
        }

        public AbilityAttackCategory AttackCategory
        {
            get => _attackCategory;
            set => _attackCategory = value;
        }

        public AbilityAIRole AbilityRole
        {
            get => _abilityRole;
            set => _abilityRole = value;
        }

        public bool SkipIfAlreadyInState
        {
            get => _skipIfAlreadyInState;
            set => _skipIfAlreadyInState = value;
        }

        public string CooldownId
        {
            get => _cooldownId;
            set => _cooldownId = value;
        }

        public float CooldownDuration
        {
            get => _cooldownDuration;
            set => _cooldownDuration = Mathf.Max(0f, value);
        }

        protected override BTStatus OnUpdate()
        {
            if (_intent is EnemyActionIntent.Attack or EnemyActionIntent.Punish)
            {
                // 이미 발행한 공격은 유지하고 다음 공격 결정만 늦춘다. 방어 의도는 이 조건을 거치지 않는다.
                if (!_triggerRequest.TriggerIssued && !_attackStarted
                    && Context?.GetComponentCached<ActorMovementController>()?.Actor is MonsterActor { IsPetDistractionActive: true })
                    return BTStatus.Failure;
                // 비행 적의 공격은 Resolver의 Flying 분기를 거쳐야 정확한 상태(Flying_GroundAttack 등)로 전이된다.
                // 현재 슬롯 예약/리저브 흐름은 지상 전용이므로 비행 컨텍스트가 있으면 일반 Resolver 경로로 위임한다.
                if (Context?.GetComponentCached<EnemyFlyingAIContext>() == null)
                    return UpdateAttackRequest();
            }

            var request = CreateRequest();
            if (_intent == EnemyActionIntent.Counter && !TryReserveCounterSlot(request)) return BTStatus.Failure;
            if (!EnemyActionResolver.TryTransition(Context, request, _skipIfAlreadyInState, out var failureReason))
            {
                if (_intent == EnemyActionIntent.Counter)
                    EnemyActionResolver.ReleaseUncommittedAttackSlot(Context, Context?.GetComponentCached<ActorMovementController>());
                Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, failureReason ?? string.Empty);
                Context?.DebugTrace?.Record(this, "RequestActionFailure", BTStatus.Failure, failureReason);
                return BTStatus.Failure;
            }

            Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, string.Empty);
            CombatIntentHistoryUtility.RecordSelectedIntentExecution(Context?.Blackboard);
            return BTStatus.Success;
        }

        protected override void OnStart()
        {
            _attackStarted = false;
            _triggerRequest.Reset();
        }

        protected override void OnStop()
        {
            _triggerRequest.Stop();
            _attackStarted = false;
        }

        /// <summary>BT가 고른 반격도 무리의 공격 순번을 받는다. 방어에 성공해 이어지는 반격은 이 경로를 거치지 않는다.</summary>
        private bool TryReserveCounterSlot(EnemyActionRequest request)
        {
            var aiContext = Context?.GetComponentCached<EnemyAIContext>();
            if (aiContext == null) return true;

            // 실행하지 못할 요청이 순번과 협공 간격을 소모하지 않게 먼저 거른다.
            var controller = Context.GetComponentCached<ActorMovementController>();
            if (!EnemyActionResolver.IsCooldownReady(Context, _cooldownId)
                || EnemyActionResolver.IsTransitionBlockedByActionLock(controller != null ? controller.CurrentState : null, request, out _))
                return false;

            bool reserved = aiContext.TryRequestAttackSlot();
            Context.Blackboard?.SetBool(EnemyBlackboardKeys.HasAttackSlot, reserved);
            if (!reserved)
                Context.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, "반격할 공격 순번을 확보하지 못했습니다.");
            return reserved;
        }

        private BTStatus UpdateAttackRequest()
        {
            var controller = Context?.GetComponentCached<ActorMovementController>();
            if (controller == null)
                return BTStatus.Failure;

            if (_triggerRequest.TriggerIssued)
            {
                BTStatus triggerStatus = _triggerRequest.Update();
                if (_triggerRequest.ConsumeAcceptedSignal())
                {
                    _attackStarted = true;
                    CombatIntentHistoryUtility.RecordSelectedIntentExecution(
                        Context?.Blackboard);
                    EnemyActionResolver.RecordCooldown(
                        Context,
                        _cooldownId,
                        _cooldownDuration);
                }
                if (triggerStatus == BTStatus.Failure)
                {
                    Context?.Blackboard?.SetBool(
                        EnemyBlackboardKeys.HasAttackSlot,
                        false);
                    Context?.Blackboard?.SetString(
                        EnemyBlackboardKeys.ResolverFailureReason,
                        "공격 Ability 트리거가 거부되었습니다.");
                }
                return triggerStatus;
            }

            if (controller.CurrentState?.StateId == ActorStateId.Attack)
                return BTStatus.Failure;

            if (_attackStarted)
                return BTStatus.Success;

            var request = CreateRequest();
            if (EnemyActionResolver.IsTransitionBlockedByActionLock(controller.CurrentState, request, out var lockReason))
            {
                Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, lockReason ?? string.Empty);
                Context?.DebugTrace?.Record(this, "RequestAttackBlocked", BTStatus.Failure, lockReason);
                return BTStatus.Failure;
            }

            if (!EnemyActionResolver.IsCooldownReady(Context, _cooldownId))
            {
                Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, $"쿨다운이 준비되지 않았습니다. cooldownId={_cooldownId}");
                return BTStatus.Failure;
            }

            var combat = Context.GetComponentCached<EnemyCombat>();
            var aiContext = Context.GetComponentCached<EnemyAIContext>();
            var detection = Context.GetComponentCached<EnemyDetection>();
            if (combat == null || aiContext == null || detection == null || !detection.HasTarget)
            {
                Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, "공격 요청에 필요한 Combat/AIContext/Detection/Target이 없습니다.");
                return BTStatus.Failure;
            }

            // 대기 중 사선이 바뀔 수 있으므로 슬롯 예약 전에 현재 타겟을 다시 확인한다.
            if (!detection.HasLineOfSightToCurrentTarget())
            {
                Context.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, "타겟으로 향하는 사선이 가려졌습니다.");
                return BTStatus.Failure;
            }

            if (!combat.HasAvailableSkillAtDistance(
                    detection.DistanceToTarget,
                    _attackCategory,
                    _abilityRole))
            {
                string detail =
                    $"현재 거리에서 사용 가능한 공격이 없습니다. "
                    + $"distance={detection.DistanceToTarget:0.00}, "
                    + $"category={_attackCategory}, role={_abilityRole}; "
                    + combat.BuildAbilitySelectionDiagnosticSummary();
                Context?.Blackboard?.SetString(
                    EnemyBlackboardKeys.ResolverFailureReason,
                    detail);
                Context?.DebugTrace?.Record(
                    this,
                    "AbilitySelectionRejected",
                    BTStatus.Failure,
                    detail);
                return BTStatus.Failure;
            }

            if (!aiContext.TryRequestAttackSlot())
            {
                Context?.Blackboard?.SetBool(EnemyBlackboardKeys.HasAttackSlot, false);
                Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, "공격 슬롯을 확보하지 못했습니다.");
                return BTStatus.Failure;
            }

            Context?.Blackboard?.SetBool(EnemyBlackboardKeys.HasAttackSlot, true);
            Context?.Blackboard?.SetString(EnemyBlackboardKeys.ResolverFailureReason, string.Empty);
            combat.ReserveAttackSelection(_attackCategory, _abilityRole);
            aiContext.NotifyBTAttackStarted();
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
            Context.RemoteIntent?.MarkAttackRequest();
#endif
            _triggerRequest.Issue(combat, aiContext, _attackCategory);
            BTStatus status = _triggerRequest.Update();
            if (_triggerRequest.ConsumeAcceptedSignal())
            {
                CombatIntentHistoryUtility.RecordSelectedIntentExecution(
                    Context?.Blackboard);
                EnemyActionResolver.RecordCooldown(
                    Context,
                    _cooldownId,
                    _cooldownDuration);
                _attackStarted = true;
            }
            if (status == BTStatus.Failure)
            {
                Context?.Blackboard?.SetBool(EnemyBlackboardKeys.HasAttackSlot, false);
                Context?.Blackboard?.SetString(
                    EnemyBlackboardKeys.ResolverFailureReason,
                    "공격 Ability 트리거가 거부되었습니다.");
            }
            return status;
        }

        private EnemyActionRequest CreateRequest()
        {
            return new EnemyActionRequest(
                intent: _intent,
                style: _style,
                attackCategory: _attackCategory,
                cooldownId: _cooldownId,
                cooldownDuration: _cooldownDuration,
                abilityRole: _abilityRole);
        }
    }
}
