using UPlayGround.Components;

namespace UPlayGround.AI.BehaviorTree
{
    /// <summary>버티기를 시작한다. 뒤에 공격 실행 노드를 이어 붙여 되받아치게 한다.</summary>
    public class BeginDefianceNode : BTActionNode
    {
        protected override BTStatus OnUpdate()
        {
            var monster = Context?.GetComponentCached<MonsterActor>();
            if (monster == null || !monster.TryBeginDefiance()) return BTStatus.Failure;
            Context.GetComponentCached<EnemyTacticalMemory>()?.ResetLightHitStreak();
            return BTStatus.Success;
        }
    }
}
