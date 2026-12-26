using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Manager;

namespace UPlayGround.State
{
    /// <summary>방어 자세를 유지한 채 걷는 이동. 수치는 PlayerExecutionPolicySO의 guardMove가 갖고, 0이면 제자리 방어로 남는다.</summary>
    public partial class PlayerGuardState
    {
        private const float WalkFade = 0.16f;
        private const float StopFade = 0.18f;
        // 이보다 느리면 발을 끌지 않고 방어 자세로 선다.
        private const float WalkMotionSpeedSq = 0.35f * 0.35f;
        private const float TargetSearchInterval = 0.25f;

        private PlayerExecutionPolicySO.GuardMoveRule _moveRule;
        private Transform _facingTarget;
        private IDamageable _facingLife;
        private float _moveHoldUntil;
        private float _nextTargetSearch;
        private EnemyLocomotionHelper.LocoStyle _walkStyle;
        private bool _walking;
        private bool _upperBodyGuard;
        private bool _facesTarget;

        private void BeginGuardMove()
        {
            _moveRule = Svc.Party?.ExecutionPolicy?.guardMove is { IsEnabled: true } rule
                && TryResolveWalkStyle(rule, out _walkStyle) ? rule : null;
            _facingTarget = null;
            _walking = false;
            _upperBodyGuard = false;
            _nextTargetSearch = 0f;
            if (_moveRule != null)
                _moveHoldUntil = playerActor.ActorTime + _moveRule.startDelay;
        }

        private void EndGuardMove()
        {
            _walking = false;
            _facingTarget = null;
            StopUpperBodyGuard();
            playerActor.Animator.MotionTimelineSpeed = 1f;
        }

        /// <summary>막아 낸 순간에는 버티고 서며, 그 공격을 한 적을 바라본다.</summary>
        private void HoldGuardMoveForBlock(AttackData incomingAttack)
        {
            if (_moveRule == null) return;
            _moveHoldUntil = Mathf.Max(_moveHoldUntil, playerActor.ActorTime + _moveRule.blockHold);
            _walking = false;
            StopUpperBodyGuard();
            if (incomingAttack?.attacker != null)
                SetFacingTarget(incomingAttack.attacker.transform);
        }

        private bool CanGuardMove => _moveRule != null
            && playerActor.ActorTime >= _moveHoldUntil;

        /// <summary>전용 방어 걷기를 먼저 쓰고, 없으면 허용된 경우에만 일반 걷기에 상체 방어를 겹친다.</summary>
        private bool TryResolveWalkStyle(PlayerExecutionPolicySO.GuardMoveRule rule,
            out EnemyLocomotionHelper.LocoStyle style)
        {
            var animator = playerActor.Animator;
            style = EnemyLocomotionHelper.LocoStyle.Guard;
            if (animator.HasMoveClip(MotionTags.Guard_Walk)) return true;
            style = EnemyLocomotionHelper.LocoStyle.Walk;
            // 뒤와 옆으로 걷는 클립이 없으면 상대를 본 채 발만 미끄러진다.
            return rule.splitPose && animator.UpperBodyMask != null
                && animator.HasMoveClip(MotionTags.Walk) && animator.HasMoveClip(MotionTags.Walk_B)
                && animator.HasMoveClip(MotionTags.Walk_F_L90) && animator.HasMoveClip(MotionTags.Walk_F_R90);
        }

        private bool TryUpdateGuardMoveVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (_moveRule == null) return false;
            Vector3 input = CanGuardMove ? Vector3.ClampMagnitude(playerController.MoveInputVector, 1f) : Vector3.zero;
            Vector3 target = Vector3.zero;
            if (input.sqrMagnitude > 0f)
            {
                Vector3 right = Vector3.Cross(input, motor.CharacterUp);
                Vector3 direction = Vector3.Cross(motor.GroundingStatus.GroundNormal, right).normalized;
                Vector3 flat = input.normalized;
                target = direction * (input.magnitude * _moveRule.speed * playerActor.MoveSpeedScale
                    * _moveRule.DirectionRate(Vector3.Dot(flat, motor.CharacterForward), Vector3.Dot(flat, motor.CharacterRight)));
            }
            float sharpness = input.sqrMagnitude > 0f ? _moveRule.acceleration : _moveRule.braking;
            currentVelocity = motor.GetDirectionTangentToSurface(currentVelocity, motor.GroundingStatus.GroundNormal)
                              * currentVelocity.magnitude;
            currentVelocity = Vector3.Lerp(currentVelocity, target, 1f - Mathf.Exp(-sharpness * deltaTime));
            return true;
        }

        /// <summary>걷는 동안 방향 클립을 고른다. 서 있거나 막는 중이면 false를 돌려주어 기존 방어 모션이 이어진다.</summary>
        private bool UpdateGuardMoveMotion()
        {
            if (_moveRule == null) return false;
            var animator = playerActor.Animator;
            Vector3 velocity = Vector3.ProjectOnPlane(motor.BaseVelocity, motor.CharacterUp);
            if (!CanGuardMove || !playerController.HasMoveInput() && velocity.sqrMagnitude < WalkMotionSpeedSq)
            {
                StopWalking();
                return false;
            }

            // 바라볼 적이 없으면 몸이 입력 방향으로 돌아선다. 도는 몇 프레임 동안 옆걸음 클립이 스치지 않게 앞걸음으로 고정한다.
            Vector3 direction = !_facesTarget ? gameActor.transform.forward
                : playerController.HasMoveInput() ? playerController.MoveInputVector : velocity;
            GameplayTag key = EnemyLocomotionHelper.ResolveStrafe(animator, direction, gameActor.transform, _walkStyle);
            if (key == default)
            {
                StopWalking();
                return false;
            }
            if (animator.PlayingSlot != key || !animator.IsPlayingMotionSet)
            {
                float phase = _walking ? animator.GetMotionSetNormalizedTime() : 0f;
                if (animator.PlayMotion(key, WalkFade) == null)
                {
                    StopWalking();
                    return false;
                }
                // 여덟 방향 클립은 길이와 디딤 순서가 같다. 이어받지 않으면 방향을 바꿀 때마다 첫걸음부터 다시 뗀다.
                if (phase > 0f) animator.SetGaitPhase(Mathf.Repeat(phase, 1f));
            }
            _walking = true;
            if (_walkStyle == EnemyLocomotionHelper.LocoStyle.Walk && !_upperBodyGuard)
                _upperBodyGuard = animator.PlayUpperBodyOverlay(MotionTags.Guard, WalkFade) > 0f;
            animator.MatchStride(key, Mathf.Max(velocity.magnitude, _moveRule.speed * 0.5f),
                _walkStyle == EnemyLocomotionHelper.LocoStyle.Guard ? _moveRule.clipSpeed : controller.MaxWalkMoveSpeed);
            return true;
        }

        private void StopWalking()
        {
            if (!_walking) return;
            _walking = false;
            playerActor.Animator.PlayMotion(MotionTags.Guard, StopFade);
            StopUpperBodyGuard();
        }

        private void StopUpperBodyGuard()
        {
            if (!_upperBodyGuard) return;
            _upperBodyGuard = false;
            playerActor.Animator.StopUpperBodyOverlay(StopFade);
        }

        /// <summary>락온한 적, 없으면 방어를 시작할 때 앞에 있던 적을 정해진 속도까지만 따라 돈다.</summary>
        private bool TryFaceGuardTarget(ref Quaternion currentRotation, float deltaTime)
        {
            _facesTarget = false;
            if (_moveRule == null || _moveRule.turnSpeed <= 0f) return false;
            Transform target = ResolveFacingTarget();
            if (target == null || !MovementController.PlayerMovementController.TryGetAlignmentDirection(
                    motor.TransientPosition, target.position, motor.CharacterUp, out Vector3 direction))
                return false;
            _facesTarget = true;
            currentRotation = Quaternion.RotateTowards(currentRotation,
                Quaternion.LookRotation(direction, motor.CharacterUp), _moveRule.turnSpeed * deltaTime).normalized;
            return true;
        }

        private Transform ResolveFacingTarget()
        {
            if (Services.TryGet<ILockOnTargetService>(out var lockOn) && lockOn.GetLockOnTarget() is { } locked && locked != null)
                return locked;
            if (_facingTarget != null && IsFacingTargetValid(_facingTarget)) return _facingTarget;
            _facingTarget = null;
            if (_moveRule.facingRange > 0f && playerActor.ActorTime >= _nextTargetSearch)
            {
                _nextTargetSearch = playerActor.ActorTime + TargetSearchInterval;
                SetFacingTarget(_combat.FindGuardFacingTarget(_moveRule.facingRange));
            }
            return _facingTarget;
        }

        // 물러나며 막는 동안 상대를 놓치지 않게 찾을 때보다 조금 멀리까지 유지한다.
        private bool IsFacingTargetValid(Transform target)
        {
            float limit = _moveRule.facingRange * 1.4f;
            return target.gameObject.activeInHierarchy
                && (target.position - motor.TransientPosition).sqrMagnitude <= limit * limit
                && (_facingLife == null || _facingLife.IsAlive());
        }

        private void SetFacingTarget(Transform target)
        {
            _facingTarget = target;
            _facingLife = target != null ? target.GetComponentInParent<IDamageable>() : null;
        }
    }
}
