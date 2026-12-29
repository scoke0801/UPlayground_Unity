using System.Collections;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Gameplay.World
{
    /// <summary>문틀의 로컬 X축을 따라 두 문짝과 충돌체를 함께 이동한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class SlidingDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private BoxCollider _left;
        [SerializeField] private BoxCollider _right;
        [SerializeField] private LayerMask _occupants;
        [SerializeField, Min(0.01f)] private float _travel;
        [SerializeField, Min(0.01f)] private float _speed;

        private Vector3 _leftClosed;
        private Vector3 _rightClosed;
        private float _distance;
        private bool _opening;
        private bool _moving;

        private void Awake()
        {
            if (_left != null && _right != null)
            {
                _leftClosed = _left.transform.localPosition;
                _rightClosed = _right.transform.localPosition;
            }
        }

        public string InteractionLabel => _opening ? "문 닫기" : "문 열기";

        public bool CanInteract() => isActiveAndEnabled && !_moving && _left != null &&
            _right != null && _travel > 0f && _speed > 0f;

        public void Interact(GameActor interactor)
        {
            if (!(interactor is PlayerActor) || !CanInteract())
                return;

            _opening = !_opening;
            _moving = true;
            StartCoroutine(Slide());
        }

        private IEnumerator Slide()
        {
            float target = _opening ? _travel : 0f;
            while (_distance != target)
            {
                yield return null;
                float next = Mathf.MoveTowards(_distance, target, _speed * Time.deltaTime);
                Vector3 offset = Vector3.right * next;
                Vector3 left = _leftClosed - offset;
                Vector3 right = _rightClosed + offset;
                // 한쪽 이동 경로에 사람이 있으면 양쪽을 동시에 멈춘다.
                if (IsBlocked(_left, left) || IsBlocked(_right, right))
                {
                    _opening = _distance != 0f && (_distance == _travel || _opening);
                    break;
                }

                _left.transform.localPosition = left;
                _right.transform.localPosition = right;
                _distance = next;
            }
            _moving = false;
        }

        private bool IsBlocked(BoxCollider leaf, Vector3 next)
        {
            Transform panel = leaf.transform;
            Vector3 delta = panel.parent.TransformVector(next - panel.localPosition);
            Vector3 center = panel.TransformPoint(leaf.center);
            Vector3 half = Vector3.Scale(leaf.size, panel.lossyScale) * 0.5f;
            Vector3 sweep = Quaternion.Inverse(panel.rotation) * delta;
            half += new Vector3(Mathf.Abs(sweep.x), Mathf.Abs(sweep.y), Mathf.Abs(sweep.z)) * 0.5f;
            return Physics.CheckBox(center + delta * 0.5f, half, panel.rotation,
                _occupants, QueryTriggerInteraction.Ignore);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _moving = false;
            _opening = _distance != 0f;
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
