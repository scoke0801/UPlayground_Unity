using System.Collections;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Manager;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>조작대에서 다리를 내리고 저장된 개방 상태를 복원한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class DrawbridgeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _openedFlag;
        [SerializeField] private Transform _hinge;
        [SerializeField] private Collider _deck;
        [SerializeField] private Collider[] _entryBarriers;
        [SerializeField] private Vector3 _loweredAngles;
        [SerializeField] private Vector3 _raisedAngles;
        [Min(0.1f), SerializeField] private float _loweringDegreesPerSecond;

        private IGlobalFlagService _flags;
        private Quaternion _loweredRotation;
        private Quaternion _raisedRotation;
        private Coroutine _motion;

        private void Awake()
        {
            _loweredRotation = Quaternion.Euler(_loweredAngles);
            _raisedRotation = _loweredRotation * Quaternion.Euler(_raisedAngles);
            ApplyPosition(false);
        }

        private IEnumerator Start()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += OnFlagChanged;
            Restore();
        }

        private void OnDestroy()
        {
            if (_flags == null)
                return;

            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= OnFlagChanged;
        }

        private void OnDisable()
        {
            if (_motion != null)
                Restore();
        }

        public string InteractionLabel => "다리 내리기";

        public bool CanInteract() => isActiveAndEnabled && _flags != null && !_flags.GetFlag(_openedFlag);

        public void Interact(GameActor interactor)
        {
            if (interactor is PlayerActor && CanInteract())
                _flags.SetFlag(_openedFlag, true);
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }

        private void OnFlagChanged(string key, bool value)
        {
            if (key != _openedFlag)
                return;

            if (value && isActiveAndEnabled && _motion == null)
                _motion = StartCoroutine(Lower());
            else
                Restore();
        }

        private void Restore()
        {
            if (_motion != null)
            {
                StopCoroutine(_motion);
                _motion = null;
            }

            ApplyPosition(_flags.GetFlag(_openedFlag));
        }

        private IEnumerator Lower()
        {
            do
            {
                _hinge.localRotation = Quaternion.RotateTowards(_hinge.localRotation, _loweredRotation,
                    _loweringDegreesPerSecond * Time.deltaTime);
                yield return null;
            } while (_hinge.localRotation != _loweredRotation);

            ApplyPosition(true);
            _motion = null;
        }

        private void ApplyPosition(bool isOpen)
        {
            _hinge.localRotation = isOpen ? _loweredRotation : _raisedRotation;
            _deck.enabled = isOpen;
            foreach (Collider barrier in _entryBarriers)
                barrier.enabled = !isOpen;
        }
    }
}
