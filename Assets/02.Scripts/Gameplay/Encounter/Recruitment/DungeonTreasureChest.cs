using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Reward;
using UPlayGround.Manager;
using UnityEngine;

namespace UPlayGround.Gameplay.Encounter
{
    [DisallowMultipleComponent]
    public sealed class DungeonTreasureChest : MonoBehaviour, IGestureInteractable
    {
        [SerializeField] private InteractionGestureSO _gesture;
        public InteractionGestureSO Gesture => _gesture;

        [SerializeField] private string _openedFlag;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private string _rewardClaimedFlag;
        [SerializeField] private RewardData _reward;
        [SerializeField] private GameObject _closedVisual;
        [SerializeField] private GameObject _openedVisual;
        [SerializeField] private GameObject _rewardDisplay;
        [SerializeField, Min(0f)] private float _rewardRevealSeconds;

        private IGlobalFlagService _flags;
        private Coroutine _rewardReveal;
        private bool _claiming;

        private System.Collections.IEnumerator Start()
        {
            while (!Services.TryGet(out _flags)) yield return null;
            _flags.OnFlagsReloaded += RestoreVisual;
            RestoreVisual();
        }

        private void OnEnable()
        {
            if (_flags != null) RestoreVisual();
        }

        private void OnDisable()
        {
            StopRewardReveal();
        }

        private void OnDestroy()
        {
            if (_flags != null) _flags.OnFlagsReloaded -= RestoreVisual;
        }

        private void RestoreVisual()
        {
            StopRewardReveal();
            bool opened = _flags.GetFlag(_openedFlag);
            _closedVisual.SetActive(!opened);
            _openedVisual.SetActive(opened);
            if (_rewardDisplay != null)
                _rewardDisplay.SetActive(opened && !_flags.GetFlag(_rewardClaimedFlag));
        }

        private void StopRewardReveal()
        {
            if (_rewardReveal == null) return;
            StopCoroutine(_rewardReveal);
            _rewardReveal = null;
        }

        private System.Collections.IEnumerator HideRewardAfterReveal()
        {
            yield return new WaitForSeconds(_rewardRevealSeconds);
            _rewardReveal = null;
            _rewardDisplay.SetActive(false);
        }

        public bool CanInteract() => isActiveAndEnabled && _flags != null && !_claiming
            && (string.IsNullOrEmpty(_requiredFlag) || _flags.GetFlag(_requiredFlag))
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
                {
                    _flags.SetFlag(_rewardClaimedFlag, true);
                    if (_rewardDisplay != null)
                    {
                        if (isActiveAndEnabled && _rewardRevealSeconds > 0f)
                            _rewardReveal = StartCoroutine(HideRewardAfterReveal());
                        else
                            _rewardDisplay.SetActive(false);
                    }
                }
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
