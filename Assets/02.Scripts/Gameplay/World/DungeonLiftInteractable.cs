using System;
using System.Collections;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Cinematic;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Manager;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>도착한 층을 기억하고, 이용 가능한 첫 행선지의 발판으로 플레이어를 옮긴다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class DungeonLiftInteractable : MonoBehaviour, IGestureInteractable
    {
        [SerializeField] private InteractionGestureSO _gesture;
        public InteractionGestureSO Gesture => _gesture;

        [Serializable]
        private sealed class Route
        {
            public Transform landing;
            public string requiredFlag;
            public string alternateFlag;
            public string arrivalFlag;
        }

        [Tooltip("걸어서 이 기착지를 찾거나 여기서 출발했을 때 남기는 도착 기록")]
        [SerializeField] private string _stationArrivalFlag;
        [Tooltip("위에서부터 검사한다. 조건 두 개 중 하나를 만족하면 이용하며 둘 다 비우면 항상 이용한다.")]
        [SerializeField] private Route[] _routes = Array.Empty<Route>();
        [Tooltip("고정된 승강장 좌표계를 부모로 쓰는 손잡이 축과 움직이는 추")]
        [SerializeField] private Transform _handle;
        [SerializeField] private Transform _counterweight;
        [SerializeField] private DungeonMechanismFeedbackSO _feedback;

        private IGlobalFlagService _flags;
        private bool _isTravelling;
        private int _travelVersion;
        private Collider _control;
        private Quaternion _handleRest;
        private Vector3 _weightRest;

        private void Awake()
        {
            _control = GetComponent<Collider>();
            if (_handle != null) _handleRest = _handle.localRotation;
            if (_counterweight != null) _weightRest = _counterweight.localPosition;
        }

        private void OnEnable() => StartCoroutine(BindFlags());

        private IEnumerator BindFlags()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += CancelTravel;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            CancelTravel();
            if (_flags == null) return;
            _flags.OnFlagsReloaded -= CancelTravel;
            _flags = null;
        }

        private void CancelTravel()
        {
            // 새 저장을 불러온 뒤 옛 화면 전환의 콜백이 도착해도 좌표와 플래그를 덮지 않는다.
            ++_travelVersion;
            _isTravelling = false;
            SetDrivePosition(0f);
        }

        private void OnTriggerEnter(Collider other) => RecordWalkIn(other);
        private void OnTriggerStay(Collider other) => RecordWalkIn(other);

        private void RecordWalkIn(Collider other)
        {
            if (!isActiveAndEnabled || _flags == null || string.IsNullOrWhiteSpace(_stationArrivalFlag)
                || _flags.GetFlag(_stationArrivalFlag)) return;

            var player = Svc.ActorQuery?.Player as PlayerActor;
            if (player != null && player.IsAlive() && other.transform.IsChildOf(player.transform))
                _flags.SetFlag(_stationArrivalFlag, true);
        }

        private bool IsAvailable(Route route)
        {
            if (route?.landing == null || !route.landing.gameObject.activeInHierarchy) return false;
            bool primary = !string.IsNullOrWhiteSpace(route.requiredFlag);
            bool alternate = !string.IsNullOrWhiteSpace(route.alternateFlag);
            return (!primary && !alternate) || (primary && _flags.GetFlag(route.requiredFlag))
                || (alternate && _flags.GetFlag(route.alternateFlag));
        }

        private Route FindRoute()
        {
            if (!isActiveAndEnabled || _flags == null || _isTravelling) return null;
            foreach (Route route in _routes)
                if (IsAvailable(route)) return route;
            return null;
        }

        public bool CanInteract() => FindRoute() != null;

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor player || !player.IsAlive() || player.IsRecoveringFromFall
                || player.PlayerController?.Motor == null) return;
            Route route = FindRoute();
            if (route == null) return;

            if (!string.IsNullOrWhiteSpace(_stationArrivalFlag) && !_flags.GetFlag(_stationArrivalFlag))
                _flags.SetFlag(_stationArrivalFlag, true);

            int version = ++_travelVersion;
            _isTravelling = true;
            _feedback?.Engage(transform.position);
            StartCoroutine(Depart(player, route, version));
        }

        private IEnumerator Depart(PlayerActor player, Route route, int version)
        {
            var settings = player.PlayerController.FallSettings;
            float duration = _feedback != null ? _feedback.gateSeconds : settings?.coverSeconds ?? 0f;
            if (_gesture != null) duration = Mathf.Max(duration, _gesture.DriveDuration);
            if ((_handle != null || _counterweight != null) && duration > 0f)
            {
                // 조작 직후에는 화면을 열어 둬 손잡이와 추가 맞물리는 것을 보여 준다.
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    yield return null;
                    if (version != _travelVersion) yield break;
                    elapsed += Time.deltaTime;
                    SetDrivePosition(_gesture != null && _gesture.HasDrive
                        ? _gesture.drive.Evaluate(elapsed) : Mathf.SmoothStep(0f, 1f, elapsed / duration));
                }
            }

            if (player == null || !player.IsAlive() || player.IsRecoveringFromFall || !IsAvailable(route)
                || (player.transform.position - _control.ClosestPoint(player.transform.position)).sqrMagnitude
                    > player.InteractionRadius * player.InteractionRadius)
            {
                CancelTravel();
                yield break;
            }

            void Arrive()
            {
                if (version != _travelVersion || player == null || !player.IsAlive() || player.IsRecoveringFromFall
                    || player.PlayerController?.Motor == null || !IsAvailable(route)) return;

                // 교체 파티는 한 PlayerActor를 공유하므로 출전 모델을 별도로 이동시키지 않는다.
                player.TeleportTo(route.landing.position, route.landing.rotation);
                player.PlayerController.Motor.BaseVelocity = Vector3.zero;
                player.PlayerController.ResetFallTracking();
                if (!string.IsNullOrWhiteSpace(route.arrivalFlag))
                    _flags.SetFlag(route.arrivalFlag, true);
                _feedback?.Latch(route.landing.position);
            }
            void Finish()
            {
                if (version == _travelVersion) CancelTravel();
            }

            // 캐릭터의 안전 지점 이동에 쓰는 암전 속도로 페이드한다.
            if (settings != null && Services.TryGet<ICinematicStageService>(out var cinematic))
            {
                var cover = new ScreenCoverRequest(CinematicStageTransitionType.Fade, settings.coverSeconds,
                    settings.holdSeconds, settings.revealSeconds, Arrive, Finish);
                if (!cinematic.TryPlayScreenCover(cover)) Finish();
                yield break;
            }

            Arrive();
            Finish();
        }

        private void SetDrivePosition(float travel)
        {
            // 원본 손잡이는 승강장 +Z축으로 돌며, 추의 최상단과 도르래 사이에 0.10m를 남긴다.
            if (_handle != null)
                _handle.localRotation = Quaternion.AngleAxis(65f * travel, Vector3.forward) * _handleRest;
            if (_counterweight != null)
                _counterweight.localPosition = _weightRest + Vector3.up * (0.42f * travel);
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => _isTravelling;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
