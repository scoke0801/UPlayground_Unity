using System;
using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;
using UnityEngine.Serialization;
using UPlayGround;
using UPlayGround.Debugging;
using UPlayGround.State;
using UPlayGround.CameraSystem;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Simulation;
using UPlayGround.Diagnostics;

namespace UPlayGround.MovementController
{
    public partial class ActorMovementController : MonoBehaviour, ICharacterController, ICameraMotionProvider
    {
        [Header("Stable Movement")]
        public float MaxWalkMoveSpeed = 3f;
        public float MaxRunMoveSpeed = 6.5f;
        public float MaxSprintMoveSpeed = 10f;
        public float StableMovementSharpness = 15;
        public float OrientationSharpness = 10;
        
        [Header("Air Movement")]
        public float MaxAirMoveSpeed = 3f;
        public float AirAccelerationSpeed = 5f;
        public float Drag = 0.1f;

        [Header("Jumping")]
        public float JumpSpeed = 10f;
        public float JumpPreGroundingGraceTime = 0.1f; // 땅에 닿기 직전 점프 입력 허용 시간
        public float JumpPostGroundingGraceTime = 0.05f; // 낭떠러지에서 떨어진 후 점프 허용 시간 (코요테 타임) — 유예 시간과 합산 고려하여 축소
        public float LandDrag = 1.5f;  // 착지 시점에 적용할 Drag은 별도로 사용한다.
         
        [Header("Jump Feel")]
        public float FallGravityMultiplier = 2.5f;   // 하강 시 중력 배율
        public float RiseGravityMultiplier = 1.5f;   // 상승 시 중력 배율 (감속 강화)

        [Header("External Velocity")]
        [Min(0f)]
        [Tooltip("AddForce MotionEvent가 요청할 수 있는 최대 상향 속도. 수평/하향 속도에는 적용하지 않습니다.")]
        public float MotionEventUpwardSpeedLimit = 12f;
        
        [Header("Dash")]
        public float DashSpeed = 12f;
        
        [Header("Misc")]
        public Vector3 Gravity = new Vector3(0, -30f, 0);

        protected List<Collider> IgnoredColliders = new List<Collider>();
        protected Vector3 _internalVelocityAdd = Vector3.zero;
        private Vector3 _pendingPlanarKnockbackVelocity;
        private PendingVerticalLaunch _pendingVerticalLaunch;
        private readonly List<DirectionalVelocityDamper> _impulseDampers = new();
        private bool _pendingPlanarVelocityStop;
        private Vector3 _gatherPoint;
        private float _gatherStop, _gatherRate, _gatherLeft;

        /// <summary>
        /// 다음 KCC 합성 마지막 단계에 1회성 속도 변화를 더한다.
        /// 상태 이동이나 명시적인 이동 이벤트처럼 감쇠가 필요 없는 변화에 사용한다.
        /// </summary>
        public void QueueVelocityChange(Vector3 deltaVelocity)
        {
            _internalVelocityAdd += deltaVelocity;
        }

        /// <summary>정해진 시간에 걸쳐 한 지점 가까이로 미끄러지게 한다. 남은 거리의 95%를 그 시간에 좁힌다.</summary>
        // 넉백은 상태가 다음 스텝에 속도를 새로 정하면 사라지므로, 서 있거나 걷는 적에게도 듣도록 스텝마다 다시 정한다.
        public void GatherTo(Vector3 point, float stopDistance, float seconds)
        {
            if (seconds <= 0f) return;
            _gatherPoint = point;
            _gatherStop = stopDistance;
            _gatherRate = 3f / seconds;
            _gatherLeft = seconds;
        }

        private void ApplyGather(ref Vector3 velocity, float deltaTime)
        {
            _gatherLeft -= deltaTime;
            Vector3 up = Motor.CharacterUp;
            Vector3 pull = Vector3.ProjectOnPlane(_gatherPoint - Motor.TransientPosition, up);
            float distance = pull.magnitude;
            velocity = up * Vector3.Dot(velocity, up);
            if (distance > _gatherStop) velocity += pull * ((distance - _gatherStop) / distance * _gatherRate);
            else _gatherLeft = 0f;
        }

        /// <summary>
        /// 캐릭터 Up 축을 제외한 수평 넉백을 등록한다.
        /// 잘못된 입력에 수직 성분이 있어도 접지 해제나 Launch로 승격하지 않는다.
        /// </summary>
        public void AddPlanarKnockback(Vector3 deltaVelocity, float directionalDrag = 8f)
        {
            Vector3 up = Motor != null ? Motor.CharacterUp : Vector3.up;
            Vector3 planarVelocity = Vector3.ProjectOnPlane(deltaVelocity, up);
            if (planarVelocity.sqrMagnitude <= 0.0001f)
                return;

            _pendingPlanarKnockbackVelocity += planarVelocity;
            if (directionalDrag > 0f)
            {
                _impulseDampers.Add(
                    new DirectionalVelocityDamper(planarVelocity, directionalDrag));
                _impulseDampers.Sort(CompareImpulseDampers);
            }
        }

        /// <summary>
        /// 수직 Launch와 선택적 수평 넉백을 별도 채널로 등록한다.
        /// Replace 정책은 기존 점프 속도와 같은 스텝의 여러 피격 Launch를 합산하지 않는다.
        /// </summary>
        public void AddLaunch(
            float upwardSpeed,
            Vector3 planarVelocity,
            float planarDrag = 0f,
            VerticalLaunchVelocityPolicy verticalPolicy =
                VerticalLaunchVelocityPolicy.Replace)
        {
            AddPlanarKnockback(planarVelocity, planarDrag);
            _pendingVerticalLaunch.Enqueue(upwardSpeed, verticalPolicy);
            if (_pendingVerticalLaunch.HasValue && Motor != null)
                Motor.ForceUnground();
        }

        /// <summary>
        /// MotionEvent의 로컬 이동 요청을 적용한다. 수평/하향 성분은 일반 속도 변화로,
        /// 상향 성분은 상태 허용 여부와 설정된 한계를 통과한 Launch로 처리한다.
        /// </summary>
        public void QueueMotionVelocityChange(Vector3 deltaVelocity)
        {
            Vector3 up = Motor != null ? Motor.CharacterUp : Vector3.up;
            float verticalSpeed = Vector3.Dot(deltaVelocity, up);
            Vector3 planarVelocity = deltaVelocity - up * verticalSpeed;
            if (planarVelocity.sqrMagnitude > 0.0001f)
                QueueVelocityChange(planarVelocity);

            if (verticalSpeed <= 0f)
            {
                if (verticalSpeed < 0f)
                    QueueVelocityChange(up * verticalSpeed);
                return;
            }

            float authoredUpwardSpeed =
                ExternalVelocityPolicy.ClampAuthoredUpwardSpeed(
                    verticalSpeed,
                    MotionEventUpwardSpeedLimit,
                    _currentState?.AllowsUpwardMotionVelocityChange != false);
            AddLaunch(
                authoredUpwardSpeed,
                Vector3.zero,
                verticalPolicy: VerticalLaunchVelocityPolicy.AtLeast);
        }

        /// <summary>
        /// 다음 KCC 합성에서 수평 속도를 0으로 만든다(벽 충돌 등 즉시 정지 요청).
        ///
        /// <see cref="ClearExternalVelocityChanges"/>만으로는 이미 <c>Motor.Velocity</c>에 흡수된 넉백이 남는다.
        /// pending은 등록 다음 스텝에 권위 속도로 합산되고, 그 뒤 감쇠는 <c>_impulseDampers</c>가
        /// "현재 속도에서 차감"하는 방식이라 damper만 지우면 오히려 감쇠가 사라진다.
        /// 그래서 잔여 요청 제거와 별개로 합성 결과 자체를 한 번 눌러야 한다.
        ///
        /// KCC는 OnMovementHit 이후에도 transient velocity를 계속 투영·갱신하므로
        /// 콜백 안에서 Motor 속도를 직접 써도 덮인다. 다음 UpdateVelocity 말미에 1회 소비한다.
        /// </summary>
        public void RequestPlanarVelocityStop()
        {
            ClearExternalVelocityChanges();
            _pendingPlanarVelocityStop = true;
        }

        /// <summary>아직 소비되지 않은 외부 속도 요청과 감쇠 modifier를 모두 제거한다.</summary>
        public void ClearExternalVelocityChanges()
        {
            _internalVelocityAdd = Vector3.zero;
            _pendingPlanarKnockbackVelocity = Vector3.zero;
            _pendingVerticalLaunch.Clear();
            _impulseDampers.Clear();
            _gatherLeft = 0f;
        }

        /// <summary>레거시 호출 호환. 신규 코드는 ClearExternalVelocityChanges를 사용한다.</summary>
        [Obsolete("ClearExternalVelocityChanges를 사용하세요.")]
        public void ClearImpulse() => ClearExternalVelocityChanges();

        /// <summary>레거시 호출 호환. 신규 코드는 분리된 외력 API를 사용한다.</summary>
        [Obsolete("QueueVelocityChange, AddPlanarKnockback 또는 AddLaunch를 사용하세요.")]
        public void AddImpulse(Vector3 velocity, float drag = 8f)
        {
            Vector3 up = Motor != null ? Motor.CharacterUp : Vector3.up;
            float upwardSpeed = Vector3.Dot(velocity, up);
            Vector3 planarVelocity = velocity - up * upwardSpeed;
            if (upwardSpeed > 0f)
            {
                AddLaunch(upwardSpeed, planarVelocity, drag);
                return;
            }

            AddPlanarKnockback(planarVelocity, drag);
            if (upwardSpeed < 0f)
                QueueVelocityChange(up * upwardSpeed);
        }

        /// <summary> 현재 Impulse가 활성화 중인지 (EnemyAirborneState tumble 판정용) </summary>
        public bool HasImpulse =>
            _pendingPlanarKnockbackVelocity.sqrMagnitude > 0.0001f
            || _pendingVerticalLaunch.HasValue
            || _impulseDampers.Count > 0;

        /// <summary>현재 KCC 권위 속도에 아직 소비되지 않은 1회성 delta-v를 합친 예측값.</summary>
        public Vector3 PredictedVelocity
        {
            get
            {
                Vector3 velocity =
                    (Motor != null ? Motor.Velocity : Vector3.zero)
                    + _internalVelocityAdd
                    + _pendingPlanarKnockbackVelocity;
                return ResolvePendingVerticalLaunch(velocity);
            }
        }

        private Vector3 ResolvePendingVerticalLaunch(Vector3 velocity)
        {
            if (!_pendingVerticalLaunch.HasValue)
                return velocity;

            Vector3 up = Motor != null ? Motor.CharacterUp : Vector3.up;
            float currentUpwardSpeed = Vector3.Dot(velocity, up);
            float resolvedUpwardSpeed =
                _pendingVerticalLaunch.Resolve(currentUpwardSpeed);
            return velocity + up * (resolvedUpwardSpeed - currentUpwardSpeed);
        }

        private static int CompareImpulseDampers(
            DirectionalVelocityDamper left,
            DirectionalVelocityDamper right)
        {
            int result = left.Direction.x.CompareTo(right.Direction.x);
            if (result != 0) return result;
            result = left.Direction.y.CompareTo(right.Direction.y);
            if (result != 0) return result;
            result = left.Direction.z.CompareTo(right.Direction.z);
            if (result != 0) return result;
            result = left.Drag.CompareTo(right.Drag);
            if (result != 0) return result;
            // List.Sort는 불안정 정렬이므로 여기서 0을 돌려주면 방향/Drag가 같고
            // 잔여 속도만 다른 damper의 적용 순서가 프레임마다 뒤집힐 수 있다.
            // Apply는 availableSpeed 클램프 때문에 순서에 의존하므로 완전 순서를 만든다.
            return left.RemainingSpeed.CompareTo(right.RemainingSpeed);
        }

        public KinematicCharacterMotor Motor { get; private set; }
        public bool TryGetCameraMotionContext(out CameraMotionContext context)
        {
            // 모터가 꺼진 동안(애니메이션 툴 프리뷰·소멸 연출)에는 접지·속도가 갱신되지 않은 값이다.
            // 그대로 넘기면 카메라가 공중 구도로 오판해 거리를 고정하고 사용자 줌을 무시한다.
            if (Motor == null || !Motor.enabled)
            {
                context = CameraMotionContext.Unavailable;
                return false;
            }

            bool isStableOnGround = Motor.GroundingStatus.IsStableOnGround;
            // 수영 중에는 지면 판정을 끄지만 수면 이동이므로 카메라는 지상 구도로 유지한다.
            bool isGrounded = isStableOnGround || CurrentState is PlayerSwimState;
            Vector3 up = Motor.CharacterUp;
            Vector3 groundNormal = isStableOnGround
                ? Motor.GroundingStatus.GroundNormal
                : up;
            var gliding = CurrentState as PlayerSuperJumpGlidingState;
            float sprintFeedback = CurrentState is PlayerGroundMoveState
                && Actor != null && Actor.MoveAnimType == UPlayGround.Data.EnumType.BaseMoveAnimType.Sprint
                && MaxSprintMoveSpeed > MaxRunMoveSpeed
                ? Mathf.InverseLerp(MaxRunMoveSpeed, MaxSprintMoveSpeed,
                    Vector3.ProjectOnPlane(Motor.Velocity, groundNormal).magnitude) : 0f;
            bool frameLanding = Actor != null && Actor.Techniques?.FrameLanding == true;
            Vector3 offset = frameLanding ? Actor.Techniques.LandingOffset(up) : Vector3.zero;
            context = new CameraMotionContext(
                true,
                isGrounded || frameLanding,
                frameLanding ? Vector3.ProjectOnPlane(Motor.Velocity, up) : Motor.Velocity,
                groundNormal,
                up, gliding?.IsGliding ?? false, gliding?.SpeedFeedback ?? 0f, sprintFeedback, offset);
            return true;
        }

        public GameActor Actor { get; private set; }
        public MotionWarpController MotionWarp { get; private set; }
        public ActorStateMachine StateMachine { get; private set; }
        private ActorSimulationParticipant _simulationParticipant;

        public void SetSimulationParticipant(ActorSimulationParticipant participant) =>
            _simulationParticipant = participant;

        protected void Awake()
        {
            EnsureReferences();
            EnsureStateMachine();
        }

        protected virtual void OnEnable()
        {
            EnsureReferences();
            EnsureStateMachine();
            ResetMotorInterpolationBaseline();
            // 비활성화 중 회수한 태그를 현재 상태 기준으로 복원한다.
            ApplySemanticStateTag(_currentState?.StateId);
        }

        /// <summary>
        /// KCC 보간 기준점을 현재 트랜스폼 위치로 맞춘다.
        /// 모터는 Awake에서 TransientPosition만 잡고 InitialTickPosition은 (0,0,0)으로 남긴다.
        /// 스폰·재활성 직후 FixedUpdate보다 LateUpdate가 먼저 오면 보간이 월드 원점과 현재 위치
        /// 사이를 이어, 액터가 원점 쪽 허공(원점에서 먼 씬이면 지면 한참 아래)에 그려진다.
        /// 제거하면 대화 대역과 조우 참가자가 등장하자마자 지면 아래로 사라지는 버그가 재발한다.
        /// </summary>
        private void ResetMotorInterpolationBaseline()
        {
            // Motor.Transform은 모터 Awake에서 잡힌다. 아직이면 스폰 위치가 그대로 기준점이 되므로 건드리지 않는다.
            if (Motor == null || Motor.Transform == null)
                return;

            Motor.SetPositionAndRotation(Motor.Transform.position, Motor.Transform.rotation);
        }

        protected virtual void OnDisable()
        {
            // 비활성화·풀 반환 경로에서는 OnExit이 돌지 않으므로
            // 여기서 시맨틱 상태 태그를 회수한다. 남겨 두면 재사용된 액터가
            // State.Hit/Death를 계속 보유해 피격 리액션이 영구히 차단된다.
            ClearSemanticStateTag();
            ClearExternalVelocityChanges();
        }

        private void EnsureStateMachine()
        {
            if (StateMachine != null)
                return;

            StateMachine = new ActorStateMachine(this);
            RegisterDefaultStates();
        }

        protected virtual void RegisterDefaultStates()
        {
        }

        private void EnsureReferences()
        {
            Motor = GetComponent<KinematicCharacterMotor>();
            Actor = GetComponent<GameActor>();
            _simulationParticipant = GetComponent<ActorSimulationParticipant>();
            MotionWarp = GetComponent<MotionWarpController>();
            if (MotionWarp == null)
                MotionWarp = gameObject.AddComponent<MotionWarpController>();
            
            if (Motor == null)
            {
                Debug.LogError("[ActorMovementController] KinematicCharacterMotor를 찾을 수 없습니다.", this);
                return;
            }

            // 스크립트 리컴파일 후 NonSerialized 필드가 초기화될 수 있으므로 OnEnable에서도 재할당한다.
            Motor.CharacterController = this;
        }

        protected virtual void Start()
        {
        }

        protected virtual void Update()
        {
            if (_simulationParticipant != null && _simulationParticipant.IsSuspended)
                return;

            // Motor가 비활성화된 경우(파티 대기 상태) 상태 머신을 멈춰 InputBuffer를 공유 소비하지 않도록 함
            if (_currentState != null && (Motor == null || Motor.enabled))
            {
                // 로컬 타임스케일이 적용된 시간을 사용
                float deltaTime = Actor.DeltaTime;
                _currentState.UpdateState(deltaTime);
            }
        }

        /// <summary>레거시 호출 호환. 신규 코드는 QueueVelocityChange를 사용한다.</summary>
        [Obsolete("QueueVelocityChange를 사용하세요.")]
        public void AddVelocity(Vector3 velocity) => QueueVelocityChange(velocity);

        public void AddIgnoreCollider(Collider inCollider)
        {
            IgnoredColliders.Add(inCollider);
        }

        public void RemoveIgnoreCollider(Collider inCollider)
        {
            IgnoredColliders.Remove(inCollider);
        }
    }

    public partial class ActorMovementController : MonoBehaviour, ICharacterController
    {
        // 상태 관리
        private GameActorState _currentState;
        public GameActorState CurrentState => _currentState;

        /// <summary>현재 부여 중인 시맨틱 상태 태그. ApplySemanticStateTag만 갱신한다.</summary>
        private GameplayTag _semanticStateTag;
        public event Action<GameActorState, GameActorState> OnStateChanged;

        /// <summary>
        /// 상태 전환
        /// </summary>
        public bool TryTransitionToState(GameActorState newState)
        {
            if (!CanEnterState(newState, evaluateTransitionGuard: true))
                return false;

            return EnterState(newState);
        }

        internal bool TryTransitionToConfiguredState<TContext>(
            GameActorState newState,
            IConfigurableState<TContext> configurable,
            in TContext context)
        {
            if (!CanEnterState(newState, evaluateTransitionGuard: true))
                return false;

            configurable.Configure(context);
            return EnterState(newState);
        }

        public bool TryTransitionToState(ActorStateId stateId)
            => StateMachine.TryTransition(stateId);

        public bool TryTransitionToState<TContext>(ActorStateId stateId, in TContext context)
            => StateMachine.TryTransition(stateId, context);
        
        /// <summary>
        /// 상태 전환
        /// </summary>
        public bool TransitionToState(GameActorState newState)
        {
            if (newState == null)
            {
                Debug.LogError("Cannot transition to null state!");
                return false;
            }

            if (!CanEnterState(newState, evaluateTransitionGuard: false))
                return false;

            return EnterState(newState);
        }

        internal bool TransitionToConfiguredState<TContext>(
            GameActorState newState,
            IConfigurableState<TContext> configurable,
            in TContext context)
        {
            if (!CanEnterState(newState, evaluateTransitionGuard: false))
                return false;

            configurable.Configure(context);
            return EnterState(newState);
        }

        protected virtual bool CanEnterState(
            GameActorState newState,
            bool evaluateTransitionGuard)
        {
            if (newState == null)
                return false;
            if (evaluateTransitionGuard
                && _currentState != null
                && !newState.CanTransitionState(_currentState.StateId))
            {
                return false;
            }

            // 단일 캐시 인스턴스는 활성 상태인 자신에게 재진입할 수 없다.
            // 같은 타입 재진입이 필요한 공격 계열은 별도 실행 인스턴스를 사용한다.
            if (ReferenceEquals(_currentState, newState))
                return false;

            if (_currentState != null
                && _currentState.GetType() == newState.GetType()
                && (!newState.AllowsSameTypeReentry
                    || !newState.CanReenterFrom(_currentState)))
            {
                return false;
            }

            if (_currentState?.BlocksExitTo(newState) == true)
            {
                return false;
            }

            return true;
        }

        private bool EnterState(GameActorState newState)
        {
            GameActorState oldState = _currentState;

            // 이전 상태 종료
            _currentState?.OnExit(newState);
            Actor?.Animator?.FlushRootMotion();

            // 새 상태 설정
            _stepVelocity = default;
            _wallHit = false;
            GroundMotionBlocked = false;
            _currentState = newState;

            // 시맨틱 상태 태그(State.Hit/Stun/...)는 상태가 아니라 컨트롤러가 소유한다.
            // 상태 쪽 OnEnter/OnExit에 두면 파생 상태가 base 호출을 한 번만 빠뜨려도
            // 태그가 잔존하고, 그 액터는 이후 영구히 피격 리액션이 차단된다.
            // 전환 경로가 하나뿐인 이곳에서 처리해 그 사고 자체를 없앤다.
            ApplySemanticStateTag(newState.StateId);

            // 새 상태 진입
            _currentState.OnEnter(oldState);
            OnStateChanged?.Invoke(oldState, _currentState);

            if (this is PlayerMovementController)
            {
                RuntimeLog.Trace(
                    RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                    $"[PlayerState] {Actor?.name ?? name}: {oldState?.StateId.ToString() ?? "None"} -> {_currentState.StateId}",
                    Actor != null ? Actor : this);
            }

            return true;
        }

        /// <summary>
        /// 현재 시맨틱 상태 태그를 새 상태에 맞게 교체한다.
        /// <paramref name="stateId"/>가 null이면 태그를 제거하기만 한다(상태 머신 해제).
        /// </summary>
        private void ApplySemanticStateTag(ActorStateId? stateId)
        {
            GameplayTag next = stateId.HasValue
                ? GameActorState.ResolveSemanticStateTag(stateId.Value)
                : default;
            if (_semanticStateTag.Equals(next))
                return;

            if (_semanticStateTag.IsValid())
                Actor?.Tags?.RemoveTag(_semanticStateTag);
            _semanticStateTag = next;
            if (_semanticStateTag.IsValid())
                Actor?.Tags?.AddTag(_semanticStateTag);
        }

        /// <summary>
        /// 상태 머신을 놓을 때 시맨틱 상태 태그를 반드시 회수한다.
        /// 풀 반환·비활성화·씬 전환처럼 OnExit이 돌지 않는 경로를 위한 안전망.
        /// </summary>
        public void ClearSemanticStateTag() => ApplySemanticStateTag(null);

        public void TransitionToState(ActorStateId stateId)
            => StateMachine.Transition(stateId);

        public void TransitionToState<TContext>(ActorStateId stateId, in TContext context)
            => StateMachine.Transition(stateId, context);
    }
    
    public partial class ActorMovementController : MonoBehaviour, ICharacterController
    {
        // 이동 상태가 가속과 제동을 모두 계산한 뒤, KCC가 벽 때문에 속도를 투영한 경우만 구분한다.
        private Vector3 _stepVelocity;
        private bool _wallHit;
        internal bool GroundMotionBlocked { get; private set; }

        protected static bool OpposesGroundMotion(Vector3 velocity, Vector3 normal, Vector3 up, float slope)
        {
            float height = Vector3.Dot(normal, up);
            return Mathf.Abs(height) < Mathf.Cos(slope * Mathf.Deg2Rad) &&
                Vector3.Dot(velocity, normal) - Vector3.Dot(velocity, up) * height < -0.001f;
        }

        private bool WasBlockedOnGround()
        {
            if (!Motor.GroundingStatus.IsStableOnGround ||
                Motor.BaseVelocity.sqrMagnitude + 0.0001f >= _stepVelocity.sqrMagnitude) return false;
            if (_wallHit) return true;
            // 이미 겹쳐 있던 면은 KCC가 OnMovementHit을 호출하기 전에 직접 투영한다.
            for (int i = 0; i < Motor.OverlapsCount; i++)
                if (OpposesGroundMotion(_stepVelocity, Motor.Overlaps[i].Normal,
                    Motor.CharacterUp, Motor.MaxStableSlopeAngle)) return true;
            return false;
        }

        public virtual void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            // deltaTime은 KCCSimulator가 LocalTimeScale을 반영해서 전달
            _currentState?.UpdateRotation(ref currentRotation, deltaTime);
            currentRotation = currentRotation.normalized;
        }

        public virtual void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            // currentVelocity는 KCC 충돌 해결을 거친 유일한 권위 값이다.
            // 이전 프레임 impulse를 역산하지 않고 상태, 감쇠, 신규 delta를 순서대로 합성한다.
            _currentState?.UpdateVelocity(ref currentVelocity, deltaTime);
            ConstrainStateVelocity(ref currentVelocity, deltaTime);

            if (!Motor.GroundingStatus.IsStableOnGround)
            {
                if (_currentState is { GravityOwner: GravityOwnership.Controller })
                {
                    float verticalSpeed = Vector3.Dot(currentVelocity, Motor.CharacterUp);
                    float gravityMultiplier = _currentState.GetGravityMultiplier(verticalSpeed);
                    currentVelocity += gravityMultiplier * deltaTime * Gravity;
                }
            }

            _currentState?.ConstrainVelocityAfterGravity(ref currentVelocity, deltaTime);

            for (int i = _impulseDampers.Count - 1; i >= 0; i--)
            {
                var damper = _impulseDampers[i];
                damper.Apply(ref currentVelocity, deltaTime);
                if (damper.IsActive)
                    _impulseDampers[i] = damper;
                else
                    _impulseDampers.RemoveAt(i);
            }

            if (_internalVelocityAdd.sqrMagnitude > 0f)
            {
                if (Vector3.Dot(_internalVelocityAdd, Motor.CharacterUp) > 0f)
                    Motor.ForceUnground();

                currentVelocity += _internalVelocityAdd;
                _internalVelocityAdd  = Vector3.zero;
            }

            if (_pendingPlanarKnockbackVelocity.sqrMagnitude > 0f)
            {
                currentVelocity += _pendingPlanarKnockbackVelocity;
                _pendingPlanarKnockbackVelocity = Vector3.zero;
            }

            if (_gatherLeft > 0f) ApplyGather(ref currentVelocity, deltaTime);

            if (_pendingVerticalLaunch.HasValue)
            {
                currentVelocity = ResolvePendingVerticalLaunch(currentVelocity);
                _pendingVerticalLaunch.Clear();
            }

            // 모든 합성 이후에 눌러야 상태가 직접 덮어쓴 속도까지 정지시킬 수 있다.
            // 수직 성분은 남겨 낙하/착지가 그대로 이어지게 한다.
            if (_pendingPlanarVelocityStop)
            {
                _pendingPlanarVelocityStop = false;
                currentVelocity = Motor.CharacterUp * Vector3.Dot(currentVelocity, Motor.CharacterUp);
            }

            _wallHit = false;
            _stepVelocity = Motor.GroundingStatus.IsStableOnGround ? currentVelocity : default;
            MotionWarp?.RecordRequestedMotorVelocity(currentVelocity, deltaTime);
        }

        /// <summary>외부 충격을 더하기 전에 자발적인 상태 이동만 제한한다.</summary>
        protected virtual void ConstrainStateVelocity(ref Vector3 velocity, float deltaTime) { }

        public virtual void BeforeCharacterUpdate(float deltaTime)
        {
            Actor?.Animator?.BeginRootMotionStep();
            MotionWarp?.BeginMotorStep(Motor.TransientPosition);
            _currentState?.BeforeCharacterUpdate(deltaTime);
        }

        public virtual void AfterCharacterUpdate(float deltaTime)
        {
            GroundMotionBlocked = WasBlockedOnGround();
            _currentState?.AfterCharacterUpdate(deltaTime);
            MotionWarp?.CompleteMotorStep(
                Motor.TransientPosition,
                Motor.CharacterUp);
            Actor?.Animator?.EndRootMotionStep();
        }

        public virtual void PostGroundingUpdate(float deltaTime)
        {
            _currentState?.PostGroundingUpdate(deltaTime);
        }

        /// <summary>
        /// 호출 시점: 모터가 주변의 물리적 장애물을 감지하고 충돌 계산을 시작하기 직전, 매 충돌 후보마다 호출됩니다.
        /// 역할: 특정 콜라이더와 충돌할지 말지를 결정하는 **'통행권 체크'**입니다.
        /// </summary>
        public virtual bool IsColliderValidForCollisions(Collider coll)
        {
            return coll != null && !IgnoredColliders.Contains(coll);
        }
        
        /// <summary>
        /// 호출 시점: 캐릭터의 아래쪽으로 발을 뻗어(Probing) 지면을 찾았을 때 호출됩니다.
        /// 역할: 캐릭터가 밟고 있는 지면에 대한 정보를 처리합니다.
        /// </summary>
        public virtual void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
            _currentState?.OnGroundHit(hitCollider, hitNormal, hitPoint, ref hitStabilityReport);
        }
        
        /// <summary>
        /// 호출 시점: 캐릭터가 실제로 Velocity에 의해 이동하다가 무언가에 '턱' 하고 걸렸을 때 호출됩니다.
        /// 역할: 이동 중 방해물을 만났을 때의 후처리를 담당합니다.
        /// </summary>
        public virtual void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref HitStabilityReport hitStabilityReport)
        {
            if (!hitStabilityReport.IsStable && !_wallHit && _stepVelocity.sqrMagnitude > 0f)
                _wallHit = OpposesGroundMotion(_stepVelocity, hitNormal, Motor.CharacterUp, Motor.MaxStableSlopeAngle);
            _currentState?.OnMovementHit(hitCollider, hitNormal, hitPoint, ref hitStabilityReport);
        }
        
        /// <summary>
        /// 호출 시점: OnGroundHit 직후, 혹은 벽에 부딪혔을 때 호출되어 해당 표면이 '안정적인지'를 최종 판정합니다.
        /// 역할: KCC의 핵심 로직 중 하나로, 부딪힌 지점의 법선(Normal) 등을 계산해서
        /// 캐릭터가 여기서 멈출지, 미끄러질지, 아니면 위로 걸어 올라갈지를 결정합니다.
        /// </summary>
        public virtual void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition,
            Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
        {
        }
        
        /// <summary>
        /// 호출 시점: 일반적인 이동 계산 외에, 캐릭터가 물리 엔진의 오차 등으로 인해 물체 안으로 겹쳐졌을 때(Depenetration) 호출됩니다.
        /// 역할: 예기치 못한 충돌이나 텔레포트 등으로 인해 벽 속에 끼었을 때의 예외 처리를 담당합니다.
        /// </summary>
        public virtual void OnDiscreteCollisionDetected(Collider hitCollider)
        {
        }
    }
}

namespace UPlayGround.MovementController
{
}
