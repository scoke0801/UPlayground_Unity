using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Path;
using UPlayGround.MovementController;
using UPlayGround.Manager;
using UPlayGround.InputDefine;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Stat;
using UPlayGround.Contracts.Ability;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Diagnostics;

namespace UPlayGround.State
{
    /// <summary>
    /// 공격 상태 — 루트모션 기반 Motion Warp
    ///
    /// [이동 로직]
    ///   타겟 있음 + IsMotionWarping: WarpRemainingTime(워프 이벤트 구간의 남은 시간) 기반으로
    ///              속력을 역산해 타겟 방향으로 이동. 루트모션 Y축만 유지.
    ///   그 외: 루트모션 원본 그대로 적용.
    ///
    /// [워프 구간 지정]
    ///   공격 MotionSet 타임라인에 MotionEvent_MotionWarp 이벤트를 추가.
    ///   endTime을 Collision 이벤트 startTime 직전으로 맞추면 된다.
    /// </summary>
    public partial class PlayerAttackState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Attack;
        public override bool AllowsSameTypeReentry => true;
        public override bool CanReenterFrom(GameActorState currentState)
        {
            if (currentState is not PlayerAttackState currentAttack)
                return false;

            PlayerInterruptAction requestedType = _forcedAttackAction &
                (PlayerInterruptAction.LightAttack |
                 PlayerInterruptAction.HeavyAttack |
                 PlayerInterruptAction.Skill);

            if (requestedType == PlayerInterruptAction.None)
                return false;

            // 모션 재생 중 기본 약/강공격 재진입은 금지한다. 기본 연계는
            // ComboWindow만 소유하며, 재진입은 isCombo=false로 1타를 재시작한다.
            // 저작된 스킬 캔슬과 MotionSet 완료 경계의 새 체인 진입만 허용한다.
            if (currentAttack.gameActor.Animator.IsPlayingMotionSet)
                return (requestedType & PlayerInterruptAction.Skill) != 0;

            return true;
        }

        // 후딜(리커버리) 꼬리 구간에선 Combat에 Recovery를 합성해 적 AI가 Punish 기회로 인식하게 한다.
        protected override ActorStateTag StateTagsCore
            => IsInRecoveryTail() ? (ActorStateTag.Combat | ActorStateTag.Recovery) : ActorStateTag.Combat;
        public override bool IsExecutingSkill => _currentAttack?.attackKind == AttackKind.SkillAttack;

        public override bool CanPlayHitReaction(in UPlayGround.Combat.HitContext hit)
            => base.CanPlayHitReaction(hit) && (! (playerActor?.Techniques?.RollingBlade == true) || hit.DefenseType == AttackDefenseType.Unblockable) && (hit.DefenseType == AttackDefenseType.Unblockable || !(playerActor?.Techniques?.StormResistance > 0)) && (!_shelteredCast ||
                hit.DefenseType == AttackDefenseType.Unblockable || !(playerActor.Techniques?.ChantScale < 1f));

        public override bool SuppressesHitReaction => _isSwapEvadeCounterAttack || _isEntryAttack || _isSwapSpecialAttack;

        private PlayerCombat    _combat;
        private PlayerEquipment _equipment;

        private AttackData _currentAttack;
        private float      _attackTimer;
        private int _castingSlot = -1;
        private bool _shelteredCast;
        private float _lightPressedAt, _orbStarted;
        private bool _orbPending, _orbReleased, _orbLetGo;

        private bool _comboInputted;
        private bool _comboContinuesSameType;
        private bool _hasPendingAttack;
        private bool _pendingAttackIsHeavy;
        private UPlayGround.Input.BufferedInput _pendingInput;
        private float _comboInputOffset;
        // 현재 공격 모션에서 액티브 히트(콜리전)가 최소 1회 발생했는지. 이동 후딜 캔슬 게이트에 사용.
        // 단일 페이즈 공격은 윈드업에도 CurrentHitPhaseIndex == LastHitPhaseIndex == 0 이라
        // 페이즈 비교만으로는 윈드업을 못 거른다 → 히트 1회 발생 여부를 함께 본다.
        private bool _hasActiveHitFired;
        private float _lastActiveHitEndTime = -1f;
        private bool _wasActiveHit;
        private bool _isHeavyAttack;
        private float _flurrySpent;
        private bool _flurrying, _finishingFlurry;
        internal bool UsingFlurry => _flurrying || _finishingFlurry;
        private bool _isCounter;
        private bool _isParryCounter;
        private bool _isSwapEvadeCounterAttack;
        private bool _isDodgeCounterAttack;
        private bool _isEntryAttack;
        private bool _isSwapSpecialAttack;
        private readonly PlayerInterruptAction _forcedAttackAction;
        private readonly AbilityTriggerRequest? _triggerRequest;
        private bool _hasConsumedForcedAttackAction;
        private bool _hasConsumedTriggerRequest;
        private AbilityExecutionHandle _abilityExecutionHandle;

        private PlayerActorAnimator _playerActorAnimator;

        // 호밍 타겟 (Motion Warp + 회전 보정 공통)
        private Transform _ultimateTarget;
        private Transform _homingTarget;
        private bool _followBlade;
        private Transform _dodgeCounterTarget;
        private MotionWarpController _motionWarp;
        private object _enemyBodyPassThroughSource;
        private int _enemyBodyLayer;

        internal void SetEnemyBodyPassThrough(object source, bool enabled)
        {
            if (enabled)
            {
                _enemyBodyLayer = LayerMask.NameToLayer("Enemy");
                _enemyBodyPassThroughSource = source;
            }
            else if (ReferenceEquals(_enemyBodyPassThroughSource, source))
            {
                _enemyBodyPassThroughSource = null;
            }
        }

        internal bool IsGroundedPassThrough => _enemyBodyPassThroughSource is BeginCollisionEvent
            && motor.GroundingStatus.IsStableOnGround && !motor.MustUnground();

        internal bool IgnoresEnemyBody(Collider collider)
            => _enemyBodyPassThroughSource != null && collider.gameObject.layer == _enemyBodyLayer
               && (playerActor.Techniques?.DartActive != true ||
                   !WeaponTechniqueState.SolidTarget(collider.GetComponentInParent<MonsterActor>()))
               && (_enemyBodyPassThroughSource != _fang || (_fangTarget != null &&
                   collider.transform.IsChildOf(_fangTarget.transform)));

        private bool _resumesLoad, _pushBlocked, _pushOwnsTravel;
        internal float PushResistance => _excursion?.damageReduction ?? 0;
        private AttackExcursionEvent _excursion;
        private Vector3 _excursionStart;
        private Vector3 _excursionForward;
        private float _excursionDistance;
        private Vector3 _pivot;
        private float _travel, _orbit, _startRadius;
        private readonly System.Collections.Generic.List<Renderer> _hiddenMeshes = new();
        private bool _excursionHidden;

        internal void BeginExcursion(AttackExcursionEvent source)
        {
            SetExcursionHidden(false);
            _excursion = source;
            _pushBlocked = false;
            _pushOwnsTravel = source.pushRadius > 0;
            _excursionStart = motor.TransientPosition;
            _excursionForward = Vector3.ProjectOnPlane(motor.TransientRotation * Vector3.forward, motor.CharacterUp).normalized;
            _excursionForward = Quaternion.AngleAxis(source.yawDegrees, motor.CharacterUp) * _excursionForward;
            _excursionDistance = 0f;
            if (!source.Traversal) return;

            _travel = source.freeDistance;
            _orbit = 0;
            var input = Vector3.ProjectOnPlane(playerController.MoveInputVector, motor.CharacterUp);
            if (source.inputStep > 0 && input.sqrMagnitude > 0)
            {
                _travel = source.inputStep;
                _excursionForward = input.normalized;
            }
            if (playerActor.Techniques?.FlashActive == true)
            {
                _homingTarget = playerActor.Techniques.NextPass();
                _motionWarp.SetTarget(_homingTarget);
                _playerActorAnimator?.SetWeaponAimTarget(_homingTarget);
                if (_homingTarget == null) _travel = 0f;
            }
            if (_homingTarget == null) return;
            Vector3 offset = Vector3.ProjectOnPlane(_homingTarget.position - _excursionStart, motor.CharacterUp);
            _startRadius = offset.magnitude;
            if (_startRadius <= Mathf.Epsilon) return;
            if (source.pastTarget > 0 && playerActor.Techniques?.DartActive == true)
            {
                var foe = _homingTarget.GetComponentInParent<MonsterActor>();
                if (foe == null || !foe.CanTakeDamage()) return;
                float radius = Body(foe)?.radius ?? 0f;
                var path = playerActor.Techniques.ExitPath(foe, offset, radius, source.pastTarget + motor.Capsule.radius);
                _excursionForward = path.normalized;
                _travel = Mathf.Min(source.approachLimit, path.magnitude);
                return;
            }
            if (source.pushRadius > 0)
            {
                if (_startRadius < source.approachLimit && Vector3.Dot(_excursionForward, offset) > 0)
                    _travel = Mathf.Clamp(_startRadius + source.pastTarget, source.minimumTravel, source.approachLimit);
                return;
            }
            if (source.sweep != 0 && _startRadius <= source.approachLimit)
            {
                _pivot = _excursionStart + offset;
                _orbit = Mathf.Sign(source.sweep) * Mathf.Min(Mathf.Abs(source.sweep),
                    source.arcLength / Mathf.Max(source.stopDistance, _startRadius));
            }
            else if (source.sweep == 0 && source.approachLimit > 0 &&
                     Vector3.Dot(_excursionForward, offset) > 0)
            {
                _travel = source.ApproachTravel(_startRadius);
            }
        }

        internal void UpdateExcursion(AttackExcursionEvent source, float distance, bool hidden)
        {
            if (!ReferenceEquals(_excursion, source)) return;
            _excursionDistance = distance;
            SetExcursionHidden(hidden);
        }

        // 파티클과 판정은 계속 실행하고, 이미 다른 이유로 가려진 메시의 상태는 건드리지 않는다.
        private void SetExcursionHidden(bool hidden)
        {
            if (_excursionHidden == hidden) return;
            _excursionHidden = hidden;
            if (hidden)
            {
                gameActor.GetComponentsInChildren(false, _hiddenMeshes);
                for (int i = _hiddenMeshes.Count - 1; i >= 0; --i)
                {
                    var mesh = _hiddenMeshes[i];
                    if (mesh.forceRenderingOff || !(mesh is MeshRenderer || mesh is SkinnedMeshRenderer))
                        _hiddenMeshes.RemoveAt(i);
                    else
                        mesh.forceRenderingOff = true;
                }
                return;
            }
            foreach (var mesh in _hiddenMeshes)
                if (mesh) mesh.forceRenderingOff = false;
            _hiddenMeshes.Clear();
        }

        internal void EndExcursion(AttackExcursionEvent source)
        {
            if (ReferenceEquals(_excursion, source))
            {
                if (source.pastTarget > 0) playerActor.Techniques?.LandThrust();
                SetExcursionHidden(false);
                _excursion = null;
            }
        }

        // 밀려나거나 벽에 막혔을 때도 누적 속도 대신 실제 위치에서 남은 거리만 이동한다.
        private Vector3 GetExcursionVelocity(float deltaTime)
        {
            if (deltaTime <= 0f) return Vector3.zero;
            Vector3 target = _excursionStart + _excursionForward *
                (_excursion.Traversal ? _excursionDistance * _travel : _excursionDistance);
            if (_excursion.Traversal && _orbit != 0)
            {
                // 시작 순간의 원을 따른다. 대상 소멸이나 순간 이동으로 끌려가지 않는다.
                float radius = Mathf.Lerp(_startRadius, _excursion.stopDistance, _excursionDistance);
                var direction = Quaternion.AngleAxis(-_orbit * Mathf.Rad2Deg * _excursionDistance,
                    motor.CharacterUp) * (_excursionStart - _pivot).normalized;
                target = _pivot + direction * radius;
            }
            Vector3 remaining = Vector3.ProjectOnPlane(target - motor.TransientPosition, motor.CharacterUp);
            return Vector3.ClampMagnitude(remaining / deltaTime, Mathf.Max(0f, _excursion.maxSpeed));
        }

        private object _inputMovementSource;
        internal bool UsesActionWalk => _inputMovementSource is AttackInputMovementEvent { walkSpeed: > 0f };
        private float _inputMovementSpeedMultiplier;
        private float _inputMovementRotationSpeed;
        private object _gravityOverrideSource;
        private float _attackGravityMultiplier = 1f;

        /// <summary>도약 스킬의 탄도만 저작값으로 조정하고 다른 이동 상태는 보존한다.</summary>
        public void BeginGravityOverride(object source, float multiplier)
        {
            _gravityOverrideSource = source;
            _attackGravityMultiplier = Mathf.Max(0f, multiplier);
        }

        /// <summary>이 구간이 소유한 중력 배율을 반납한다.</summary>
        public void EndGravityOverride(object source)
        {
            if (!ReferenceEquals(_gravityOverrideSource, source)) return;
            _gravityOverrideSource = null;
            _attackGravityMultiplier = 1f;
        }

        public override float GetGravityMultiplier(float verticalSpeed)
            => playerActor?.Techniques?.Leaping == true ? 0f : base.GetGravityMultiplier(verticalSpeed) * _attackGravityMultiplier;

        private bool _selfLaunched;
        private bool _selfLaunchLeftGround;

        /// <summary>
        /// 띄운 적과 함께 솟는다. 착지하기 전까지 다음 약/강공격은 공중 공격으로 이어지고,
        /// 지상 전용 동작(가드·구르기·점프·걷기)으로는 끊지 않는다.
        /// </summary>
        public void BeginSelfLaunch(SelfLaunchProfile profile)
        {
            if (_selfLaunched || profile is not { IsEnabled: true })
                return;
            _selfLaunched = true;
            _selfLaunchLeftGround = false;
            BeginGravityOverride(profile, profile.gravityScale);
            controller.AddLaunch(profile.upwardSpeed, Vector3.zero);
        }

        public override void PostGroundingUpdate(float deltaTime)
        {
            base.PostGroundingUpdate(deltaTime);
            if (!_selfLaunched)
                return;
            if (!motor.GroundingStatus.IsStableOnGround)
                _selfLaunchLeftGround = true;
            else if (_selfLaunchLeftGround)
            {
                _selfLaunched = false;
                EndGravityOverride(_gravityOverrideSource);
            }
        }

        /// <summary>함께 솟은 공격을 공중 공격이나 낙하로 넘긴다.</summary>
        private void EnterAerialFollowUp()
        {
            bool hasFollowUp = _hasPendingAttack || _comboInputted;
            bool heavy = _comboInputted ? _isHeavyAttack : _pendingAttackIsHeavy;
            _hasPendingAttack = false;
            _comboInputted = false;
            _combat.ResetCombo();
            if (hasFollowUp
                && controller.TryTransitionToState(new PlayerJumpAttackState(controller, startAsFinish: heavy)))
                return;
            controller.TransitionToState(ActorStateId.Airborne);
        }

        /// <summary>저작된 구간에서만 달리기 속도에 비례한 공격 중 이동을 허용한다.</summary>
        public void BeginInputMovement(object source, float speedMultiplier, float rotationSpeed)
        {
            _inputMovementSource = source;
            _inputMovementSpeedMultiplier = Mathf.Max(0f, speedMultiplier);
            _inputMovementRotationSpeed = Mathf.Max(0f, rotationSpeed);
        }

        /// <summary>이 구간이 열었던 입력 이동만 닫아 뒤이은 구간을 보존한다.</summary>
        public void EndInputMovement(object source)
        {
            if (!ReferenceEquals(_inputMovementSource, source)) return;
            _inputMovementSource = null;
            _inputMovementSpeedMultiplier = 0f;
            _inputMovementRotationSpeed = 0f;
        }


        private AttackPoseLinger _poseLinger;
        private float _contactTime, _settleLimit;
        private PlayerExecutionPolicySO _swing;

        // 단발 기본기만 보정한다. 다단·유지기·별도 여운이 있는 모션은 원래의 시간표를 유지한다.
        private void PrepareSwing(MotionSetAsset asset)
        {
            _swing = null;
            if (_currentAttack?.attackKind != AttackKind.NormalAttack || _currentAttack.heldLight ||
                asset == null || asset.motionSet is not { } set || set.motions is not { Count: 1 }
                || set.HasPlaybackLayers || set.globalEvents is { Count: > 0 }
                || set.motions[0].events is not { } events) return;

            MotionEventBase contact = null;
            _settleLimit = set.TotalDuration;
            foreach (var evt in events)
            {
                if (evt is AttackPoseLingerEvent) return;
                if (evt is ComboWindowEvent && set.TryGetEventGlobalStart(evt, out float combo))
                    _settleLimit = Mathf.Min(_settleLimit, combo);
                if (evt is not (BeginCollisionEvent or SpawnProjectileEvent)) continue;
                if (contact != null) return;
                contact = evt;
            }
            if (contact != null && set.TryGetEventGlobalStart(contact, out _contactTime))
                _swing = Svc.Party?.ExecutionPolicy;
        }

        private void SettleSwing()
        {
            if (_swing == null || !_combat.RouteContext.HasHit) return;
            float time = gameActor.Animator.CurrentMotionSetTime;
            float end = time + _swing.lingerDuration;
            BeginPoseLinger(end, Mathf.Min(_settleLimit, end + _swing.settleDuration),
                _swing.lingerRate, _swing.catchUpRate);
        }

        /// <summary>벤 자세의 여운을 시작한다. 전투 정책에서 켠 경우에만 재생 속도를 바꾼다.</summary>
        public void BeginPoseLinger(float end, float settle, float lingerRate, float catchUpRate)
        {
            if (Svc.Party?.ExecutionPolicy?.attackPoseLinger != true || _combat.IsPossibleCollide
                || _combat.CurrentHitPhaseIndex < _combat.LastHitPhaseIndex) return;
            _poseLinger.Begin(gameActor.Animator.CurrentMotionSetTime, end, settle, lingerRate, catchUpRate);
        }

        private void UpdatePoseLinger()
        {
            if (!_poseLinger.IsActive) return;
            _poseLinger.Step(gameActor.Animator.CurrentMotionSetTime,
                _hasPendingAttack || _comboInputted || playerController.HasMoveInput() || playerController.HasGuardInput()
                || playerActor.IsPressingNextAction);
            ApplyAttackSpeed();
        }

        public PlayerAttackState(ActorMovementController controller) : base(controller)
        {
        }

        private PlayerAttackState(ActorMovementController controller, PlayerInterruptAction forcedAttackAction) : base(controller)
        {
            _forcedAttackAction = forcedAttackAction;
        }

        private PlayerAttackState(
            ActorMovementController controller,
            PlayerInterruptAction forcedAttackAction,
            in AbilityTriggerRequest triggerRequest)
            : base(controller)
        {
            _forcedAttackAction = forcedAttackAction;
            _triggerRequest = triggerRequest;
        }

        public static bool TryEnterTriggered(
            PlayerMovementController controller,
            in AbilityTriggerRequest request)
        {
            if (controller == null
                || request.Ability == null
                || !UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(
                    request.Variant,
                    out AbilityAttackInfo attackInfo))
                return false;
            PlayerActor actor = controller.GetComponent<PlayerActor>();
            if (actor == null
                || !ActorAbilityMotionResolver.TryResolve(
                    actor,
                    attackInfo,
                    out MotionSetAsset motionAsset)
                || motionAsset == null)
                return false;

            var state = new PlayerAttackState(
                controller,
                PlayerInterruptAction.Skill,
                request);
            return controller.TryTransitionToState(state);
        }

        public override bool CanTransitionState(ActorStateId fromState)
        {
            if (fromState == ActorStateId.Hit) return false;
            return true;
        }

        /// <summary>
        /// 진입 후 재생할 공격 모션이 실제로 존재하는지 side effect 없이 미리 판정한다.
        /// GetMotion()와 동일한 우선순위 체인을 따라 다음 Motion를 미리 조회 후
        /// ActorAnimator.HasMotion으로 보유 여부만 확인한다.
        ///
        /// 호출자 측 입력 소비/콤보 인덱스/스킬 게이지 등은 변경하지 않으므로
        /// false 반환 시 현재 상태를 그대로 유지해도 안전하다.
        /// </summary>
        public static bool CanEnter(PlayerMovementController controller)
            => CanEnter(controller, PlayerInterruptAction.None);

        public static bool CanEnter(PlayerMovementController controller, PlayerInterruptAction forcedAttackAction)
        {
            if (controller == null) return false;

            var playerActor = controller.GetComponent<PlayerActor>();
            if (playerActor == null) return false;

            var combat   = playerActor.GetCombat();
            var animator = playerActor.Animator;
            if (combat == null || animator == null) return false;

            // 강 공격 입력이 들어와 있고 피니시 가능한 타겟이 있다면
            // PlayerFinishAttackState로 라우팅된다 → AttackState 진입은 항상 허용.
            // 브레이크 특수공격은 Interact 입력 전용으로 유지한다.
            bool hasForcedAttack = forcedAttackAction != PlayerInterruptAction.None;
            bool isHeavyPending = hasForcedAttack
                ? (forcedAttackAction & PlayerInterruptAction.HeavyAttack) != 0
                : PlayerAttackInputArbiter.IsHeavyPreferred();
            if (isHeavyPending && combat.FindFinishableTarget() != null)
                return true;

            MotionSetAsset peekedKey = PeekNextMotion(playerActor, controller, combat, isHeavyPending, forcedAttackAction);
            if (peekedKey == default) return false;

            return animator.HasMotion(peekedKey);
        }

        /// <summary>
        /// CanEnter 판정 후 통과하면 PlayerAttackState로 전환한다.
        /// 모션이 없으면 진입 자체를 막아 기존 애니메이션이 끊기는 스터터를 방지한다.
        /// </summary>
        public static bool TryEnter(PlayerMovementController controller)
            => TryEnter(controller, PlayerInterruptAction.None);

        public static bool TryEnter(PlayerMovementController controller, PlayerInterruptAction forcedAttackAction)
        {
            if (!CanEnter(controller, forcedAttackAction)) return false;

            var playerActor = controller.GetComponent<PlayerActor>();
            var combat = playerActor != null ? playerActor.GetCombat() : null;
            bool hasForcedAttack = forcedAttackAction != PlayerInterruptAction.None;
            bool isHeavyPending = hasForcedAttack
                ? (forcedAttackAction & PlayerInterruptAction.HeavyAttack) != 0
                : PlayerAttackInputArbiter.IsHeavyPreferred();
            if (isHeavyPending && combat != null)
            {
                Transform finishTarget = combat.FindFinishableTarget();
                if (finishTarget != null)
                {
                    Svc.Input.InputBuffer.ConsumeInput(PlayerAction.HeavyAttack);
                    controller.TransitionToState(new PlayerFinishAttackState(controller, finishTarget));
                    return true;
                }
            }

            var nextAttackState = hasForcedAttack
                ? new PlayerAttackState(controller, forcedAttackAction)
                : new PlayerAttackState(controller);

            // 공용 상태 머신이 재진입을 거절하는 경우를 성공으로 보고하지 않는다.
            // false를 반환해야 인터럽트 해석기가 입력을 삼키지 않고 정식 콤보 처리로 넘길 수 있다.
            if (controller.CurrentState is PlayerAttackState currentAttack
                && !nextAttackState.CanReenterFrom(currentAttack))
            {
                return false;
            }

            controller.TransitionToState(nextAttackState);
            return true;
        }

        /// <summary>
        /// GetMotion()의 우선순위 그대로 다음 Motion를 미리 산출 (side effect 없음).
        /// 0순위: 패리 반격 → 카운터 → 등장 공격 → 스킬 → 강/약 콤보.
        /// </summary>
        private static MotionSetAsset PeekNextMotion(
            PlayerActor playerActor,
            PlayerMovementController controller,
            PlayerCombat combat,
            bool isHeavyAttack,
            PlayerInterruptAction forcedAttackAction)
        {
            bool hasForcedAttack = forcedAttackAction != PlayerInterruptAction.None;

            if (!hasForcedAttack)
            {
                if (isHeavyAttack && playerActor.Techniques?.UsesThrust == true &&
                    (combat.IsParryCounterAvailable || combat.IsPerfectGuardCounterAvailable || combat.IsDodgeCounterAvailable))
                    return combat.PeekHeavyAttackMotion(false);
                // 0순위: 패리 반격
                if (combat.IsParryCounterAvailable)
                    return combat.PeekParryCounterAttackMotion();

                // 1순위: 퍼펙트 가드 반격
                bool isCounter = combat.IsPerfectGuardCounterAvailable
                                 || (playerActor.Tags?.HasTag(GameplayTags.State_Combat_Counter) ?? false);
                if (isCounter)
                    return combat.PeekCounterAttackMotion();

                // 1순위: 회피 카운터 / 스왑 회피 카운터
                if (combat.IsDodgeCounterAvailable || playerActor.IsSwapEvadeCounterAttackPending)
                    return combat.PeekSwapEvadeCounterAttackMotion();

                // 2순위: 풀 게이지 교체 특수 공격
                if (playerActor.IsSwapSpecialAttackPending)
                    return combat.PeekSwapSpecialAttackMotion();

                // 3순위: 교체 등장 공격
                if (playerActor.IsEntryAttackPending)
                    return combat.PeekEntryAttackMotion();
            }

            // ★ 연계 라우트 판정(side effect 없음). GetMotion의 실행 우선순위와 맞춘다.
            {
                var route = ComboRouteRunner.ResolveRoute(playerActor, controller, combat,
                    isHeavyAttack, forcedAttackAction, recordToken: false);
                if (route != null)
                    return ResolveAttackMotion(playerActor, route.attackInfo);
            }

            if ((forcedAttackAction & PlayerInterruptAction.LightAttack) != 0)
                return combat.PeekNormalAttackMotion(combat.CanResumeDodge);

            if ((forcedAttackAction & PlayerInterruptAction.HeavyAttack) != 0)
                return combat.PeekHeavyAttackMotion(false);

            if ((forcedAttackAction & PlayerInterruptAction.Skill) != 0)
            {
                for (int ordinal = 0; ordinal < PlayerAbilityResourceView.SkillSlotCount; ordinal++)
                {
                    int i = (int)UPlayGround.Data.Combat.PlayerSkillLayout.At(ordinal);
                    if (!controller.HasSkillInput(i)) continue;
                    if (playerActor.Abilities != null
                        && playerActor.Abilities.HasPlayerAbility((PlayerSkillSlot)i))
                    {
                        return TryPeekAbility(playerActor, controller, i, out MotionSetAsset abilityKey)
                            ? abilityKey
                            : default;
                    }

                    continue;
                }

                return default;
            }

            // 1순위: 숫자 키 스킬. 판정 권위는 GameplayAbility에 있다.
            for (int ordinal = 0; ordinal < PlayerAbilityResourceView.SkillSlotCount; ordinal++)
            {
                int i = (int)UPlayGround.Data.Combat.PlayerSkillLayout.At(ordinal);
                if (!controller.HasSkillInput(i)) continue;
                if (playerActor.Abilities != null
                    && playerActor.Abilities.HasPlayerAbility((PlayerSkillSlot)i))
                {
                    return TryPeekAbility(playerActor, controller, i, out MotionSetAsset abilityKey)
                        ? abilityKey
                        : default;
                }
                continue;
            }

            // 2순위: 기본 약/강 콤보. 콤보 입력 없는 첫 진입이므로 isCombo=false.
            return isHeavyAttack
                ? combat.PeekHeavyAttackMotion(false)
                : combat.PeekNormalAttackMotion(combat.CanResumeDodge);
        }

        private static bool TryPeekAbility(
            PlayerActor actor,
            PlayerMovementController controller,
            int skillSlot,
            out MotionSetAsset motionAsset)
        {
            motionAsset = default;
            if (actor?.Abilities == null
                || !System.Enum.IsDefined(typeof(PlayerSkillSlot), skillSlot)
                || !actor.Abilities.HasPlayerAbility((PlayerSkillSlot)skillSlot))
                return false;

            bool grounded = controller?.Motor == null
                            || controller.Motor.GroundingStatus.IsStableOnGround;
            AbilityActivationResult result = actor.Abilities.EvaluatePlayerSlot(
                (PlayerSkillSlot)skillSlot, grounded, null, out AbilityVariantDefinition variant);
            if (result != AbilityActivationResult.Success || variant == null)
                return false;
            return UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(
                       variant,
                       out AbilityAttackInfo attackInfo)
                   && ActorAbilityMotionResolver.TryResolve(
                       actor,
                       attackInfo,
                       out motionAsset)
                   && CanPayTechnique(actor, motionAsset);
        }

        internal static bool TryKeepCharge(PlayerMovementController controller, PlayerActor actor, float load)
        {
            for (int ordinal = 0; ordinal < PlayerAbilityResourceView.SkillSlotCount; ordinal++)
            {
                int i = (int)PlayerSkillLayout.At(ordinal);
                if (!controller.HasSkillInput(i)) continue;
                if (!TryPeekAbility(actor, controller, i, out var motion)) return false;
                foreach (var part in motion.motionSet.motions)
                {
                    if (part?.events == null) continue;
                    foreach (var evt in part.events)
                    {
                        if (evt is not AttackExcursionEvent move || move.keepChargeSeconds <= 0) continue;
                        if (!TryEnter(controller, PlayerInterruptAction.Skill) ||
                            controller.CurrentState is not PlayerAttackState attack ||
                            attack._currentAttack?.motionAsset != motion) return false;
                        attack._resumesLoad = true;
                        actor.Techniques.PreserveLoad(load, move.keepChargeSeconds);
                        return true;
                    }
                }
                return false;
            }
            return false;
        }

        private static bool CanPayTechnique(PlayerActor actor, MotionSetAsset motion)
        {
            if (actor.Techniques == null || motion?.motionSet?.motions == null) return true;
            foreach (var part in motion.motionSet.motions)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is Data.Event.WeaponTechniqueEvent technique &&
                        technique.technique == Data.Event.WeaponTechniqueEvent.Kind.Cover)
                        return actor.GetCombat()?.DefenseController?.ShieldPower > 0;
            }
            return true;
        }

        private static MotionSetAsset ResolveAttackMotion(PlayerActor actor, AbilityAttackInfo attackInfo)
        {
            return ActorAbilityMotionResolver.TryResolve(
                actor,
                attackInfo,
                out MotionSetAsset motionAsset)
                ? motionAsset
                : null;
        }

        private PlayerInterruptAction GetCurrentAttackInputType()
        {
            if (_isCounter
                || _isParryCounter
                || _isSwapEvadeCounterAttack
                || _isDodgeCounterAttack
                || _isEntryAttack
                || _isSwapSpecialAttack)
            {
                return PlayerInterruptAction.None;
            }

            if (_abilityExecutionHandle.IsValid)
                return PlayerInterruptAction.Skill;

            return _isHeavyAttack
                ? PlayerInterruptAction.HeavyAttack
                : PlayerInterruptAction.LightAttack;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);
            gameActor.Tags?.AddTag(GameplayTags.State_Combat_Attack);

            ApplyAttackSpeed();

            bool hasForcedAttack = _forcedAttackAction != PlayerInterruptAction.None;
            // 약/강 선입력이 둘 다 남아 있으면 "더 최근에 누른 쪽"이 이긴다.
            // (예전엔 강을 무조건 먼저 소비해, 버퍼에 남은 오래된 강 입력이 방금 누른 약 입력을 이겼다)
            _isHeavyAttack = !hasForcedAttack
                             && PlayerAttackInputArbiter.TryConsumeAttackInput(out bool consumedHeavy)
                             && consumedHeavy;

            _playerActorAnimator = playerActor.Animator as PlayerActorAnimator;
            _motionWarp = controller.MotionWarp;

            _combat    = playerActor.GetCombat();
            // 이전 공격이 CancelWindowEvent 종료 전에 잘렸을 때의 잔존 캔슬 윈도우 정리(stale 방지).
            _combat?.ResetCancelWindows();
            _equipment = playerActor.GetPlayerEquipment();
            _equipment?.SetMainWeaponDrawn(true);
            // 공격 중 FootIK를 끄지 않는다. IK on/off 전환 자체가 발을 ~38mm 튀게 하는 스냅 원인이었음.
            // 들린 발은 per-foot weight(_footLiftThreshold)가 자동으로 weight를 낮추므로 ForceDisable 불필요.

            _isParryCounter = !hasForcedAttack && _combat.IsParryCounterAvailable;
            if (_isParryCounter)
            {
                _combat.CloseParryCounterWindow();
                RuntimeLog.Trace(
                    RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                    "[ParryCounter] 패리 반격 진입",
                    playerActor);
            }

            bool hasPerfectGuardCounterTag = !hasForcedAttack
                                             && (gameActor.Tags?.HasTag(GameplayTags.State_Combat_Counter) ?? false);
            if (hasPerfectGuardCounterTag)
                gameActor.Tags?.RemoveTag(GameplayTags.State_Combat_Counter);

            // 퍼펙트 가드 반격은 카운터 윈도우가 1차 소스. ConsumePerfectGuardCounterWindow가
            // 윈도우를 닫으며 소비하므로 별도 Close 호출은 불필요하다.
            // 윈도우가 프레임 경계에서 만료된 경우에도 태그가 남아 있으면 반격을 성립시켜
            // PeekNextMotion의 (윈도우 OR 태그) 판정과 실행 분기를 일치시킨다.
            bool consumedPerfectGuardCounter = !hasForcedAttack
                                               && !_isParryCounter
                                               && _combat.ConsumePerfectGuardCounterWindow();
            _isCounter = !hasForcedAttack
                         && !_isParryCounter
                         && (consumedPerfectGuardCounter || hasPerfectGuardCounterTag);

            _dodgeCounterTarget = _combat.DodgeCounterTarget != null ? _combat.DodgeCounterTarget.transform : null;
            bool consumedDodgeCounter = !hasForcedAttack && _combat.ConsumeDodgeCounterWindow();
            bool consumedSwapEvadeCounter = !hasForcedAttack
                                            && !consumedDodgeCounter
                                            && playerActor.ConsumeSwapEvadeCounterAttackPending();
            _isDodgeCounterAttack = consumedDodgeCounter;
            _isSwapEvadeCounterAttack = consumedDodgeCounter || consumedSwapEvadeCounter;
            _isSwapSpecialAttack = !hasForcedAttack && !_isSwapEvadeCounterAttack && playerActor.ConsumeSwapSpecialAttackPending();
            _isEntryAttack = !hasForcedAttack && playerActor.ConsumeEntryAttackPending();

            if ((_forcedAttackAction & PlayerInterruptAction.LightAttack) != 0)
            {
                Svc.Input.InputBuffer.ConsumeInput(PlayerAction.Attack);
                _isHeavyAttack = false;
            }
            else if ((_forcedAttackAction & PlayerInterruptAction.HeavyAttack) != 0)
            {
                // forced action은 직전 AttackState가 완료 경계에서 이미 후보를 확정한 값이다.
                // 버퍼 소비 결과로 타입을 다시 뒤집으면, 로컬에서 인계된 강공격이 약공격으로 변질된다.
                Svc.Input.InputBuffer.ConsumeInput(PlayerAction.HeavyAttack);
                _isHeavyAttack = true;
            }

            if (_isHeavyAttack && playerActor.Techniques?.UsesThrust == true &&
                (_isCounter || _isParryCounter || _isDodgeCounterAttack))
            {
                playerActor.Techniques.AnswerThrust(true);
                _isCounter = _isParryCounter = _isDodgeCounterAttack = _isSwapEvadeCounterAttack = false;
            }

            bool shouldResetCombo = !_isCounter
                                    && !_isParryCounter
                                    && !_isSwapEvadeCounterAttack
                                    && !_isEntryAttack
                                    && !_isSwapSpecialAttack
                                    && !_combat.CanUseStoredCombo(_isHeavyAttack);
            if (shouldResetCombo)
                // 진입 입력 하나는 위 중재기에서 이미 소비했다. 같은 프레임에 들어온 다음 연타까지
                // 지우지 않으면서, 공격 상태 재진입의 약/강 체인 분기 메모리는 보존한다.
                _combat.ResetComboPreserveChains();
            _attackTimer = 0f;
            _hasActiveHitFired = false;
            _lastActiveHitEndTime = -1f;
            _wasActiveHit = false;
            _comboContinuesSameType = true;

            if (_isHeavyAttack)
            {
                Transform finishTarget = _combat.FindFinishableTarget();
                if (finishTarget != null)
                {
                    controller.TransitionToState(new PlayerFinishAttackState(controller, finishTarget));
                    return;
                }
            }

            var animKey   = GetMotion();
            var animState = PlayCurrentAttackMotion(animKey, GetAttackBlendDuration(animKey));
            if (_isParryCounter)
                RuntimeLog.Trace(
                    RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                    $"[ParryCounter] PlayMotion({animKey}) → {(animState != null ? "성공" : "실패(모션셋 없음)")}",
                    playerActor);

            if (animState != null)
                gameActor.Animator.OnMotionSetCompleted += ChangeToNextState;
            else
            {
                ChangeToNextState();
                return;
            }

            if (_isDodgeCounterAttack)
                CameraManager.Instance?.CombatCamera?.PlayDodgeCounter(_homingTarget, CameraShakeIdType.PlayerHit);
        }

        public override bool GrantsInvincibility => playerActor?.Techniques is { } techniques &&
            (techniques.ShadowSafe || techniques.WheelSafe || techniques.DartSafe || techniques.LeapSafe || FangSafe);

        public override void OnExit(GameActorState toState)
        {
            EndPounce();
            if (playerActor.Techniques?.ChoosingSpot == true) gameActor.Animator.BreakInfiniteLoop();
            playerActor.Techniques?.EndAim();
            _castingSlot = -1;
            _shelteredCast = false;
            if (_currentAttack?.heldLight == true) gameActor.Animator.BreakInfiniteLoop();
            _orbPending = false;
            if (_resumesLoad) playerActor.ResumeHeldCharge();
            playerActor.Techniques?.StopWheel();
            playerActor.Techniques?.EndReversal();
            playerActor.Techniques?.StopShadowTravel();
            playerActor.Techniques?.EndStep();
            playerActor.Techniques?.FinishBlade();
            playerActor.Techniques?.EndThrust();
            playerActor.Techniques?.EndStorm();
            _enemyBodyPassThroughSource = null;
            if (toState?.StateId is ActorStateId.Dodge or ActorStateId.Hit or ActorStateId.Death)
                playerActor.Techniques?.Interrupt();
            if (_flurrying && toState?.StateId is ActorStateId.Guard or ActorStateId.Dodge or ActorStateId.Dash)
                playerActor.Techniques?.CancelFlurry();
            _flurrySpent = 0;
            _flurrying = _finishingFlurry = false;
            SetExcursionHidden(false);
            _excursion = null;
            EndInputMovement(_inputMovementSource);
            EndGravityOverride(_gravityOverrideSource);
            if (toState?.StateId == ActorStateId.Dodge && motor.GroundingStatus.IsStableOnGround)
                _combat.RememberDodgeSource();
            if (toState?.StateId != ActorStateId.Attack)
                _combat.ClearRouteContext();
            gameActor.Tags?.RemoveTag(GameplayTags.State_Combat_Attack);

            // 공격 종료 시 열린 채 남은 캔슬 윈도우 정리(다음 상태로 누수 방지).
            _combat.ResetCancelWindows();
            _combat.ClearHitTargets();
            _combat.EndMotionUltimate();
            gameActor.Animator.OnMotionSetCompleted -= ChangeToNextState;
            _playerActorAnimator.IsOpenedComboWindow = false;
            _swing = null;
            gameActor.Animator.MotionTimelineSpeed = 1f;
            gameActor.Animator.Speed = gameActor.LocalTimeScale;
            // 공격 진입 시 끄지 않으므로 여기서 다시 켤 필요도 없음 (IK는 계속 활성 유지).
            _homingTarget = null;
            _playerActorAnimator?.SetWeaponAimTarget(null);
            _dodgeCounterTarget = null;
            _isDodgeCounterAttack = false;
            _motionWarp?.EndTargetLock();
            _motionWarp?.EndMotionWarpForStateExit();
            _motionWarp?.ClearTarget();
            if (_abilityExecutionHandle.IsValid)
            {
                // 이 AttackState가 시작한 실행만 종료한다. Ultimate처럼 새 Ability가
                // 이미 primary가 된 뒤 공격 상태가 빠져나갈 수 있으므로, "현재 활성"
                // Ability를 취소하면 새 Ultimate를 잘못 종료하게 된다.
                playerActor.Abilities?.EndAbility(_abilityExecutionHandle, false);
                _abilityExecutionHandle = default;
            }
            base.OnExit(toState);
        }

        // 첫 마력탄과 모은 탄이 같은 프레임에 발사되지 않게 한다.
        // 이벤트 순회 중에는 재생 모션을 바꾸지 않고 다음 상태 갱신에서 전환한다.
        internal bool DeferLightShot()
        {
            if (_currentAttack?.canHoldLight != true) return false;
            _currentAttack.canHoldLight = false;
            return _orbPending = CanStartHeldLight();
        }

        private bool CanStartHeldLight() =>
            !_hasPendingAttack && !_comboInputted && _lightPressedAt == playerActor.LightPressedAt &&
            playerActor.HoldingLight && gameActor.ActorTime - _lightPressedAt >= _combat.DrawSettings.lightHoldSeconds;

        // 누른 채로 약공격을 끝내면 놓기 입력을 기다리지 않고 바로 다음 자세로 넘어간다.
        // 즉시 발동하는 비껴 베기, 창과 방패의 전용 강공격은 기존 입력 소유자가 처리한다.
        private bool TryChainCharge()
        {
            bool continuing = playerActor.Techniques?.RotationLink == true;
            if (_selfLaunched || _comboInputted || (!continuing && _currentAttack?.attackKind != AttackKind.NormalAttack) ||
                !playerController.IsChargeAttackHeld() || !playerActor.HoldingHeavy ||
                _combat.DrawSettings is not { stance: not null, consumeFervor: false, consumeShield: false } draw ||
                (_hasPendingAttack && _pendingInput.PhysicalTime > playerActor.HeavyPressedAt)) return false;

            bool chant = draw.consumeCells && (playerActor.Techniques?.CanQuickChant == true ||
                (_currentAttack.heldLight && !_orbReleased));
            if (continuing && !_combat.CanCombo) return false;
            if (!continuing && !chant && (!_combat.CanCombo || _combat.IsPossibleCollide ||
                _combat.CurrentHitPhaseIndex < _combat.LastHitPhaseIndex)) return false;

            _combat.CloseComboWindow();
            _combat.SetEnableCollision(false);
            _combat.ResetCombo();
            controller.TransitionToState(new PlayerChargeState(playerController));
            return true;
        }

        private bool UpdateHeldLight()
        {
            bool start = _orbPending || (_currentAttack?.canHoldLight == true && CanStartHeldLight());
            if (_currentAttack?.heldLight == true)
            {
                if (!playerActor.HoldingLight || playerActor.LightPressedAt != _lightPressedAt) _orbLetGo = true;
                if (!_orbReleased)
                {
                    bool full = !_orbLetGo && gameActor.ActorTime - _orbStarted >= _combat.DrawSettings.lightFullSeconds;
                    if (gameActor.Animator.IsInfiniteLooping && (full || _orbLetGo))
                    {
                        _currentAttack.fullLight = full;
                        _orbReleased = true;
                        gameActor.Animator.BreakInfiniteLoop();
                    }
                    return false;
                }
                start = !_orbLetGo && _combat.CanCombo && !_hasPendingAttack && !_comboInputted;
            }
            if (!start) return false;
            _orbPending = false;
            _orbReleased = false;
            _orbLetGo = !playerActor.HoldingLight || playerActor.LightPressedAt != _lightPressedAt;
            // 같은 모션 요청은 진행 중인 재생을 돌려주므로, 연속 영창 때는 직전 탄의 이벤트부터 닫는다.
            if (_currentAttack?.heldLight == true)
            {
                gameActor.Animator.StopMotionSet();
                _combat.ResetCancelWindows();
            }
            _orbStarted = gameActor.ActorTime - _combat.DrawSettings.lightHoldSeconds;
            _attackTimer = 0;
            _hasActiveHitFired = _wasActiveHit = false;
            _lastActiveHitEndTime = -1;
            _currentAttack = _combat.BeginHeldLight();
            if (_currentAttack?.motionAsset == null || PlayCurrentAttackMotion(_currentAttack.motionAsset,
                    _currentAttack.motionAsset.motionSet.internalBlendDuration) == null)
                controller.TransitionToState(ActorStateId.Idle);
            return true;
        }

        public override void UpdateState(float deltaTime)
        {
            var techniques = playerActor.Techniques;
            if (StepPounce()) return;
            if (techniques?.AimInterrupted == true)
            {
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }
            techniques?.AimStep(deltaTime);
            if (techniques?.ReversalStep >= 0)
            {
                int step = techniques.TakeReversalStep();
                if (step >= 0)
                {
                    _currentAttack = _combat.ContinueReversal(step);
                    _attackTimer = 0;
                    _hasActiveHitFired = _wasActiveHit = false;
                    _lastActiveHitEndTime = -1;
                    if (_currentAttack?.motionAsset != null &&
                        PlayCurrentAttackMotion(_currentAttack.motionAsset,
                            _currentAttack.motionAsset.motionSet.internalBlendDuration) != null) return;
                    techniques.EndReversal();
                    controller.TransitionToState(ActorStateId.Idle);
                    return;
                }
            }
            // MotionSet은 완료 처리에서 먼저 재생 상태를 내린 뒤 완료 이벤트를 보낸다.
            // 다른 완료 구독자의 예외나 외부 중단으로 ChangeToNextState 콜백이 누락되더라도
            // 다음 프레임 Attack 상태에 영구 잔류하지 않도록 상태 측에서 종료를 보증한다.
            if (!gameActor.Animator.IsPlayingMotionSet)
            {
                ChangeToNextState();
                return;
            }

            _attackTimer += deltaTime * GetAttackSpeed();

            // 이번 공격 모션에서 액티브 히트가 한 번이라도 열렸는지 기록(이동 후딜 캔슬 게이트용).
            bool activeHit = _combat.IsPossibleCollide;
            bool crossedWindow = !_hasActiveHitFired && _combat.HasOpenedHitWindow;
            if (activeHit || crossedWindow) _hasActiveHitFired = true;
            if ((_wasActiveHit || crossedWindow) && !activeHit)
            {
                _lastActiveHitEndTime = _attackTimer;
                SettleSwing();
            }
            _wasActiveHit = activeHit;

            // 선입력은 전역 큐의 수명을 연장하지 않고 현재 공격의 단일 대기 슬롯으로 즉시 이관한다.
            CapturePendingAttackIntent();
            UpdatePoseLinger();

            // 인터럽트(캔슬): 허용 액션·허용 구간을 ResolveCancelMask가 함께 산출한다.
            // 이동/방어계 캔슬은 콤보보다 우선하고, 약/강공격과 스킬은 아래의
            // 콤보 처리 후에 평가해 하나의 입력이 두 전환 경로에서 중복 소비되지 않게 한다.
            // allowGuardCancel: 가드(hold) 캔슬은 액티브 히트가 한 번이라도 발생한 뒤(리커버리/멀티히트 간격)에만
            // 허용한다. 초기 윈드업에서 가드를 쥔 채 시작하는 패리/카운터 반격이 곧바로 가드로 튕기는 걸 막는다.
            var cancelMask = _combat.ResolveCancelMask();
            if (techniques?.ChoosingSpot == true) cancelMask = PlayerInterruptAction.Dodge | PlayerInterruptAction.Dash;
            if (_flurrying) cancelMask |= PlayerInterruptAction.Dash;
            if (techniques?.BladeAway == true) cancelMask = PlayerInterruptAction.Dodge | PlayerInterruptAction.Dash;
            if (_flurrying || (_currentAttack?.heldLight == true && !_orbReleased))
                cancelMask |= PlayerInterruptAction.Dodge | PlayerInterruptAction.Guard;
            const PlayerInterruptAction controlCancelMask =
                PlayerInterruptAction.Dodge
                | PlayerInterruptAction.Jump
                | PlayerInterruptAction.Dash
                | PlayerInterruptAction.Guard;
            PlayerInterruptAction allowedControlCancels = cancelMask & controlCancelMask;
            if (_selfLaunched)
                allowedControlCancels &= PlayerInterruptAction.Dash;
            if (allowedControlCancels != PlayerInterruptAction.None
                && PlayerInterruptResolver.TryInterrupt(playerController, allowedControlCancels,
                    allowGuardCancel: _hasActiveHitFired || _flurrying || _currentAttack?.heldLight == true))
                return;

            if (UpdateFlurry(techniques, deltaTime) || TryChainCharge() || UpdateHeldLight()) return;

            if (_selfLaunched)
            {
                if ((_hasPendingAttack || _comboInputted)
                    && !_combat.IsPossibleCollide
                    && _combat.CurrentHitPhaseIndex >= _combat.LastHitPhaseIndex)
                    ChangeToNextState();
                return;
            }

            if (_combat.CanCombo)
            {
                if (!_comboInputted && _hasPendingAttack)
                {
                    _comboInputOffset = Mathf.Abs(_pendingInput.PhysicalTime - _combat.ComboOpenedAt);
                    bool continuesSameType = _pendingAttackIsHeavy == _isHeavyAttack;
                    bool hasNextComboHit = !continuesSameType
                                           || _combat.CanContinueStoredCombo(_isHeavyAttack);
                    if (!hasNextComboHit)
                    {
                        // 독립 스킬에서 시작한 연계는 약공 체인 인덱스가 -1이어도 저작한 후속 라우트로 이어진다.
                        var action = _pendingAttackIsHeavy
                            ? PlayerInterruptAction.HeavyAttack : PlayerInterruptAction.LightAttack;
                        hasNextComboHit = ComboRouteRunner.ResolveRoute(playerActor, playerController,
                            _combat, _pendingAttackIsHeavy, action, recordToken: false) != null;
                    }

                    if (hasNextComboHit)
                    {
                        if (ComboRouteRunner.DebugLog)
                            RuntimeLog.Trace(RuntimeLogCategory.Combat | RuntimeLogCategory.Input,
                                $"[연계 확정] 순번={_pendingInput.Sequence} 입력={_pendingInput.PhysicalTime:F4} " +
                                $"창={_combat.ComboOpenedAt:F4} 차이={_comboInputOffset:F4} 판정중={activeHit}", playerActor);
                        _comboInputted = true;
                        _comboContinuesSameType = continuesSameType;
                        _isHeavyAttack = _pendingAttackIsHeavy;
                        _hasPendingAttack = false;
                        _combat.CloseComboWindow();
                    }
                    // 현재 타입의 막타라면 0번으로 즉시 래핑하지 않는다.
                    // 입력은 로컬 슬롯에 그대로 두고 MotionSet 완료 경계에서 체인을
                    // ResetCombo한 뒤 새 AttackState의 1타로 인계한다.
                }
            }

            // 기본 약/강공격은 AttackState의 ComboWindow가 단일 소유한다.
            // 공용 인터럽트가 먼저 소비하면 isCombo=false로 재진입해 매번 1타로 되감긴다.
            // 콤보가 받지 못한 스킬 입력만 저작된 캔슬로 넘긴다.
            // 기본 약/강공격은 ComboWindow 밖에서 AttackState를 재진입하지 않는다.
            if (!_comboInputted)
            {
                const PlayerInterruptAction offensiveCancelMask =
                    PlayerInterruptAction.Skill;
                PlayerInterruptAction allowedOffensiveCancels = cancelMask & offensiveCancelMask;
                if (allowedOffensiveCancels != PlayerInterruptAction.None
                    && PlayerInterruptResolver.TryInterrupt(
                        playerController,
                        allowedOffensiveCancels,
                        allowGuardCancel: false))
                {
                    return;
                }
            }

            if (_hasActiveHitFired && !_combat.IsPossibleCollide && _comboInputted
                && _combat.CurrentHitPhaseIndex >= _combat.LastHitPhaseIndex)
            {
                ChangeToNextState();
                return;
            }

            // 이동 후딜 캔슬: 마지막 히트 페이즈 이후(리커버리) 구간에서 이동 입력이 들어오면
            // 모션 완료를 기다리지 않고 즉시 지상 이동으로 캔슬한다. 콤보(위)가 우선이며,
            // 윈드업/멀티히트 간격은 게이트(액티브 히트 1회 이상 + 마지막 페이즈 통과 + 콜리전 비활성)로 제외한다.
            // 콤보 윈도우가 열려 있는 동안엔 억제 — 스틱을 쥔 채 반응형으로 콤보를 이을 수 있게 하고,
            // 윈도우가 닫힌 리커버리 꼬리에서만 이동 캔슬을 허용한다.
            if (!_flurrying && (_currentAttack.interruptActions & PlayerInterruptAction.Move) != 0
                && !_combat.CanCombo
                && _hasActiveHitFired
                && IsMoveCancelDelayElapsed()
                && !_combat.IsPossibleCollide
                && _combat.CurrentHitPhaseIndex >= _combat.LastHitPhaseIndex
                && playerController.HasMoveInput())
            {
                _combat.ResetCombo();
                controller.TransitionToState(ActorStateId.GroundMove);
            }
        }

        /// <summary>
        /// 전역 InputBuffer의 약/강 입력을 즉시 회수해 현재 공격이 소유하는
        /// 단일 "다음 공격" 슬롯에 보관한다. ComboWindow를 기다리며 전역 버퍼의
        /// 만료를 멈추지 않으므로 다른 액션의 수명을 연장하지 않는다.
        /// </summary>
        private void CapturePendingAttackIntent()
        {
            if (!PlayerAttackInputArbiter.TryConsumeAttackInput(out bool isHeavy, out var input))
                return;

            // 이미 다음 콤보가 확정된 후의 추가 연타는 소비만 하고 적재하지 않는다.
            // 현재 타격 하나가 미래 타격 여러 개를 예약할 수 없게 하는 상한이다.
            if (_comboInputted || (_hasPendingAttack && _pendingInput.Sequence >= input.Sequence))
                return;

            _hasPendingAttack = true;
            _pendingAttackIsHeavy = isHeavy;
            _pendingInput = input;
            if (ComboRouteRunner.DebugLog)
                RuntimeLog.Trace(RuntimeLogCategory.Combat | RuntimeLogCategory.Input,
                    $"[후속 입력] 순번={input.Sequence} 강={isHeavy} 입력={input.PhysicalTime:F4} 회수={Time.unscaledTime:F4} " +
                    $"게임시각={input.Timestamp:F4} 모션={_currentAttack?.motionKey}", playerActor);
        }

        // 후딜 꼬리 진입 후 이 시간만큼 지속돼야 Recovery로 노출한다. 버퍼된 콤보는 이 시간 안에
        // 다음 공격으로 전환되므로, 캔슬창을 후딜로 오인해 적 Punish 빈도가 콤보마다 누적되는 것을 막는다.
        private const float RecoveryRevealDelay = 0.1f;

        /// <summary>
        /// 공격의 후딜(리커버리) 꼬리 구간인지. 마지막 히트 페이즈를 지나 히트박스 콜리전이 닫히고,
        /// 캔슬/콤보 없이 RecoveryRevealDelay 이상 지속(=플레이어가 후딜에 커밋)된 상태.
        /// 이동 후딜 캔슬 게이트(UpdateState)와 동일한 기준에 dwell 조건을 더한 것이며,
        /// ActorStateTag.Recovery로 노출해 적 AI의 IsPlayerRecovering(=Punish 가중치)이 실제 후딜을 잡도록 한다.
        /// </summary>
        private bool IsInRecoveryTail()
            => _combat != null
               && !_comboInputted
               && !(_hasPendingAttack && _combat.CanCombo)
               && _hasActiveHitFired
               && !_combat.IsPossibleCollide
               && _combat.CurrentHitPhaseIndex >= _combat.LastHitPhaseIndex
               && _lastActiveHitEndTime >= 0f
               && _attackTimer - _lastActiveHitEndTime >= RecoveryRevealDelay;

        // 실제 유지 시간으로 기세를 태운다. 모션 구간이 되풀이돼도 입력과 비용을 다시 시작하지 않는다.
        private bool UpdateFlurry(WeaponTechniqueState skill, float deltaTime)
        {
            if (_flurrying)
            {
                bool remains = skill.BurnFlurry(deltaTime, ref _flurrySpent);
                _currentAttack.spentCells = Mathf.RoundToInt(_flurrySpent);
                // 콜백에서 먼저 풀린 강공격과 아직 전달되지 않은 방어 입력을 섞지 않는다.
                if (remains && playerController.HeavyHeld) return false;
                return PlayFlurryPart(skill, true);
            }
            if (_finishingFlurry || skill?.IsStepping != true || !playerController.HeavyHeld ||
                _currentAttack?.attackKind != AttackKind.HeavyAttack || _hasPendingAttack || _comboInputted ||
                _attackTimer < _combat.DefenseController.Rules.stepHold || _combat.IsPossibleCollide ||
                _combat.CurrentHitPhaseIndex < _combat.LastHitPhaseIndex) return false;
            return PlayFlurryPart(skill, skill.Cells == 0);
        }

        private bool PlayFlurryPart(WeaponTechniqueState skill, bool finish)
        {
            _combat.SetEnableCollision(false);
            _combat.CloseComboWindow();
            _combat.ResetCancelWindows();
            if (finish) skill.EndStep();
            else skill.StartFlurry();
            _finishingFlurry = finish;
            _flurrying = !finish;
            int tier = _combat.DefenseController.Rules.CrossTier(_flurrySpent);
            _currentAttack = _combat.ContinueFlurry(tier, finish);
            _attackTimer = 0;
            _hasActiveHitFired = _wasActiveHit = false;
            _lastActiveHitEndTime = -1f;
            var motion = _currentAttack?.motionAsset;
            if (motion == null || PlayCurrentAttackMotion(motion, GetAttackBlendDuration(motion)) == null)
                controller.TransitionToState(ActorStateId.Idle);
            return true;
        }

        private void ChangeToNextState()
        {
            if (_fangStage == FangStage.Latched)
            {
                JumpOff();
                return;
            }
            EndPounce();
            playerActor.Techniques?.EndStep();
            _flurrySpent = 0;
            _flurrying = _finishingFlurry = false;
            // 모션 완료 이벤트가 UpdateState보다 먼저 실행된 프레임의 입력도
            // 전역 버퍼에 남기지 않고 로컬 슬롯으로 회수한다.
            CapturePendingAttackIntent();

            if (_abilityExecutionHandle.IsValid)
            {
                // 완료 시점에도 이 상태가 소유한 핸들만 닫는다. 상태 종료와 새 Ability
                // 시작이 같은 프레임에 겹쳐도 새 primary 실행을 건드리지 않는다.
                playerActor.Abilities?.EndAbility(_abilityExecutionHandle, true);
                _abilityExecutionHandle = default;
            }
            _combat.ClearHitTargets();
            _combat.EndMotionUltimate(completed: true);
            _attackTimer = 0f;
            _hasActiveHitFired = false;
            _lastActiveHitEndTime = -1f;
            _wasActiveHit = false;

            if (_selfLaunched)
            {
                EnterAerialFollowUp();
                return;
            }

            // 대기 중인 강 입력으로 피니시가 가능한 경우에만 여기서 소비한다.
            // 피니시 대상이 없는데 미리 소비하면 새 강공 체인을 시작할 입력이 사라진다.
            if ((_comboInputted && _isHeavyAttack) || (!_comboInputted && _hasPendingAttack && _pendingAttackIsHeavy))
            {
                Transform finishTarget = _combat.FindFinishableTarget();
                if (finishTarget != null)
                {
                    _hasPendingAttack = false;
                    controller.TransitionToState(new PlayerFinishAttackState(controller, finishTarget));
                    return;
                }
            }

            if (_comboInputted)
            {
                _isCounter      = false;
                _isParryCounter = false;
                _isSwapEvadeCounterAttack = false;
                _isEntryAttack  = false;
                _isSwapSpecialAttack = false;
                bool continueCombo = _comboContinuesSameType;

                // 다음 콤보 키를 미리 조회해 보유 여부를 확인.
                // 모션이 없으면 콤보 인덱스를 진행시키지 않고 Idle/Move로 이탈.
                // 연계 라우트가 매칭되면 라우트 모션으로 판정(기본 콤보 리스트가 비어 있어도
                // 라우트 진입이 막히지 않도록 — 콤보 연속 입력은 약/강만 가능).
                var peekRoute = ComboRouteRunner.ResolveRoute(
                    playerActor, playerController, _combat,
                    _isHeavyAttack, PlayerInterruptAction.None, recordToken: false);

                MotionSetAsset peekedKey = peekRoute != null
                    ? ResolveAttackMotion(playerActor, peekRoute.attackInfo)
                    : (_isHeavyAttack ? _combat.PeekHeavyAttackMotion(continueCombo)
                                      : _combat.PeekNormalAttackMotion(continueCombo));

                if (peekedKey == null || !gameActor.Animator.HasMotion(peekedKey))
                {
                    _comboInputted = false;
                    _combat.ResetCombo();
                    if (playerController.HasMoveInput())
                        controller.TransitionToState(ActorStateId.GroundMove);
                    else
                        controller.TransitionToState(ActorStateId.Idle);
                    return;
                }

                gameActor.Animator.OnMotionSetCompleted -= ChangeToNextState;
                bool precise = _comboInputted && _pendingInput != null &&
                    _pendingInput.PhysicalTime > _combat.LastInputInterruption &&
                    _combat.HasRhythm(_pendingInput.PhysicalTime);
                MotionSetAsset animKey = GetMotion();
                if (precise && animKey != null) _combat.RewardRhythm(_currentAttack);
                if (ComboRouteRunner.DebugLog)
                    RuntimeLog.Trace(RuntimeLogCategory.Combat | RuntimeLogCategory.Input,
                        $"[연계 전환] 순번={_pendingInput?.Sequence} 시각={Time.unscaledTime:F4} 모션={_currentAttack?.motionKey}",
                        playerActor);
                // 콤보 간 0.25초 고정 블렌드는 짧은 공격에서 정지 프레임처럼 보인다.
                // MotionSet에 저작된 내부 블렌드 시간을 연속 공격 전환에도 사용한다.
                var animState = PlayCurrentAttackMotion(animKey, GetAttackBlendDuration(animKey));
                if (animState == null)
                {
                    // Peek 이후 런타임 해석/재생이 실패해도 완료 콜백 없는 Attack 상태에
                    // 영구 잔류하지 않도록 즉시 안전 상태로 복귀한다.
                    _comboInputted = false;
                    _combat.ResetCombo();
                    controller.TransitionToState(
                        playerController.HasMoveInput() ? ActorStateId.GroundMove : ActorStateId.Idle);
                    return;
                }

                gameActor.Animator.OnMotionSetCompleted += ChangeToNextState;
                _playerActorAnimator.IsOpenedComboWindow = false;
                _combat.CloseComboWindow();
                _comboInputted = false;
                _comboContinuesSameType = true;
            }
            else
            {
                _combat.ResetCombo();

                // 콤보 윈도우가 닫힌 뒤 들어온 입력과 막타에서 받은 다음 입력은 MotionSet 완료
                // 경계에서 체인을 완전히 초기화한 다음 새 AttackState의 1타로 연결한다.
                // 완주 체인을 같은 상태에서 0번으로 래핑하면 다음 콤보 창의 수명주기가 이전
                // 시퀀스에 묶여, 이후 공격이 1타씩만 반복되는 문제가 생긴다.
                if (TryRestartPendingAttackChain())
                    return;

                _equipment?.FinishSheathedMotion(_currentAttack?.motionAsset);
                if (playerController.HasMoveInput())
                    controller.TransitionToState(ActorStateId.GroundMove);
                else
                    controller.TransitionToState(ActorStateId.Idle);
            }
        }

        private bool TryRestartPendingAttackChain()
        {
            if (!_hasPendingAttack)
                return false;

            PlayerInterruptAction action = _pendingAttackIsHeavy
                ? PlayerInterruptAction.HeavyAttack
                : PlayerInterruptAction.LightAttack;
            _hasPendingAttack = false;
            return TryEnter(playerController, action);
        }

        private static float GetAttackBlendDuration(MotionSetAsset motionAsset)
        {
            return motionAsset?.motionSet?.InternalBlendDuration ?? 0f;
        }

        private MotionSetAsset GetMotion()
        {
            _ultimateTarget = null;
            // 강제 입력은 AttackState 진입을 확정한 최초 공격에만 적용한다.
            // 막타 뒤 pending 입력으로 새 체인을 시작하면 같은 상태 인스턴스에서 후속 콤보도
            // 재생되므로, 필드를 계속 참조하면 승인된 2타 이후에도 매번 1타(false)로 실행된다.
            PlayerInterruptAction forcedAttackAction = _hasConsumedForcedAttackAction
                ? PlayerInterruptAction.None
                : _forcedAttackAction;
            _hasConsumedForcedAttackAction = true;

            if (_triggerRequest.HasValue && !_hasConsumedTriggerRequest)
            {
                _hasConsumedTriggerRequest = true;
                AbilityTriggerRequest request = _triggerRequest.Value;
                AbilityAttackInfo resolvedAttackInfo = null;
                MotionSetAsset resolvedMotion = null;
                bool grounded = playerController.Motor == null
                                || playerController.Motor.GroundingStatus
                                    .IsStableOnGround;
                AbilityActivationResult prepare =
                    playerActor.Abilities.TryPrepareAbility(
                        request.Ability,
                        grounded,
                        null,
                        candidate =>
                            UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(
                                candidate,
                                out resolvedAttackInfo)
                            && ActorAbilityMotionResolver.TryResolve(
                                playerActor,
                                resolvedAttackInfo,
                                out resolvedMotion),
                        out AbilityExecutionHandle handle,
                        out AbilityVariantDefinition variant,
                        request.TriggerEvent);
                if (prepare != AbilityActivationResult.Success)
                    return null;

                _currentAttack = _combat.ExecuteAbilityAttack(variant);
                if (_currentAttack == null)
                {
                    playerActor.Abilities.Abort(handle);
                    return null;
                }

                AbilityActivationResult commit = playerActor.Abilities.Commit(handle);
                if (commit != AbilityActivationResult.Success)
                {
                    playerActor.Abilities.Abort(handle);
                    _currentAttack = null;
                    return null;
                }

                _abilityExecutionHandle = handle;
                playerActor.Abilities.BindActiveExecutionToTrigger(request);
                return resolvedMotion ?? _currentAttack.motionAsset;
            }

            // 0순위: 패리 반격
            if (_isParryCounter)
            {
                _currentAttack = _combat.ExecuteParryCounterAttack();
                return _currentAttack?.motionAsset ?? null;
            }

            // 1순위: 퍼펙트 가드 반격
            if (_isCounter)
            {
                _currentAttack = _combat.ExecuteCounterAttack();
                return _currentAttack?.motionAsset ?? null;
            }

            // 1순위: 스왑 회피 카운터
            if (_isSwapEvadeCounterAttack)
            {
                _currentAttack = _combat.ExecuteSwapEvadeCounterAttack();
                return _currentAttack?.motionAsset ?? null;
            }

            // 2순위: 풀 게이지 교체 특수 공격
            if (_isSwapSpecialAttack)
            {
                _currentAttack = _combat.ExecuteSwapSpecialAttack();
                return _currentAttack?.motionAsset ?? null;
            }

            // 3순위: 교체 등장 공격
            if (_isEntryAttack)
            {
                _currentAttack = _combat.ExecuteEntryAttack();
                return _currentAttack?.motionAsset ?? null;
            }

            // ★ 연계 라우트 — forced/normal 공통 단일 판정점 (설계 §5.3, advisor #1).
            //   "약약약→강"의 강공은 HeavyAttack 인터럽트(forced)로 들어와 아래 forced 분기로
            //   빠지므로, forced 분기보다 '앞'에서 라우트를 가로채야 한다.
            //   여기서 pending 토큰을 트래커에 1회 push(기록)하고, 매칭 시 라우트를 실행한다.
            {
                var routeAttack = ComboRouteRunner.TryExecuteRoute(playerActor, playerController, _combat,
                    _isHeavyAttack, forcedAttackAction, out var routeMotion,
                    _comboInputted && _pendingInput != null && _pendingInput.PhysicalTime > _combat.LastInputInterruption
                        ? _comboInputOffset : float.PositiveInfinity);
                if (routeAttack != null)
                {
                    _currentAttack = routeAttack;
                    return routeMotion;
                }
            }

            if ((forcedAttackAction & PlayerInterruptAction.LightAttack) != 0)
            {
                _currentAttack = _combat.ExecuteAttack(_combat.CanResumeDodge);
                return _currentAttack?.motionAsset ?? default;
            }

            if ((forcedAttackAction & PlayerInterruptAction.HeavyAttack) != 0)
            {
                _currentAttack = _combat.ExecuteHeavyAttack(false);
                return _currentAttack?.motionAsset ?? default;
            }

            // 1순위: 숫자 키 스킬
            bool skillAllowed = forcedAttackAction == PlayerInterruptAction.None
                                || (forcedAttackAction & PlayerInterruptAction.Skill) != 0;
            for (int ordinal = 0; skillAllowed && ordinal < PlayerAbilityResourceView.SkillSlotCount; ordinal++)
            {
                int i = (int)UPlayGround.Data.Combat.PlayerSkillLayout.At(ordinal);
                if (!playerController.HasSkillInput(i)) continue;

                if (playerActor.Abilities != null
                    && playerActor.Abilities.HasPlayerAbility((PlayerSkillSlot)i))
                {
                    // 입력 예약과 실제 발동 사이에 적이 죽을 수 있다. 실패 시 기본 공격도 시작하지 않는다.
                    bool ultimate = (PlayerSkillSlot)i == PlayerSkillSlot.Ultimate;
                    Transform target = ultimate ? _combat.FindUltimateTarget() : null;
                    if (ultimate && target == null) return null;
                    bool grounded = playerController.Motor == null
                                    || playerController.Motor.GroundingStatus.IsStableOnGround;
                    AbilityActivationResult prepareResult =
                        playerActor.Abilities.TryPreparePlayerSlot(
                            (PlayerSkillSlot)i,
                            grounded,
                            null,
                            out AbilityExecutionHandle prepared,
                            out AbilityVariantDefinition variant);
                    if (prepareResult != AbilityActivationResult.Success)
                    {
                        RuntimeLog.Trace(
                            RuntimeLogCategory.Combat | RuntimeLogCategory.Player,
                            $"[PlayerAttackState] Ability {i + 1} 활성화 실패: {prepareResult}",
                            playerActor);
                        continue;
                    }

                    _currentAttack = _combat.ExecuteAbilityAttack(variant);
                    if (_currentAttack == null || !CanPayTechnique(playerActor, _currentAttack.motionAsset))
                    {
                        playerActor.Abilities.Abort(prepared);
                        _currentAttack = null;
                        // 준비 중 자원이 바뀐 기술을 약공격으로 대체하지 않는다.
                        if (playerActor.Techniques != null) return default;
                        continue;
                    }

                    AbilityActivationResult commitResult = playerActor.Abilities.Commit(prepared);
                    if (commitResult != AbilityActivationResult.Success)
                    {
                        playerActor.Abilities.Abort(prepared);
                        _currentAttack = null;
                        continue;
                    }

                    _abilityExecutionHandle = prepared;
                    _castingSlot = i;
                    if (ultimate)
                    {
                        _ultimateTarget = target;
                        _combat.FaceUltimateTarget(target);
                        _combat.BeginMotionUltimate(target);
                    }
                    return _currentAttack.motionAsset;
                }

                Debug.LogWarning(
                    $"[PlayerAttackState] 슬롯 {i}에 GameplayAbility가 없습니다.");
                continue;
            }

            // 2순위: 기본 약/강 콤보
            bool continueCombo = !_comboInputted || _comboContinuesSameType;
            _currentAttack = _isHeavyAttack
                ? _combat.ExecuteHeavyAttack(continueCombo && _comboInputted)
                : _combat.ExecuteAttack((continueCombo && _comboInputted) || _combat.CanResumeDodge);

            return _currentAttack?.motionAsset ?? default;
        }

        private Animancer.AnimancerState PlayCurrentAttackMotion(MotionSetAsset motionAsset, float fadeDuration)
        {
            if (_currentAttack?.canHoldLight == true)
                _lightPressedAt = playerActor.LightPressedAt;
            _poseLinger.Reset();
            PrepareSwing(motionAsset);
            _pushOwnsTravel = false;
            ApplyAttackSpeed();
            // 0초 이벤트보다 먼저 빈 선택까지 확정한다. 콤보도 같은 진입점을 사용한다.
            _motionWarp.EndMotionWarpForStateExit();
            bool locked = _ultimateTarget != null || CameraManager.Instance.GetLockOnTarget() != null;
            _followBlade = !locked && _currentAttack?.attackKind == AttackKind.NormalAttack &&
                _equipment != null && _equipment.GetMainWeaponType() == WeaponType.DualBlade;
            _motionWarp.BeginTargetLock(locked
                ? Vector3.zero : playerController.MoveInputVector, alignSelectedTarget: true);
            Transform selectedAttackTarget = playerActor.Techniques?.ReversalTarget;
            if (selectedAttackTarget == null)
                selectedAttackTarget = _ultimateTarget != null ? _ultimateTarget : FindHomingTarget(motionAsset);
            _homingTarget = _ultimateTarget != null ? _ultimateTarget
                : _combat.GetAttackWarpTarget(selectedAttackTarget, _combat.AttackAssistSearchRange);
            if (playerActor.Techniques?.DartActive == true)
            {
                _homingTarget = playerActor.Techniques.ThrustTarget(CameraManager.Instance.GetLockOnTarget(),
                    playerController.MoveInputVector);
                selectedAttackTarget = _homingTarget;
            }
            _motionWarp.SetTarget(_homingTarget);
            _shelteredCast = false;
            if (_castingSlot >= 0 && playerActor.Techniques != null && motionAsset != null)
            {
                foreach (var part in motionAsset.motionSet.motions)
                {
                    if (part.events == null) continue;
                    foreach (var evt in part.events)
                    {
                        if (evt is not WeaponTechniqueEvent field || (!field.holdUntilRelease && field.aimSeconds <= 0)) continue;
                        _shelteredCast = field.radiusPerCell > 0;
                        playerActor.Techniques.BeginAim(field, _castingSlot, selectedAttackTarget);
                    }
                }
                _castingSlot = -1;
            }
            // 상체·투사체 조준 사거리는 지상 발 위치 보정의 접근 반경과 다르다.
            _playerActorAnimator?.SetWeaponAimTarget(selectedAttackTarget);

            var inertial = Svc.Party?.ExecutionPolicy?.inertialAttack;
            if (inertial is { enabled: true })
            {
                if (inertial.Connects(gameActor.Animator.CurrentMotionAsset, motionAsset)
                    && gameActor.Animator.TryBeginInertialBlend(inertial.blendSeconds))
                    fadeDuration = 0f;
                else if (motionAsset != null && inertial.motions.Contains(motionAsset))
                    gameActor.Animator.PrepareInertialBlend();
            }

            // 무기 서브 Animator가 자기 세트에서 같은 모션을 찾도록 Motion Key를 함께 넘긴다.
            var state = motionAsset != null
                ? gameActor.Animator.PlayMotion(
                    motionAsset,
                    _currentAttack?.ResolvedMotionKey ?? default,
                    fadeDuration)
                : null;
            if (state == null)
            {
                _motionWarp.EndTargetLock();
                _motionWarp.ClearTarget();
            }
            return state;
        }

        private bool IsMoveCancelDelayElapsed()
        {
            float delay = _currentAttack != null ? Mathf.Max(0f, _currentAttack.moveCancelDelayAfterLastHit) : 0f;
            if (delay <= 0f) return true;
            if (_lastActiveHitEndTime < 0f) return false;
            return _attackTimer - _lastActiveHitEndTime >= delay;
        }

        private Transform FindHomingTarget(MotionSetAsset motionAsset)
        {
            if (_currentAttack == null) return null;

            if (_isDodgeCounterAttack && _dodgeCounterTarget != null)
                return _dodgeCounterTarget;

            Transform preferredTarget = _combat.CurrentAttackPreferredTarget;
            if (_isSwapEvadeCounterAttack && preferredTarget != null)
                return preferredTarget;

            Transform lockOnTarget = CameraManager.Instance.GetLockOnTarget();
            if (lockOnTarget != null)
                return lockOnTarget;

            if ((_isEntryAttack || _isSwapSpecialAttack) && preferredTarget != null)
                return preferredTarget;

            return _combat.FindNormalAttackFacingTarget(
                _currentAttack.attackKind == AttackKind.NormalAttack ? motionAsset?.motionSet : null);
        }

        #region Movement & Rotation

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (playerActor.Techniques != null && playerActor.Techniques.BladeMotion(out var travel))
            {
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(travel, currentVelocity, motor.CharacterUp);
                return;
            }
            base.UpdateVelocity(ref currentVelocity, deltaTime);
            bool isStableOnGround = motor.GroundingStatus.IsStableOnGround;
            Vector3 carryGroundNormal = isStableOnGround
                ? motor.GroundingStatus.GroundNormal
                : motor.LastGroundingStatus.GroundNormal;
            Vector3 authoritativeVelocity =
                ActorVelocityUtility.SuppressGroundedSlopeUpwardCarry(
                    currentVelocity,
                    motor.CharacterUp,
                    carryGroundNormal,
                    isStableOnGround,
                    motor.LastGroundingStatus.IsStableOnGround,
                    motor.MustUnground());

            // 대상 거리가 공격 속도와 원본 전진량까지 늘리지 않도록 GAS 공격 속도만 적용한다.
            ApplyAttackSpeed();

            if (PounceVelocity(deltaTime, out var pounce))
            {
                currentVelocity = pounce;
                return;
            }
            Vector3 rootVelocity = gameActor.Animator.GetRootMotionStepVelocity(deltaTime);
            if (_excursion != null && !_combat.IsMotionWarping)
                rootVelocity = GetExcursionVelocity(deltaTime);
            else if (_pushOwnsTravel)
                rootVelocity = Vector3.zero;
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

            // 적 몸체를 통과하는 동안 락온 대상 앞에서 돌진이 멈추지 않게 한다.
            if (_flurrying && isStableOnGround)
                currentVelocity = FlurryVelocity(deltaTime);
            else if (playerActor.Techniques?.WheelMotion == true)
                currentVelocity = playerActor.Techniques.WheelVelocity;
            else if (playerActor.Techniques != null &&
                playerActor.Techniques.TurnVelocity(deltaTime, out Vector3 turning))
                currentVelocity = turning;
            else if (_excursion?.pushRadius > 0 && playerActor.Techniques != null)
            {
                if (!_pushBlocked)
                    _pushBlocked = playerActor.Techniques.PushAside(motor.TransientPosition, _excursionForward,
                        Mathf.Max(0, Vector3.Dot(currentVelocity, _excursionForward)), _excursion);
                if (_pushBlocked) currentVelocity = Vector3.zero;
            }
            else if (_enemyBodyPassThroughSource == null)
            {
                currentVelocity = _motionWarp.ClampApproachVelocity(
                    currentVelocity,
                    motor.TransientPosition,
                    deltaTime);
            }

            if (playerActor.Techniques?.Leaping == true && deltaTime > 0)
            {
                Vector3 vertical = motor.CharacterUp * playerActor.Techniques.LeapSpeed(deltaTime);
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(currentVelocity, vertical, motor.CharacterUp);
            }
            else if (!_motionWarp.ShouldOverrideVerticalVelocity)
            {
                // 일반 지상 공격은 KCC 탄도를 보존한다. MatchTargetY 계열만 워프가 수직 권위를 갖는다.
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                    currentVelocity,
                    authoritativeVelocity,
                    motor.CharacterUp);
            }

            if (_inputMovementSource != null && isStableOnGround)
            {
                Vector3 input = Vector3.ProjectOnPlane(playerController.MoveInputVector, motor.CharacterUp);
                Vector3 inputRight = Vector3.Cross(input, motor.CharacterUp);
                Vector3 groundInput = Vector3.Cross(motor.GroundingStatus.GroundNormal, inputRight).normalized
                                      * Mathf.Clamp01(input.magnitude);
                if (_inputMovementSource is AttackInputMovementEvent movement && movement.walkSpeed > 0f)
                {
                    // 사격 클립의 전진 루트를 다시 더하지 않는다.
                    currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                        groundInput * (movement.walkSpeed * playerActor.MoveSpeedScale),
                        authoritativeVelocity, motor.CharacterUp);
                }
                else
                    currentVelocity += groundInput
                        * (controller.MaxRunMoveSpeed * _inputMovementSpeedMultiplier * playerActor.MoveSpeedScale);
            }
        }

        // 난무는 루트 이동을 더하지 않는다. 살아 있는 표적의 몸 앞에서 멈추고 이동 입력으로 옆을 잡는다.
        private Vector3 FlurryVelocity(float dt)
        {
            var rules = _combat.DefenseController.Rules;
            var move = Vector3.ProjectOnPlane(playerController.MoveInputVector, motor.CharacterUp);
            Vector3 velocity = move.magnitude > rules.directionThreshold ? move * rules.flurrySteer : Vector3.zero;
            var enemy = _homingTarget != null ? _homingTarget.GetComponentInParent<MonsterActor>() : null;
            if (dt <= 0 || enemy == null || !enemy.CanTakeDamage()) return velocity;
            Vector3 offset = Vector3.ProjectOnPlane(enemy.transform.position - motor.TransientPosition, motor.CharacterUp);
            float gap = offset.magnitude - (Body(enemy)?.radius ?? 0);
            if (gap > rules.flurryStand && gap < rules.flurryReach)
                velocity += offset.normalized * Mathf.Min(rules.flurryChase, (gap - rules.flurryStand) / dt);
            return velocity;
        }

        private float GetAttackSpeed()
        {
            float speed = playerActor.AbilitySystem != null
                && playerActor.AbilitySystem.TryGetAttribute(
                    global::UPlayGround.Data.Stat.Attributes.Combat.AttackSpeed,
                       current: true,
                       out float attackSpeed)
                ? Mathf.Clamp(attackSpeed, 0.1f, 5f)
                : 1f;
            return _flurrying ? speed * _combat.DefenseController.Rules.FlurrySpeed(_flurrySpent) : speed;
        }

        private void ApplyAttackSpeed()
        {
            float attackSpeed = GetAttackSpeed();
            float rate = _poseLinger.IsActive ? _poseLinger.Rate : 1f;
            if (!_hasActiveHitFired && _swing != null && _swing.approachSpeed is { length: > 0 })
            {
                float lead = _contactTime - gameActor.Animator.CurrentMotionSetTime;
                if (lead > 0f) rate = _swing.approachSpeed.Evaluate(lead);
            }
            gameActor.Animator.MotionTimelineSpeed = attackSpeed * rate;
            gameActor.Animator.Speed = attackSpeed * gameActor.LocalTimeScale;
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (playerActor.Techniques?.SteerBlade(ref currentRotation, deltaTime) == true) return;
            if (_excursion != null && playerActor.Techniques?.DartActive == true &&
                _excursionForward.sqrMagnitude > Mathf.Epsilon)
            {
                currentRotation = Quaternion.LookRotation(_excursionForward, motor.CharacterUp);
                return;
            }
            Transform target = _fangTarget != null ? _fangTarget.transform : playerActor.Techniques?.ReversalTarget;
            if (target != null)
            {
                Vector3 towards = Vector3.ProjectOnPlane(target.position - motor.TransientPosition, motor.CharacterUp);
                if (towards.sqrMagnitude > Mathf.Epsilon)
                    currentRotation = Quaternion.LookRotation(towards, motor.CharacterUp);
                return;
            }
            if (UsesActionWalk && !_combat.IsMotionWarping && _homingTarget == null &&
                TryFaceAim(ref currentRotation, deltaTime)) return;
            currentRotation *= gameActor.Animator.RootMotionStepDeltaRotation;
            if (_motionWarp.TryEvaluateRotation(currentRotation, motor.TransientPosition,
                    _combat.IsMotionWarping, _combat.WarpRemainingTime, _combat.WarpDuration,
                    _combat.WarpMinDistance, _combat.WarpMaxDistance, _combat.WarpMaxSpeed,
                    out Quaternion warpedRotation))
                currentRotation = warpedRotation;
            if (_inputMovementSource != null && _inputMovementRotationSpeed > 0f)
            {
                Vector3 direction = Vector3.ProjectOnPlane(playerController.MoveInputVector, motor.CharacterUp);
                if (direction.sqrMagnitude > 0.0001f)
                    currentRotation = Quaternion.RotateTowards(currentRotation,
                        Quaternion.LookRotation(direction, motor.CharacterUp),
                        _inputMovementRotationSpeed * deltaTime);
            }
            if (_followBlade && !_flurrying && !_combat.IsMotionWarping &&
                playerController.MoveInputVector.sqrMagnitude < .0001f)
                _combat.FollowBladeContact(ref currentRotation, motor.TransientPosition, deltaTime);
            currentRotation = currentRotation.normalized;
        }

        #endregion

    }
}
