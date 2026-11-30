using System;
using UPlayGround.FlowGraph;
using UPlayGround.Manager;

namespace UPlayGround.TriggerSystem
{
    /// <summary>로드 화면과 전환 입력 잠금이 해제될 때까지 장면 연출을 보류한다.</summary>
    [Serializable]
    public sealed class SceneTransitionFinishedCondition : FlowCondition
    {
        public override bool Evaluate(FlowContext context) =>
            ActorSvc.SceneTransition is { IsLoading: false }
            && !LoadingSceneController.IsPresentationVisible;
    }
}
