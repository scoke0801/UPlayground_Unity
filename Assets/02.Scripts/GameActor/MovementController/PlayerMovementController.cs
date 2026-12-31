using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using KinematicCharacterController;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.State;
using UPlayGround.Input;
using UPlayGround.Diagnostics;

namespace UPlayGround.MovementController
{
    public struct PlayerCharacterInputs
    {
        // 이동 & 회전
        public Vector2 MoveInput;
        public Quaternion CameraRotation;
        
        // 이동 상태 변경
        public InputCondition CrouchInput;
        
        // 일회성 상태 변경 - 이동
        public InputCondition DodgeInput;
        public InputCondition DashInput;
        public InputCondition JumpInput; 
        
        // 일회성 상태 변경 - 공격
        public InputCondition AttackInput;
        public InputCondition HeavyAttackInput;

        // 차지 공격
        public bool  HeavyHeld;        // 같은 입력 표본의 강공격 유지 여부. 모으기 임계값과 구분한다.
        public bool  ChargeAttackHeld; // 현재 홀드 중 (임계값 초과)
        public float ChargeHoldTime;   // 누른 총 시간
        
        // 일회성 상태 변경 - 기타
        public InputCondition EquipInput;
        public InputCondition InteractInput;
        public bool InteractHeld;

        // 수영 중 대시 버튼을 누르는 동안 빠르게 헤엄친다.
        public bool SwimFastHeld;

        public List<InputCondition> SkillInput;
        
        public InputCondition GuardInput;

        public void ClearAll()
        {
            MoveInput = Vector2.zero;
            CameraRotation = Quaternion.identity;
            ClearInputConditions();
            InteractHeld = false;
            SwimFastHeld = false;
            HeavyHeld = false;
            ChargeAttackHeld = false;
            ChargeHoldTime = 0f;
        }
        
        public void ClearInputConditions()
        {
            CrouchInput = InputCondition.None;
            
            DodgeInput = InputCondition.None;
            DashInput  = InputCondition.None;
            JumpInput  = InputCondition.None;
            
            AttackInput      = InputCondition.None;
            HeavyAttackInput = InputCondition.None;

            EquipInput = InputCondition.None;
            InteractInput = InputCondition.None;
            GuardInput = InputCondition.None;

            if (SkillInput == null)
                return;

            for (int i = 0; i < SkillInput.Count; i++)
                SkillInput[i] = InputCondition.None;
        }
    }
    
    // BeforeCharacterUpdate -> UpdateRotation / UpdateVelocity -> KCC Motor -> AfterCharacterUpdate
    public partial class PlayerMovementController : ActorMovementController
    {
        private readonly RaycastHit[] _startHits = new RaycastHit[KinematicCharacterMotor.MaxHitsBudget];

        // 첫 물리 스텝에 닿을 거리도 포함한다. 중립 전에 다른 방향으로 움직이던 잔속은 제외한다.
        internal bool TryWallStart(Vector3 input, float requestedSpeed, out Vector3 slide)
        {
            slide = input;
            if (!Motor.GroundingStatus.IsStableOnGround || input.sqrMagnitude < .0001f) return false;

            int count = Motor.CharacterCollisionsSweep(Motor.TransientPosition, Motor.TransientRotation,
                input.normalized, StartProbeDistance(requestedSpeed, StableMovementSharpness, Time.fixedDeltaTime),
                out _, _startHits);
            bool blocked = false;
            for (int i = 0; i < count; i++)
            {
                blocked |= ProjectStartOnWall(ref slide, _startHits[i].normal, Motor.CharacterUp, Motor.MaxStableSlopeAngle);
            }
            return blocked;
        }

        internal static float GroundResponse(float sharpness, float dt) =>
            Mathf.Clamp01(1f - Mathf.Exp(-sharpness * dt));

        private static float StartProbeDistance(float requested, float sharpness, float dt) =>
            KinematicCharacterMotor.CollisionOffset * 2f + Mathf.Max(0f, requested) * GroundResponse(sharpness, dt) * dt;

        private static bool ProjectStartOnWall(ref Vector3 slide, Vector3 normal, Vector3 up, float slope)
        {
            if (!OpposesGroundMotion(slide, normal, up, slope)) return false;
            slide = Vector3.ProjectOnPlane(slide, Vector3.ProjectOnPlane(normal, up));
            return true;
        }

        [Header("Dash Cooldown")]
        [SerializeField] private float _dashCooldown = 1.5f;

        [Header("Jump Additional")]
        public int MaxJumpCount = 2;           // 최대 점프 횟수 (2 = 2단 점프)
        public float DoubleJumpSpeed = 8f;     // 2단 점프 속도 (1단과 다르게 설정 가능)

        private Vector3 _moveInputVector; // 입력값 캐싱
        private Vector3 _lookInputVector;
        private Vector3 _cameraForwardDirection;

        private PlayerCharacterInputs _inputState;

        private float _dashCooldownTimer;

        public Vector3 LookInputVector => _lookInputVector;
        public Vector3 MoveInputVector => _moveInputVector;
        private Quaternion _cameraRotation = Quaternion.identity;
        /// <summary>카메라 피치를 포함한 이동 방향. 수중 3D 이동처럼 시선을 따라 움직이는 상태가 쓴다.</summary>
        public Vector3 CameraRelativeMoveVector
        {
            get
            {
                Vector2 stick = _inputState.MoveInput;
                return Vector3.ClampMagnitude(_cameraRotation * new Vector3(stick.x, 0f, stick.y), 1f);
            }
        }
        /// <summary> 카메라 평면 정면 방향 — 이동 입력 유무와 관계없이 항상 최신값 유지 </summary>
        public Vector3 CameraForwardDirection => _cameraForwardDirection;
        
        public bool IsDashReady => _dashCooldownTimer <= 0f;

        /// <summary>대시 쿨타임 잔여 시간(초). 0이면 사용 가능. UI 쿨타임 표시용.</summary>
        public float DashCooldownRemaining => Mathf.Max(0f, _dashCooldownTimer);
        /// <summary>대시 쿨타임 전체 길이(초). UI fill 비율 계산용.</summary>
        public float DashCooldownDuration => _dashCooldown;

        /// <summary>
        /// 대시 쿨타임 시작/종료 통지 (remaining, duration). 대시 쿨타임은 이 컨트롤러가 소유하므로
        /// UI는 이 이벤트로 표시 시작/종료 트리거를 받고, 진행 중 잔여 시간은 매 프레임 폴링한다.
        /// </summary>
        public event Action<float, float> OnDashCooldownChanged;

        protected override void RegisterDefaultStates()
        {
            StateMachine.Register(new PlayerIdleState(this));
            StateMachine.Register(new PlayerGroundMoveState(this));
            StateMachine.Register(new PlayerAirborneState(this));
            StateMachine.Register(new PlayerSuperJumpGlidingState(this));
            StateMachine.Register(new PlayerSwimState(this));
        }

        public void StartDashCooldown()
        {
            _dashCooldownTimer = _dashCooldown;
            OnDashCooldownChanged?.Invoke(_dashCooldown, _dashCooldown);
        }

        protected override void Start() 
        {
            base.Start();
            
            // 스트리밍 셸은 모델 연결 뒤 RefreshForCharacter에서 초기 상태에 진입한다.
            if (Actor.Animator != null && CurrentState == null)
                TransitionToState(ActorStateId.Idle);
        }

        protected override void Update()
        {
            // 궁극기/시네마틱 잠금 중에도 InputManager는 같은 프레임의 performed 입력을
            // 공유 InputBuffer에 추가할 수 있다. 이때 IdleState를 계속 갱신하면 버퍼 입력이나
            // 접지 변화가 Attack/Dodge/Airborne 상태 진입을 일으키고, 새 상태의 OnEnter가
            // 궁극기 MotionSet을 Interrupted로 덮어쓴다. 입력 잠금의 의미에 맞게 플레이어
            // 상태 머신만 정지하되, 아래의 독립적인 대시 쿨다운 시계는 계속 갱신한다.
            if (Actor is not PlayerActor { IsInputSuppressed: true })
            {
                base.Update();
                UpdateWaterImmersion();
            }
            
            if (_dashCooldownTimer > 0f)
            {
                _dashCooldownTimer -= Time.deltaTime;
                if (_dashCooldownTimer <= 0f)
                {
                    _dashCooldownTimer = 0f;
                    OnDashCooldownChanged?.Invoke(0f, _dashCooldown); // 종료 통지(표시 끄기 트리거)
                }
            }
        }

        public void ClearInputAll()
        {
            _inputState.ClearAll();
            _moveInputVector = Vector3.zero;
        }

        /// <summary>다른 버튼의 같은 프레임 입력을 건드리지 않고 이동 입력만 해제한다.</summary>
        public void ClearMoveInput()
        {
            _inputState.MoveInput = Vector2.zero;
            _moveInputVector = Vector3.zero;
        }

        public void ClearInputConditions()
        {
            _inputState.ClearInputConditions();
        }
        
        // PlayerActor에서 호출하여 입력 전달
        public void SetInputs(PlayerCharacterInputs input)
        {
            if (Motor == null)
                return;
            
            _inputState = input;
            _cameraRotation = input.CameraRotation;

            // 1. 기본적인 이동 입력 벡터 (X, Z)
            Vector3 rawMoveInput = new Vector3(input.MoveInput.x, 0f, input.MoveInput.y);

            // 2. 카메라가 바라보는 방향을 지면(CharacterUp)에 투영하여 기준 방향 설정
            Vector3 cameraPlanarDirection = Vector3.ProjectOnPlane(input.CameraRotation * Vector3.forward, Motor.CharacterUp).normalized;
            if (cameraPlanarDirection.sqrMagnitude == 0f)
            {
                cameraPlanarDirection = Vector3.ProjectOnPlane(input.CameraRotation * Vector3.up, Motor.CharacterUp).normalized;
            }
            
            // 3. 카메라 기준의 회전값 생성
            Quaternion cameraPlanarRotation = Quaternion.LookRotation(cameraPlanarDirection, Motor.CharacterUp);

            // 4. 입력 벡터를 카메라 회전에 맞춰 변환 (카메라 앞방향이 캐릭터의 이동 앞방향이 됨)
            _moveInputVector = cameraPlanarRotation * rawMoveInput;

            // 5. 카메라 정면 방향은 항상 갱신 (TurnInPlace 등 Idle 상태에서도 참조)
            _cameraForwardDirection = cameraPlanarDirection;

            // 6. 캐릭터가 바라볼 방향 설정 (이동 중일 때만 업데이트)
            if (_moveInputVector.sqrMagnitude > 0f)
            {
                _lookInputVector = _moveInputVector.normalized;
            }
        }
        
        private readonly RaycastHit[] _travelHits = new RaycastHit[16];
        private bool _horizontalTravel;

        protected override void ConstrainStateVelocity(ref Vector3 velocity, float deltaTime)
        {
            base.ConstrainStateVelocity(ref velocity, deltaTime);
            if (deltaTime <= 0 || Actor?.Techniques?.HorizontalTravel != true) return;
            var up = Motor.CharacterUp;
            var flat = Vector3.ProjectOnPlane(velocity, up);
            float distance = flat.magnitude * deltaTime;
            if (distance <= KinematicCharacterMotor.CollisionOffset) return;
            var dir = flat.normalized;
            var capsule = Motor.Capsule;
            var center = Motor.TransientPosition + Motor.TransientRotation * capsule.center;
            float half = Mathf.Max(0f, capsule.height * .5f - capsule.radius);
            int count = Physics.CapsuleCastNonAlloc(center + up * half, center - up * half,
                capsule.radius, dir, _travelHits, distance, Motor.CollidableLayers, QueryTriggerInteraction.Ignore);
            float advance = count == _travelHits.Length ? 0 : distance;
            float slope = Mathf.Cos(Motor.MaxStableSlopeAngle * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                var hit = _travelHits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform) ||
                    Vector3.Dot(hit.normal, up) >= slope || !IsColliderValidForCollisions(hit.collider) ||
                    Physics.GetIgnoreCollision(capsule, hit.collider)) continue;
                advance = Mathf.Min(advance, Mathf.Max(0, hit.distance - KinematicCharacterMotor.CollisionOffset));
            }
            if (advance < distance)
                velocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(dir * (advance / deltaTime), velocity, up);
        }

        private float _requestedUp;

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            base.UpdateVelocity(ref currentVelocity, deltaTime);
            // 적을 통과하는 지상 공격도 경사면에서 생긴 상승 속도를 다음 물리 틱에 넘기지 않는다.
            _horizontalTravel = Actor?.Techniques?.HorizontalTravel == true
                || CurrentState is PlayerAttackState { IsGroundedPassThrough: true };
            if (_horizontalTravel) _requestedUp = Vector3.Dot(currentVelocity, Motor.CharacterUp);
        }

        public override void AfterCharacterUpdate(float deltaTime)
        {
            base.AfterCharacterUpdate(deltaTime);
            if (_horizontalTravel)
                Motor.BaseVelocity = ActorVelocityUtility.LimitTravelAscent(
                    Motor.BaseVelocity, Motor.CharacterUp, _requestedUp);
        }

        public override bool IsColliderValidForCollisions(Collider collider)
            => base.IsColliderValidForCollisions(collider)
               && (CurrentState is not PlayerAttackState attack || !attack.IgnoresEnemyBody(collider))
               && (CurrentState is not PlayerDashAttackState dash || !dash.IgnoresEnemyBody(collider));

        public override void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref HitStabilityReport hitStabilityReport)
        {
            base.OnMovementHit(hitCollider, hitNormal, hitPoint, ref hitStabilityReport);
            if (CurrentState is PlayerGroundMoveState
                && Actor != null && Actor.MoveAnimType == BaseMoveAnimType.Sprint
                && _moveInputVector.sqrMagnitude > 0f
                && UPlayGround.Components.NpcBumpReceiver.TryGetFor(hitCollider, out var receiver))
                receiver.TryReceive(Motor.BaseVelocity, hitPoint, hitNormal);
        }
    }

    public partial class PlayerMovementController : ActorMovementController
    {
        public bool HasMoveInput()
        {
            return _moveInputVector.sqrMagnitude > 0;
        }

        public bool HasDodgeInput()
        {   
            return _inputState.DodgeInput == InputCondition.Pressed;
        }
        
        public bool HasDashInput()
        {
            return _inputState.DashInput == InputCondition.Pressed;
        }
        public bool HasJumpInput()
        {
            return _inputState.JumpInput == InputCondition.Pressed;
        }

        public bool HasCrouchInput()
        {
            return _inputState.CrouchInput == InputCondition.Pressed;
        }

        public void ClearCrouchInput()
        {
            _inputState.CrouchInput = InputCondition.None;
        }
        
        public void ClearJumpInput()
        {
            _inputState.JumpInput = InputCondition.None;
        }
        
        public bool HasAttackInput()
        {
            return _inputState.AttackInput == InputCondition.Pressed;
        }

        public bool HasHeavyAttackInput()
        {
            return _inputState.HeavyAttackInput == InputCondition.Pressed;
        }

        internal bool HeavyHeld => _inputState.HeavyHeld;
        public bool  IsChargeAttackHeld() => _inputState.ChargeAttackHeld;
        public float GetChargeHoldTime()  => _inputState.ChargeHoldTime;

        public bool HasEquipInput()
        {
            return _inputState.EquipInput == InputCondition.Pressed;
        }

        public bool HasGuardInput()
        {
            return _inputState.GuardInput == InputCondition.Pressed;
        }
        
        public bool HasInteractInput()
        {
            return _inputState.InteractInput == InputCondition.Pressed;
        }

        public bool IsInteractHeld()
        {
            return _inputState.InteractHeld;
        }

        public bool HasSkillInput(int index)
        {
            if (_inputState.SkillInput == null || _inputState.SkillInput.Count <= index)
                return false;
            
            return _inputState.SkillInput[index] == InputCondition.Pressed;
        }

        public InputCondition GetSkillInput(int index)
        {
            if (_inputState.SkillInput == null
                || index < 0
                || _inputState.SkillInput.Count <= index)
                return InputCondition.None;
            return _inputState.SkillInput[index];
        }

    }

    public partial class PlayerMovementController : ActorMovementController
    {
        private void OnLanded()
        {
            RuntimeLog.Trace(
                RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                "[PlayerMovement] 착지",
                Actor != null ? Actor : this);
        }

        private void OnLeaveStableGround()
        {
            RuntimeLog.Trace(
                RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                "[PlayerMovement] 지면 이탈",
                Actor != null ? Actor : this);
        }
    }
}
