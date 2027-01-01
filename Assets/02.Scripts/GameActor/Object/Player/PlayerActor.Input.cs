using System;
using UPlayGround.Core.Input;
using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Event;
using UPlayGround.Data.Stat;
using UPlayGround.MovementController;
using UPlayGround.Input;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.Combat;
using UPlayGround.State;
using UPlayGround.UI;
using Random = UnityEngine.Random;
using UPlayGround.AI.CombatDecision;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround
{
    // Input 처리
    public partial class PlayerActor : GameActor, IDamageable
    {
        private bool _isInputRegistered;
        private IInputService _registeredInputService;

        private void RegisterInputEvents()
        {
            if (_isInputRegistered) return;

            // 씬 오브젝트의 OnEnable은 GameManager의 비동기 초기화보다 먼저 호출될 수 있다.
            // 이 경우 한 번 실패한 등록을 Update에서 재시도할 수 있도록 상태를 유지한다.
            if (!Services.TryGet<IInputService>(out var I))
                return;

            _cachedInputManager = I;
            _registeredInputService = I;
            _isInputRegistered = true;

            InputLayer layer = InputLayer.Level_0;

            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Move,        OnInputMove,             OnInputMove,                 OnInputMove,             null,             OnMoveCanceled,  layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Jump,        null,                    OnInputPerformedJump,        null,                    null,             null,            layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SuperJump, null, OnInputPerformedSuperJump, null, null, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.BreakLink, null, OnInputPerformedBreakLink, null, null, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Walk,        null,                    OnInputPerformedWalk,        null, CanInputGlidingRestrictedAction, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Crouching,   null,                    OnInputPerformedCrouching,   null, CanInputGlidingRestrictedAction, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Dodge,       null,                    OnInputPerformedDodge,       null, CanInputGlidingRestrictedAction, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Dash, null, OnInputPerformedDash,
                OnInputCanceledDash, null, CancelGlidingBoostInput, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Attack,      null,                    OnInputPerformedAttack,      null, CanInputGlidingRestrictedAction, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.HeavyAttack, OnHeavyAttackStarted,    null,                        OnHeavyAttackCanceled, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility, OnInputStartedSkill_1, OnInputPerformedSkill_1, OnInputCanceledSkill_1, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility2, OnInputStartedSkill_4, OnInputPerformedSkill_4, OnInputCanceledSkill_4, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility3, OnInputStartedSkill_5, OnInputPerformedSkill_5, OnInputCanceledSkill_5, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility4, OnInputStartedSkill_6, OnInputPerformedSkill_6, OnInputCanceledSkill_6, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillUltimate, OnInputStartedSkill_2, OnInputPerformedSkill_2, OnInputCanceledSkill_2, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.ElementBuff, OnInputStartedElementalImbue, OnInputPerformedElementalImbue, OnInputCanceledElementalImbue, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Equip,       null,                    OnInputPerformedEquipWeapon, null, CanInputGlidingRestrictedAction, null, layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Interact,    null,                    OnInputPerformedInteraction, null,                    CanInputInteract, null,            layer);
            I.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Guard,       OnInputStartedGuard,     null,                        OnInputFinishedGuard, CanInputGlidingRestrictedAction, CancelHeldInputState, layer);
        }

        private void UnRegisterInputEvents()
        {
            if (!_isInputRegistered) return;
            _isInputRegistered = false;

            // 등록 당시의 인스턴스에서 해제해야 서비스 레지스트리 정리 순서와 무관하게
            // 콜백이 남지 않는다.
            var I = _registeredInputService;
            _registeredInputService = null;
            if (I == null)
                return;

            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Move,        OnInputMove,             OnInputMove,                 OnInputMove);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Jump,        null,                    OnInputPerformedJump,        null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SuperJump, null, OnInputPerformedSuperJump, null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.BreakLink, null, OnInputPerformedBreakLink, null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Walk,        null,                    OnInputPerformedWalk,        null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Crouching,   null,                    OnInputPerformedCrouching,   null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Dodge,       null,                    OnInputPerformedDodge,       null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Dash, null, OnInputPerformedDash, OnInputCanceledDash);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Attack,      null,                    OnInputPerformedAttack,      null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.HeavyAttack, OnHeavyAttackStarted,    null,                        OnHeavyAttackCanceled);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility, OnInputStartedSkill_1, OnInputPerformedSkill_1, OnInputCanceledSkill_1);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility2, OnInputStartedSkill_4, OnInputPerformedSkill_4, OnInputCanceledSkill_4);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility3, OnInputStartedSkill_5, OnInputPerformedSkill_5, OnInputCanceledSkill_5);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillAbility4, OnInputStartedSkill_6, OnInputPerformedSkill_6, OnInputCanceledSkill_6);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.SkillUltimate, OnInputStartedSkill_2, OnInputPerformedSkill_2, OnInputCanceledSkill_2);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.ElementBuff, OnInputStartedElementalImbue, OnInputPerformedElementalImbue, OnInputCanceledElementalImbue);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Equip,       null,                    OnInputPerformedEquipWeapon, null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Interact,    null,                    OnInputPerformedInteraction, null);
            I.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.Guard,       OnInputStartedGuard,     null,                        OnInputFinishedGuard);
        }

        #region Input Callbacks

        private void OnInputMove(InputAction.CallbackContext obj)         => _currentMoveInput = obj.ReadValue<Vector2>();
        private void OnMoveCanceled()                                      { _currentMoveInput = Vector2.zero; PlayerMovementPlayerController.ClearMoveInput(); }
        private void OnInputPerformedJump(InputAction.CallbackContext obj)
        {
            if (PlayerMovementPlayerController?.IsTraversing == true)
            {
                PlayerMovementPlayerController.ReleaseGlider();
                return;
            }
            _jumpInputCondition = InputCondition.Pressed;
        }
        private void OnInputPerformedCrouching(InputAction.CallbackContext obj)
            => _crouchInputCondition = _crouchInputCondition == InputCondition.Pressed ? InputCondition.None : InputCondition.Pressed;
        private void OnInputPerformedDodge(InputAction.CallbackContext obj)        => _dodgeInputCondition        = InputCondition.Pressed;
        private void OnInputPerformedDash(InputAction.CallbackContext obj)
        {
            if (MovementController.CurrentState is PlayerSuperJumpGlidingState gliding)
            {
                gliding.RequestBoost(true);
                return;
            }
            _dashInputCondition = InputCondition.Pressed;
        }

        private void OnInputCanceledDash(InputAction.CallbackContext obj) => CancelGlidingBoostInput();

        private void CancelGlidingBoostInput()
        {
            if (MovementController?.CurrentState is PlayerSuperJumpGlidingState gliding)
                gliding.RequestBoost(false);
        }
        private void OnInputPerformedWalk(InputAction.CallbackContext obj)
            => MoveAnimType = MoveAnimType == BaseMoveAnimType.Walk ? BaseMoveAnimType.Run : BaseMoveAnimType.Walk;
        private float _heavyPressedAt;

        /// <summary>회피 전 누르고 있던 강공격을 복귀 시 새로 누른 입력으로 해석하지 않는다.</summary>
        internal void CancelHeldHeavyAttack()
        {
            _chargeAttackHeld = false;
            _chargeHoldTime = 0f;
            _heavyInputCondition = InputCondition.None;
        }

        private bool _shieldHeavy;
        internal float HeavyPressedAt => _heavyPressedAt;
        internal bool HoldingHeavy => _chargeAttackHeld;
        private UnityEngine.InputSystem.Controls.ButtonControl _rotationButton;
        private bool _rotationChord;

        // 조합 입력이 원래 액션을 취소해도 실제 누른 버튼을 놓을 때까지 강공격을 유지한다.
        private void UpdateRotationChord()
        {
            if (!_rotationChord) return;
            if (_chargeAttackHeld && _rotationButton.device.added && _rotationButton.isPressed) return;
            _rotationChord = false;
            _rotationButton = null;
            _chargeAttackHeld = false;
        }

        // 돌파 중에도 강공격을 누른 채라면 자세 진입 시간부터 다시 센다.
        internal void ResumeHeldCharge()
        {
            if (_chargeAttackHeld) _chargeHoldTime = ChargeThreshold;
        }

        private void OnHeavyAttackStarted(InputAction.CallbackContext obj) =>
            StartHeldHeavy(obj.control as UnityEngine.InputSystem.Controls.ButtonControl);

        private void StartHeldHeavy(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            _rotationChord = false;
            _rotationButton = Techniques?.UsesRotation == true ? button : null;
            _heavyPressedAt = Time.unscaledTime;
            _chargeHoldTime   = 0f;
            _chargeAttackHeld = true;
            _shieldHeavy = Techniques?.StartShieldHeavy() == true;
            if (Techniques?.UsesStep == true || Techniques?.UsesThrust == true || _shieldHeavy)
            {
                InputMgr.InputBuffer.AddInput(PlayerAction.HeavyAttack,
                    bufferTime: PlayerInputBufferPolicy.GetDuration(PlayerAction.HeavyAttack),
                    replaceExisting: true, physicalTime: _heavyPressedAt);
                _heavyInputCondition = InputCondition.Pressed;
            }
        }

        private void OnHeavyAttackCanceled(InputAction.CallbackContext obj)
        {
            if (_chargeAttackHeld && Techniques?.Rotating == true && _rotationButton != null &&
                _rotationButton.device.added && _rotationButton.isPressed)
            {
                _rotationChord = true;
                return;
            }
            _rotationChord = false;
            _rotationButton = null;
            if (_shieldHeavy) Techniques?.ReleaseDrop();
            if (!_shieldHeavy && _chargeAttackHeld && Techniques?.NeedsHeavyRelease != true && Techniques?.UsesStep != true && Techniques?.UsesThrust != true && (_chargeHoldTime < ChargeThreshold || Techniques?.CannotCharge == true))
            {
                // 짧은 누름은 이 릴리스에서 처음이자 한 번만 일반 강공격으로 확정한다.
                InputMgr.InputBuffer.AddInput(
                    PlayerAction.HeavyAttack,
                    bufferTime: PlayerInputBufferPolicy.GetDuration(PlayerAction.HeavyAttack),
                    replaceExisting: true, physicalTime: _heavyPressedAt);
                _heavyInputCondition = InputCondition.Pressed;
            }
            _chargeAttackHeld = false;
        }
        // 연타 중에는 새로 누른 약공격과 이미 발사한 입력을 구분한다.
        internal float LightPressedAt { get; private set; }
        internal bool HoldingLight => IsInputActionHeld(PlayerAction.Attack);
        private void OnInputPerformedAttack(InputAction.CallbackContext obj)
        {
            if (!IsAlive()) return;
            LightPressedAt = ActorTime;
            Techniques?.RequestPincer();
            _attackInputCondition = InputCondition.Pressed;
        }
        private void OnInputPerformedEquipWeapon(InputAction.CallbackContext obj)  => _equipInputCondition    = InputCondition.Pressed;
        private void OnInputStartedSkill_4(InputAction.CallbackContext obj) => SetSkillHeld((int)PlayerSkillSlot.Skill2, true);
        private void OnInputPerformedSkill_4(InputAction.CallbackContext obj) => PressEquippedSkill((int)PlayerSkillSlot.Skill2);
        private void OnInputCanceledSkill_4(InputAction.CallbackContext obj) => SetSkillReleased((int)PlayerSkillSlot.Skill2);
        private void OnInputStartedSkill_5(InputAction.CallbackContext obj) => SetSkillHeld((int)PlayerSkillSlot.Skill3, true);
        private void OnInputPerformedSkill_5(InputAction.CallbackContext obj) => PressEquippedSkill((int)PlayerSkillSlot.Skill3);
        private void OnInputCanceledSkill_5(InputAction.CallbackContext obj) => SetSkillReleased((int)PlayerSkillSlot.Skill3);
        private void OnInputStartedSkill_6(InputAction.CallbackContext obj) => SetSkillHeld((int)PlayerSkillSlot.Skill4, true);
        private void OnInputPerformedSkill_6(InputAction.CallbackContext obj) => PressEquippedSkill((int)PlayerSkillSlot.Skill4);
        private void OnInputCanceledSkill_6(InputAction.CallbackContext obj) => SetSkillReleased((int)PlayerSkillSlot.Skill4);
        private void OnInputStartedSkill_1(InputAction.CallbackContext obj) => SetSkillHeld(0, true);
        private void OnInputPerformedSkill_1(InputAction.CallbackContext obj) => PressEquippedSkill(0);
        private void OnInputCanceledSkill_1(InputAction.CallbackContext obj) => SetSkillReleased(0);
        private void OnInputStartedSkill_2(InputAction.CallbackContext obj)
        {
            if (!UltimateChainActive) SetSkillHeld(1, true);
        }

        /// <summary>연쇄 중에는 새로 누른 궁극기 입력만 파티에 전달한다.</summary>
        public event Action UltimateFollowupPressed;
        public bool UltimateChainActive { get; private set; }
        public float UltimateWindowRemaining { get; set; }
        public int UltimateWindowCount { get; set; }
        /// <summary>연쇄 대기 중 누르면 합류할 동료의 얼굴. 대기 밖에서는 비어 있다.</summary>
        public Sprite UltimateChainNextFace { get; set; }

        public void SetUltimateChainActive(bool active)
        {
            UltimateChainNextFace = null;
            // 연쇄 호출은 한 번의 누름이다. 키를 뗄 때 다음 모션의 대기 입력을 지우지 않는다.
            _skillInputHeld[(int)PlayerSkillSlot.Ultimate] = false;
            _skillInputCondition[(int)PlayerSkillSlot.Ultimate] = InputCondition.None;
            UltimateChainActive = active;
            UltimateWindowCount = 0;
            UltimateWindowRemaining = 0f;
        }

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        // 빌드 촬영도 실제 입력과 같은 연계 허용 시간과 강공격 버퍼를 거친다.
        public void FilmUltimatePress() => OnInputPerformedSkill_2(default);
        /// <summary>촬영 기록에서 방벽의 실제 생성과 해제 시점을 구분한다.</summary>
        public float FilmWard => Techniques?.WardCapacity ?? 0f;

        /// <summary>회복 효과가 지속 중인지 촬영 기록에 제공한다.</summary>
        public bool FilmRegenerating => Techniques?.Regenerating == true;

        /// <summary>강화 기술이 유지되는 동안의 경직 저항과 공격 배율을 읽는다.</summary>
        public (bool braced, float scale) FilmEffects => (Techniques?.Braced == true, Techniques?.DamageScale ?? 1f);

        /// <summary>회복 시연 직전과 복원 시점에만 현재 체력과 HUD를 함께 맞춘다.</summary>
        public void SetFilmHealth(float health)
        {
            _currentHealth = Mathf.Clamp(health, 1f, _maxHealth);
            OnHpChanged?.Invoke(_currentHealth, _maxHealth);
        }

        public void FilmHeavyPress(bool held)
        {
            if (held) StartHeldHeavy(null);
            else OnHeavyAttackCanceled(default);
        }
#endif

        private void OnInputPerformedSkill_2(InputAction.CallbackContext obj)
        {
            if (!UltimateChainActive) RequestPartyUltimate();
            else if (UltimateWindowRemaining > 0f && Time.timeScale > 0f)
                UltimateFollowupPressed?.Invoke();
        }

        /// <summary>수동 시전과 연속 시전 모두 현재 캐릭터의 시퀀스 또는 궁극기 슬롯을 사용한다.</summary>
        public bool RequestPartyUltimate()
        {
            var combat = GetCombat();
            if (combat == null || combat.IsUltimatePlaying) return false;
            var status = combat.RequestUltimate();
            if (status != UltimateRequestStatus.NotConfigured)
                return status == UltimateRequestStatus.Started;
            _skillInputCondition[(int)PlayerSkillSlot.Ultimate] = InputCondition.Pressed;
            return true;
        }
        private void OnInputCanceledSkill_2(InputAction.CallbackContext obj)
        {
            if (!UltimateChainActive) SetSkillReleased(1);
        }
        private void OnInputStartedElementalImbue(InputAction.CallbackContext obj)
            => SetSkillHeld((int)PlayerSkillSlot.ElementalImbue, true);
        private void OnInputPerformedElementalImbue(InputAction.CallbackContext obj)
            => _skillInputCondition[(int)PlayerSkillSlot.ElementalImbue] = InputCondition.Pressed;
        private void OnInputCanceledElementalImbue(InputAction.CallbackContext obj)
            => SetSkillReleased((int)PlayerSkillSlot.ElementalImbue);

        private void PressEquippedSkill(int slot)
        {
            if (Techniques != null && !UltimateChainActive)
            {
                var skill = Svc.Party?.ResolveSkill(CharacterType, Abilities.AbilitySet, (PlayerSkillSlot)slot);
                if (Techniques.TryRecast(skill?.abilityId))
                {
                    SetSkillHeld(slot, false);
                    _skillInputCondition[slot] = InputCondition.None;
                    return;
                }
            }
            _skillInputCondition[slot] = InputCondition.Pressed;
        }

        internal bool HoldingSkill(int slot) => (uint)slot < (uint)_skillInputHeld.Count && _skillInputHeld[slot];

        private void SetSkillHeld(int slot, bool held)
        {
            if ((uint)slot >= (uint)_skillInputHeld.Count)
                return;
            _skillInputHeld[slot] = held;
        }

        private void SetSkillReleased(int slot)
        {
            if ((uint)slot >= (uint)_skillInputHeld.Count)
                return;
            _skillInputHeld[slot] = false;
            _skillInputCondition[slot] = InputCondition.Canceled;
        }
        private void OnInputPerformedInteraction(InputAction.CallbackContext obj)
        {
            _interactionInputCondition = InputCondition.Pressed;

            if (HasBreakAction)
                InputMgr.InputBuffer.AddInput(
                    PlayerAction.Interact,
                    bufferTime: PlayerInputBufferPolicy.GetDuration(PlayerAction.Interact));
        }
        private void OnInputStartedGuard(InputAction.CallbackContext obj)
        {
            _guardInputCondition = InputCondition.Pressed;
            _combat?.DefenseController?.SetProjectileGuardInput(true);
        }
        private void OnInputFinishedGuard(InputAction.CallbackContext obj)
        {
            _guardInputCondition = InputCondition.None;
            _combat?.DefenseController?.SetProjectileGuardInput(false);
        }

        private void CancelHeldInputState()
        {
            Techniques?.InterruptAim();
            _combat?.DefenseController?.SetProjectileGuardInput(false);
            _guardInputCondition = InputCondition.None;
            _chargeAttackHeld = false;
            _chargeHoldTime = 0f;

            for (int i = 0; i < _skillInputHeld.Count; i++)
            {
                _skillInputHeld[i] = false;
                _skillInputCondition[i] = InputCondition.None;
                _skillInputSnapshot[i] = InputCondition.None;
            }
        }

        #endregion

        /// <summary>플레이어 액션이 지금 눌려 있는지. 이벤트 콜백 없이 매 프레임 상태를 읽는다.</summary>
        private bool IsInputActionHeld(string action) =>
            InputMgr != null
            && InputMgr.GetAction(InputMapNames.PlayerAction, action, out InputAction inputAction)
            && inputAction.IsPressed();

        /// <summary>다음 행동 버튼을 누르고 있는지. 짧게/길게 구분이 끝나 입력 버퍼에 들어오기 전의 누름도 잡는다.</summary>
        public bool IsPressingNextAction =>
            IsInputActionHeld(PlayerAction.Attack) || IsInputActionHeld(PlayerAction.HeavyAttack)
            || IsInputActionHeld(PlayerAction.Dash) || IsInputActionHeld(PlayerAction.Jump);

        public void ClearCrouchInput()
        {
            _crouchInputCondition = InputCondition.None;
            PlayerMovementPlayerController.ClearCrouchInput();
        }

        public void ClearJumpInput()
        {
            _jumpInputCondition = InputCondition.None;
            PlayerMovementPlayerController.ClearJumpInput();
        }

        private bool CanInputInteract()
        {
            if (ContextAction == ContextActionKind.Revive || !IsAlive()) return false;
            if (!CanInputGlidingRestrictedAction()) return false;
            if (HasBreakAction)
                return true;

            if (GameObjectMgr.InteractionHandler?.CurrentClosestInteractable?.IsInteracting() == true)
                return true;

            return GameObjectMgr.CanInteract();
        }

        public bool CanStartInteraction()
        {
            // 화면에 안내가 없는 상호작용은 실행하지 않는다.
            return GameObjectMgr != null && GameObjectMgr.CanInteract()
                   && IsSelectedInteraction(GameObjectMgr.InteractionHandler?.CurrentClosestInteractable);
        }

        private void ClearAllInputState()
        {
            Techniques?.InterruptAim();
            _combat?.DefenseController?.SetProjectileGuardInput(false);
            _currentMoveInput          = Vector2.zero;
            _jumpInputCondition        = InputCondition.None;
            _crouchInputCondition      = InputCondition.None;
            _dodgeInputCondition       = InputCondition.None;
            _dashInputCondition        = InputCondition.None;
            _attackInputCondition      = InputCondition.None;
            _heavyInputCondition       = InputCondition.None;
            _equipInputCondition       = InputCondition.None;
            _interactionInputCondition = InputCondition.None;
            _guardInputCondition       = InputCondition.None;
            _chargeAttackHeld          = false;
            _chargeHoldTime            = 0f;
            for (int i = 0; i < _skillInputCondition.Count; ++i)
            {
                _skillInputCondition[i] = InputCondition.None;
                _skillInputHeld[i] = false;
                _skillInputSnapshot[i] = InputCondition.None;
            }
        }

        public void SetInputSuppressed(bool suppressed)
        {
            if (suppressed) PlayerMovementPlayerController?.CancelGliding();
            _isInputSuppressed = suppressed;
            ClearAllInputState();
            PlayerMovementPlayerController?.ClearInputAll();
            InputMgr?.InputBuffer?.Clear();
        }

        /// <summary>
        /// 교체 어시스트 공격을 다음 Update()에서 실행하도록 예약한다.
        /// PartyManager가 교체 성공 시 incoming 캐릭터에 호출.
        /// </summary>
        public void QueueSwapAssist() => _swapAssistQueued = true;

        /// <summary>
        /// 어시스트 스왑(§4.3) — 패리 윈도우 우선. 입장 캐릭터에 패리 창을 열고,
        /// 창이 비소비로 만료되면 기존 어시스트 즉시공격으로 폴백하도록 예약한다.
        /// PartyManager가 교체 성공 + 어시스트 조건일 때 호출.
        /// </summary>
        public void OpenAssistParryAndQueueFallback()
        {
            if (_combat.DefenseController?.Rules != null)
            {
                _assistParryFallbackPending = false;
                QueueSwapAssist();
                return;
            }
            _combat.OpenAssistParryWindow();
            _assistParryFallbackPending = true;
            _assistParryFallbackTime    = ActorTime + _combat.AssistParryWindowDuration;
        }

        public void BeginSwapEvadeIFrame(float duration)
        {
            _swapEvadeInvincibleEndTime = ActorTime + Mathf.Max(0f, duration);
        }

        /// <summary>
        /// 경직 내성 창을 부여한다. 리액션 상태(Hit/Stun/Knockdown)가 Idle로 자연 종료될 때 호출.
        /// 창 동안 약한 리액션(Light/Hit)은 무시되어 연속 경직(스턴락)을 막는다.
        /// 데미지·무적과는 무관 — 데미지는 그대로 들어가고, 큰 리액션은 통과한다.
        /// </summary>
        public void GrantStaggerImmunity(float duration)
        {
            float end = ActorTime + Mathf.Max(0f, duration);
            if (end > _staggerImmuneEndTime)
                _staggerImmuneEndTime = end;
            if (!_staggerImmunityTagGranted && duration > 0f)
            {
                Tags?.AddTag(GameplayTags.State_SuperArmor);
                _staggerImmunityTagGranted = true;
            }
        }

        public void QueueSwapEvade(MonsterActor target, float counterWindow)
        {
            _swapEvadeQueued = true;
            _swapEvadeTarget = target;
            _swapEvadeCounterInputEndTime = ActorTime + Mathf.Max(0f, counterWindow);
        }

        /// <summary>
        /// 등장 공격을 다음 Update()에서 실행하도록 예약한다.
        /// PartyManager가 교체 성공 + 범위 내 적 존재 시 호출.
        /// 어시스트와는 배타적으로만 동작한다 (PartyManager가 보장).
        /// </summary>
        public void QueueEntryAttack(MonsterActor target)
        {
            _entryAttackQueued = true;
            _entryAttackTarget = target;
        }

        public bool TryStartSwapSpecialAttack()
        {
            _isSwapSpecialAttackPending = true;

            bool entered = PlayerMovementPlayerController != null
                           && PlayerAttackState.TryEnter(PlayerMovementPlayerController);
            if (!entered)
            {
                _isSwapSpecialAttackPending = false;
            }

            return entered;
        }

        public bool TryStartEntryAttack()
        {
            _isEntryAttackPending = true;

            bool entered = PlayerMovementPlayerController != null
                           && PlayerAttackState.TryEnter(PlayerMovementPlayerController);
            if (!entered)
            {
                _isEntryAttackPending = false;
            }

            return entered;
        }

        /// <summary>
        /// 큐에 쌓인 등장 공격을 소비한다. 무력화 상태이면 폐기.
        /// </summary>
        private void ConsumeEntryAttackQueue()
        {
            ActorStateId? stateId = MovementController?.CurrentState?.StateId;
            if (stateId is ActorStateId.Hit or ActorStateId.Death or ActorStateId.Grabbed or ActorStateId.Knockdown)
            {
                _entryAttackQueued = false;
                _entryAttackTarget = null;
                return;
            }

            // 가장 가까운 적 방향으로 회전 스냅
            if (_entryAttackTarget != null && _entryAttackTarget.IsAlive())
            {
                Vector3 toTarget = _entryAttackTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(toTarget);
            }

            // §5.2 등장 변형 — 타깃 상태로 변형을 고르도록 combat에 전달(클리어 전에).
            _combat.SetPendingEntryTarget(_entryAttackTarget);

            _entryAttackQueued = false;
            _entryAttackTarget = null;
            TryStartEntryAttack();
        }

        private void ConsumeSwapEvadeQueue()
        {
            ActorStateId? stateId = MovementController?.CurrentState?.StateId;
            if (stateId is ActorStateId.Hit or ActorStateId.Death or ActorStateId.Grabbed or ActorStateId.Knockdown)
            {
                _swapEvadeQueued = false;
                _swapEvadeTarget = null;
                return;
            }

            if (_swapEvadeTarget != null && _swapEvadeTarget.IsAlive())
            {
                Vector3 toTarget = _swapEvadeTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(toTarget);
            }

            PlaySwapEvadeFeedback(_swapEvadeTarget);

            _combat.SetPendingSwapAttackTarget(_swapEvadeTarget);
            _swapEvadeQueued = false;
            _swapEvadeTarget = null;
            TryStartSwapEvadeCounterAttack();
            Debug.Log("[PlayerActor] 스왑 회피 카운터 발동");
        }

        private void PlaySwapEvadeFeedback(MonsterActor target)
        {
            var party = Svc.Party;
            if (party == null) return;

            Vector3 fxPos = TryGetSocket(party.SwapEvadeFxSocket, out var socket)
                ? socket.position
                : transform.position;
            fxPos += party.SwapEvadeFxOffset;

            if (party.SwapEvadeEnableHitStop && party.SwapEvadeHitStopDuration > 0f)
                GameCombatMgr?.ExecuteHitStop(
                    party.SwapEvadeHitStopDuration,
                    party.SwapEvadeHitStopTimeScale);

            CameraMgr?.CombatCamera?.PlayDodgeCounter(
                target != null ? target.transform : null,
                party.SwapEvadeCameraShakeKey);

            if (!string.IsNullOrWhiteSpace(party.SwapEvadeFxKey))
                GameObjectMgr?.ShowFX(party.SwapEvadeFxKey, fxPos, transform.rotation);

            if (party.SwapEvadeSpawnDodgeVitalOrb)
                GameCombatMgr?.TrySpawnVitalOrb(VitalOrbTrigger.Dodge, fxPos);
        }

        private bool TryStartSwapEvadeCounterAttack()
        {
            _isSwapEvadeCounterAttackPending = true;

            bool entered = PlayerMovementPlayerController != null
                           && PlayerAttackState.TryEnter(PlayerMovementPlayerController);
            if (!entered)
                _isSwapEvadeCounterAttackPending = false;

            return entered;
        }

        /// <summary>
        /// PlayerAttackState.OnEnter 가 호출. true면 이번 공격을 등장 공격으로 처리.
        /// 한 번 호출되면 자동으로 false로 리셋된다.
        /// </summary>
        public bool ConsumeEntryAttackPending()
        {
            if (!_isEntryAttackPending) return false;
            _isEntryAttackPending = false;
            return true;
        }

        public bool ConsumeSwapEvadeCounterAttackPending()
        {
            if (!_isSwapEvadeCounterAttackPending) return false;
            _isSwapEvadeCounterAttackPending = false;
            return true;
        }

        public bool ConsumeSwapSpecialAttackPending()
        {
            if (!_isSwapSpecialAttackPending) return false;
            _isSwapSpecialAttackPending = false;
            return true;
        }

        /// <summary> 등장 공격 대기 여부를 소비하지 않고 조회 (PlayerAttackState 진입 가능 판정용). </summary>
        public bool IsEntryAttackPending => _isEntryAttackPending;
        public bool IsSwapEvadeCounterAttackPending => _isSwapEvadeCounterAttackPending;
        public bool IsSwapSpecialAttackPending => _isSwapSpecialAttackPending;
    }
}
