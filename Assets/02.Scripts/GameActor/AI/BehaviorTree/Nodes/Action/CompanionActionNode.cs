namespace UPlayGround.AI.BehaviorTree
{
    public enum CompanionAction { Hold, Return, Dodge, Rescue, Attack, Follow }

    public sealed class CompanionActionNode : BTActionNode
    {
        public CompanionAction action;

        protected override BTStatus OnUpdate()
        {
            var actor = Context?.GetComponentCached<CompanionActor>();
            return actor != null && actor.Decide(action) ? BTStatus.Success : BTStatus.Failure;
        }
    }
}
