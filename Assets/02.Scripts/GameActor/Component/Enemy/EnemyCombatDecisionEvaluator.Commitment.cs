using UPlayGround.AI.CombatDecision;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Group;
using UnityEngine;

namespace UPlayGround.Components
{
    public partial class EnemyCombatDecisionEvaluator
    {
        private IntentCommitment _commitment;
        private bool _hasCommitment;

        /// <summary>전략에 유지 시간이 있으면 고른 의도를 지키고, 없으면 판단할 때마다 다시 고른다.</summary>
        private IntentScore SelectIntent(in IntentEvaluationContext ctx, BehaviorPhase phase, EnemyBehaviorSO behavior)
        {
            var strategy = phase != null && phase.combatStrategyOverride != null
                ? phase.combatStrategyOverride
                : behavior != null ? behavior.combatStrategy : null;
            if (strategy == null || strategy.maximumCommitmentSeconds <= 0f)
            {
                _hasCommitment = false;
                return SelectWeightedTopIntent(strategy != null ? strategy.intentSharpness : 1f);
            }

            float now = Time.time;
            bool hasOpening = ctx.IsPlayerStaggered || ctx.IsPlayerRecovering;
            int targetId = _detection.CurrentTarget.GetInstanceID();
            GroupMorale morale = _context != null ? _context.GroupMorale : GroupMorale.Steady;
            if (_hasCommitment)
            {
                var input = new IntentCommitmentInput
                {
                    Now = now,
                    Score = GetScore(_commitment.Intent),
                    LastHitTime = _memory != null ? _memory.LastHitTime : float.NegativeInfinity,
                    LastActionTime = _memory != null ? _memory.LastCombatActionTime : float.NegativeInfinity,
                    IsPoiseBroken = ctx.IsPoiseBroken,
                    HasOpening = hasOpening,
                    IsReady = ctx.ActionDelayElapsed,
                    TargetId = targetId,
                    Morale = morale
                };
                if (IntentCommitmentPolicy.CanKeep(in _commitment, in input))
                    return new IntentScore(_commitment.Intent, input.Score);
            }

            IntentScore selected = SelectWeightedTopIntent(strategy.intentSharpness);
            float minimum = Mathf.Min(strategy.minimumCommitmentSeconds, strategy.maximumCommitmentSeconds);
            _commitment = new IntentCommitment(
                selected.Intent, now, now + minimum,
                now + Random.Range(Mathf.Max(minimum, strategy.maximumCommitmentSeconds * 0.6f), strategy.maximumCommitmentSeconds),
                hasOpening, ctx.ActionDelayElapsed, targetId, morale);
            _hasCommitment = true;
            return selected;
        }
    }
}
