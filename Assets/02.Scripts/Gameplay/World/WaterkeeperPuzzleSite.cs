using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Gameplay.World
{
    /// <summary>월드 조사 입력을 해당 물길지기 표식으로 전달한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class WaterkeeperPuzzleSite : MonoBehaviour, IInteractable
    {
        public enum SiteKind { RiverStone, FloodRecord, Lookout, Pillar, Shelter }

        [SerializeField] private WaterkeeperPuzzle _puzzle;
        [SerializeField] private SiteKind _kind;
        [SerializeField] private int _stoneIndex;
        [SerializeField] private bool _hasMatchingCarving;
        [SerializeField] private Transform _shelterMarker;
        [SerializeField] private GameObject _solvedVisual;
        [SerializeField, TextArea] private string _inscription;

        internal SiteKind Kind => _kind;
        internal int StoneIndex => _stoneIndex;
        internal bool HasMatchingCarving => _hasMatchingCarving;
        internal Transform ShelterMarker => _shelterMarker;
        internal string Inscription => _inscription;

        internal void SetSolvedVisual(bool isSolved)
        {
            if (_solvedVisual != null)
                _solvedVisual.SetActive(isSolved);
        }

        public string InteractionLabel => "조사하기";

        public bool CanInteract() => isActiveAndEnabled && _puzzle != null && _puzzle.IsReady;

        public void Interact(GameActor interactor)
        {
            if (interactor is PlayerActor && CanInteract())
                _puzzle.Inspect(this);
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
