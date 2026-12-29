using System.Collections;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Gameplay.World
{
    /// <summary>고정된 문틀에서 조작하며 문짝과 충돌체는 경첩을 따라 함께 움직인다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class HingedDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private BoxCollider _leaf;
        [SerializeField] private LayerMask _occupants;
        [SerializeField] private float _openAngle;
        [SerializeField, Min(1)] private float _degreesPerSecond;

        private Quaternion _closed;
        private float _angle;
        private bool _opening;
        private bool _moving;

        private void Awake()
        {
            if (_leaf != null)
                _closed = _leaf.transform.localRotation;
        }

        public string InteractionLabel => _opening ? "문 닫기" : "문 열기";

        public bool CanInteract() => isActiveAndEnabled && !_moving && _leaf != null;

        public void Interact(GameActor interactor)
        {
            if (!(interactor is PlayerActor) || !CanInteract())
                return;

            _opening = !_opening;
            _moving = true;
            StartCoroutine(Swing());
        }

        private IEnumerator Swing()
        {
            float target = _opening ? _openAngle : 0f;
            Transform hinge = _leaf.transform;
            Vector3 half = Vector3.Scale(_leaf.size, hinge.lossyScale) * 0.5f;
            Vector3 offset = Vector3.Scale(_leaf.center, hinge.lossyScale);
            while (_angle != target)
            {
                yield return null;
                // 프레임이 길어져도 문 끝이 한 번에 사람을 통과하지 않게 한다.
                float next = Mathf.MoveTowards(_angle, target, Mathf.Min(4f, _degreesPerSecond * Time.deltaTime));
                Quaternion local = _closed * Quaternion.Euler(0, next, 0);
                Quaternion world = hinge.parent.rotation * local;
                if (Physics.CheckBox(hinge.position + world * offset, half, world,
                                     _occupants, QueryTriggerInteraction.Ignore))
                {
                    // 처음부터 막혔으면 같은 방향으로 재시도하고, 중간에 막혔으면 반대로 열 수 있다.
                    if (_angle == 0f || _angle == _openAngle)
                        _opening = !_opening;
                    break;
                }

                hinge.localRotation = local;
                _angle = next;
            }
            _moving = false;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _moving = false;
            _opening = _angle != 0f;
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
