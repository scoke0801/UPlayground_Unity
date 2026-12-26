using UPlayGround.Components;
using UnityEngine;

namespace UPlayGround.AI.BehaviorTree
{
    /// <summary>약공격만 정해진 횟수 이상 이어 맞아 버티며 되받아칠 수 있는지 판단한다. 횟수를 비우면 등급 정책의 값을 쓴다.</summary>
    public class CanDefyLightHitsNode : BTConditionNode
    {
        [SerializeField] private int _threshold;

        public int Threshold
        {
            get => _threshold;
            set => _threshold = Mathf.Max(0, value);
        }

        protected override BTStatus OnUpdate()
        {
            var monster = Context?.GetComponentCached<MonsterActor>();
            if (monster == null) return BTStatus.Failure;
            // 이미 버티는 중이면 공격으로 들어갈 때까지 이 분기를 유지한다.
            if (monster.ActiveDefiance != null) return BTStatus.Success;
            var memory = Context.GetComponentCached<EnemyTacticalMemory>();
            if (memory == null || memory.LightHitStreak == 0) return BTStatus.Failure;
            int required = _threshold > 0 ? _threshold : monster.DefianceRequiredLightHits;
            if (memory.LightHitStreak < required || !monster.CanBeginDefiance()) return BTStatus.Failure;
            // 되받아칠 공격이 없는데 빛나면 물러나며 빛나기만 한다. 지금 칠 수 있을 때만 시작한다.
            var context = Context.GetComponentCached<EnemyAIContext>();
            return context != null && context.CanUseSkill() && context.CanRequestAttackSlot()
                ? BTStatus.Success
                : BTStatus.Failure;
        }
    }
}
