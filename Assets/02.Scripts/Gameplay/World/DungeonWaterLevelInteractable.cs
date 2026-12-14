using System.Collections;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using UnityEngine;

namespace UPlayGround.Gameplay.World
{
    /// <summary>세 눈금을 순환하며 수위에 맞는 길을 열고 주 통로가 걸리면 손잡이를 고정한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class DungeonWaterLevelInteractable : MonoBehaviour, IGestureInteractable
    {
        [SerializeField] private InteractionGestureSO _gesture;
        [SerializeField] private InteractionGestureSO _lowGesture;
        [SerializeField] private InteractionGestureSO _highGesture;

        // 수위에 따라 바퀴살이 다른 각도에서 출발한다.
        public InteractionGestureSO Gesture => !string.IsNullOrWhiteSpace(_requiredFlag)
            && (_flags == null || !HasFlag(_requiredFlag)) ? null : _level switch
        {
            0 when _lowGesture != null => _lowGesture,
            HighestLevel when _highGesture != null => _highGesture,
            _ => _gesture
        };

        private const int HighestLevel = 2;
        [SerializeField] private DungeonMechanismFeedbackSO _feedback;

        private readonly struct StopBar
        {
            private readonly Transform _post;
            private readonly Vector3 _up;
            private readonly Vector3 _down;

            public StopBar(Collider barrier)
            {
                _post = barrier.transform;
                _up = _post.localPosition;
                Vector3 travel = Vector3.down * barrier.bounds.size.y;
                _down = _up + (_post.parent == null ? travel : _post.parent.InverseTransformVector(travel));
            }

            public void Lower(float fraction)
            {
                if (_post == null) return;
                _post.localPosition = Vector3.Lerp(_up, _down, fraction);
                // 공중에 놓인 얇은 발판 아래로 차단봉이 비치지 않게 끝까지 내려간 뒤 숨긴다.
                if (_post.gameObject.activeSelf != (fraction < 1f))
                    _post.gameObject.SetActive(fraction < 1f);
            }
        }

        private static StopBar[] CaptureStops(Collider[] barriers)
        {
            var stops = new StopBar[barriers.Length];
            for (int i = 0; i < barriers.Length; i++)
                if (barriers[i] != null) stops[i] = new StopBar(barriers[i]);
            return stops;
        }

        [System.Serializable]
        private sealed class SideBridge
        {
            [Range(0, HighestLevel)] public int level;
            [Tooltip("주 통로가 열려도 이 길을 계속 사용할 수 있게 한다.")]
            public bool keepWhenSolved;
            public Transform hinge;
            public Vector3 raisedAngles;
            public Collider deck;
            public Collider[] entryBarriers = System.Array.Empty<Collider>();

            private Quaternion _lowered;
            private Quaternion _raised;
            private StopBar[] _stops;

            public void Initialize()
            {
                _lowered = hinge.localRotation;
                _raised = _lowered * Quaternion.Euler(raisedAngles);
                _stops = CaptureStops(entryBarriers);
            }

            public bool IsOpen(int current, int target) =>
                current == target ? keepWhenSolved : current == level;

            public void Move(bool fromOpen, bool toOpen, float progress, float swing)
            {
                hinge.localRotation = Quaternion.Slerp(fromOpen ? _lowered : _raised,
                    toOpen ? _lowered : _raised, swing);
                MoveStops(deck, _stops, fromOpen, toOpen, progress);
            }
        }

        [SerializeField] private string _alignedFlag;
        [SerializeField] private bool _autoFlow;
        [SerializeField] private bool _showRouteClue;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private string _lockedHint;
        [SerializeField] private string _clearedFlag;
        [SerializeField] private string _bypassFlag;
        [Range(0, HighestLevel), SerializeField] private int _initialLevel;
        [Range(0, HighestLevel), SerializeField] private int _alignedLevel = HighestLevel;
        [SerializeField] private SideBridge[] _sideBridges = System.Array.Empty<SideBridge>();
        [SerializeField] private Transform _float;
        [SerializeField] private Transform _waterSurface;
        [SerializeField] private Transform _waterColumn;
        [Min(0.01f), SerializeField] private float _rise = 1f;
        [SerializeField] private Transform _hinge;
        [SerializeField] private Vector3 _raisedAngles;
        [SerializeField] private Collider _deck;
        [Tooltip("입구마다 메시와 콜라이더를 함께 담은 독립 차단봉 오브젝트를 지정한다.")]
        [SerializeField] private Collider[] _entryBarriers = System.Array.Empty<Collider>();
        [Min(0.01f), SerializeField] private float _stepDuration = 1f;

        private IGlobalFlagService _flags;
        private Coroutine _motion;
        private int _level;
        private Vector3 _lowFloatPosition;
        private Vector3 _lowWaterPosition;
        private Vector3 _lowColumnScale;
        private Quaternion _loweredRotation;
        private Quaternion _raisedRotation;
        private Quaternion _wheelRotation;
        private StopBar[] _stops;
        private DungeonClueLine _gaugeClue;
        private DungeonClueLine _bridgeClue;
        private DungeonClueLine _routeClue;
        private DungeonClueLine[] _branchClues;

        private void Awake()
        {
            if (_float == null || _hinge == null || _deck == null || string.IsNullOrWhiteSpace(_alignedFlag)
                || _initialLevel == _alignedLevel)
            {
                enabled = false;
                return;
            }

            foreach (var bridge in _sideBridges)
            {
                if (bridge == null || bridge.hinge == null || bridge.deck == null)
                {
                    enabled = false;
                    return;
                }
                bridge.Initialize();
            }

            _wheelRotation = transform.localRotation;
            _stops = CaptureStops(_entryBarriers);
            _lowFloatPosition = _float.localPosition;
            if (_waterSurface != null)
                _lowWaterPosition = _waterSurface.localPosition;
            if (_waterColumn != null)
                _lowColumnScale = _waterColumn.localScale;
            _loweredRotation = _hinge.localRotation;
            _raisedRotation = _loweredRotation * Quaternion.Euler(_raisedAngles);
            if (_showRouteClue && _feedback != null && _feedback.clueMaterial != null)
            {
                _gaugeClue = new DungeonClueLine(_float.parent, "TargetMark", _feedback);
                _bridgeClue = new DungeonClueLine(_float.parent, "BridgeMark", _feedback);
                _routeClue = new DungeonClueLine(_float.parent, "WaterRoute", _feedback);
                _branchClues = new DungeonClueLine[_sideBridges.Length];
                for (int i = 0; i < _branchClues.Length; i++)
                    _branchClues[i] = new DungeonClueLine(_float.parent, "BranchMark", _feedback);
            }
            SetLevel(_initialLevel);
        }

        private void OnEnable() => StartCoroutine(BindFlags());

        private IEnumerator BindFlags()
        {
            while (!Services.TryGet(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += Restore;
            _flags.OnFlagChanged += OnFlagChanged;
            Restore();
            if (!_autoFlow) yield break;
            var wait = new WaitForSeconds(.2f);
            while (isActiveAndEnabled)
            {
                var player = Svc.ActorQuery?.Player;
                if (_motion == null && player != null && !IsAligned()
                    && (string.IsNullOrWhiteSpace(_requiredFlag) || HasFlag(_requiredFlag)))
                {
                    // 저울팔은 다음 층에 있을 수 있으므로 플레이어가 접근하는 밸브를 기준으로 한다.
                    Vector3 delta = player.Transform.position - transform.position;
                    if (Mathf.Abs(delta.y) < 8 && delta.sqrMagnitude < 900)
                        _motion = StartCoroutine(TurnWheel());
                }
                yield return wait;
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (_motion != null) SetLevel(_level);
            _motion = null;
            HideClues();
            if (_flags == null) return;

            _flags.OnFlagsReloaded -= Restore;
            _flags.OnFlagChanged -= OnFlagChanged;
            _flags = null;
        }

        private bool HasFlag(string key) => !string.IsNullOrWhiteSpace(key) && _flags.GetFlag(key);

        private bool IsAligned() => HasFlag(_alignedFlag) || HasFlag(_clearedFlag) || HasFlag(_bypassFlag);

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _alignedFlag || key == _clearedFlag || key == _bypassFlag
                || (_showRouteClue && key == _requiredFlag) || (key == _requiredFlag && !value))
                Restore();
        }

        private void Restore()
        {
            if (_motion != null)
            {
                StopCoroutine(_motion);
                _motion = null;
            }

            // 해당 층 완료 또는 옛 정상 처치 기록만 가진 저장도 통행을 복원한다.
            SetLevel(IsAligned() ? _alignedLevel : _initialLevel);
        }

        public bool CanInteract() => !_autoFlow && isActiveAndEnabled && _flags != null && _motion == null
            && !IsAligned() && (string.IsNullOrWhiteSpace(_requiredFlag) || HasFlag(_requiredFlag)
                || !string.IsNullOrWhiteSpace(_lockedHint));

        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor || !CanInteract()) return;
            if (!string.IsNullOrWhiteSpace(_requiredFlag) && !HasFlag(_requiredFlag))
            {
                UI_Scene_Notification.ShowSystemMessage("수위계", _lockedHint);
                return;
            }
            _motion = StartCoroutine(TurnWheel());
        }

        private IEnumerator TurnWheel()
        {
            int next = _autoFlow ? _alignedLevel : (_level + 1) % (HighestLevel + 1);
            _feedback?.Engage(transform.position);
            _feedback?.Flow(_float.position);
            float duration = _feedback != null ? _feedback.waterStepSeconds : _stepDuration;
            var gesture = Gesture;
            if (gesture != null) duration = Mathf.Max(duration, gesture.DriveDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float turn = gesture != null && gesture.HasDrive
                    ? gesture.drive.Evaluate(elapsed) : Phase(progress, 0f, .5f);
                ApplyPose(next, progress, turn);
            }

            _motion = null;
            _feedback?.Latch(transform.position);
            if (next == _alignedLevel)
            {
                _flags.SetFlag(_alignedFlag, true);
                if (!_autoFlow) UI_Scene_Notification.ShowSystemMessage("수위계", "걸쇠가 잠기고 다리가 고정됐다.");
                yield break;
            }

            SetLevel(next);
            UI_Scene_Notification.ShowSystemMessage("수위계", next == HighestLevel
                ? "부표가 맨 위에 닿았다. 한 번 더 돌리면 물이 빠진다."
                : "손잡이가 한 번 더 돌아갈 것 같다.");
        }

        private void SetLevel(int level)
        {
            _level = level;
            ApplyPose(level, 0f);
        }

        // 손잡이가 먼저 돌고 수위가 따라온다. 차단봉이 올라온 구간에서만 저울팔을 움직인다.
        private const float SwingStart = 0.2f;
        private const float SwingEnd = 0.8f;

        private static float Phase(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private void ApplyPose(int next, float progress, float turnFraction = 0f)
        {
            float level = Mathf.Lerp(_level, next, Phase(progress, 0f, SwingEnd));
            // 최고 눈금에서 물이 빠질 때에도 손잡이는 같은 방향으로 한 칸 돈다.
            int steps = _autoFlow ? (next - _level + HighestLevel + 1) % (HighestLevel + 1) : 1;
            float turn = (_level + steps * turnFraction) * (360f / (HighestLevel + 1));
            transform.localRotation = _wheelRotation * Quaternion.AngleAxis(turn, Vector3.up);
            Vector3 offset = Vector3.up * (_rise * level / HighestLevel);
            _float.localPosition = _lowFloatPosition + offset;
            if (_waterSurface != null)
                _waterSurface.localPosition = _lowWaterPosition + offset;
            if (_waterColumn != null)
                _waterColumn.localScale = _lowColumnScale + offset;
            float swing = Phase(progress, SwingStart, SwingEnd);
            float fraction = Mathf.Lerp(MainBridgeFraction(_level), MainBridgeFraction(next), swing);
            _hinge.localRotation = Quaternion.Slerp(_raisedRotation, _loweredRotation, fraction);
            MoveStops(_deck, _stops, _level == _alignedLevel, next == _alignedLevel, progress);
            foreach (var bridge in _sideBridges)
                bridge.Move(bridge.IsOpen(_level, _alignedLevel), bridge.IsOpen(next, _alignedLevel), progress, swing);
            DrawClues(progress, level);
        }

        private void DrawClues(float progress, float level)
        {
            if (_gaugeClue == null) return;
            bool ready = !_autoFlow || (_flags != null && HasFlag(_requiredFlag));
            if (!ready && level != _alignedLevel)
            {
                HideClues();
                return;
            }

            Vector3 towardWheel = Vector3.ProjectOnPlane(transform.position - _float.position, Vector3.up).normalized;
            if (towardWheel == Vector3.zero) towardWheel = transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, towardWheel).normalized;
            Vector3 goalOffset = Vector3.up * (_rise * _alignedLevel / HighestLevel);
            Vector3 gauge = _float.parent.TransformPoint(_lowFloatPosition + goalOffset)
                + towardWheel * _feedback.basinClueRadius;
            Vector3 bridgeMark = _hinge.position + Vector3.up * .65f;
            Color gold = _feedback.brassClue;
            _gaugeClue.Polygon(gauge, right, Vector3.up, .22f, 4, gold, startAngle: Mathf.PI / 4f);
            _bridgeClue.Polygon(bridgeMark, right, Vector3.up, .33f, 4, gold, startAngle: Mathf.PI / 4f);
            for (int i = 0; i < _branchClues.Length; i++)
                _branchClues[i].Polygon(_sideBridges[i].hinge.position + Vector3.up * .65f, right,
                    Vector3.up, .33f, i == 0 ? 3 : 6, gold * .38f);

            if (progress > SwingStart)
                _routeClue.Segment(gauge, Vector3.Lerp(gauge, bridgeMark, Phase(progress, SwingStart, SwingEnd)), gold);
            else
                _routeClue.Hide();
        }

        private void HideClues()
        {
            if (_gaugeClue == null) return;
            _gaugeClue.Hide();
            _bridgeClue.Hide();
            _routeClue.Hide();
            foreach (var mark in _branchClues) mark.Hide();
        }

        private float MainBridgeFraction(int level)
        {
            // 갈림길에서는 선택한 눈금의 다리만 내려온다. 단일 저울팔은 눈금마다 조금씩 기운다.
            if (_sideBridges.Length > 0) return level == _alignedLevel ? 1f : 0f;
            return Mathf.InverseLerp(_initialLevel, _alignedLevel, level);
        }

        private static void MoveStops(Collider deck, StopBar[] stops, bool fromOpen, bool toOpen, float progress)
        {
            // 차단봉이 움직이는 동안은 다리가 수평이므로 발밑 충돌을 유지한다.
            bool supported = (fromOpen && progress <= SwingStart) || (toOpen && progress >= SwingEnd)
                || (fromOpen && toOpen);
            if (deck.enabled != supported) deck.enabled = supported;
            float lowered = fromOpen ? 1f : 0f;
            if (fromOpen != toOpen)
                lowered = toOpen ? Phase(progress, SwingEnd, 1f) : 1f - Phase(progress, 0f, SwingStart);
            foreach (var stop in stops) stop.Lower(lowered);
        }

        public Transform GetInteractionTransform() => transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => null;
        public bool IsInteracting() => false;
        public void StopInteract() { }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }
    }
}
