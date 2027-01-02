using UnityEngine;
using UPlayGround.Data.Enemy;
using UPlayGround.State;

namespace UPlayGround.Components
{
    public partial class EnemyTacticalMemory
    {
        private readonly EnemyPerceptionDelay _perception = new();
        private bool _hasReactionDelay;

        private PlayerReadFlags ReadLivePlayer()
        {
            var flags = PlayerReadFlags.None;
            var state = _playerController != null ? _playerController.CurrentState : null;
            if (state == null) return flags;
            if (IsPlayerInCombatState()) flags |= PlayerReadFlags.Attacking;
            if (IsPlayerGuardState(state.StateName)) flags |= PlayerReadFlags.Guarding;
            if (state.StateName == "Hit") flags |= PlayerReadFlags.Staggered;
            if (IsPlayerRecoveringNow()) flags |= PlayerReadFlags.Recovering;
            if ((state.StateTags & ActorStateTag.CastingOrCharging) != 0) flags |= PlayerReadFlags.CastingOrCharging;
            return flags;
        }

        private void UpdatePerception()
        {
            var strategy = ResolveStrategy();
            float max = strategy != null ? Mathf.Max(strategy.reactionDelayMin, strategy.reactionDelayMax) : 0f;
            _hasReactionDelay = max > 0f;
            if (!_hasReactionDelay) return;
            float min = Mathf.Min(strategy.reactionDelayMin, strategy.reactionDelayMax);
            _perception.Observe(ReadLivePlayer(), Time.time, Random.Range(min, max));
        }

        private void ResetPerception() => _perception.Reset();

        private bool Perceives(PlayerReadFlags flag, bool live)
            => _hasReactionDelay ? (_perception.Perceived & flag) != 0 : live;

        private EnemyCombatStrategySO ResolveStrategy()
        {
            if (_selfContext == null) return null;
            var phase = _selfContext.CurrentPhase;
            if (phase != null && phase.combatStrategyOverride != null) return phase.combatStrategyOverride;
            var data = _selfContext.BehaviorData;
            return data != null ? data.combatStrategy : null;
        }
    }
}
