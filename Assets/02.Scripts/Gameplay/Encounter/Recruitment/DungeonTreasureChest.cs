using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Reward;
using UPlayGround.Manager;
using UnityEngine;

namespace UPlayGround.Gameplay.Encounter
{
    [DisallowMultipleComponent]
    public sealed class DungeonTreasureChest : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _openedFlag;
        [SerializeField] private string _rewardClaimedFlag;
        [SerializeField] private RewardData _reward;
        [SerializeField] private GameObject _closedVisual;
        [SerializeField] private GameObject _openedVisual;

        private IGlobalFlagService _flags;
        private bool _claiming;

        private System.Collections.IEnumerator Start()
        {
            while (!Services.TryGet(out _flags)) yield return null;
            _flags.OnFlagsReloaded += RestoreVisual;
            RestoreVisual();
        }

        private void OnDestroy()
        {
            if (_flags != null) _flags.OnFlagsReloaded -= RestoreVisual;
        }

        private void RestoreVisual()
        {
            bool opened = _flags.GetFlag(_openedFlag);
            _closedVisual.SetActive(!opened);
            _openedVisual.SetActive(opened);
        }

        public bool CanInteract() => isActiveAndEnabled && _flags != null && !_claiming
            && !_flags.GetFlag(_rewardClaimedFlag);

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor || !CanInteract()) return;

            // 보상을 담을 자리가 없어도 철창 조건은 충족되고, 보상은 다시 받을 수 있다.
            _claiming = true;
            try
            {
                _flags.SetFlag(_openedFlag, true);
                RestoreVisual();
                if (Svc.Reward?.TryGrant(_reward, RewardGrantTarget.BattleParty) == RewardGrantResult.Success)
                    _flags.SetFlag(_rewardClaimedFlag, true);
            }
            finally
            {
                _claiming = false;
            }
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
