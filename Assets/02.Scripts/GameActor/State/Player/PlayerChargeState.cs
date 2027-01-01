using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.State
{
    /// <summary>
    /// 차지 공격 상태
    ///
    /// 흐름:
    ///   1. OnEnter: chargeAttackList[0]의 UPlayGround.Gameplay.Tag.GameplayTag로 MotionSet 재생
    ///   2. MotionSet 내 첫 번째 InfiniteLoop 구간에서 차지 포즈 대기 (Stage 0)
    ///   3. InfiniteLoop 진입 시점부터 chargeRatio(0→1) 누적
    ///   4. chargeRatio가 StageThresholds[stageIndex]를 초과하면 BreakInfiniteLoop →
    ///      MotionSet이 다음 InfiniteLoop까지 자동 진행 (Stage 1, 2 ...)
    ///   5. 버튼 뗌 또는 최대 차지 도달 → ExecuteChargeAttack(stageIndex) + BreakInfiniteLoop
    ///   6. 루프 해제 후 애니메이션이 공격 구간으로 진행 → OnMotionSetCompleted → 상태 종료
    ///
    /// 취소:
    ///   - chargeInterruptActions 마스크에 포함된 입력(기본 Dodge) 시 해당 상태로 전환
    ///     (BreakInfiniteLoop는 OnExit에서 처리)
    ///   - 피격(Hit) 시 CanTransitionState → true (BreakInfiniteLoop는 OnExit에서 처리)
    /// </summary>
    public class PlayerChargeState : PlayerActorState
    {
        public override ActorStateId StateId => ActorStateId.Charge;
        protected override ActorStateTag StateTagsCore => ActorStateTag.Combat
            | (!_isFired ? ActorStateTag.CastingOrCharging : ActorStateTag.None);

        private PlayerCombat _combat;
        private PlayerEquipment _equipment;

        // 차지 시간 (InfiniteLoop 진입 후 카운트)
        private float _chargeTime;
        private float _chargeRatio;
        private float _savedTime, _drawDuration;
        private bool _swift, _releaseChant, _ram;
        private int _heardStage;
        private ParticleSystem _focus;
        private IParticleEffectService _focusPool;
        private Transform _focusSocket;
        private int _pulseFrame;

        private void StartFocus()
        {
            var draw = _combat.DrawSettings;
            if (draw == null || !draw.chargeFocus || !Services.TryGet(out _focusPool)) return;
            _focus = _focusPool.RentParticles(draw.chargeFocus, 1);
            if (!_focus) return;
            if (!gameActor.TryGetSocket(draw.fullChargeVfxSocket, out _focusSocket))
                gameActor.TryGetSocket(ActorSocketType.Center, out _focusSocket);
            _pulseFrame = -1;
            FollowFocus();
            PulseFocus();
        }

        private void FollowFocus()
        {
            if (!_focus) return;
            var draw = _combat.DrawSettings;
            var root = gameActor.transform;
            var origin = _focusSocket ? _focusSocket : root;
            _focus.transform.SetPositionAndRotation(origin.position + root.TransformDirection(draw.fullChargeVfxOffset), root.rotation);
            _focus.transform.localScale = draw.chargeFocus.transform.localScale * Mathf.Lerp(draw.initialFocusScale, 1f, _chargeRatio);
        }

        private void PulseFocus()
        {
            // 마지막 단과 완충이 같은 프레임에 들어와도 섬광은 한 번만 재생한다.
            if (!_focus || _pulseFrame == Time.frameCount) return;
            _pulseFrame = Time.frameCount;
            _focus.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _focus.Play(true);
        }

        private void StopFocus()
        {
            if (_focus) _focusPool.ReturnParticles(_focus, true);
            _focus = null;
            _focusSocket = null;
            _focusPool = null;
        }

        private void PlayStageSound(int stage)
        {
            if (stage <= _heardStage) return;
            _heardStage = stage;
            if (stage > 0) PulseFocus();
            var sounds = _combat.DrawSettings?.stageSounds;
            if (sounds != null && stage < sounds.Length && !string.IsNullOrEmpty(sounds[stage]))
                Svc.Sound?.PlaySfx(sounds[stage], gameActor.transform.position);
        }
        private float _drawnAt = float.NegativeInfinity, _safeUntil;
        private int _waitingDraw = -1;
        public override bool GrantsInvincibility => _safeUntil > 0f && gameActor.ActorTime < _safeUntil;
        internal float LoadResistance(AttackDefenseType type)
        {
            var draw = _combat?.DrawSettings;
            return draw != null && draw.CanWithstand(_armored, _isFired, type) ? draw.resistance : 0f;
        }
        private bool _armored;
        private bool _rotating, _winded;
        private float _recoverUntil;
        private bool  _isInLoop;      // InfiniteLoop 구간에 진입했는지
        private bool  _isFired;       // BreakInfiniteLoop 한 번만 호출되도록
        private bool  _releasedBeforeLoop; // 루프 진입 전에 이미 버튼을 뗐는지
        private GameplayTagHandle _superArmorTagHandle;

        private const float MaxChargeTime = 1.5f; // 풀 차지까지 걸리는 시간 (초)

        // 스테이지 전환 임계값. OnEnter에서 AbilitySetSO 기반 전투 뷰로 초기화.
        private float[] _stageThresholds = System.Array.Empty<float>();

        // 락온/소프트 타겟 (회전 보정용)
        private Transform _softRotationTarget;

        public PlayerChargeState(ActorMovementController controller) : base(controller) { }

        // 버티기로 오른 단계와 돌파 후 돌려받은 시간까지 실제 공격과 같은 기준으로 표시한다.
        internal float VisibleChargeTime => _isFired ? 0f : playerController.GetChargeHoldTime() + _savedTime;
        internal float VisibleDrawRatio => _isFired ? 0 : _chargeRatio;
        internal bool ShowingCharge => !_isFired;
        internal bool HoldsFacing => !_isFired && _combat?.DrawSettings?.holdFacing == true;
        internal bool UsesActionWalk => !_isFired && _combat?.DrawSettings is { drawWalkSpeed: > 0 };
        internal float VisibleChantCells
        {
            get
            {
                var draw = _combat.DrawSettings;
                float step = _swift ? draw.swiftCellSeconds : draw.cellSeconds;
                return step > 0 ? _chargeTime / step : 0;
            }
        }

        /// <summary>
        /// 한 단계 이상 차징 완료 여부.
        /// InfiniteLoopStageIndex >= 1 이면 첫 번째 임계값을 넘어 슈퍼아머 조건 충족.
        /// </summary>
        public override bool CanPlayHitReaction(in HitContext hit)
            => base.CanPlayHitReaction(hit) && (hit.DefenseType == AttackDefenseType.Unblockable ||
                _combat?.DrawSettings?.consumeCells != true || !(playerActor.Techniques?.ChantScale < 1f));

        public bool HasChargedAtLeastOneStage => _armored ||
            _isInLoop && gameActor != null &&
            gameActor.Animator.InfiniteLoopStageIndex >= 1;

        // 한 단계 이상 차징 중이면 Hit/Airborne/Grabbed 전환 차단 (슈퍼아머)
        // 그 외(Dodge 등)는 항상 허용
        public override bool CanTransitionState(ActorStateId fromState)
        {
            if (HasChargedAtLeastOneStage &&
                (fromState == ActorStateId.Hit || fromState == ActorStateId.Airborne || fromState == ActorStateId.Grabbed))
                return false;
            return true;
        }

        public override void OnEnter(GameActorState fromState)
        {
            base.OnEnter(fromState);

            // 차지 중 FootIK를 끄지 않는다. IK on/off 전환이 발 스냅 원인. (PlayerAttackState 참고)

            _combat             = playerActor.GetCombat();
            _equipment          = playerActor.GetPlayerEquipment();
            _equipment?.SetMainWeaponDrawn(true);
            _chargeTime         = 0f;
            _winded = false;
            _recoverUntil = 0;
            _rotating = playerActor.Techniques?.UsesRotation == true;
            _armored = false;
            _drawnAt = float.NegativeInfinity;
            _waitingDraw = -1;
            _safeUntil = 0;
            _drawDuration = 0;
            _savedTime = playerActor.Techniques?.StartDraw(_combat.DrawSettings?.readySeconds ?? 0, out _drawDuration) ?? 0;
            // 연계가 열리기 전에는 시위를 당길 수 없다. 짧게 눌렀는지는 입력에서 이미 판별했다.
            if (_drawDuration > 0 && fromState is PlayerAttackState)
                _savedTime -= Mathf.Max(0f, playerController.GetChargeHoldTime() - _combat.DrawSettings.stanceSeconds);
            if (_combat.DrawSettings?.armorAfter > 0 && playerActor.Techniques != null)
                // 상태 전환 프레임의 입력 사본에는 돌파 전부터 누른 시간이 남아 있을 수 있다.
                _savedTime = playerActor.Techniques.ResumeLoad(_combat.DrawSettings.stanceSeconds);
            _swift = _combat.DrawSettings?.consumeCells == true && playerActor.Techniques?.StartChant() == true;
            _heardStage = -1;
            PlayStageSound(0);
            _releaseChant = _ram = false;
            _chargeRatio        = 0f;
            _isInLoop           = false;
            _isFired            = false;
            _releasedBeforeLoop = false;
            _superArmorTagHandle = default;
            _stageThresholds    = _combat.GetChargeStageThresholds();


            // chargeAttackList[0]의 UPlayGround.Gameplay.Tag.GameplayTag로 애니메이션 재생
            // 해당 애니메이션에는 반드시 InfiniteLoop LoopEvent가 포함되어야 함
            var attackData = _combat.GetFirstChargeAttackMotion();
            if (attackData == default)
            {
                ExitToIdle();
                return;
            }

            if (_rotating && !playerActor.Techniques.BeginRotation(_combat.StanceAttack))
            {
                ExitToIdle();
                return;
            }
            var animState = gameActor.Animator.PlayMotion(
                attackData, _combat.ChargeMotionKey, 0.15f);
            if (animState == null)
            {
                ExitToIdle();
                return;
            }

            gameActor.Animator.OnMotionSetCompleted += OnAttackAnimEnd;
            StartFocus();

            // 소프트 회전 타겟 등록
            _softRotationTarget = CameraManager.Instance.GetLockOnTarget();
        }

        public override void OnExit(GameActorState toState)
        {
            StopFocus();
            // 진입 시 끄지 않으므로 다시 켤 필요 없음.

            if (_rotating) playerActor.Techniques?.EndRotation(toState?.StateId == ActorStateId.Attack);
            gameActor.Animator.OnMotionSetCompleted -= OnAttackAnimEnd;

            // 피격 등 강제 전환 시 남은 모든 InfiniteLoop 차단
            gameActor.Animator.BreakAllInfiniteLoops();

            _combat.SetEnableCollision(false);
            _combat.ClearHitTargets();

            _softRotationTarget = null;
            playerActor.Techniques?.StopHaul();
            if (_superArmorTagHandle.IsValid)
                gameActor.Tags?.RemoveTag(_superArmorTagHandle);
            _superArmorTagHandle = default;
            base.OnExit(toState);
        }

        public override void UpdateState(float deltaTime)
        {
            FollowFocus();
            // ── 취소: 데이터(chargeInterruptActions) + 캔슬 윈도우(콜리전 비활성)로 제어 ──
            // 차지 루프는 콜리전이 강제 비활성이라 윈도우가 열려 회피 캔슬이 유지되고,
            // 발동 스윙(콜리전 활성) 중에는 캔슬되지 않는다.
            if (_rotating)
            {
                if (_recoverUntil > 0)
                {
                    if (gameActor.ActorTime >= _recoverUntil) ExitToIdle();
                    return;
                }
                if (_isFired) return;
                var spin = playerActor.Techniques;
                if (spin == null || !spin.Rotating) { ExitToIdle(); return; }
                _winded = spin.Breath <= 0;
                if (!_winded && PlayerInterruptResolver.TryInterrupt(playerController, _combat.GetChargeInterruptActions())) return;
                if (_winded || !playerController.IsChargeAttackHeld())
                {
                    if (!_winded && spin.RotationLevel == 0)
                    {
                        spin.EndRotation();
                        if (!PlayerAttackState.TryEnter(playerController, PlayerInterruptAction.HeavyAttack)) ExitToIdle();
                        return;
                    }
                    int stage = spin.EndRotation() - 1;
                    _chargeRatio = stage * 0.5f;
                    Release(stage, false);
                }
                return;
            }
            if (_combat.IsCancelWindowOpen
                && PlayerInterruptResolver.TryInterrupt(playerController, _combat.GetChargeInterruptActions()))
                return;

            // IsChargeAttackHeld: 버튼을 현재 누르고 있는지 (threshold 초과 여부 포함)
            // 버튼을 뗀 순간부터 false가 되므로 1프레임 플래그보다 신뢰성 높음
            bool isHeld = playerController.IsChargeAttackHeld();

            var draw = _combat.DrawSettings;
            if (draw?.stance != null)
            {
                if (_isFired) return;
                if (_waitingDraw >= 0)
                {
                    float remaining = draw.riposteWindow - (gameActor.ActorTime - _drawnAt);
                    if (playerActor.Techniques?.ShouldHoldDraw(draw.riposteRange, remaining) == true) return;
                    Release(_waitingDraw, false);
                    return;
                }
                if (draw.consumeShield && isHeld && playerController.HasGuardInput())
                {
                    int power = _combat.DefenseController.SpendShieldPower();
                    if (power > 0)
                    {
                        _ram = true;
                        Release(_combat.DefenseController.Rules.maxPower + power - 1, false);
                        playerActor.CancelHeldHeavyAttack();
                        return;
                    }
                }
                float held = playerController.GetChargeHoldTime() + _savedTime;
                if (!draw.consumeCells && draw.stageSounds is { Length: > 1 })
                {
                    int filled = 0;
                    while (filled < draw.stageThresholds.Count && held >= draw.stageThresholds[filled]) filled++;
                    PlayStageSound(filled);
                }
                if (draw.armorAfter > 0 && playerActor.Techniques != null &&
                    PlayerAttackState.TryKeepCharge(playerController, playerActor, draw.CompletedLoad(held)))
                    return;
                float previous = _chargeRatio;
                _chargeRatio = _drawDuration > 0
                    ? Mathf.Clamp01(1f - (draw.readySeconds - held) / _drawDuration)
                    : draw.DrawProgress(held);
                if (previous < 1 && _chargeRatio >= 1) PlayFullChargeVfx();
                if (!_armored && ((draw.armorAfter > 0 && held >= draw.armorAfter) || playerActor.Techniques?.Braced == true))
                {
                    _armored = true;
                    _superArmorTagHandle = gameActor.Tags.AddTag(GameplayTags.State_SuperArmor,
                        new GameplayTagSource("PlayerChargeState", 0));
                }
                _isInLoop = gameActor.Animator.IsInfiniteLooping;
                int poured = 0;
                if (draw.consumeCells)
                {
                    // 첫 별을 모으는 도중 손을 떼면 그 별까지만 모은다.
                    _releaseChant |= !isHeld;
                    int available = playerActor.Techniques?.Cells ?? 0;
                    float step = _swift ? draw.swiftCellSeconds : draw.cellSeconds;
                    float scale = playerActor.Techniques?.ChantScale ?? 1f;
                    float elapsed = _chargeTime += deltaTime / scale;
                    poured = draw.PouredCells(draw.stanceSeconds + elapsed, _swift, available);
                    PlayStageSound(poured);
                    if (available > 0 && poured == 0) return;
                    isHeld = available > 0 && !_releaseChant &&
                        (poured < available || elapsed < step * available + draw.fullHoldSeconds);
                    if (isHeld) return;
                    playerActor.CancelHeldHeavyAttack();
                }
                if ((draw.armorAfter > 0 || _drawDuration > 0) && draw.fullHoldSeconds > 0 &&
                    held > draw.readySeconds + draw.fullHoldSeconds)
                {
                    isHeld = false;
                    playerActor.CancelHeldHeavyAttack();
                }
                if (!isHeld)
                {
                    int stage = draw.SelectStage(held, out bool exact);
                    if (draw.consumeCells)
                        stage = playerActor.Techniques?.Pour(poured) ?? 0;
                    if (draw.consumeFervor)
                    {
                        stage = playerActor.Techniques.LoadFervor(_chargeRatio >= 1f);
                        _armored = true;
                        if (!_superArmorTagHandle.IsValid)
                            _superArmorTagHandle = gameActor.Tags.AddTag(GameplayTags.State_SuperArmor,
                                new GameplayTagSource("PlayerChargeState", 0));
                    }
                    if (draw.consumeShield)
                        stage = Mathf.Max(0, _combat.DefenseController.SpendShieldPower() - 1);
                    if (draw.riposteWindow > 0)
                    {
                        _drawnAt = gameActor.ActorTime;
                        if (playerActor.Techniques?.ShouldHoldDraw(draw.riposteRange, draw.riposteWindow) == true)
                        {
                            _waitingDraw = stage;
                            return;
                        }
                    }
                    Release(stage, exact);
                }
                return;
            }

            // 발도는 원본 클립의 루프 도달 시각과 입력 시각이 다르다.
            // 일찍 놓은 뒤 다시 눌러도 첫 해제 시점에 확정한 준비도를 유지한다.
            if (draw != null && !_isFired && !_releasedBeforeLoop)
            {
                float previous = _chargeRatio;
                _chargeRatio = draw.DrawProgress(playerController.GetChargeHoldTime());
                if (previous < 1f && _chargeRatio >= 1f) PlayFullChargeVfx();
            }

            // ── 루프 진입 전에 버튼을 이미 뗐다면 기록 ────────────────
            if (!_isInLoop && !isHeld)
                _releasedBeforeLoop = true;

            // ── InfiniteLoop 진입 감지 ──────────────────────────────────
            if (!_isInLoop && gameActor.Animator.IsInfiniteLooping)
            {
                _isInLoop   = true;
                _chargeTime = 0f;

                // 루프 도달 전에 이미 뗐으면 최소 차지로 즉시 발동
                if (_releasedBeforeLoop)
                {
                    FireChargeAttack();
                    return;
                }
            }

            // ── 루프 대기 중 충돌 강제 비활성화 (BeginCollision 이벤트 오발 방지) ──
            if (_isInLoop && !_isFired)
                _combat.SetEnableCollision(false);

            // ── 차지 비율 누적 및 발동 ──────────────────────────────────
            if (_isInLoop && !_isFired)
            {
                if (draw != null)
                {
                    if (!isHeld) FireChargeAttack();
                    return;
                }

                // InfiniteLoop 안에서만 차지 시간 누적
                // 루프 간 이동 구간(애니메이션 전환 중)에서는 누적하지 않아
                // 루프 도달 전에 _chargeRatio >= 1.0f 로 조기 발동되는 문제 방지
                if (gameActor.Animator.IsInfiniteLooping)
                {
                    _chargeTime  += deltaTime;
                    _chargeRatio  = Mathf.Clamp01(_chargeTime / MaxChargeTime);

                    // ── 스테이지 전환: 홀드 중 임계값 도달 시 다음 InfiniteLoop로 진행 ──
                    int stageIndex = gameActor.Animator.InfiniteLoopStageIndex;
                    if (stageIndex >= 1 && !_superArmorTagHandle.IsValid)
                    {
                        _superArmorTagHandle = gameActor.Tags.AddTag(
                            GameplayTags.State_SuperArmor,
                            new GameplayTagSource("PlayerChargeState", 0));
                    }
                    if (isHeld
                        && stageIndex < _stageThresholds.Length
                        && _chargeRatio >= _stageThresholds[stageIndex])
                    {
                        gameActor.Animator.BreakInfiniteLoop();
                        return;
                    }

                    // 풀 차지 자동 발동 (루프 안에서만)
                    if (_chargeRatio >= 1.0f)
                    {
                        PlayFullChargeVfx();
                        FireChargeAttack();
                        return;
                    }
                }

                // 버튼을 뗐을 때는 루프 여부 무관하게 발동
                if (!isHeld)
                {
                    FireChargeAttack();
                }
            }
        }

        private void PlayFullChargeVfx()
        {
            if (_focus)
            {
                FollowFocus();
                PulseFocus();
                return;
            }
            var (key, socket, offset) = _combat.GetFullChargeVfxData();
            if (string.IsNullOrEmpty(key)) return;

            Vector3 pos = gameActor.TryGetSocket(socket, out Transform socketTM)
                ? socketTM.position + offset
                : gameActor.transform.position + offset;
            
            ActorSvc.Objects.ShowFX(key, pos, gameActor.transform.rotation);
        }

        internal bool TryRiposte(in CombatResult incoming)
        {
            if (incoming.Hit.DefenseType == AttackDefenseType.Unblockable &&
                _combat.DrawSettings?.armorAfter > 0 && !_isFired)
            {
                _armored = false;
                if (_superArmorTagHandle.IsValid) gameActor.Tags?.RemoveTag(_superArmorTagHandle);
                _superArmorTagHandle = default;
            }
            if (incoming.Hit.DefenseType == AttackDefenseType.Unblockable ||
                incoming.DefenseOutcome == DefenseOutcome.Invincible ||
                incoming.DefenseOutcome == DefenseOutcome.PerfectDodge) return false;
            var draw = _combat.DrawSettings;
            if (draw != null && draw.CanWithstand(_armored, _isFired, incoming.Hit.DefenseType) &&
                incoming.DamageApplied && incoming.FinalDamage > 0f)
            {
                float elapsed = playerController.GetChargeHoldTime() + _savedTime;
                _savedTime += draw.CompletedLoad(elapsed, true) - elapsed;
            }
            if (draw == null || !draw.CanAnswer(gameActor.ActorTime - _drawnAt,
                    incoming.Hit.DefenseType != AttackDefenseType.Unblockable) || incoming.Hit.Damage <= 0f)
                return false;
            _drawnAt = float.NegativeInfinity;
            if (!Release(draw.stages.Count - 1, false)) return false;
            _safeUntil = gameActor.ActorTime + draw.riposteSafe;
            var attributes = playerActor.AbilitySystem.Attributes;
            attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Resource.BladeEnergy,
                attributes.GetCurrent(global::UPlayGround.Data.Stat.Attributes.Resource.MaxBladeEnergy));
            if (incoming.Attacker is MonsterActor attacker)
            {
                _softRotationTarget = attacker.transform;
                if (!incoming.Hit.IsProjectile)
                {
                    if (attacker.Grade == MonsterActorGrade.Boss)
                        attacker.ReceiveBossParry(playerActor, _combat.DefenseController.Rules);
                    else if (incoming.Hit.DefenseType == AttackDefenseType.Parryable) attacker.OnParried();
                }
            }
            return true;
        }

        private bool Release(int index, bool exact)
        {
            StopFocus();
            bool replacing = _isFired;
            _waitingDraw = -1;
            _isFired = true;
            gameActor.Animator.BreakAllInfiniteLoops();
            _combat.SetEnableCollision(false);
            _combat.ClearHitTargets();
            var attack = _combat.ExecuteChargeAttack(index, _chargeRatio, replacing);
            if (attack?.motionAsset == null)
            {
                ExitToIdle();
                return false;
            }
            if (_winded)
            {
                float scale = _combat.DefenseController.Rules.rotation.weak;
                attack.damage *= scale;
                attack.damageMultiplier *= scale;
            }
            if (index == 0 && _drawDuration > 0)
            {
                float scale = _combat.DrawSettings.PartialDamage(_chargeRatio);
                attack.damageMultiplier *= scale;
                attack.damage *= scale;
            }
            if (exact)
            {
                attack.preciseInput = true;
                attack.damage *= _combat.DrawSettings.flashDamage;
                attack.breakDamage *= _combat.DrawSettings.flashBreak;
                attack.damageMultiplier *= _combat.DrawSettings.flashDamage;
                attack.breakDamageMultiplier *= _combat.DrawSettings.flashBreak;
            }
            var state = gameActor.Animator.PlayMotion(attack.motionAsset, attack.ResolvedMotionKey, 0.05f);
            if (state == null)
            {
                ExitToIdle();
                return false;
            }
            return true;
        }

        private void FireChargeAttack()
        {
            if (_isFired) return;
            StopFocus();
            _isFired = true;

            // 현재 InfiniteLoop 단계로 공격 데이터 확정
            int stageIndex = gameActor.Animator.InfiniteLoopStageIndex;
            var attackData = _combat.ExecuteChargeAttack(stageIndex, _chargeRatio);
            _combat.ClearHitTargets();

            // 락온 없을 때: 발동 후 방향 보정을 위한 소프트 타겟 확보
            // → UpdateRotation의 _softRotationTarget 추적이 이어지도록
            if (CameraManager.Instance.GetLockOnTarget() == null && attackData != null)
            {
                _softRotationTarget = _combat.FindNormalAttackFacingTarget();
            }

            // 현재 및 이후의 모든 InfiniteLoop 차단 → 애니메이션이 공격 구간으로 진행
            gameActor.Animator.BreakAllInfiniteLoops();

            // 히트 판정은 애니메이션 이벤트(BeginCollision)에서 활성화됨
        }

        private void OnAttackAnimEnd()
        {
            // 저프레임에서 자세 루프의 끝을 한 프레임에 넘더라도 해제 신호는 상태가 받는다.
            if (!_isFired && _combat.DrawSettings?.stance != null) return;
            _combat.SetEnableCollision(false);
            _combat.ClearHitTargets();
            if (_winded)
            {
                _recoverUntil = gameActor.ActorTime + _combat.DefenseController.Rules.rotation.tired;
                return;
            }
            ExitToIdle();
        }

        private void ExitToIdle()
        {
            _combat.ResetCombo();
            if (playerController.HasMoveInput())
                controller.TransitionToState(ActorStateId.GroundMove);
            else
                controller.TransitionToState(ActorStateId.Idle);
        }

        public override void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            if (_rotating && (!_isFired || _recoverUntil > 0))
            {
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                    playerActor.Techniques?.SpinVelocity ?? Vector3.zero, currentVelocity, motor.CharacterUp);
                return;
            }
            if (_isFired && (_ram || _combat.DrawSettings?.consumeFervor == true))
            {
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                    playerActor.Techniques.HaulVelocity, currentVelocity, motor.CharacterUp);
                return;
            }
            if (!_isFired && _combat.DrawSettings is { drawWalkSpeed: > 0 } draw)
            {
                currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                    Vector3.ClampMagnitude(playerController.MoveInputVector, 1f) * draw.drawWalkSpeed,
                    currentVelocity, motor.CharacterUp);
                return;
            }
            // InfiniteLoop 중(차지 대기)에는 제자리 고정
            // 루프 해제 후(실제 공격)에는 루트모션 적용
            if (_isInLoop && !_isFired)
            {
                currentVelocity = Vector3.zero;
                return;
            }

            currentVelocity = ActorVelocityUtility.ReplacePlanarPreserveVertical(
                gameActor.Animator.GetRootMotionStepVelocity(deltaTime),
                currentVelocity,
                motor.CharacterUp);
        }

        public override void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            if (_isFired && (_ram || _combat.DrawSettings?.consumeFervor == true)) return;
            if ((_rotating && !_isFired) || HoldsFacing) return;
            // 시위를 놓은 뒤 화살이 떠나기 전에 이동 방향으로 몸을 돌리지 않는다.
            if (_combat.DrawSettings is { drawWalkSpeed: > 0 } && TryFaceAim(ref currentRotation, deltaTime)) return;
            Transform rotTarget = CameraManager.Instance.GetLockOnTarget() ?? _softRotationTarget;

            if (rotTarget != null)
            {
                Vector3 dir = rotTarget.position - gameActor.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
                    currentRotation = Quaternion.Slerp(currentRotation, targetRot, deltaTime * 10f);
                    currentRotation = currentRotation.normalized;
                }
                return;
            }

            Vector3 moveInput = playerController.MoveInputVector;
            if (moveInput.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveInput.normalized);
                currentRotation = Quaternion.Slerp(currentRotation, targetRot, deltaTime * 8f);
                currentRotation = currentRotation.normalized;
            }
        }

        /// <summary> 현재 차지 비율 (0~1). UI 게이지 등에 활용 가능 </summary>
        public float ChargeRatio => _chargeRatio;
    }
}
