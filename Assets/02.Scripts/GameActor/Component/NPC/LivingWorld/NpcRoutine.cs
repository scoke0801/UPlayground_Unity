using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.State;

namespace UPlayGround.Components.LivingWorld
{
    /// <summary>기존 NPC에 시간대별 작업·이동·휴식을 연결하는 씬 바인딩. 서사와 보상은 소유하지 않는다.</summary>
    [DisallowMultipleComponent]
    public sealed class NpcRoutine : MonoBehaviour
    {
        /// <summary>이전 작업점에서 출발하는 검증된 경유점과 작업 체류 시간이다.</summary>
        [Serializable]
        public sealed class Step
        {
            public NpcWorkPoint point;
            public Transform[] waypoints = Array.Empty<Transform>();
            [Min(0.1f)] public float seconds = 15f;
            public MotionSetAsset travelMotion;
            public MotionSetAsset travelIdleMotion;
            public GameObject travelPropPrefab;
            public MotionSetAsset endMotion;
            public bool isContentPending;
        }

        [SerializeField] private NpcActor _actor;
        [SerializeField] private string _mapId;
        [Tooltip("서사 배치가 허용한 뒤에만 일과를 시작한다. 준비 전에는 false를 유지한다.")]
        [SerializeField] private bool _isPlacementReady;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private string _blockedFlag;
        [SerializeField] private Step[] _steps = Array.Empty<Step>();
        [SerializeField] private Step _rest = new();
        [Tooltip("일과 반복과 중단 후 복귀 시 현재 위치에서 통행 가능한 경유점으로 합류한다.")]
        [SerializeField] private bool _joinFromCurrentPosition;
        [SerializeField] private Transform _propSocket;
        [SerializeField] private int _prepareMinute = 360;
        [SerializeField] private int _workMinute = 540;
        [SerializeField] private int _restMinute = 1080;
        [SerializeField] private int _nightMinute = 1320;
        [SerializeField] private string _householdId;
        [Min(0), SerializeField] private int _midShiftBreakMinutes = 40;
        [Min(0), SerializeField] private int _breakSpreadMinutes = 30;
        [Tooltip("시작과 중단 후 재시도의 주민별 시간차")]
        [Min(0f), SerializeField] private float _startDelaySeconds;
        [Min(0.1f), SerializeField] private float _retrySeconds = 5f;
        [Min(0.1f), SerializeField] private float _travelTimeout = 20f;
        [Min(0.1f), SerializeField] private float _stuckSeconds = 2f;
        [Min(0.01f), SerializeField] private float _progressDistance = 0.1f;
        [Min(0.01f), SerializeField] private float _arrivalDistance = 0.35f;
        [Min(0.05f), SerializeField] private float _heightTolerance = 0.5f;
        [Min(0.1f), SerializeField] private float _speedMultiplier = 0.6f;
        [Min(0f), SerializeField] private float _fadeSeconds = 0.25f;
        [Min(0.1f), SerializeField] private float _completionTimeout = 10f;

        private NpcMovementController _controller;
        private NpcBrain _brain;
        private IGameTimeService _time;
        private IGlobalFlagService _flags;
        private Coroutine _binding;
        private Step _activeStep;
        private ulong _reservation;
        private GameObject _prop;
        private static readonly Dictionary<GameObject, NpcRoutine> PropReceivers = new();
        private GameObject _propEventActor, _propEventModel;
        private NpcWorkPoint _borrowedWorkPoint;
        private Transform _boundPropSocket;
        private Animator _boundAnimator;
        private AnimatorCullingMode _previousWorkCulling;
        private bool _evaluatesWorkPose;
        private int _cursor, _waypoint, _period = -1;
        private IResidentProgressService _ledger;
        private Data.Save.ResidentProgress _progress;
        private uint _epoch;
        private bool _resumePending, _midShiftBreak;
        private float _workedBefore;
        private int _breakStart;
        private int _day = -1;
        private int _lastMinute = -1;
        private string _residentKey;
        public bool HasEnvironment => _environmentProducer != null;
        public bool HasShelter
        {
            get
            {
                if (_rest?.point != null && _rest.point.IsSheltered) return true;
                foreach (var step in _steps)
                    if (CanShelterAt(step)) return true;
                return false;
            }
        }
        private static bool CanShelterAt(Step step) => step?.point != null && step.point.IsSheltered
            && !step.isContentPending && step.travelPropPrefab == null && step.point.Alignment == null
            && step.point.HeldPropPrefab == null && !step.point.HasSceneProp;
        private readonly Step _shelter = new();
        public string NextPointId => _steps.Length == 0 ? _rest?.point?.PointId
            : _steps[_cursor % _steps.Length]?.point?.PointId;
        public string BlockReason { get; private set; }
        public int ReservationMisses { get; private set; }
        public int BlockedTrips { get; private set; }
        public bool HasTool => _prop != null || _borrowedWorkPoint != null && _borrowedWorkPoint.IsScenePropHeldBy(this);
        public string CurrentPointId => _activeStep?.point?.PointId;
        public string PreviousPointId => _progress?.previousPointId;
        public string DecisionReason => _isRiskActive ? "위험 대피" : _needsShelter ? "비바람 피신"
            : _isSocial ? "이웃과 교류" : _period == 3 ? "야간 휴식" : _period == 2 ? "퇴근"
            : _midShiftBreak ? "근무 중 식사 휴식" : _useRest ? "작업 후 휴식" : _period == 0 ? "준비" : "근무";
        public float RetryIn => Mathf.Max(0, _retryAt - Time.time);
        public float StalledSeconds => _isWorking || !HasReservation ? 0 : _stuckElapsed;
        private float _retryAt, _elapsed, _stuckElapsed, _bestDistance;
        private bool _isWorking, _needsShelter, _isRiskActive, _useRest;
        private bool _localAlarm, _externalRisk, _returningTool;
        private long _environmentRevision = -1;
        private object _environmentProducer;
        private int _resumeAfterFrame;
        private UPlayGround.Simulation.ActorSimulationParticipant _simulation;
        private bool _isSocial, _isFinishing, _hasFinishedMotion;
        private Action _completion;
        private ulong _execution;
        private UPlayGround.Data.Actor.NPC.NpcWorkAlignmentSO _workAlignment;
        private Vector3 _workAlignmentOrigin, _workAlignmentTarget;
        private Quaternion _workAlignmentStartRotation, _workAlignmentTargetRotation;
        private bool _workAlignmentComplete;
        private readonly RaycastHit[] _joinHits = new RaycastHit[8];
        public NpcLifeController Life { get; internal set; }
        public event Action Cancelled;
        public Vector3 ActorPosition => _actor != null ? _actor.transform.position : transform.position;
        public bool CanYield => CanRun && !_isRiskActive && !_needsShelter && !HasReservation
            && !HasTool && (_midShiftBreak || _period >= 2 || _useRest || _steps.Length == 0);

        public bool HasReservation => _activeStep?.point != null && _activeStep.point.IsOwnedBy(this, _reservation);
        public bool IsWorking => _isWorking && HasReservation;
        /// <summary>휴식 예약에 도착한 주민만 휴식 대사를 사용할 수 있다.</summary>
        public bool IsResting => IsWorking && ReferenceEquals(_activeStep, _rest) && !_isSocial;
        /// <summary>교류 모션에는 혼잣말을 겹치지 않는다.</summary>
        public bool IsSocializing => _isSocial && HasReservation;
        /// <summary>배치가 준비된 일과만 일반 배회를 대신한다. 일시 중단 중에도 이동 소유권은 유지한다.</summary>
        public bool HasMovementControl => isActiveAndEnabled && _isPlacementReady;
        public bool CanRun => HasMovementControl && _actor != null && _actor.isActiveAndEnabled
            && _time != null && _flags != null && !_actor.IsRoutinePaused
            && (_simulation == null || _simulation.State != UPlayGround.Simulation.ActorSimulationState.Suspended)
            && !_actor.IsInteracting() && !_actor.IsDialogueStaged
            && (!Services.TryGet<IDialogueService>(out var dialogue) || !dialogue.IsDialogueActive)
            && (string.IsNullOrEmpty(_requiredFlag) || _flags.GetFlag(_requiredFlag))
            && (string.IsNullOrEmpty(_blockedFlag) || !_flags.GetFlag(_blockedFlag));
        public float SpeedMultiplier => _speedMultiplier;
        public float ArrivalDistance => HasReservation && _waypoint >= _activeStep.waypoints.Length
            && _activeStep.point.Alignment != null && _activeStep.point.Alignment.IsValid
                ? _activeStep.point.Alignment.ArrivalDistance : _arrivalDistance;
        public bool IsAligningWork => IsWorking && _workAlignment != null && !_workAlignmentComplete && !_isFinishing;
        public float FadeSeconds => _fadeSeconds;
        public bool NeedsShelter => _needsShelter;
        public string MapId => _mapId;
        public MotionSetAsset TravelMotion => HasReservation ? _activeStep.travelMotion : null;
        public MotionSetAsset TravelIdleMotion => HasReservation ? _activeStep.travelIdleMotion : null;
        private Transform PropSocket => _propSocket != null ? _propSocket : _boundPropSocket;
        public Transform Target => !HasReservation ? null : _waypoint < _activeStep.waypoints.Length
            ? _activeStep.waypoints[_waypoint] : _activeStep.point.transform;

        private void OnEnable()
        {
            _period = -1;
            _cursor = 0;
            _useRest = false;
            _retryAt = Time.time + _startDelaySeconds;
            UPlayGround.Simulation.ActorSimulationParticipant.AnyStateChanged += OnSimulationChanged;
            if (_actor != null) TryBindActor(_actor);
            _binding = StartCoroutine(BindServices());
        }

        /// <summary>프리팹에 몸을 복제하지 않고 씬의 기존 주민 한 명만 연결한다.</summary>
        public bool TryBindActor(NpcActor actor)
        {
            if (actor == null || !isActiveAndEnabled) return false;
            var controller = actor.GetComponent<NpcMovementController>();
            var brain = actor.GetComponent<NpcBrain>();
            if (controller == null || brain == null || controller.Routine != null && controller.Routine != this) return false;
            DetachActor();
            _actor = actor;
            _resumePending = true;
            _progress = null;
            _residentKey = _rest?.point != null ? actor.ActorId + "/" + _rest.point.PointId : actor.ActorId;
            _breakStart = BreakStart(_workMinute, _restMinute, _breakSpreadMinutes,
                string.IsNullOrEmpty(_householdId) ? _residentKey : _householdId);
            if (_time != null) OnMinuteChanged(_time.CurrentDay, _time.MinuteOfDay);
            _controller = controller;
            _brain = brain;
            _simulation = actor.GetComponent<UPlayGround.Simulation.ActorSimulationParticipant>();
            var animator = actor.GetComponentInChildren<Animator>(true);
            _boundAnimator = animator;
            _propEventActor = actor.gameObject;
            _propEventModel = animator != null ? animator.gameObject : null;
            PropReceivers[_propEventActor] = this;
            if (_propEventModel != null) PropReceivers[_propEventModel] = this;
            _boundPropSocket = animator != null && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            _controller.Routine = this;
            _actor.OnRoutineInterrupted += OnActorRoutineInterrupted;
            return true;
        }

        /// <summary>모션의 접촉 이벤트만 현장 소품을 인계한다. 중단된 실행과 다른 모션의 발화를 거부한다.</summary>
        public static bool TransferSceneProp(GameObject target, bool take)
        {
            if (target == null || !PropReceivers.TryGetValue(target, out var routine)
                || routine == null || !routine.IsWorking || routine._actor == null
                || routine._actor.Animator == null) return false;
            var step = routine._activeStep;
            var expected = take ? step.point.Motion : step.endMotion;
            if (expected == null || routine._actor.Animator.CurrentMotionAsset != expected
                || take == routine._isFinishing) return false;
            // 긴 렌더 프레임에서 접촉 이벤트가 물리 적용보다 먼저 와도 먼 도구를 집지 않는다.
            if (take && routine._workAlignment != null && !routine.HasWorkAlignmentArrived())
            {
                routine.ReportBlocked();
                return false;
            }
            if (take)
            {
                if (!step.point.TryTakeSceneProp(routine, routine._reservation, routine.PropSocket))
                {
                    routine.CancelRoutine();
                    routine.BlockReason = "도구를 손에 인계할 수 없음";
                    return false;
                }
                routine._borrowedWorkPoint = step.point;
                return true;
            }
            if (!step.point.TryPlaceSceneProp(routine, routine._reservation)) return false;
            routine._borrowedWorkPoint = null;
            return true;
        }

        private IEnumerator BindServices()
        {
            while (!Services.TryGet(out _time) || !Services.TryGet(out _flags)) yield return null;
            _time.OnGameMinuteChanged += OnMinuteChanged;
            _flags.OnFlagsReloaded += OnFlagsReloaded;
            _flags.OnFlagChanged += OnFlagChanged;
            OnMinuteChanged(_time.CurrentDay, _time.MinuteOfDay);
            _binding = null;
        }

        /// <summary>I가 서사 배치와 보행 구간을 연결한 뒤 시작 가능 여부를 전달한다.</summary>
        public void SetPlacementReady(bool ready)
        {
            _isPlacementReady = ready;
            CancelRoutine();
        }

        /// <summary>환경 생산자 교체 시 이전 생산자의 늦은 통지를 차단한다.</summary>
        public void BindEnvironment(object producer)
        {
            if (ReferenceEquals(producer, _environmentProducer)) return;
            _environmentProducer = producer;
            _environmentRevision = -1;
        }

        /// <summary>현재 생산자만 해제하며 새 생산자의 입력을 지우지 않는다.</summary>
        public void ReleaseEnvironment(object producer)
        {
            if (ReferenceEquals(producer, _environmentProducer)) BindEnvironment(null);
        }

        /// <summary>D 또는 독립 검사 입력을 소비한다. 날씨를 생성하거나 저장하지 않는다.</summary>
        public bool ApplyEnvironment(object producer, string mapId, long revision, bool isReady, bool needsShelter)
        {
            if (producer == null || !ReferenceEquals(producer, _environmentProducer)
                || mapId != _mapId || revision <= _environmentRevision) return false;
            _environmentRevision = revision;
            // 미준비 통지는 진행 중인 안전 행동과 마지막 준비 상태를 유지한다.
            if (!isReady || _needsShelter == needsShelter) return true;
            _needsShelter = needsShelter;
            LeaveWork();
            return true;
        }

        /// <summary>위험 발생 시 소품·예약을 먼저 정리한다. 진행 중 대화는 강제로 덮어쓰지 않는다.</summary>
        public void SetRiskActive(bool active)
        {
            _externalRisk = active;
            RefreshRisk();
        }

        public void SetLocalAlarm(bool active)
        {
            _localAlarm = active;
            RefreshRisk();
        }

        private void RefreshRisk()
        {
            bool active = _externalRisk || _localAlarm;
            if (_isRiskActive == active) return;
            _isRiskActive = active;
            LeaveWork();
            // 경보가 처음 울렸을 때는 평시의 작업 재시도 대기를 건너뛴다.
            if (active) _retryAt = Time.time;
        }

        private void LeaveWork()
        {
            if (IsWorking && _borrowedWorkPoint == _activeStep.point && _activeStep.endMotion != null)
            {
                _returningTool = true;
                return;
            }
            CancelRoutine();
        }

        internal static int BreakStart(int begin, int end, int spread, string key)
        {
            uint seed = 0;
            if (key != null)
                foreach (char c in key) seed = unchecked(seed * 31 + c);
            int range = Mathf.Clamp(spread, 0, Mathf.Max(0, (end - begin) / 4));
            return (begin + end) / 2 + (int)(seed % (2 * range + 1)) - range;
        }

        internal static bool IsClockJump(int previous, int now, bool sameDay, float frameMinutes)
        {
            // 정수 분 경계 이벤트는 느린 한 프레임에 여러 분을 건너뛸 수 있다.
            return previous >= 0 && (!sameDay || now < previous ||
                now - previous > Mathf.Max(1, Mathf.CeilToInt(frameMinutes)));
        }

        private void OnMinuteChanged(int day, float minute)
        {
            int period = minute < _prepareMinute || minute >= _nightMinute ? 3
                : minute < _workMinute ? 0 : minute < _restMinute ? 1 : 2;
            bool pause = period == 1 && _rest?.point != null && minute >= _breakStart
                && minute < _breakStart + _midShiftBreakMinutes;
            bool sameDay = _day == day;
            int now = (int)minute;
            float frameMinutes = (_ledger?.ResidentMinutesPerSecond ?? 0f) * Time.unscaledDeltaTime;
            bool jumped = IsClockJump(_lastMinute, now, sameDay, frameMinutes);
            _lastMinute = now;
            _day = day;
            if (jumped) _resumePending = true;
            if (!jumped && sameDay && _period == period && pause == _midShiftBreak) return;
            _midShiftBreak = pause;
            if (sameDay && _period == period)
            {
                if (!_isRiskActive && !_needsShelter && !_isSocial) LeaveWork();
                return;
            }
            _period = period;
            _cursor = 0;
            _useRest = false;
            LeaveWork();
        }

        private void OnFlagChanged(string key, bool value)
        {
            if (key == _requiredFlag || key == _blockedFlag) CancelRoutine();
        }

        private void OnFlagsReloaded()
        {
            _progress = null;
            _resumePending = true;
            _cursor = 0;
            _useRest = false;
            // 환경 생산자가 복원 순서와 무관하게 마지막 준비 상태를 소유한다.
            CancelRoutine();
            _resumeAfterFrame = Time.frameCount + 2;
        }

        private void OnSimulationChanged(GameActor actor, UPlayGround.Simulation.ActorSimulationState state)
        {
            if (actor != _actor) return;
            if (state == UPlayGround.Simulation.ActorSimulationState.Suspended)
            {
                _borrowedWorkPoint?.ReleaseScenePropOnUnbind(this);
                _borrowedWorkPoint = null;
            }
            _resumePending = true;
            CancelRoutine();
            if (_time != null) OnMinuteChanged(_time.CurrentDay, _time.MinuteOfDay);
        }

        /// <summary>Idle 또는 Wander에서 예약을 얻은 경우에만 일과 상태로 진입한다.</summary>
        public bool TryStart()
            => Life != null && Life.HasProfile ? Life.TryStart() : TryStartSelected();

        internal bool TryStartSelected()
        {
            if (!CanRun || _controller == null || _controller.Motor == null || Time.time < _retryAt
                || Time.frameCount < _resumeAfterFrame) return false;
            if (HasReservation) return true;
            // 대화가 손 인계 이후 끊겼다면 다른 자리로 떠나기 전에 원 작업대에서 반환한다.
            if (_borrowedWorkPoint != null && _borrowedWorkPoint.IsScenePropHeldBy(this))
            {
                foreach (var pending in _steps)
                {
                    if (pending?.point != _borrowedWorkPoint || pending.endMotion == null) continue;
                    if (TryReserve(pending) && BeginReserved())
                    {
                        _returningTool = true;
                        _workedBefore = 0;
                        return true;
                    }
                    CancelRoutine();
                    return false;
                }
            }
            ResumeProgress();
            bool rest = _isRiskActive || _needsShelter || _midShiftBreak || _period >= 2 || _useRest || _steps.Length == 0;
            int selected = _period == 0 ? GetNextReadyStep(-1) : _cursor;
            Step step = rest ? _rest : selected < 0 ? null : _steps[selected % _steps.Length];
            if (!rest && selected >= 0) _cursor = selected;
            bool reserved = _isRiskActive || _needsShelter ? TryReserveShelter() : TryReserve(step);
            if (!reserved && !rest && _period == 1)
            {
                for (int offset = 1; offset < _steps.Length && !reserved; offset++)
                {
                    int index = (_cursor + offset) % _steps.Length;
                    if (!TryReserve(_steps[index])) continue;
                    _cursor = index;
                    reserved = true;
                }
            }
            if (!reserved)
            {
                if (rest || !TryReserve(_rest))
                {
                    BlockReason = (_isRiskActive || _needsShelter) && !HasShelter
                        ? "대피 경로 없음" : "자리 또는 접근 경로 재시도";
                    ReservationMisses++;
                    _useRest = false;
                    _retryAt = Time.time + _retrySeconds + _startDelaySeconds;
                    return false;
                }
                _useRest = true;
            }
            if (BeginReserved())
            {
                BlockReason = null;
                RememberGoal();
                return true;
            }
            CancelRoutine();
            return false;
        }

        private bool TryReserveShelter()
        {
            if (_rest?.point != null && _rest.point.IsSheltered && TryReserve(_rest)) return true;
            // 소품 없는 실내 자리와 그 접근 경로만 빌린다. 해당 직업의 작업은 실행하지 않는다.
            if (_rest?.point == null || _rest.point.Motion == null) return false;
            foreach (var candidate in _steps)
            {
                if (!CanShelterAt(candidate)) continue;
                _shelter.point = candidate.point;
                _shelter.waypoints = candidate.waypoints;
                _shelter.seconds = _rest.seconds;
                if (TryReserve(_shelter)) return true;
            }
            return false;
        }

        private void ResumeProgress()
        {
            if (_ledger == null && !Services.TryGet(out _ledger)) return;
            if (!_resumePending && _epoch == _ledger.ResidentEpoch) return;
            _resumePending = false;
            _epoch = _ledger.ResidentEpoch;
            string id = Life != null && !string.IsNullOrEmpty(Life.ResidentId) ? Life.ResidentId : _residentKey;
            _progress = _ledger.GetResident(_mapId, id);
            if (_progress == null || _steps.Length == 0 || _period != 1) return;
            int minute = (int)_time.MinuteOfDay;
            bool sameShift = _progress.day == _time.CurrentDay && _progress.period == _period
                && minute >= _progress.minute;
            int index = -1;
            for (int i = 0; i < _steps.Length; i++)
                if (_steps[i]?.point != null && !_steps[i].isContentPending
                    && _steps[i].point.PointId == _progress.pointId) { index = i; break; }
            if (sameShift && index >= 0)
            {
                _cursor = index;
                _useRest = _progress.takingBreak;
            }
            else
            {
                _progress.workedSeconds = 0;
                _cursor = Mathf.Max(0, GetNextReadyStep(-1));
                _useRest = false;
            }
            // 비활성 시간은 한 주기 안으로 접는다. 이동이나 생산 성공을 기록하지 않는다.
            float rate = _ledger.ResidentMinutesPerSecond;
            if (rate <= 0 || _isRiskActive || _needsShelter) return;
            int from = sameShift && index >= 0 ? _progress.minute : _workMinute;
            int pause = _rest?.point == null ? 0 : Mathf.Max(0,
                Mathf.Min(minute, _breakStart + _midShiftBreakMinutes) - Mathf.Max(from, _breakStart));
            float seconds = (minute - from - pause) / rate;
            float rest = _rest?.point != null ? _rest.seconds : 0;
            float cycle = rest;
            foreach (var step in _steps)
                if (step?.point != null && !step.isContentPending) cycle += step.seconds;
            if (cycle <= rest || seconds <= 0) return;
            float previous = float.IsFinite(_progress.workedSeconds) ? Mathf.Max(0, _progress.workedSeconds) : 0;
            seconds = (seconds + previous) % cycle;
            for (int i = 0; i <= _steps.Length + 1; i++)
            {
                float duration = _useRest ? rest : _steps[_cursor]?.seconds ?? 0;
                if (seconds < duration) break;
                seconds -= duration;
                if (_useRest) { _useRest = false; continue; }
                int next = GetNextReadyStep(_cursor);
                if (next < 0) break;
                _useRest = next <= _cursor && rest > 0;
                _cursor = next;
            }
            _progress.workedSeconds = seconds;
            _progress.pointId = _steps[_cursor]?.point?.PointId;
            _progress.takingBreak = _useRest;
            _progress.day = _time.CurrentDay;
            _progress.period = _period;
            _progress.minute = minute;
        }

        private void RememberGoal()
        {
            _workedBefore = 0;
            if (_progress == null || _isRiskActive || _needsShelter || _midShiftBreak || _steps.Length == 0) return;
            string goal = _steps[_cursor]?.point?.PointId;
            bool rest = ReferenceEquals(_activeStep, _rest);
            if (_progress.day == _time.CurrentDay && _progress.period == _period
                && _progress.pointId == goal && _progress.takingBreak == rest
                && float.IsFinite(_progress.workedSeconds) && _activeStep.endMotion == null
                && !_activeStep.point.HasSceneProp && _activeStep.point.Alignment == null)
                _workedBefore = Mathf.Clamp(_progress.workedSeconds, 0, _activeStep.seconds);
            _progress.pointId = goal;
            _progress.day = _time.CurrentDay;
            _progress.minute = (int)_time.MinuteOfDay;
            _progress.period = _period;
            _progress.takingBreak = rest;
            _progress.workedSeconds = _workedBefore;
        }

        internal bool TryReserveSocial(Step step)
        {
            if (!CanYield || !TryReserve(step)) return false;
            _isSocial = true;
            return true;
        }

        internal bool BeginReserved()
            => HasReservation && CanRun && _controller != null
                && _controller.TransitionToState(new NpcRoutineState(_controller, this));

        internal void PlayExpression(MotionSetAsset motion)
        {
            if (motion != null && _actor != null) _actor.Animator?.PlayMotion(motion, _fadeSeconds);
        }

        internal void LookAtInterest(Vector3 position)
        {
            Vector3 direction = Vector3.ProjectOnPlane(position - ActorPosition, Vector3.up);
            if (_brain != null && direction.sqrMagnitude > 0.001f)
                _brain.BeginIdleLook(Quaternion.LookRotation(direction.normalized));
        }

        private bool _requiresTransfer;

        private static bool HasTransfer(MotionSetAsset asset, bool take)
        {
            var set = asset != null ? asset.motionSet : null;
            if (set == null) return false;
            if (set.globalEvents != null)
                foreach (var entry in set.globalEvents)
                    if (entry is Data.Event.NpcWorkPropEvent e && e.take == take) return true;
            if (set.motions == null) return false;
            foreach (var motion in set.motions)
            {
                if (motion?.events == null) continue;
                foreach (var entry in motion.events)
                    if (entry is Data.Event.NpcWorkPropEvent e && e.take == take) return true;
            }
            return false;
        }

        private bool TryReserve(Step step)
        {
            if (step?.point == null || step.isContentPending || step.point.MapId != _mapId || step.waypoints == null) return false;
            // 실물 인계 모션은 시작과 정리 양쪽이 준비돼야 한다. 대피는 휴식 동작을 쓴다.
            var motion = ReferenceEquals(step, _shelter) ? _rest.point.Motion : step.point.Motion;
            bool take = HasTransfer(motion, true);
            if (take != HasTransfer(step.endMotion, false) || take != step.point.HasSceneProp
                || take && !step.point.ScenePropAvailable)
            {
                BlockReason = "현장 도구 또는 집기·반환 동작 누락";
                return false;
            }
            if (_borrowedWorkPoint != null && !_borrowedWorkPoint.IsScenePropHeldBy(this))
                _borrowedWorkPoint = null;
            if (_borrowedWorkPoint != null && (step.travelPropPrefab != null
                || step.point != _borrowedWorkPoint && (step.point.HasSceneProp || step.point.HeldPropPrefab != null))) return false;
            if (float.IsNaN(step.seconds) || float.IsInfinity(step.seconds) || step.seconds <= 0f) return false;
            for (int i = 0; i < step.waypoints.Length; i++) if (step.waypoints[i] == null) return false;
            if ((step.point.HeldPropPrefab != null || step.point.HasSceneProp || step.travelPropPrefab != null) && PropSocket == null) return false;
            if (step.travelPropPrefab != null && (step.travelMotion == null || step.travelIdleMotion == null)) return false;
            if (!step.point.TryReserve(this, out _reservation)) return false;
            _requiresTransfer = take;
            _activeStep = step;
            _execution++;
            _waypoint = 0;
            if ((_joinFromCurrentPosition || (Life != null && Life.HasProfile))
                && step.waypoints.Length > 0 && _controller != null && _controller.Motor != null)
            {
                int join = FindSafeJoin(step);
                if (join < 0) { step.point.Release(this, _reservation); _activeStep = null; return false; }
                _waypoint = join;
            }
            _elapsed = _stuckElapsed = 0f;
            _bestDistance = float.PositiveInfinity;
            _isWorking = false;
            SetHeldProp(step.travelPropPrefab);
            return true;
        }

        private int FindSafeJoin(Step step)
        {
            for (int i = step.waypoints.Length; i >= 0; i--)
                if (CanJoin(i == step.waypoints.Length ? step.point.transform.position : step.waypoints[i].position)) return i;
            return -1;
        }

        private int GetNextReadyStep(int after)
        {
            for (int offset = 1; offset <= _steps.Length; offset++)
            {
                int index = (after + offset) % _steps.Length;
                if (_steps[index] != null && !_steps[index].isContentPending) return index;
            }
            return -1;
        }

        private bool CanJoin(Vector3 target)
        {
            var motor = _controller.Motor;
            Vector3 offset = target - motor.TransientPosition;
            if (Mathf.Abs(Vector3.Dot(offset, motor.CharacterUp)) > _heightTolerance) return false;
            Vector3 direction = Vector3.ProjectOnPlane(offset, motor.CharacterUp);
            float distance = direction.magnitude;
            if (distance <= _arrivalDistance) return true;
            float radius = motor.Capsule.radius;
            Vector3 center = motor.TransientPosition + motor.CharacterUp * motor.Capsule.center.y;
            float halfSegment = Mathf.Max(0f, motor.Capsule.height * 0.5f - radius);
            int count = Physics.CapsuleCastNonAlloc(center - motor.CharacterUp * halfSegment,
                center + motor.CharacterUp * halfSegment, radius, direction / distance, _joinHits,
                distance, ~0, QueryTriggerInteraction.Ignore);
            if (count == _joinHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = _joinHits[i];
                if (hit.collider == motor.Capsule || hit.collider.transform.IsChildOf(_actor.transform)) continue;
                if (NpcMovementController.IsPedestrian(hit.collider)) continue;
                if (hit.collider is TerrainCollider && Vector3.Dot(hit.normal, motor.CharacterUp)
                    >= Mathf.Cos(motor.MaxStableSlopeAngle * Mathf.Deg2Rad)) continue;
                return false;
            }
            return true;
        }

        /// <summary>기존 이동 상태의 틱에서 도착·정체·작업 종료를 검사한다.</summary>
        public bool Tick(float deltaTime)
        {
            Life?.TickSession(deltaTime);
            if (!CanRun || !HasReservation || Target == null) { CancelRoutine(); return false; }
            if (_requiresTransfer && (!_activeStep.point.ScenePropAvailable || PropSocket == null))
            {
                if (!_activeStep.point.ScenePropAvailable)
                {
                    // 비활성화된 도구의 소유권을 손에 남겨 후속 일과를 막지 않는다.
                    _activeStep.point.ReleaseScenePropOnUnbind(this);
                    _borrowedWorkPoint = null;
                }
                CancelRoutine();
                BlockReason = "작업 중 도구 또는 손 연결 소실";
                return false;
            }
            _elapsed += deltaTime;
            if (_isWorking)
            {
                if (_isSocial) return true;
                if (_progress != null && !_returningTool && !_isRiskActive && !_needsShelter && !_midShiftBreak)
                {
                    _progress.workedSeconds = Mathf.Min(_activeStep.seconds, _elapsed + _workedBefore);
                    _progress.minute = (int)_time.MinuteOfDay;
                }
                if (!_returningTool && _elapsed + _workedBefore < _activeStep.seconds) return true;
                if (_activeStep.endMotion != null && !_isFinishing)
                {
                    if (_actor.Animator == null) { CancelRoutine(); return false; }
                    _isFinishing = true;
                    _elapsed = _activeStep.seconds;
                    ulong execution = _execution;
                    _completion = () => { if (_execution == execution && HasReservation) _hasFinishedMotion = true; };
                    _actor.Animator.OnMotionSetCompleted += _completion;
                    _actor.Animator.PlayMotion(_activeStep.endMotion, _fadeSeconds);
                    return true;
                }
                if (_isFinishing && !_hasFinishedMotion)
                {
                    if (_elapsed < _activeStep.seconds + _completionTimeout) return true;
                    CancelRoutine();
                    return false;
                }
                bool wasRest = ReferenceEquals(_activeStep, _rest);
                string finished = CurrentPointId;
                bool interrupted = _returningTool;
                CancelRoutine();
                if (interrupted && _isRiskActive) _retryAt = Time.time;
                if (interrupted || _isRiskActive || _needsShelter || _midShiftBreak) return false;
                int next = GetNextReadyStep(_cursor);
                _useRest = !wasRest && (next < 0 || next <= _cursor);
                if (!wasRest) _cursor = Mathf.Max(0, next);
                if (_progress != null && _steps.Length > 0)
                {
                    _progress.previousPointId = finished;
                    _progress.workedSeconds = 0;
                    _progress.pointId = _steps[_cursor]?.point?.PointId;
                    _progress.takingBreak = _useRest;
                }
                return false;
            }
            Vector3 offset = Target.position - _controller.Motor.TransientPosition;
            float distance = offset.magnitude;
            _stuckElapsed += deltaTime;
            if (distance + _progressDistance < _bestDistance)
            { _bestDistance = distance; _stuckElapsed = 0f; }
            if (_elapsed >= _travelTimeout || _stuckElapsed >= _stuckSeconds)
            { ReportBlocked(); return false; }
            if (Vector3.ProjectOnPlane(offset, _controller.Motor.CharacterUp).magnitude > ArrivalDistance
                || Mathf.Abs(Vector3.Dot(offset, _controller.Motor.CharacterUp)) > _heightTolerance) return true;
            if (!_controller.Motor.GroundingStatus.IsStableOnGround) return true;
            if (_waypoint < _activeStep.waypoints.Length)
            { _waypoint++; _bestDistance = float.PositiveInfinity; _stuckElapsed = 0f; return true; }
            if (Quaternion.Angle(_controller.Motor.TransientRotation, Target.rotation) > _brain.WorkFacingTolerance)
            { _stuckElapsed = 0f; return true; }
            var alignment = _activeStep.point.Alignment;
            if (alignment != null)
            {
                var motor = _controller.Motor;
                Vector3 facing = Vector3.ProjectOnPlane(Target.forward, motor.CharacterUp);
                if (facing.sqrMagnitude <= 0.000001f || _activeStep.point.Motion == null
                    || _actor.Animator == null)
                { ReportBlocked(); return false; }
                Quaternion targetRotation = Quaternion.LookRotation(facing.normalized, motor.CharacterUp);
                if (!alignment.CanStart(motor.TransientPosition, motor.TransientRotation,
                        Target.position, targetRotation, motor.CharacterUp))
                { ReportBlocked(); return false; }
                if (alignment.alignBeforeMotion && !alignment.HasArrived(motor.TransientPosition,
                        motor.TransientRotation, Target.position, targetRotation, motor.CharacterUp)) return true;
                _workAlignment = alignment;
                _workAlignmentOrigin = motor.TransientPosition;
                _workAlignmentTarget = Target.position;
                _workAlignmentStartRotation = motor.TransientRotation;
                _workAlignmentTargetRotation = targetRotation;
                _workAlignmentComplete = alignment.alignBeforeMotion || _returningTool;
            }
            _isWorking = true;
            _elapsed = 0f;
            SetWorkPoseEvaluation(_activeStep.point.HasSceneProp);
            SetHeldProp(_activeStep.point.HasSceneProp ? null : _activeStep.point.HeldPropPrefab);
            var motion = ReferenceEquals(_activeStep, _shelter) ? _rest.point.Motion : _activeStep.point.Motion;
            if (_returningTool && _activeStep.point.IsScenePropHeldBy(this)) return true;
            if (motion != null) _actor.Animator?.PlayMotion(motion, _fadeSeconds);
            else _actor.Animator?.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Idle, _fadeSeconds);
            return true;
        }

        /// <summary>작업 모션이 평가한 시각을 사용해 KCC 수평 이동만 보정한다.</summary>
        public bool TryGetWorkAlignmentVelocity(Vector3 position, Vector3 up, float deltaTime, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (!IsAligningWork || !CanRun) return false;
            velocity = _workAlignment.EvaluateVelocity(_workAlignmentOrigin, _workAlignmentTarget,
                position, up, WorkAlignmentTime, deltaTime);
            return true;
        }

        /// <summary>이동과 같은 모션 시각을 읽되 구간 시간을 별도로 진행시키지 않는다.</summary>
        public bool TryGetWorkAlignmentRotation(Quaternion rotation, float deltaTime, out Quaternion result)
        {
            result = rotation;
            if (!IsAligningWork || !CanRun) return false;
            if (deltaTime <= 0f || !_workAlignment.IsValid) return true;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(WorkAlignmentTime / _workAlignment.endTime));
            Quaternion desired = Quaternion.Slerp(_workAlignmentStartRotation, _workAlignmentTargetRotation, alpha);
            result = Quaternion.RotateTowards(rotation, desired, _workAlignment.maxRotationSpeed * deltaTime);
            return true;
        }

        private float WorkAlignmentTime => _actor.Animator.CurrentMotionAsset == _activeStep.point.Motion
            ? _actor.Animator.CurrentEvaluatedMotionSetTime : 0f;

        private bool HasWorkAlignmentArrived()
        {
            var motor = _controller.Motor;
            return _workAlignment.HasArrived(motor.TransientPosition, motor.TransientRotation,
                _workAlignmentTarget, _workAlignmentTargetRotation, motor.CharacterUp);
        }

        /// <summary>마지막 요청을 KCC가 소비한 뒤 도착을 확정하고 충돌 손실을 순간이동으로 보충하지 않는다.</summary>
        public void CompleteWorkAlignmentStep(float deltaTime)
        {
            if (!IsAligningWork || deltaTime <= 0f) return;
            if (!CanRun || _actor.Animator.CurrentMotionAsset != _activeStep.point.Motion
                || !_controller.Motor.GroundingStatus.IsStableOnGround)
            { ReportBlocked(); return; }
            if (WorkAlignmentTime < _workAlignment.endTime) return;
            if (!HasWorkAlignmentArrived()) { ReportBlocked(); return; }
            _workAlignmentComplete = true;
        }

        /// <summary>대화·취소·로드·비활성화에서 임시 소유권만 정리한다. 완료 사실은 쓰지 않는다.</summary>
        public void CancelRoutine()
        {
            SetWorkPoseEvaluation(false);
            bool hadExecution = _activeStep != null;
            _execution++;
            if (_completion != null && _actor != null && _actor.Animator != null)
                _actor.Animator.OnMotionSetCompleted -= _completion;
            _completion = null;
            _isFinishing = _hasFinishedMotion = _isSocial = false;
            _returningTool = false;
            _workAlignment = null;
            _workAlignmentComplete = false;
            if (_activeStep?.point != null) _activeStep.point.Release(this, _reservation);
            _activeStep = null;
            _isWorking = false;
            SetHeldProp(null);
            // 대피 전환 뒤 이전 이동 상태의 OnExit가 다시 호출돼도 대기를 연장하지 않는다.
            if (!_isRiskActive || hadExecution)
                _retryAt = Mathf.Max(_retryAt, Time.time + _retrySeconds + _startDelaySeconds);
            if (hadExecution || Life != null && Life.HasTransientActivity) Cancelled?.Invoke();
        }

        /// <summary>정면 충돌 시 밀기를 계속하지 않고 다음 시도에서 휴식점을 우선한다.</summary>
        public void ReportBlocked()
        {
            BlockedTrips++;
            BlockReason = _isWorking ? "작업 정렬 실패" : _elapsed >= _travelTimeout ? "이동 제한 시간 경과"
                : _stuckElapsed >= _stuckSeconds ? "이동 정체" : "충돌 또는 접근 실패";
            _useRest = !ReferenceEquals(_activeStep, _rest);
            CancelRoutine();
        }

        private void OnActorRoutineInterrupted()
        {
            CancelRoutine();
            // 몸의 비활성화·제거보다 먼저 현장 소품을 분리해 함께 숨거나 파괴되지 않게 한다.
            if (_actor != null && !_actor.isActiveAndEnabled)
            {
                _borrowedWorkPoint?.ReleaseScenePropOnUnbind(this);
                _borrowedWorkPoint = null;
            }
        }

        private void DetachActor()
        {
            CancelRoutine();
            // 대화·위험 중단에는 손의 실물을 유지하고, 몸 자체를 해제할 때만 현장으로 돌려준다.
            _borrowedWorkPoint?.ReleaseScenePropOnUnbind(this);
            _borrowedWorkPoint = null;
            if (_propEventActor != null) PropReceivers.Remove(_propEventActor);
            if (_propEventModel != null) PropReceivers.Remove(_propEventModel);
            _propEventActor = _propEventModel = null;
            if (_actor != null) _actor.OnRoutineInterrupted -= OnActorRoutineInterrupted;
            if (_controller != null && _controller.Routine == this) _controller.Routine = null;
            _controller = null;
            _simulation = null;
            _boundPropSocket = null;
            _boundAnimator = null;
            _evaluatesWorkPose = false;
        }

        /// <summary>디스폰 때 이전 몸과 중단 구독을 해제하며 새 몸을 생성하지 않는다.</summary>
        public void UnbindActor()
        {
            DetachActor();
            _actor = null;
            _brain = null;
        }

        /// <summary>카메라 밖에서도 접촉 이벤트가 평가된 손을 사용하도록 작업 동안만 컬링을 보류한다.</summary>
        private void SetWorkPoseEvaluation(bool required)
        {
            if (_boundAnimator == null || _evaluatesWorkPose == required) return;
            if (required)
            {
                _previousWorkCulling = _boundAnimator.cullingMode;
                _boundAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            else if (_boundAnimator.cullingMode == AnimatorCullingMode.AlwaysAnimate)
                _boundAnimator.cullingMode = _previousWorkCulling;
            _evaluatesWorkPose = required;
        }

        private void SetHeldProp(GameObject prefab)
        {
            // 운반과 작업은 같은 임시 소유권을 사용해 도착·취소 때 이전 손 소품이 남지 않는다.
            if (_prop != null) { _prop.SetActive(false); Destroy(_prop); }
            _prop = prefab != null ? Instantiate(prefab, PropSocket, false) : null;
        }

        private void OnDisable()
        {
            UPlayGround.Simulation.ActorSimulationParticipant.AnyStateChanged -= OnSimulationChanged;
            DetachActor();
            if (_binding != null) StopCoroutine(_binding);
            _binding = null;
            if (_time != null) _time.OnGameMinuteChanged -= OnMinuteChanged;
            if (_flags != null)
            {
                _flags.OnFlagsReloaded -= OnFlagsReloaded;
                _flags.OnFlagChanged -= OnFlagChanged;
            }
            _time = null;
            _ledger = null;
            _progress = null;
            _flags = null;
        }
    }
}
