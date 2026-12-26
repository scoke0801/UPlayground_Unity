using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;

namespace UPlayGround.State
{
    /// <summary>적 공중 상태의 진입 원인이 되는 선택적 피격 컨텍스트.</summary>
    public readonly struct EnemyAirborneContext
    {
        public static EnemyAirborneContext Natural => default;
        public HitContext Hit { get; }
        /// <summary>공중 피격 규칙. null이면 점프·낙하·착지만 처리한다.</summary>
        public CombatReactionPolicySO.AirborneJuggleRule Juggle { get; }
        /// <summary>밀려나는 수평 방향. 띄워진 적은 이 반대쪽(공격자)을 바라본다.</summary>
        public Vector3 PushDirection { get; }

        public EnemyAirborneContext(
            in HitContext hit,
            CombatReactionPolicySO.AirborneJuggleRule juggle = null,
            Vector3 pushDirection = default)
        {
            Hit = hit;
            Juggle = juggle;
            PushDirection = pushDirection;
        }
    }

    /// <summary>
    /// 공중 상태 - 점프/낙하, 그리고 띄워진 뒤의 공중 피격(재부양·내리꽂기·바닥 튐)
    /// </summary>
    public class EnemyAirborneState : EnemyActorState,
        IConfigurableState<EnemyAirborneContext>
    {
        public override ActorStateId StateId => ActorStateId.Airborne;
        public override bool BlocksBehaviorTree => true;
        public override GravityOwnership GravityOwner => GravityOwnership.State;

        private const float INITIAL_GROUNDING_GRACE = 0.2f;
        private const float MAXIMUM_AIRBORNE_DURATION = 15f;
        private const float FALLBACK_LAND_TIMEOUT = 2f;
        private const float MINIMUM_PLAY_RATE = 0.5f;
        private const float MOTION_COMPLETION_GRACE = 0.25f;

        private HitContext _hit;

        private bool _isActive;
        private bool _wallImpactConsumed;
        private bool _landStarted;
        private bool _hasLeftGround;
        private float _dragSpeed = 0.1f;
        private float _airborneTimer;
        private float _landTimer;
        private float _landTimeout;
        private MotionSet _landMotionSet;

        private const float LAUNCH_TURN_SPEED = 1080f;

        private CombatReactionPolicySO.AirborneJuggleRule _juggle;
        private Vector3 _pushDirection;
        private int _juggleCount;
        private bool _slammed;
        private bool _bounced;
        private bool _downPosePlayed;
        private bool _hasPendingVelocity;
        private Vector3 _pendingVelocity;
        private float _fallSpeed;

        public EnemyAirborneState(ActorMovementController controller)
            : base(controller)
        {
        }

        /// <summary>이번 공중 진입의 피격 원인을 설정하며 자연 낙하는 기본 컨텍스트를 사용한다.</summary>
        public void Configure(in EnemyAirborneContext context)
        {
            _hit = context.Hit;
            _juggle = context.Juggle;
            _pushDirection = context.PushDirection;
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            gameActor.Tags?.AddTag(GameplayTags.State_Airborne);

            _isActive = true;
            _wallImpactConsumed = false;
            _landStarted = false;
            _hasLeftGround = false;
            _dragSpeed = controller.Drag;
            _airborneTimer = 0f;
            _landTimer = 0f;
            _landTimeout = FALLBACK_LAND_TIMEOUT;
            _landMotionSet = null;
            _juggleCount = 0;
            _slammed = false;
            _bounced = false;
            _downPosePlayed = false;
            _hasPendingVelocity = false;
            _fallSpeed = 0f;

            if (_juggle != null)
            {
                PlayAirHit(0.08f);
                return;
            }

            // 진입 시 수직 속도가 양수면 상승(점프), 음수면 낙하 애니메이션
            float verticalSpeed = Vector3.Dot(controller.PredictedVelocity, motor.CharacterUp);
            if (verticalSpeed > 0f)
                gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Jump, 0.05f);
            else
                gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Fall, 0.2f);
        }

        /// <summary>
        /// 띄워진 상태에서 받은 타격을 탄도에 반영한다. 상태는 바꾸지 않는다.
        /// 자연 낙하이거나 이미 바닥에 닿았으면 false를 돌려 기존 피격 경로에 맡긴다.
        /// </summary>
        public bool TryJuggle(in HitContext hit, Vector3 pushDirection)
        {
            if (_juggle == null || !_isActive || _landStarted)
                return false;
            // 이미 내리꽂히는 중이면 피해만 받는다. 다시 떠오르면 마무리의 무게가 사라진다.
            if (_slammed)
                return true;

            if (pushDirection.sqrMagnitude > 0.0001f)
                _pushDirection = pushDirection.normalized;

            _juggleCount++;
            if (hit.AirborneSlamSpeed > 0f)
            {
                _slammed = true;
                _pendingVelocity = _pushDirection * _juggle.slamPush - motor.CharacterUp * hit.AirborneSlamSpeed;
                PlayDownPose(0.08f);
            }
            else
            {
                float speed = Vector3.Dot(controller.PredictedVelocity, motor.CharacterUp);
                float refloatSpeed = _juggle.GetRefloatSpeed(_juggleCount);
                if (refloatSpeed > 0f)
                    speed = Mathf.Max(speed, refloatSpeed);
                _pendingVelocity = _pushDirection * _juggle.refloatPush + motor.CharacterUp * speed;
                PlayAirHit(0.05f);
            }

            _hasPendingVelocity = true;
            return true;
        }

        private void PlayAirHit(float fadeDuration)
        {
            // 공중 전용 동작이 없는 비인간형은 가진 피격 동작으로 대신한다.
            gameActor.Animator.PlayMotion(
                gameActor.Animator.HasMotion(MotionTags.Air_Hit) ? MotionTags.Air_Hit : MotionTags.Hit_F,
                fadeDuration);
        }

        private void PlayDownPose(float fadeDuration)
        {
            _downPosePlayed = true;
            if (gameActor.Animator.HasMotion(MotionTags.Air_Down))
                gameActor.Animator.PlayMotion(MotionTags.Air_Down, fadeDuration);
        }

        public override void OnExit(GameActorState state)
        {
            gameActor.Animator.OnMotionSetEndedWithReason -= OnLandMotionEnded;
            _isActive = false;
            _landMotionSet = null;
            _hit = default;
            _juggle = null;
            gameActor.Tags?.RemoveTag(GameplayTags.State_Airborne);
            base.OnExit(state);
        }

        public override void UpdateState(float deltaTime)
        {
            if (!_isActive || controller.CurrentState != this)
                return;

            _airborneTimer += deltaTime;

            if (_landStarted)
            {
                _landTimer += deltaTime;
                if (_landTimer >= _landTimeout)
                {
                    Debug.LogWarning(
                        $"[EnemyAirborneState] 착지 Motion 종료 신호가 없어 강제 복귀합니다. " +
                        $"actor={gameActor.name}, timeout={_landTimeout:0.00}s",
                        gameActor);
                    ChangeToNextState();
                }

                return;
            }

            // PostGroundingUpdate의 접지 전환을 놓친 경우에도 착지 경로를 복구한다.
            if (_hasLeftGround && motor.GroundingStatus.IsStableOnGround)
            {
                OnLanded();
                return;
            }

            // KCC grounding 지연을 넘겼는데 실제로 이륙하지 않았다면 잘못된 Airborne 진입이다.
            if (!_hasLeftGround
                && motor.GroundingStatus.IsStableOnGround
                && _airborneTimer >= INITIAL_GROUNDING_GRACE)
            {
                if (_juggleCount > 0) EnterDown();
                else ChangeToNextState();
                return;
            }

            if (_airborneTimer >= MAXIMUM_AIRBORNE_DURATION)
            {
                Debug.LogWarning(
                    $"[EnemyAirborneState] 최대 공중 체류 시간을 초과해 BT 차단을 해제합니다. " +
                    $"actor={gameActor.name}, timeout={MAXIMUM_AIRBORNE_DURATION:0.00}s",
                    gameActor);
                ChangeToNextState();
            }
        }
        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_juggle != null)
            {
                Vector3 facing = Vector3.ProjectOnPlane(-_pushDirection, motor.CharacterUp);
                if (facing.sqrMagnitude > 0.0001f)
                    currentRotation = Quaternion.RotateTowards(
                        currentRotation,
                        Quaternion.LookRotation(facing, motor.CharacterUp),
                        LAUNCH_TURN_SPEED * deltaTime);
            }
            currentRotation = currentRotation.normalized;
        }

        /// <summary>공중으로 날아가던 중 벽에 부딪힌 경우(환경 넉백 T0). 한 넉백당 1회만 소비한다.</summary>
        public override void OnMovementHit(
            Collider hitCollider,
            Vector3 hitNormal,
            Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            if (_wallImpactConsumed)
                return;

            if (UPlayGround.Combat.WallImpactResolver.TryApplyWallImpact(
                    controller,
                    _hit.ReactionType,
                    hitCollider,
                    hitNormal,
                    hitPoint,
                    hitStabilityReport))
            {
                _wallImpactConsumed = true;
            }
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (_hasPendingVelocity)
            {
                _hasPendingVelocity = false;
                currentVelocity = _pendingVelocity;
            }

            if (motor.GroundingStatus.IsStableOnGround == false)
            {
                // 가변 중력: 상승/하강 구분
                float verticalSpeed = Vector3.Dot(currentVelocity, motor.CharacterUp);
                float gravityMultiplier = verticalSpeed < 0f
                    ? controller.FallGravityMultiplier
                    : controller.RiseGravityMultiplier;
                // 내리꽂히는 동안과 튄 뒤에는 원래 무게로 떨어진다.
                if (_juggle != null && !_slammed)
                    gravityMultiplier *= _juggle.GetGravityScale(_juggleCount);

                currentVelocity += gravityMultiplier * deltaTime * controller.Gravity;
            }

            // Drag
            currentVelocity *= (1f / (1f + (_dragSpeed * deltaTime)));

            if (!motor.GroundingStatus.IsStableOnGround)
                _fallSpeed = Mathf.Max(0f, -Vector3.Dot(currentVelocity, motor.CharacterUp));
        }


        public override void PostGroundingUpdate(float deltaTime)
        {
            // 실제로 지면을 떠난 시점 기록
            if (!_hasLeftGround && !motor.GroundingStatus.IsStableOnGround)
            {
                _hasLeftGround = true;
            }

            // 착지 감지
            if (motor.GroundingStatus.IsStableOnGround && !motor.LastGroundingStatus.IsStableOnGround)
            {
                OnLanded();
            }
        }
        private void ChangeToNextState()
        {
            if (!_isActive || controller.CurrentState != this)
                return;

            _isActive = false;
            gameActor.Animator.OnMotionSetEndedWithReason -= OnLandMotionEnded;
            controller.TransitionToState(ActorStateId.Idle);
        }

        private void OnLanded()
        {
            if (!_isActive || _landStarted || controller.CurrentState != this)
                return;

            if (_juggle != null)
            {
                if (_slammed && !_bounced && TryBounce())
                    return;
                EnterDown();
                return;
            }

            var state = gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Land, 0.2f);
            if (state != null)
            {
                _landStarted = true;
                _dragSpeed = controller.LandDrag;
                _landMotionSet = gameActor.Animator.CurrentMotionSet;
                _landTimer = 0f;

                float motionDuration = _landMotionSet?.TotalDuration ?? 0f;
                if (motionDuration > 0f)
                {
                    _landTimeout = Mathf.Max(
                        FALLBACK_LAND_TIMEOUT,
                        motionDuration / MINIMUM_PLAY_RATE + MOTION_COMPLETION_GRACE);
                }

                gameActor.Animator.OnMotionSetEndedWithReason += OnLandMotionEnded;
            }
            else
            {
                // 애니메이션이 없거나 찾을 수 없는 경우 즉시 다음 상태로
                ChangeToNextState();
            }
        }

        /// <summary>내리꽂힌 속도의 일부로 한 번만 되튄다.</summary>
        private bool TryBounce()
        {
            float speed = Mathf.Min(_juggle.bounceMaximumSpeed, _fallSpeed * _juggle.bounceRatio);
            _bounced = true;
            WallImpactResolver.PlayImpactFeedback(motor.TransientPosition, motor.CharacterUp);
            if (speed <= 0.5f)
                return false;

            // 착지 판정을 처음부터 다시 받는다. 이륙 전까지는 접지로 보지 않는다.
            _hasLeftGround = false;
            _airborneTimer = 0f;
            controller.AddLaunch(speed, Vector3.zero);
            return true;
        }

        /// <summary>띄워졌던 적은 서서 착지하지 않고 누운 채 다운으로 이어진다.</summary>
        private void EnterDown()
        {
            if (!_isActive || controller.CurrentState != this)
                return;

            float duration = _slammed ? _juggle.slamDownDuration : _juggle.landDownDuration;
            if (!_downPosePlayed)
                PlayDownPose(0.12f);
            _isActive = false;
            controller.TransitionToState(new EnemyKnockdownState(
                controller,
                _hit,
                overrideDownDuration: Mathf.Max(0.05f, duration),
                isAlreadyDown: true,
                getupMotion: MotionTags.Air_Getup));
        }

        private void OnLandMotionEnded(MotionSet motionSet, MotionSetEndReason _)
        {
            if (_landMotionSet != null && ReferenceEquals(motionSet, _landMotionSet))
                ChangeToNextState();
        }
    }
}
