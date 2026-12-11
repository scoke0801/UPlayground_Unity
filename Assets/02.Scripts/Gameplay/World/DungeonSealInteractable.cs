using System.Collections;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>석실의 봉인을 해제하고 저장된 상태에 맞춰 상층 출구를 연다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class DungeonSealInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _clearedFlag;
        [SerializeField] private GameObject _closedGate;
        [SerializeField] private GameObject _sealedVisual;

        private IGlobalFlagService _flags;

        private void OnEnable() => StartCoroutine(BindFlags());

        private IEnumerator BindFlags()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += OnFlagChanged;
            Restore();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_flags == null) return;

            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= OnFlagChanged;
            _flags = null;
        }

        private void Restore() => SetCleared(_flags.GetFlag(_clearedFlag));

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _clearedFlag)
                SetCleared(value);
        }

        private void SetCleared(bool cleared)
        {
            if (_closedGate != null) _closedGate.SetActive(!cleared);
            if (_sealedVisual != null) _sealedVisual.SetActive(!cleared);
        }

        public bool CanInteract() => isActiveAndEnabled && _flags != null
            && !string.IsNullOrWhiteSpace(_clearedFlag) && !_flags.GetFlag(_clearedFlag);

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor || !CanInteract()) return;

            _flags.SetFlag(_clearedFlag, true);
            UI_Scene_Notification.ShowSystemMessage("탑의 봉인",
                _closedGate != null ? "위층으로 가는 문이 열렸다." : "마지막 봉인이 풀렸다.");
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
