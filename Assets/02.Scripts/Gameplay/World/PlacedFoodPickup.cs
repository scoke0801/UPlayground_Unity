using System.Collections;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Item;
using UPlayGround.Manager;

namespace UPlayGround.Gameplay.World
{
    /// <summary>그릇을 남기고 배치된 음식 한 개를 인벤토리로 옮긴다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SceneEntityId), typeof(Collider))]
    public sealed class PlacedFoodPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ConsumableSO _food;
        [SerializeField] private GameObject _contents;
        private Collider _trigger;
        private IGlobalFlagService _flags;
        private string _key;
        private bool _taking;

        private IEnumerator Start()
        {
            _trigger = GetComponent<Collider>();
            var identity = GetComponent<SceneEntityId>();
            if (!identity.HasGuid || _food == null || _contents == null || _contents == gameObject)
            {
                Debug.LogError("배치 음식의 ID, 아이템, 표시 대상을 확인하세요.", this);
                yield break;
            }

            _key = "FoodTaken." + identity.Guid;
            while (!Services.TryGet<IGlobalFlagService>(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_flags != null)
                _flags.OnFlagsReloaded -= Refresh;
        }

        private void Refresh()
        {
            bool available = !_flags.GetFlag(_key);
            _trigger.enabled = available;
            _contents.SetActive(available);
        }

        public string InteractionLabel => "줍기";

        public bool CanInteract() => isActiveAndEnabled && !_taking && _flags != null
            && _trigger.enabled && !_flags.GetFlag(_key);

        public void Interact(GameActor interactor)
        {
            if (!(interactor is PlayerActor) || !CanInteract() || !Services.TryGet<IInventoryService>(out var inventory))
                return;

            _taking = true;
            try
            {
                if (!inventory.TryAddItem(_food.itemId, 1))
                    return;

                _flags.SetFlag(_key, true);
                Refresh();
            }
            finally
            {
                _taking = false;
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
