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
    public sealed class DungeonSealInteractable : MonoBehaviour, IGestureInteractable
    {
        [SerializeField] private InteractionGestureSO _gesture;
        public InteractionGestureSO Gesture => _gesture;

        [SerializeField] private string _clearedFlag;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private string _bypassFlag;
        [SerializeField] private GameObject _closedGate;
        [SerializeField] private GameObject _sealedVisual;
        [SerializeField] private string _observation;
        [SerializeField] private DungeonSealGate _gate;
        [SerializeField] private DungeonMechanismFeedbackSO _feedback;

        private IGlobalFlagService _flags;
        private Vector3 _closedPosition;
        private Quaternion _restRotation;
        private float _travel;
        private Coroutine _opening;
        [SerializeField] private bool _armillary;
        [SerializeField] private DungeonArmillaryView _orrery;
        private bool _aligned;
        private Vector3 _restCenter;
        private Vector3 _pivotOffset;

        private void Awake()
        {
            if (_feedback == null || _closedGate == null) return;
            _closedPosition = _closedGate.transform.localPosition;
            if (_closedGate.TryGetComponent<Renderer>(out var gateRenderer))
                _travel = gateRenderer.bounds.size.y;
            if (_sealedVisual == null) return;
            var dial = _sealedVisual.transform;
            _restRotation = dial.localRotation;
            if (_armillary && dial.TryGetComponent<MeshFilter>(out var filter))
            {
                _pivotOffset = Vector3.Scale(filter.sharedMesh.bounds.center, dial.localScale);
                _restCenter = dial.localPosition + _restRotation * _pivotOffset;
            }
        }

        public string ClearedFlag => _clearedFlag;

        private void OnEnable() => StartCoroutine(BindFlags());

        private IEnumerator BindFlags()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += OnFlagChanged;
            Restore();
            if (!_armillary) yield break;
            var wait = new WaitForSeconds(.2f);
            while (isActiveAndEnabled)
            {
                var player = Svc.ActorQuery?.Player;
                if (!_aligned && _opening == null && player != null
                    && (player.Transform.position - transform.position).sqrMagnitude < 400f)
                {
                    float phase = Time.time * 360f / _feedback.orbitSeconds;
                    if (_orrery != null) _orrery.Idle(phase, _feedback);
                    else Pose(phase, Mathf.Sin(phase * Mathf.Deg2Rad) * _feedback.orbitTilt);
                    yield return null;
                }
                else
                {
                    if (_orrery != null && _opening == null) _orrery.StopEffects();
                    yield return wait;
                }
            }
        }

        // 원본 피벗이 받침대에 있어 고리 중심을 고정한 채 두 축으로 회전한다.
        private void Pose(float yaw, float inclination)
        {
            var dial = _sealedVisual.transform;
            dial.localRotation = Quaternion.Euler(inclination, yaw, 0) * _restRotation;
            dial.localPosition = _restCenter - dial.localRotation * _pivotOffset;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_orrery != null) _orrery.StopEffects();
            _opening = null;
            if (_flags == null) return;

            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= OnFlagChanged;
            _flags = null;
        }

        private bool IsOpen() => _flags.GetFlag(_clearedFlag)
            || (!string.IsNullOrWhiteSpace(_bypassFlag) && _flags.GetFlag(_bypassFlag));

        private void Restore()
        {
            if (_opening != null)
            {
                StopCoroutine(_opening);
                _opening = null;
            }
            SetCleared(IsOpen());
        }

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _clearedFlag || key == _bypassFlag)
                Restore();
        }

        private void SetCleared(bool cleared)
        {
            if (_travel > 0f)
            {
                _closedGate.transform.localPosition = _closedPosition;
                if (_sealedVisual != null) _sealedVisual.transform.localRotation = _restRotation;
            }
            if (_closedGate != null) _closedGate.SetActive(!cleared);
            _aligned = cleared;
            if (_orrery != null)
                _orrery.ResetPose(cleared, _feedback);
            else if (_armillary)
                Pose(cleared ? 90 : 0, 0);
            else if (_sealedVisual != null)
                _sealedVisual.SetActive(!cleared);
        }

        private IEnumerator OpenGate(float start)
        {
            _feedback.Engage(transform.position);
            float elapsed = 0f;
            float lead = _orrery != null ? _feedback.chargeSeconds : 0f;
            if (_orrery != null) _orrery.BeginRelease();
            while (elapsed < lead + _feedback.gateSeconds)
            {
                yield return null;
                elapsed += Time.deltaTime;
                float progress = Mathf.SmoothStep(0, 1, (elapsed - lead) / _feedback.gateSeconds);
                _closedGate.transform.localPosition = _closedPosition + Vector3.up * (_travel * progress);
                if (_orrery != null)
                    _orrery.Drive(Mathf.Clamp01(elapsed / lead), progress, _feedback);
                else if (_armillary)
                    Pose(Mathf.Lerp(start, 450, progress), Mathf.Lerp(Mathf.Sin(start * Mathf.Deg2Rad) * _feedback.orbitTilt,
                        0, progress) + _feedback.orbitTilt * Mathf.Sin(progress * Mathf.PI));
                else if (_sealedVisual != null)
                    _sealedVisual.transform.localRotation = Quaternion.Euler(0, 360 * progress, 0) * _restRotation;
            }
            _opening = null;
            SetCleared(true);
            _feedback.Latch(transform.position);
        }

        public bool CanInteract() => isActiveAndEnabled && _flags != null
            && !string.IsNullOrWhiteSpace(_clearedFlag) && !IsOpen()
            && (string.IsNullOrWhiteSpace(_requiredFlag) || _flags.GetFlag(_requiredFlag));

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor || !CanInteract()) return;

            float phase = _armillary ? Time.time * 360f / _feedback.orbitSeconds : 0;
            _flags.SetFlag(_clearedFlag, true);
            if (_travel > 0 && isActiveAndEnabled && IsOpen())
            {
                SetCleared(false);
                if (_orrery != null) _orrery.Idle(phase, _feedback);
                _opening = StartCoroutine(OpenGate(phase % 360));
            }
            if (_gate != null)
            {
                _gate.ShowProgress(_observation);
                return;
            }
            if (!string.IsNullOrWhiteSpace(_observation))
            {
                UI_Scene_Notification.ShowSystemMessage("관측 기록", _observation);
                return;
            }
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
