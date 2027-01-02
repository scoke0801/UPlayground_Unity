using UnityEngine;
using UPlayGround.Components;

namespace UPlayGround.AI.BehaviorTree
{
    /// <summary>다음 공격의 준비 동작을 늦춘다. 뒤에 공격 실행 노드를 이어 붙여 성급한 회피를 노린다.</summary>
    public class DelayNextWindupNode : BTActionNode
    {
        [SerializeField, Min(0f)] private float _delay = 0.35f;

        public float Delay => _delay;

        protected override BTStatus OnUpdate()
        {
            var combat = Context?.GetComponentCached<EnemyCombat>();
            if (combat == null) return BTStatus.Failure;
            combat.RequestWindupDelay(_delay);
            return BTStatus.Success;
        }
    }
}
