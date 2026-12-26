using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.State;
using UnityEngine;

namespace UPlayGround
{
    /// <summary>약공격 연타에 버티며 되받아치는 규칙 연동.</summary>
    public partial class MonsterActor
    {
        private EnemyDefiance _defiance;
        private float _shatterStunSeconds;
        private float _nextDefianceTime;

        /// <summary>지금 버티는 중인 상태. 버티지 않으면 null이다.</summary>
        public EnemyDefiance ActiveDefiance => _defiance != null && _defiance.IsActive ? _defiance : null;

        /// <summary>버티기까지 이어 맞아야 하는 약공격 횟수. 버티지 않는 적은 닿을 수 없는 값이다.</summary>
        public int DefianceRequiredLightHits => ResolveDefianceRule()?.requiredLightHits ?? int.MaxValue;

        /// <summary>정책이 켜져 있고, 다시 버틸 시간이 되었고, 다른 적이 버티고 있지 않으며, 몸을 가눌 수 있는 상태인지 확인한다.</summary>
        public bool CanBeginDefiance()
        {
            if (ActiveDefiance != null) return true;
            return ResolveDefianceRule() != null
                && Time.time >= _nextDefianceTime
                && IsAlive()
                && EnemyDefiance.IsAvailableFor(_defiance)
                && _externalHitReactionSuppressionCount == 0
                && MovementController?.CurrentState?.StateId is ActorStateId.Idle or ActorStateId.Hit
                    or ActorStateId.Chase or ActorStateId.Circle or ActorStateId.Flank or ActorStateId.Retreat or ActorStateId.Patrol
                && MovementController.Motor.GroundingStatus.IsStableOnGround;
        }

        /// <summary>버티기를 시작한다. 피격 경직 중이면 경직을 풀어 바로 공격을 고를 수 있게 한다.</summary>
        public bool TryBeginDefiance()
        {
            if (ActiveDefiance != null) return true;
            if (!CanBeginDefiance()) return false;
            if (_defiance == null && !TryGetComponent(out _defiance))
                _defiance = gameObject.AddComponent<EnemyDefiance>();
            CombatReactionPolicySO.DefianceRule rule = ResolveDefianceRule();
            _defiance.Begin(rule);
            _nextDefianceTime = Time.time + rule.cooldownSeconds;
            if (MovementController.CurrentState?.StateId == ActorStateId.Hit)
                MovementController.TransitionToState(ActorStateId.Idle);
            return true;
        }

        /// <summary>이 적에게 적용되는 버티기 규칙. 등급 규칙이 꺼져 있거나 레벨이 모자라면 null이다.</summary>
        private CombatReactionPolicySO.DefianceRule ResolveDefianceRule()
        {
            ActorDefinitionSO definition = Definition;
            CombatReactionPolicySO.DefianceRule rule = CombatPolicyResolver.GetDefiance(
                definition != null ? definition.EffectiveCombatReactionPolicy : null, Grade);
            if (rule == null) return null;
            bool carriesShield = definition != null && definition.EffectiveBehaviorData is { carriesShield: true };
            return rule.AllowsLevel(Level, carriesShield) ? rule : null;
        }

        /// <summary>강공격이나 기술이 버티기를 끊었으면 경직을 무너뜨리고 긴 기절을 예약한다.</summary>
        private bool TryShatterDefiance(in HitContext hit)
        {
            // 띄우는 타격으로 끊으면 기절 없이 떠오른다. 쓰지 않은 기절 시간이 다음 기절로 넘어가지 않게 매 타격마다 비운다.
            _shatterStunSeconds = 0f;
            if (ActiveDefiance == null || !EnemyDefiance.Shatters(hit.AttackKind, hit.IsCounterAttack)) return false;
            _shatterStunSeconds = ResolveDefianceRule()?.shatterStunSeconds ?? 0f;
            _defiance.Shatter();
            _poiseStat?.ForcePoiseBreak();
            return true;
        }

        private bool HoldsAgainst(in HitContext hit)
            => ActiveDefiance != null && !EnemyDefiance.Shatters(hit.AttackKind, hit.IsCounterAttack);

        private GameActorState CreateStunState(in HitContext hit)
        {
            float seconds = _shatterStunSeconds;
            _shatterStunSeconds = 0f;
            return seconds > 0f
                ? new EnemyStunState(MovementController, seconds, preferGuardBreakMotion: true)
                : new EnemyStunState(MovementController, hit);
        }
    }
}
