using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Event;
using UPlayGround.MovementController;

namespace UPlayGround.State
{
    /// <summary>
    /// 몬스터 공격 상태 — 루트모션 기반 Motion Warp
    ///
    /// [이동 로직]
    ///   이동 보정은 저작 구간과 유효한 루트 궤적이 있을 때만 적용한다.
    ///   구간 없는 일반 근접 공격은 첫 타격 전 회전만 보정한다.
    ///
    /// [워프 구간 지정]
    ///   공격 MotionSet 타임라인에 MotionEvent_MotionWarp 이벤트 추가.
    ///   endTime을 Collision 이벤트 startTime 직전으로 맞추면 된다.
    /// </summary>
    public class EnemyAttackState : EnemyActorState
    {
        public const string StateNameValue = nameof(ActorStateId.Attack);

        public override ActorStateId StateId => ActorStateId.Attack;
        public override bool BlocksBehaviorTree => true;
        public override GravityOwnership GravityOwner => GravityOwnership.State;

        private EnemyCombat    _combat;
        private BossPatternRun _pattern;
        private EnemyAIContext _context;
        private EnemyDetection _detection;

        private AbilityAttackInfo _currentSkill;
        private float           _attackTimer;
        private float           _attackTimeout;
        private bool            _isAttackActive;
        private float _aimCommitTime;
        private bool _hasAuthoredRotation;
        private MotionWarpHandle _openingWarp;
        // 브레이크로 끊을 수 있는 시전 중일 때만 값이 있다.
        private UPlayGround.Components.MonsterBreakGauge _channelGauge;
        private readonly bool _useTriggeredAbility;

        // 버티며 되받아치는 공격은 피하거나 끊을 시간을 주려고 휘두르기 직전까지 느리게 재생한다.
        private const float DefianceSwingSeconds = 0.15f;
        private const float DefianceMinimumRate = 0.1f;
        private float _defianceSwingTime;

        // Motion Warp는 재생 속도를 최저 0.5배까지 낮출 수 있다. 저작 길이의 2배와
        // 약간의 여유를 허용한 뒤에도 완료 콜백이 오지 않으면 공격 상태를 회수한다.
        private const float FALLBACK_ATTACK_TIMEOUT = 4f;
        private const float MINIMUM_WARP_PLAY_RATE = 0.5f;
        private const float MOTION_COMPLETION_GRACE = 0.25f;

        // 호밍 타겟 (Motion Warp + 회전 보정 공통)
        private Transform _homingTarget;
        private MotionWarpController _motionWarp;

        public EnemyAttackState(
            ActorMovementController controller,
            EnemyCombat combat,
            EnemyAIContext context,
            EnemyDetection detection,
            bool useTriggeredAbility = false)
            : base(controller)
        {
            _combat    = combat;
            _context   = context;
            _detection = detection;
            _useTriggeredAbility = useTriggeredAbility;
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            if (fromState == ActorStateId.Hit) return false;
            return true;
        }

        public override bool IgnoresPoiseDamage => _channelGauge != null;

        public override bool IsExecutingSkill => _isAttackActive && _currentSkill != null;

        public override bool CanPlayHitReaction(in HitContext hit)
        {
            // 저지 가능한 시전은 브레이크로만 끊는다. 일반 피격 경직이 끊으면 파훼 조건이 무의미해진다.
            return _pattern == null && _channelGauge == null
                   && base.CanPlayHitReaction(hit)
                   && _combat != null
                   && (!_combat.IsPossibleCollide ||
                       (hit.WeaponHit.counterLift && hit.WeaponHit.launch &&
                        gameActor is MonsterActor { Grade: MonsterActorGrade.Normal }));
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            _attackTimer    = 0f;
            _attackTimeout  = FALLBACK_ATTACK_TIMEOUT;
            _isAttackActive = true;
            _aimCommitTime = 0f;
            _hasAuthoredRotation = false;
            _openingWarp = default;
            _defianceSwingTime = 0f;
            _motionWarp     = controller.MotionWarp;

            gameActor.GetComponent<UPlayGround.Components.PoiseStat>()?.SetHyperArmor(true);
            ActorWeaponTrailController.StartAttackTrails(gameActor);

            if (_useTriggeredAbility)
            {
                _combat.TryConsumeTriggeredAbility(out _currentSkill);
            }
            else
            {
                float distanceToTarget = _detection.DistanceToTarget;
                _currentSkill = _combat.SelectAndExecuteSkill(distanceToTarget);
            }

            if (_currentSkill != null)
            {
                _motionWarp.BeginTargetLock();
                _homingTarget = _currentSkill.baseInfo.attackType == AttackType.Melee && _detection.HasTarget
                    ? _detection.CurrentTarget : null;
                _motionWarp.SetTarget(_homingTarget);
                var motionAsset = _combat.CurrentMotionAsset;
                _hasAuthoredRotation = MotionWarpController.HasAuthoredRotation(motionAsset?.motionSet);
                var animState = motionAsset != null
                    ? gameActor.Animator.PlayAbilityMotion(_currentSkill.motionKey, 0.1f)
                    : null;
                if (animState != null && motionAsset is BossPatternMotion timeline && _currentSkill.pattern)
                {
                    _pattern = _combat.StartPattern(timeline, _currentSkill.pattern);
                    _pattern.AttachPose(animState);
                    return;
                }
                if (animState != null)
                    BeginDefiantWindup();
                if (!_currentSkill.useMotionEventTelegraph)
                    _combat.BeginCurrentSkillTelegraph();
                if (_currentSkill.interruptibleByBreak && animState != null)
                    BeginInterruptibleChannel();

                if (animState != null)
                {
                    // 첫 타격까지만 조준한다. 다단 공격의 다음 이벤트로 조준 창을 다시 열지 않는다.
                    if (gameActor.Animator.TryGetTimeUntilNextEvent<BeginCollisionEvent, SpawnProjectileEvent>(out float untilHit))
                        _aimCommitTime = gameActor.Animator.CurrentMotionSetTime
                            + Mathf.Max(0f, untilHit * gameActor.Animator.MotionTimelineSpeed - _combat.AimCommitLeadTime);

                    TryBeginOpeningWarp();
                    float motionDuration = motionAsset.motionSet?.TotalDuration ?? 0f;
                    if (motionDuration > 0f)
                    {
                        _attackTimeout =
                            motionDuration / (MINIMUM_WARP_PLAY_RATE * gameActor.Animator.MotionTimelineSpeed)
                            + MOTION_COMPLETION_GRACE;
                    }

                    gameActor.Animator.OnMotionSetCompleted += OnAttackAnimationEnd;
                }
                else
                {
                    Debug.LogWarning("[EnemyAttackState] 공격 Motion Key를 해석할 수 없습니다.");
                    OnAttackAnimationEnd();
                }

            }
            else
            {
                Debug.LogWarning("[EnemyAttackState] 사용 가능한 스킬이 없습니다!");
                TransitionToNextState();
            }
        }

        private void BeginDefiantWindup()
        {
            var defiance = (gameActor as MonsterActor)?.ActiveDefiance;
            float delay = _combat.ConsumeWindupDelay();
            if (defiance == null && delay <= 0f) return;
            defiance?.MarkAttackStarted();
            var animator = gameActor.Animator;
            if (!animator.TryGetTimeUntilNextEvent<BeginCollisionEvent, SpawnProjectileEvent>(out float untilHit)) return;
            // 버티기의 예고 시간이 일부러 늦춘 시간보다 먼저다. 늦춘 공격도 마지막 휘두름은 원래 빠르기로 친다.
            float warning = defiance != null ? defiance.RemainingWarning : untilHit + delay;
            float rate = EnemyDefiance.ResolveWindupRate(
                untilHit, DefianceSwingSeconds, warning, DefianceMinimumRate);
            if (rate >= 1f) return;
            _defianceSwingTime = animator.CurrentMotionSetTime + untilHit - DefianceSwingSeconds;
            animator.MotionTimelineSpeed = rate;
        }

        private void EndDefiantWindup()
        {
            if (_defianceSwingTime <= 0f) return;
            _defianceSwingTime = 0f;
            gameActor.Animator.MotionTimelineSpeed = 1f;
        }

        private void TryBeginOpeningWarp()
        {
            var animator = gameActor.Animator;
            float start = animator.CurrentMotionSetTime;
            if (_homingTarget == null || _aimCommitTime <= start || _hasAuthoredRotation ||
                _combat.UsesCircularWarning || _motionWarp.IsMotionWarping ||
                !MotionEvent_MotionWarp.IsMotionWarpEnabled ||
                animator.TryGetTimeUntilNextEvent<MotionEvent_MotionWarp>(out _) ||
                animator.TryGetTimeUntilNextEvent<LinearRushAimEvent, LinearRushMoveEvent>(out _) ||
                !animator.TryGetTimeUntilNextEvent<BeginCollisionEvent>(out _)) return;

            // 조준이 끝나면 회피할 수 있도록 첫 판정 이전에 닫고, 다단 공격 중 재선정하지 않는다.
            var settings = MotionWarpWindowSettings.Default(_aimCommitTime - start);
            settings.windowStartTime = start;
            settings.windowEndTime = _aimCommitTime;
            settings.translationWeight = 0f;
            settings.usePlaybackRateWarp = false;
            settings.maxWarpAngle = MotionEvent_MotionWarp.DefaultMaxWarpAngle;
            settings.targetPolicy = MotionWarpTargetPolicy.Live;
            _openingWarp = _motionWarp.BeginWarpWindow(settings);
            _hasAuthoredRotation = true;
            _combat.BeginMotionWarp(_openingWarp);
        }

        public override void OnExit(GameActorState toState)
        {
            base.OnExit(toState);
            if (_pattern != null) _combat.EndPattern();
            _pattern = null;

            EndDefiantWindup();
            (gameActor as MonsterActor)?.ActiveDefiance?.End();
            EndInterruptibleChannel();
            _motionWarp?.EndTargetLock();
            _motionWarp?.EndMotionWarpForStateExit();
            _motionWarp?.ClearTarget();
            _isAttackActive = false;
            _homingTarget   = null;
            _combat.ResetLinearRush();
            _combat.CancelCurrentAction();
            ActorWeaponTrailController.StopAttackTrails(gameActor);
            gameActor.Animator.Speed = gameActor.LocalTimeScale;

            gameActor.Animator.OnMotionSetCompleted -= OnAttackAnimationEnd;
            gameActor.GetComponent<UPlayGround.Components.PoiseStat>()?.SetHyperArmor(false);
            _context.ReleaseGroupSlot();
        }

        public override void UpdateState(float deltaTime)
        {
            if (TryTransitionToAirborne(deltaTime))
                return;

            if (!_isAttackActive || _currentSkill == null) return;
            if (_pattern != null)
            {
                var run = _pattern;
                if (!run.Tick(deltaTime) || run != _pattern) return;
                if (run.StunTime > 0f && gameActor is MonsterActor monster && monster.IsAlive())
                {
                    var timeline = _combat.CurrentMotionAsset as BossPatternMotion;
                    monster.BreakGauge?.ExposeForStun(run.StunTime, _currentSkill.pattern.exposure);
                    controller.TransitionToState(new EnemyStunState(controller,run.StunTime,timeline ? timeline.fatigue : null));
                }
                else OnAttackAnimationEnd();
                return;
            }

            // 브레이크 이벤트 안에서 바로 전이하면 같은 타격의 후속 처리와 겹치므로 상태 갱신에서 확인한다.
            if (_channelGauge != null && _channelGauge.IsExposed)
            {
                controller.TransitionToState(
                    new EnemyStunState(controller, _currentSkill.interruptStunSeconds));
                return;
            }

            _attackTimer += deltaTime;
            if (_defianceSwingTime > 0f && gameActor.Animator.CurrentMotionSetTime >= _defianceSwingTime)
                EndDefiantWindup();
            if (_openingWarp.IsValid && gameActor.Animator.CurrentMotionSetTime >= _aimCommitTime)
            {
                _combat.EndMotionWarp(_openingWarp);
                _openingWarp = default;
            }
            _combat.UpdateTelegraphs();
            _combat.UpdateLinearRush();

            if (_attackTimer >= _attackTimeout)
            {
                Debug.LogWarning(
                    $"[EnemyAttackState] 공격 Motion 완료 신호가 없어 강제 종료합니다. " +
                    $"actor={gameActor.name}, " +
                    $"ability={_combat.CurrentAbility?.abilityId ?? "-"}, " +
                    $"motion={_combat.CurrentMotionAsset?.name ?? "-"}, " +
                    $"timeout={_attackTimeout:0.00}s",
                    gameActor);
                ForceCompleteAttack();
                return;
            }

            // 검출 요청만 표시하고 실제 Overlap은 EnemyCombat.LateUpdate에서 수행한다(갓 적용된 포즈).
            if ((_currentSkill.baseInfo.attackType == AttackType.Melee
                 || _combat.HasActiveExplicitCollision)
                && _combat.IsPossibleCollide)
                _combat.RequestMeleeHitCheck();
        }

        private void OnAttackAnimationEnd()
        {
            if (TryTransitionToAirborne(gameActor != null ? gameActor.DeltaTime : Time.deltaTime))
                return;

            if (!_isAttackActive) return;

            ApplyChannelCompleteReward();
            _combat.CompleteCurrentAbility();
            _combat.ClearHitTargets();
            TransitionToNextState();
        }

        private void ForceCompleteAttack()
        {
            gameActor.Animator.OnMotionSetCompleted -= OnAttackAnimationEnd;
            // 완료 신호가 없어 강제 종료한 시전에는 완료 보상을 주지 않는다.
            EndInterruptibleChannel();
            OnAttackAnimationEnd();
        }

        private void BeginInterruptibleChannel()
        {
            var gauge = gameActor.GetComponent<UPlayGround.Components.MonsterBreakGauge>();
            if (gauge == null || !gauge.TryPrepareInterruptWindow(_currentSkill.interruptGaugeRatio))
            {
                Debug.LogWarning(
                    $"[EnemyAttackState] 저지 가능한 시전이지만 브레이크 게이지를 쓸 수 없습니다. actor={gameActor.name}",
                    gameActor);
                return;
            }

            _channelGauge = gauge;
        }

        private void EndInterruptibleChannel()
        {
            if (_channelGauge != null) _channelGauge.EndInterruptWindow();
            _channelGauge = null;
        }

        private void ApplyChannelCompleteReward()
        {
            if (_channelGauge == null || _currentSkill.channelCompleteHealRatio <= 0f) return;
            if (gameActor is MonsterActor monster)
                monster.ApplyHealingEffect(monster.MaxHealth *_currentSkill.channelCompleteHealRatio);
        }

        private bool TryTransitionToAirborne(float deltaTime)
        {
            if (_pattern?.IsHop==true || !ShouldTransitionToAirborne(deltaTime))
                return false;

            controller.TransitionToState(
                ActorStateId.Airborne,
                EnemyAirborneContext.Natural);
            return true;
        }

        private void TransitionToNextState()
        {
            bool didHit = _pattern?.DidHit ?? _combat.LastHitCount > 0;
            _context.DecidePostAttack(didHit);
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            base.UpdateVelocity(ref currentVelocity, deltaTime);

            float lastVerticalVelocity = currentVelocity.y;

            if (_pattern != null)
                currentVelocity = _pattern.Velocity;
            else if (_combat.TryGetLinearRushVelocity(motor.TransientPosition, deltaTime, out Vector3 rushVelocity))
            {
                // 돌진 구간은 예고한 경로를 그대로 지나야 하므로 루트모션과 워프 대신 경로 속도를 쓴다.
                currentVelocity = rushVelocity;
            }
            else if (_currentSkill != null && _currentSkill.baseInfo.attackType == AttackType.Ranged)
            {
                currentVelocity = Vector3.zero;
            }
            else
            {
                // 워프 구간에서 클립 재생 속도를 타겟 거리 비율로 보정해 풋슬라이딩 감소.
                float playbackScale = _combat.IsMotionWarping
                    ? _motionWarp.WarpPlayRateScale
                    : 1f;
                gameActor.Animator.Speed = playbackScale * gameActor.LocalTimeScale;

                Vector3 rootVelocity = gameActor.Animator.GetRootMotionStepVelocity(deltaTime);
                currentVelocity = _motionWarp.EvaluateVelocity(
                    rootVelocity,
                    motor.TransientPosition,
                    _combat.IsMotionWarping,
                    _combat.WarpRemainingTime,
                    _combat.WarpDuration,
                    _combat.WarpMinDistance,
                    _combat.WarpMaxDistance,
                    _combat.WarpMaxSpeed,
                    deltaTime,
                    _combat.EndMotionWarpAction);

                currentVelocity = _motionWarp.ClampApproachVelocity(
                    currentVelocity,
                    motor.TransientPosition,
                    deltaTime);
            }

            bool overrideVertical = _motionWarp.ShouldOverrideVerticalVelocity;
            if (_pattern?.IsHop==true)
            {
                if(motor.GroundingStatus.IsStableOnGround) motor.ForceUnground();
                currentVelocity.y=_pattern.Lift;
                return;
            }
            if (!overrideVertical)
                currentVelocity.y = lastVerticalVelocity;

            if (overrideVertical)
                return;

            if (motor.GroundingStatus.IsStableOnGround)
            {
                if (currentVelocity.y < 0) currentVelocity.y = -0.1f;
            }
            else
            {
                currentVelocity += controller.Gravity * deltaTime;
            }
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_pattern != null)
            {
                currentRotation = _pattern.Facing;
                return;
            }
            currentRotation *= gameActor.Animator.RootMotionStepDeltaRotation;
            if (_combat.TryEvaluateLinearRushRotation(
                    currentRotation, motor.TransientPosition, deltaTime, out Quaternion rushRotation))
            {
                currentRotation = rushRotation;
                return;
            }

            // 워프 구간: rotationCurve 기반 곡선 보간으로 타겟 방향 정렬.
            if (_motionWarp.TryEvaluateRotation(
                    currentRotation,
                    motor.TransientPosition,
                    _combat.IsMotionWarping,
                    _combat.WarpRemainingTime,
                    _combat.WarpDuration,
                    _combat.WarpMinDistance,
                    _combat.WarpMaxDistance,
                    _combat.WarpMaxSpeed,
                    out Quaternion warpRotation))
            {
                currentRotation = warpRotation;
                return;
            }
            else if (!_hasAuthoredRotation && _detection.HasTarget
                     && gameActor.Animator.CurrentMotionSetTime < _aimCommitTime)
            {
                Vector3 dir = _detection.CurrentTarget.position - motor.TransientPosition;
                dir.y = 0f;

                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir);
                    currentRotation = Quaternion.Slerp(
                        currentRotation, targetRot,
                        1f - Mathf.Exp(-controller.OrientationSharpness * deltaTime));
                }
            }

            currentRotation = currentRotation.normalized;
        }
    }
}
