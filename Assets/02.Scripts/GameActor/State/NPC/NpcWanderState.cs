using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// NPC 배회 상태.
    /// EnemyPatrolState 구조를 그대로 따르되 전투 로직은 제거합니다.
    /// </summary>
    public class NpcWanderState : NpcActorState
    {
        public override ActorStateId StateId => ActorStateId.Wander;

        private NpcBrain _brain;

        private Vector3 _targetPosition;
        private float   _waitTimer;
        private float   _waitDuration;
        private bool    _isWaiting;

        private float   _stuckTimer;
        private Vector3 _lastPosition;
        private int     _retryCount;
        private bool    _isPlayingWalkAnim;

        private const float STUCK_CHECK_INTERVAL    = 0.5f;
        private const float STUCK_DISTANCE_THRESHOLD = 0.15f;
        private const int   MAX_RETRY               = 3;

        public NpcWanderState(NpcMovementController controller, NpcBrain brain) : base(controller)
        {
            _brain = brain;
        }

        public override bool CanTransitionState(ActorStateId fromState) => true;

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _isWaiting  = false;
            _waitTimer  = 0f;
            _stuckTimer = 0f;
            _retryCount = 0;
            _lastPosition = motor.TransientPosition;

            if (!SetNewWanderPoint()) return;
            _isPlayingWalkAnim = true;
            gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Walk, 0.25f);
        }

        public override void OnExit(GameActorState nextState)
        {
            _brain?.EndIdleLook();
            base.OnExit(nextState);
        }

        public override void UpdateState(float deltaTime)
        {
            // 대화 시작 시 즉시 TalkState로 전환 (상호작용 대화와 연출 홀드 모두)
            if (npcActor.IsInteracting() || npcActor.IsDialogueStaged)
            {
                npcController.TransitionToState(new NpcTalkState(npcController));
                return;
            }

            if (npcActor.IsRoutinePaused || !_brain.EnableWander
                || npcController.Routine != null && npcController.Routine.HasMovementControl)
            {
                npcController.TransitionToState(new NpcIdleState(npcController));
                return;
            }

            if (_isWaiting)
            {
                _brain.TickIdleLook(deltaTime);
                if (TickLifeGesture(_brain, deltaTime)) return;
                _waitTimer += deltaTime;
                if (_waitTimer >= _waitDuration)
                    ExitWait();
            }
            else
            {
                float dist = HorizontalDistance(motor.TransientPosition, _targetPosition);
                if (dist <= _brain.WanderArrivalDistance)
                {
                    EnterWait();
                    return;
                }

                _stuckTimer += deltaTime;
                if (_stuckTimer >= STUCK_CHECK_INTERVAL)
                {
                    CheckStuck();
                    _stuckTimer = 0f;
                    if (_isWaiting) return;
                }

                UpdateLocomotionAnim();
            }
        }

        // 정체 판정(최대 1.5초 지연)을 기다리지 않고, 실제 속도가 없으면 즉시 Idle로 전환한다.
        // 장애물에 막혀도 Walk 애니메이션이 계속 재생되어 제자리 걷기로 보이는 문제를 막는다.
        private void UpdateLocomotionAnim()
        {
            Vector3 vel = motor.BaseVelocity;
            vel.y = 0f;
            bool isMoving = vel.sqrMagnitude >= EnemyLocomotionHelper.MIN_SPEED_SQ * (_isPlayingWalkAnim ? 0.5f : 1f);

            if (isMoving == _isPlayingWalkAnim)
            {
                if (isMoving) MatchWalk();
                return;
            }
            _isPlayingWalkAnim = isMoving;

            var motion = isMoving
                ? UPlayGround.Data.Actor.Animation.MotionTags.Walk
                : UPlayGround.Data.Actor.Animation.MotionTags.Idle;
            gameActor.Animator.PlayMotion(motion, 0.2f);
            if (isMoving) MatchWalk();
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (npcActor.IsRoutinePaused || npcActor.IsInteracting() || npcActor.IsDialogueStaged) return;
            if (_isWaiting) return;

            Vector3 dir = (_targetPosition - motor.TransientPosition);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;

            Quaternion target = Quaternion.LookRotation(dir.normalized);
            currentRotation = Quaternion.Slerp(
                currentRotation, target,
                1 - Mathf.Exp(-npcController.OrientationSharpness * deltaTime));
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (!motor.GroundingStatus.IsStableOnGround) return;

            if (_isWaiting)
            {
                currentVelocity = Vector3.zero;
                return;
            }

            Vector3 dir = (_targetPosition - motor.TransientPosition);
            dir.y = 0f;

            Vector3 targetVel = dir.normalized * (npcController.MaxWalkMoveSpeed * _brain.WanderSpeedMultiplier);
            targetVel = motor.GetDirectionTangentToSurface(
                targetVel, motor.GroundingStatus.GroundNormal) * targetVel.magnitude;

            currentVelocity = Vector3.Lerp(
                currentVelocity, targetVel,
                1 - Mathf.Exp(-npcController.StableMovementSharpness * deltaTime));
        }

        // 이동 중 정면 충돌 시 새 지점으로
        public override void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
            ref KinematicCharacterController.HitStabilityReport hitStabilityReport)
        {
            if (_isWaiting) return;

            Vector3 moveDir = (_targetPosition - motor.TransientPosition).normalized;
            moveDir.y = 0f;
            if (Vector3.Dot(moveDir, hitNormal) < -0.35f)
            {
                _retryCount++;
                if (_retryCount >= MAX_RETRY) EnterWait();
                else SetNewWanderPoint();
            }
        }

        // ── 내부 헬퍼 ───────────────────────────────────────────────

        private void EnterWait()
        {
            _isWaiting  = true;
            _waitTimer  = 0f;
            _waitDuration = _brain.SamplePatrolWaitTime();
            _brain.BeginIdleLook(motor.TransientRotation);
            _stuckTimer = 0f;
            _isPlayingWalkAnim = false;
            gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Idle, 0.25f);
        }

        private void ExitWait()
        {
            _brain.EndIdleLook();
            _isWaiting  = false;
            _waitTimer  = 0f;
            _retryCount = 0;
            if (!SetNewWanderPoint()) return;
            _isPlayingWalkAnim = true;
            gameActor.Animator.PlayMotion(UPlayGround.Data.Actor.Animation.MotionTags.Walk, 0.25f);
        }

        private void CheckStuck()
        {
            float moved = HorizontalDistance(motor.TransientPosition, _lastPosition);
            if (moved < STUCK_DISTANCE_THRESHOLD)
            {
                _retryCount++;
                if (_retryCount >= MAX_RETRY) EnterWait();
                else SetNewWanderPoint();
            }
            else
            {
                _retryCount = 0;
            }
            _lastPosition = motor.TransientPosition;
        }

        private bool SetNewWanderPoint()
        {
            if (!_brain.TryGetWanderPoint(motor.TransientPosition, out _targetPosition))
            {
                EnterWait();
                return false;
            }
            _lastPosition     = motor.TransientPosition;
            _stuckTimer       = 0f;
            return true;
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
