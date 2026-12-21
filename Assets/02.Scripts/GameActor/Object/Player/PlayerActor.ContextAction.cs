using UnityEngine;
using UPlayGround.Core.Input;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround
{
    /// <summary>상호작용 버튼의 승자를 프레임마다 하나 정한다. 안내와 실행은 모두 이 값을 읽는다.</summary>
    public partial class PlayerActor
    {
        private readonly ContextActionSelector _contextSelector = new();
        private ContextActionRules _contextRules = new();

        public ContextActionKind ContextAction => _contextSelector.Current;

        /// <summary>파티 설정의 순서·수치를 적용한다.</summary>
        public void SetContextActionRules(ContextActionRules rules)
        {
            if (rules != null) _contextRules = rules;
        }

        /// <summary>브레이크가 승자일 때만 화면에 표시한 그 대상을 돌려준다.</summary>
        internal bool HasBreakAction => ContextAction is ContextActionKind.Break or ContextActionKind.LinkBreak;

        public Transform FindBreakTargetForInput()
        {
            if (!HasBreakAction) return null;
            MonsterActor candidate = GetCombat()?.BreakCandidate;
            return candidate != null && ContextAction == GetCombat().BreakKind && GetCombat().CanReachBreak(candidate)
                ? candidate.transform
                : null;
        }

        /// <summary>월드 대상끼리 겹칠 때도 파티 설정의 행동 순서를 따른다.</summary>
        public int GetInteractionPriority(IInteractable target)
        {
            int index = System.Array.IndexOf(_contextRules.order, InteractionKind(target));
            return index < 0 ? int.MaxValue : index;
        }

        private static ContextActionKind InteractionKind(IInteractable target) =>
            target is DropItemActor ? ContextActionKind.Pickup : ContextActionKind.Interact;

        /// <summary>안내 전환 대기 중 다른 종류의 대상에 입력이 넘어가지 않게 한다.</summary>
        public bool IsSelectedInteraction(IInteractable target) =>
            target != null && ContextAction == InteractionKind(target);

        private void UpdateContextAction()
        {
            _contextSelector.Update(CollectContextActions(), IsInputActionHeld(PlayerAction.Interact),
                CrisisRemaining, DeltaTime, _contextRules);
        }

        private int CollectContextActions()
        {
            if (!IsAlive()) return 0;

            var target = ActorSvc.Objects?.InteractionHandler?.CurrentClosestInteractable;
            // 진행 중인 상호작용은 끝날 때까지 다른 행동에 버튼을 내주지 않는다.
            if (target != null && target.IsInteracting())
                return ContextActionSelector.Bit(ContextActionKind.Interact);

            int available = 0;
            if (CanExecuteBreakNow() && GetCombat()?.BreakCandidate != null)
                available |= ContextActionSelector.Bit(GetCombat().BreakKind);
            if (RescueAvailable)
                available |= ContextActionSelector.Bit(ContextActionKind.Revive);
            if (target != null && target.CanInteract())
                available |= ContextActionSelector.Bit(InteractionKind(target));
            if (Services.TryGet<IWorldPointerInputService>(out var worldItems) && worldItems.HasInteractionCandidate)
                available |= ContextActionSelector.Bit(ContextActionKind.Pickup);
            return available;
        }

        // 공중·수중에서는 브레이크가 실행되지 않으므로 다른 행동의 버튼을 막지 않는다.
        private bool CanExecuteBreakNow()
        {
            var movement = MovementController;
            return movement != null && movement.Motor != null
                   && movement.Motor.GroundingStatus.IsStableOnGround
                   && movement.CurrentState?.StateId != ActorStateId.Swim;
        }
    }
}
