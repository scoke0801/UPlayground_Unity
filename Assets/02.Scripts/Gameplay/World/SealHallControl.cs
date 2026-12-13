using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class SealHallControl : MonoBehaviour, IGestureInteractable
    {
        public enum Action
        {
            Inspect, Moon, Star, Sun, Left, Middle, Right, Reset, Test, Horizontal, Vertical, Shoot
        }

        [SerializeField] private SealHallTrial _trial;
        [SerializeField] private Action _action;
        [SerializeField] private string _inscription;

        public InteractionGestureSO Gesture => null;
        public bool CanInteract() => isActiveAndEnabled && _trial != null && _trial.Available(_action);

        public void Interact(GameActor interactor)
        {
            if (interactor is PlayerActor player && player.IsAlive() && CanInteract())
                _trial.Use(_action, player, _inscription);
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
