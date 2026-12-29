using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.Ability.Core;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Input;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Contracts.Ability;
using UPlayGround.Data.Ability;

namespace UPlayGround.UI.InputPrompt
{
    /// <summary>
    /// 기본 동작과 장착 기술이 네 자리를 공유하는 HUD. 슬롯(<see cref="UISkillSlot"/>)들을 호스팅하며 두 신호로 구동한다:
    /// - <b>자원/Ready</b>: <see cref="PlayerAbilityResourceView.OnGaugeChanged"/> 이벤트 기반(핫패스 아님).
    /// - <b>콤보 다음 키 강조</b>: <see cref="ComboRouteResolver.CollectHints"/>를 입력 윈도우 변화 시에만 재계산.
    ///
    /// <see cref="UI_Base"/>를 상속해 UIManager 생명주기(Show/Hide)로 구동된다(다른 HUD와 동일).
    /// 활성 캐릭터는 <see cref="IUIPartyService"/>에서 받고 교체(OnSwapCompleted)를 따른다.
    /// 프리팹 배치/슬롯 구성/글로우 연출은 Unity 에디터 작업.
    /// </summary>
    public class UI_HUD_Skill : UI_Base
    {
        [Tooltip("스킬바를 구성하는 슬롯들(왼→오). 각 슬롯은 자신의 토큰으로 정의된다.")]
        [SerializeField] private List<UISkillSlot> _slots = new();

        [Header("고정 슬롯 보강")]
        [Tooltip("프리팹에 Dash 슬롯이 없으면 런타임에 자동으로 추가한다.")]
        [SerializeField] private bool _ensureDashSlot = true;
        [Tooltip("Dash 슬롯 아이콘. 비워두면 키캡만 표시한다.")]
        [SerializeField] private Sprite _dashIcon;
        [Tooltip("Dash 슬롯 삽입 위치(0=맨 앞).")]
        [SerializeField] private int _dashSlotIndex = 1;

        [Header("표시 갱신")]
        [SerializeField, Min(0.01f)] private float _stateRefreshInterval = 0.05f;
        private float _nextStateRefresh;
        private readonly string[] _shownAbilities = new string[PlayerSkillLayout.Count];
        private WeaponResourceHud _weaponHud;
        private UnityEngine.UI.Image _modifierPanel;
        private TMPro.TextMeshProUGUI _modifierLabel;
        private RectTransform _modifierKey;
        private Tween _modifierTween;
        private UnityEngine.UI.Image _inkBackground;
        private UnityEngine.UI.Image _skillBackground;
        private Tween _landscapeTween;
        private float _landscapeBlend;

        private IInputService _layoutInput;
        private InputAction _skillModifier;
        private bool _showSkills;
        private PlayerActor      _player;
        private PlayerCombat     _combat;
        private PlayerAbilityResourceView _gauge;
        private PlayerMovementController _movement; // 대시 쿨타임 소스(이동 컨트롤러 소유)
        private IAbilityRuntimeReader _abilityReader;
        private Func<ComboRouteEntry, bool> _resourceFilter; // 메서드그룹 delegate 캐시

        private IUIPartyService _partyManager;
        private bool _subscribedSwap;

        private readonly List<ComboRouteResolver.ComboRouteHint> _hints = new();
        private int _lastSignature = NoSignature;
        private bool _hasVisibleCooldown;
        private const int NoSignature = int.MinValue;

        // ── UI_Base 생명주기 ─────────────────────────────────────────
        protected override void RegisterInputEvents()
        {
            var input = Svc.Input;
            if (input == null)
                return;

            RegisterSkillInput(input, PlayerAction.Attack, OnLightAttack);
            RegisterSkillInput(input, PlayerAction.HeavyAttack, OnHeavyAttack);
            RegisterSkillInput(input, PlayerAction.Dash, OnDash);
            RegisterSkillInput(input, PlayerAction.SkillAbility, OnAbility);
            RegisterSkillInput(input, PlayerAction.SkillAbility2, OnAbility2);
            RegisterSkillInput(input, PlayerAction.SkillAbility3, OnAbility3);
            RegisterSkillInput(input, PlayerAction.SkillAbility4, OnAbility4);


        }

        protected override void UnRegisterInputEvents()
        {
            var input = Svc.Input;
            if (input == null)
                return;

            UnRegisterSkillInput(input, PlayerAction.Attack, OnLightAttack);
            UnRegisterSkillInput(input, PlayerAction.HeavyAttack, OnHeavyAttack);
            UnRegisterSkillInput(input, PlayerAction.Dash, OnDash);
            UnRegisterSkillInput(input, PlayerAction.SkillAbility, OnAbility);
            UnRegisterSkillInput(input, PlayerAction.SkillAbility2, OnAbility2);
            UnRegisterSkillInput(input, PlayerAction.SkillAbility3, OnAbility3);
            UnRegisterSkillInput(input, PlayerAction.SkillAbility4, OnAbility4);


        }

        protected override void OnShow()
        {
            base.OnShow();
            Canvas.preWillRenderCanvases -= RefreshWeaponHud;
            Canvas.preWillRenderCanvases += RefreshWeaponHud;

            EnsureSlotsBound();
            EnsureModifierPrompt(UIVisualThemeProvider.Current);
            _layoutInput = Svc.Input;
            if (_layoutInput != null)
            {
                _layoutInput.OnBindingStructureChanged += ResolveModifier;
            }

            ResolveModifier();

            _partyManager = UISvc.Party;
            if (_partyManager != null)
            {
                _partyManager.OnSwapCompleted += OnSwapCompleted;
                _partyManager.OnPartyProgressionChanged += OnPartyProgressionChanged;
                _subscribedSwap = true;
                Bind(_partyManager.ActiveCharacter);
            }
            else
            {
                Bind(UISvc.Actors?.Player);
            }
        }

        protected override void OnHide()
        {
            Teardown();
        }

        protected override void OnDispose()
        {
            Teardown();
        }

        private void Teardown()
        {
            _weaponHud?.Hide();
            Canvas.preWillRenderCanvases -= RefreshWeaponHud;
            _landscapeTween?.Kill();
            _landscapeTween = null;
            foreach (var slot in _slots) slot?.StopPaintBloom();
            _modifierTween?.Kill();
            _modifierTween = null;
            if (_layoutInput != null) _layoutInput.OnBindingStructureChanged -= ResolveModifier;
            _skillModifier = null;
            _layoutInput = null;
            if (_subscribedSwap && _partyManager != null)
            {
                _partyManager.OnSwapCompleted -= OnSwapCompleted;
                _partyManager.OnPartyProgressionChanged -= OnPartyProgressionChanged;
            }
            _subscribedSwap = false;
            _partyManager   = null;
            Bind(null);
        }

        private void EnsureModifierPrompt(UIVisualThemeSO theme)
        {
            if (_modifierPanel != null) return;
            var source = _slots.Find(slot => slot != null && slot.Token == ComboInputToken.LightAttack);
            if (source == null || source.KeyIcon == null || source.Label == null) return;

            ((RectTransform)transform).sizeDelta = CombatHudSize;
            if (!TryGetComponent<UISafeAreaFitter>(out _)) gameObject.AddComponent<UISafeAreaFitter>();
            foreach (var slot in _slots)
            {
                if (slot == null) continue;
                slot.AlignCombatIcons(theme);
                slot.PreparePaintBloom(theme);
                bool skill = IsSkillSlot(slot.Token);
                if (skill) slot.SharedModifier = PlayerAction.SkillModifier;
                if (slot.Label == null || !slot.Label.transform.parent.TryGetComponent<UnityEngine.UI.Image>(out var ribbon))
                    continue;
                if (theme != null)
                    StyleCombatLabel(ribbon, slot.Label, theme);
                slot.Label.color = skill && theme != null ? Color.Lerp(theme.Warning, Color.white, .55f) : HudGoldTrim.Ivory;
            }

            // 배경은 전환 키 바인딩과 무관하게 두 입력 레이어가 공유한다.
            var background = new GameObject("CombatInk", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                .GetComponent<UnityEngine.UI.Image>();
            background.rectTransform.SetParent(source.transform.parent, false);
            background.rectTransform.SetAsFirstSibling();
            background.rectTransform.sizeDelta = CombatHudSize;
            UI_HUD_WorldMarker.Avoid(background.rectTransform);
            background.raycastTarget = false;
            background.sprite = theme != null ? theme.CombatPanel : null;
            background.enabled = background.sprite != null;
            if (theme != null) background.color = new Color(.83f, .87f, .92f, theme.HudInkOpacity);
            _inkBackground = background;
            if (theme != null && theme.WeaponResource != null)
                _weaponHud = new WeaponResourceHud(background.rectTransform.parent as RectTransform, theme.WeaponResource);
            if (theme != null && theme.SkillLandscape != null)
            {
                _skillBackground = Instantiate(background, background.transform.parent);
                _skillBackground.name = "SkillLandscape";
                UI_HUD_WorldMarker.Avoid(_skillBackground.rectTransform);
                _skillBackground.transform.SetSiblingIndex(1);
                _skillBackground.sprite = theme.SkillLandscape;
                _skillBackground.color = new Color(.76f, .8f, .82f, theme.HudInkOpacity);
                SetLandscapeBlend(0f);
            }

            var outline = HudGoldTrim.Create(background.transform.parent, HudGoldTrim.Shape.Ring, Vector2.one * 372, Vector2.zero);
            outline.transform.SetSiblingIndex(_skillBackground ? 2 : 1);
            outline.canvasRenderer.SetAlpha(.55f);
            var panel = new GameObject("SkillModifier", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            panel.GetComponent<CanvasGroup>().blocksRaycasts = false;
            _modifierPanel = panel.GetComponent<UnityEngine.UI.Image>();
            _modifierPanel.raycastTarget = false;
            _modifierPanel.sprite = theme ? theme.ModifierRing : null;
            _modifierPanel.color = new Color(.89f, .83f, .68f, .52f);
            _modifierPanel.enabled = false;
            HudGoldTrim.Create(_modifierPanel.transform, HudGoldTrim.Shape.Ring, Vector2.one * 84, Vector2.zero);
            var rect = _modifierPanel.rectTransform;
            rect.SetParent(source.transform.parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.right;
            rect.sizeDelta = Vector2.one * 88;
            rect.anchoredPosition = PanelCenter;
            var key = Instantiate(source.KeyIcon, rect);
            _modifierKey = (RectTransform)key.transform;
            _modifierKey.anchoredPosition = new Vector2(0, 15);
            key.StyleHud(31, 66);
            key.SetAction(InputMapNames.PlayerAction, PlayerAction.SkillModifier);
            _modifierLabel = Instantiate(source.Label, rect);
            var label = _modifierLabel.rectTransform;
            label.anchorMin = label.anchorMax = Vector2.one * .5f;
            label.sizeDelta = new Vector2(44, 28);
            label.anchoredPosition = new Vector2(0, -15);
            _modifierLabel.text = "기술";
        }

        // 프리팹 생성 시와 기존 프리팹을 처음 표시할 때 같은 이름표 여백를 적용한다.
        public static void StyleCombatLabel(UnityEngine.UI.Image ribbon, TMPro.TextMeshProUGUI label, UIVisualThemeSO theme)
        {
            ribbon.enabled = false;
            ribbon.rectTransform.sizeDelta = new Vector2(108, 28);
            ribbon.rectTransform.anchoredPosition = new Vector2(0, -42);
            label.rectTransform.sizeDelta = Vector2.zero;
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.fontSizeMax = theme.LabelSize;
        }

        private void SetLandscapeBlend(float blend)
        {
            _landscapeBlend = blend;
            // 앞쪽 채색이 가리는 양을 반영해 전환 중에도 바탕의 불투명도를 유지한다.
            float alpha = _inkBackground.color.a;
            _skillBackground.canvasRenderer.SetAlpha(blend);
            foreach (var slot in _slots)
            {
                if (!slot || SlotPosition(slot.Token) == Vector2.zero) continue;
                slot.SetLayerOpacity(IsSkillSlot(slot.Token) ? blend : 1 - blend);
            }
            _inkBackground.canvasRenderer.SetAlpha(blend >= 1f ? 0f : (1f - blend) / (1f - alpha * blend));
        }

        private void UpdateModifierPrompt(bool held, bool immediate, UIVisualThemeSO theme)
        {
            if (_modifierPanel == null) return;
            bool instant = immediate || theme == null || UISvc.Settings?.Data?.reduceHudMotion == true;
            if (_skillBackground != null)
            {
                _landscapeTween?.Kill();
                _landscapeTween = null;
                float target = held ? 1f : 0f;
                if (instant) SetLandscapeBlend(target);
                else
                    _landscapeTween = DOTween.To(() => _landscapeBlend, SetLandscapeBlend, target, theme.LandscapeDuration)
                        .SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            }
            _modifierTween?.Kill();
            _modifierTween = null;
            _modifierPanel.gameObject.SetActive(_skillModifier != null);
            _modifierPanel.enabled = held && _modifierPanel.sprite;
            _modifierLabel.color = held && theme != null ? theme.Warning : HudGoldTrim.Ivory;
            var rect = _modifierKey;
            var scale = Vector3.one * (held && theme != null ? theme.PressedScale : 1f);
            if (instant)
            {
                rect.localScale = Vector3.one;
                return;
            }
            _modifierTween = rect.DOScale(scale, theme.FocusDuration).SetEase(Ease.OutCubic).SetUpdate(true)
                .SetLink(_modifierPanel.gameObject);
        }

        private void ResolveModifier()
        {
            _skillModifier = _layoutInput?.GetAction(InputMapNames.PlayerAction, PlayerAction.SkillModifier);
            RefreshLayer(true);
        }

        // 기존 프리팹의 점프 칸을 상황별 안내로 재사용한다. 실제 점프 입력은 유지한다.
        private string _contextAction;
        private UISkillSlot _contextSlot;
        private Sprite _breakIcon, _chainIcon;
        private UnityEngine.UI.Image _chainRing;

        private void SetContextPrompt(string action, UIVisualThemeSO theme)
        {
            _contextAction = action;
            if (_contextSlot == null) return;
            bool chain = action == PlayerAction.SkillUltimate;
            _contextSlot.SetContextIdle(action == null, theme);
            _contextSlot.KeyIcon?.SetAction(InputMapNames.PlayerAction, action ?? PlayerAction.Interact);
            _contextSlot.SetDefaultLabel(chain ? "연쇄 궁극기" : "브레이크");
            // 연쇄 대기에서는 누르면 나설 동료의 얼굴을 보여 줘 누구에게 넘길지 바로 읽히게 한다.
            Sprite nextFace = chain ? _player?.UltimateChainNextFace : null;
            Sprite icon = nextFace != null ? nextFace : chain ? theme?.ChainUltimateIcon : theme?.BreakIcon;
            _contextSlot.SetIcon(icon != null ? icon : (chain ? _chainIcon : _breakIcon), nextFace != null);
            if (_chainRing == null && chain && theme != null && theme.ModifierRing != null)
            {
                _chainRing = new GameObject("ChainTimer", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                    .GetComponent<UnityEngine.UI.Image>();
                _chainRing.rectTransform.SetParent(_contextSlot.transform, false);
                _chainRing.rectTransform.sizeDelta = Vector2.one * 64f;
                _chainRing.sprite = theme.ModifierRing;
                _chainRing.raycastTarget = false;
                _chainRing.type = UnityEngine.UI.Image.Type.Filled;
                _chainRing.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                _chainRing.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            }
            if (_chainRing != null)
            {
                _chainRing.enabled = chain;
                _chainRing.fillAmount = chain ? _player.UltimateWindowRemaining : 0f;
            }
        }

        private void RefreshLayer(bool force = false)
        {
            bool held = _skillModifier != null && _skillModifier.IsPressed()
                && _layoutInput.CurrentLayer == InputLayer.Level_0
                && !_layoutInput.IsPlayerActionInputSuppressed && !_layoutInput.IsRebindCaptureActive;
            bool chain = _player != null && _player.UltimateWindowRemaining > 0f;
            if (chain) held = false;
            string action = chain ? PlayerAction.SkillUltimate :
                !held && _player != null && !_player.UltimateChainActive && !_player.IsInputSuppressed
                && _player.FindBreakTargetForInput() != null ? PlayerAction.Interact : null;
            if (chain && _chainRing != null) _chainRing.fillAmount = _player.UltimateWindowRemaining;
            if (!force && held == _showSkills && action == _contextAction) return;

            bool layerChanged = held != _showSkills;
            bool chainOpened = chain && _contextAction != PlayerAction.SkillUltimate;
            _showSkills = held;
            var theme = UIVisualThemeProvider.Current;
            SetContextPrompt(action, theme);
            if (force || layerChanged) UpdateModifierPrompt(held, force, theme);
            foreach (var slot in _slots)
            {
                if (slot == null) continue;
                if (force && slot.transform is RectTransform rect)
                    rect.anchoredPosition = SlotPosition(slot.Token);
                bool visible = SlotPosition(slot.Token) != Vector2.zero && IsSkillSlot(slot.Token) == held;
                slot.SetLayerVisible(visible);
                if (_skillBackground && SlotPosition(slot.Token) != Vector2.zero)
                    slot.SetLayerOpacity(IsSkillSlot(slot.Token) ? _landscapeBlend : 1 - _landscapeBlend);
                if (!visible) continue;
                if (slot == _contextSlot && chainOpened) slot.PlayChainReady();
                else if (!force && (slot == _contextSlot ? action != null : layerChanged)) slot.PlayLayerEntry(theme);
            }
        }

        public static bool IsSkillSlot(ComboInputToken token) =>
            ComboTokenInput.TryGetAction(token, out _, out string action, out _) && PlayerAction.IsSkill(action);

        public static Vector2 CombatHudSize => new(400, 400);
        private static Vector2 PanelCenter => new(-CombatHudSize.x * .5f, CombatHudSize.y * .5f);

        // 위 칸의 이름표와 아래 칸의 키캡 사이에 전환 안내가 오도록 배치한다.
        public static Vector2 SlotPosition(ComboInputToken token) => token switch
        {
            ComboInputToken.LightAttack or ComboInputToken.Skill1 => PanelCenter + Vector2.left * 112,
            ComboInputToken.HeavyAttack or ComboInputToken.Equipped2 => PanelCenter + Vector2.up * 106,
            ComboInputToken.Jump or ComboInputToken.Equipped3 => PanelCenter + Vector2.right * 112,
            ComboInputToken.Dash or ComboInputToken.Equipped4 => PanelCenter + Vector2.down * 111,
            _ => Vector2.zero,
        };

        private void OnSwapCompleted(PlayerActor newPlayer) => Bind(newPlayer);

        private void OnPartyProgressionChanged(
            UPlayGround.Data.EnumType.CharacterActorType characterType)
        {
            if (_partyManager != null
                && characterType == _partyManager.ActiveCharacterType)
            {
                Array.Clear(_shownAbilities, 0, _shownAbilities.Length);
                ApplyGaugeStates();
            }
        }

        private static void RegisterSkillInput(
            IInputService input,
            string action,
            Action<InputAction.CallbackContext> callback)
        {
            input.RegisterInputEvent(
                InputMapNames.PlayerAction,
                action,
                null,
                callback,
                null,
                null,
                null,
                InputLayer.Level_0);
        }

        private static void UnRegisterSkillInput(
            IInputService input,
            string action,
            Action<InputAction.CallbackContext> callback)
        {
            input.UnRegisterInputEvent(
                InputMapNames.PlayerAction,
                action,
                null,
                callback,
                null);
        }

        private void OnLightAttack(InputAction.CallbackContext context) =>
            PlayUseFeedback(ComboInputToken.LightAttack);

        private void OnHeavyAttack(InputAction.CallbackContext context) =>
            PlayUseFeedback(ComboInputToken.HeavyAttack);



        private void OnDash(InputAction.CallbackContext context) =>
            PlayUseFeedback(ComboInputToken.Dash);

        private void OnAbility2(InputAction.CallbackContext context) => PlayUseFeedback(ComboInputToken.Equipped2);
        private void OnAbility3(InputAction.CallbackContext context) => PlayUseFeedback(ComboInputToken.Equipped3);
        private void OnAbility4(InputAction.CallbackContext context) => PlayUseFeedback(ComboInputToken.Equipped4);

        private void OnAbility(InputAction.CallbackContext context) =>
            PlayUseFeedback(ComboInputToken.Skill1);

        private void PlayUseFeedback(ComboInputToken token)
        {
            // 입력 콜백이 Update보다 먼저 오는 프레임에도 새로 선택한 칸을 강조한다.
            RefreshLayer();
            for (int i = 0; i < _slots.Count; i++)
            {
                UISkillSlot slot = _slots[i];
                if (slot == null || slot.Token != token)
                    continue;

                slot.PlayUseFeedback();
                return;
            }
        }

        private void OnSlotClicked(UISkillSlot slot)
        {
            if (_player == null || slot == null)
                return;

            if (slot == _contextSlot)
            {
                RefreshLayer();
                if (_contextAction != null) _layoutInput?.TryPerformPlayerAction(_contextAction);
                return;
            }

            if (!ComboTokenInput.TryGetAction(slot.Token, out _, out string actionName, out _))
                return;

            RefreshLayer();
            if (PlayerAction.IsSkill(actionName) == _showSkills)
                _layoutInput?.TryPerformPlayerAction(actionName);
        }

        private void Bind(PlayerActor player)
        {
            // 이전 게이지 구독 해제
            if (_gauge != null)
            {
                _gauge.OnGaugeChanged -= OnGaugeChanged;
                _gauge.OnCooldownChanged -= OnSkillCooldownChanged;
            }
            // 이전 대시 쿨타임 구독 해제
            if (_movement != null)
                _movement.OnDashCooldownChanged -= OnDashCooldownChanged;
            if (_abilityReader != null)
                _abilityReader.StateChanged -= OnAbilityStateChanged;

            _weaponHud?.Hide();
            _player         = player;
            _combat         = player != null ? player.GetCombat() : null;
            _gauge          = player != null ? player.SkillGauge  : null;
            _movement       = player != null ? player.PlayerController : null;
            _abilityReader  = player != null ? player.Abilities : null;
            _resourceFilter = _combat != null ? _combat.CanAffordRoute : null;
            _lastSignature  = NoSignature; // 콤보 힌트 강제 재계산

            Array.Clear(_shownAbilities, 0, _shownAbilities.Length);
            // 슬롯 1회 초기화(아이콘/키캡/게이지 슬롯)
            EnsureSlotsBound();
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].Initialize();
                if (player == null) _slots[i].ClearPresentation();
            }

            // 대시 슬롯의 쿨타임 소스를 이동 컨트롤러에 배선(게이지와 무관).
            RefreshLayer(true);
            WireDashCooldownSource();
            if (_movement != null)
                _movement.OnDashCooldownChanged += OnDashCooldownChanged;
            if (_abilityReader != null)
                _abilityReader.StateChanged += OnAbilityStateChanged;

            if (_gauge != null)
            {
                _gauge.OnGaugeChanged += OnGaugeChanged;
                _gauge.OnCooldownChanged += OnSkillCooldownChanged;
                OnGaugeChanged(_gauge.CurrentGauge, _gauge.MaxGauge); // 현재 상태 즉시 반영
            }
            else
            {
                ApplyGaugeStates();
            }

            if (player == null)
                ClearComboHints();
        }

        // ── 게이지(이벤트 구동) ──────────────────────────────────────
        private void OnGaugeChanged(float current, float max)
        {
            ApplyGaugeStates();
            _lastSignature = NoSignature; // 자원 게이트가 바뀌면 콤보 힌트도 다시 계산해야 한다.
        }

        private void OnSkillCooldownChanged(int skillSlot, float remaining, float duration)
        {
            ApplyGaugeStates();
            _lastSignature = NoSignature;
        }

        private void OnAbilityStateChanged()
        {
            ApplyGaugeStates();
            _lastSignature = NoSignature;
        }

        // 대시 쿨타임 시작/종료 트리거. 진행 중 잔여 시간은 Update의 _hasVisibleCooldown 폴링이 채운다.
        private void OnDashCooldownChanged(float remaining, float duration)
        {
            ApplyGaugeStates();
            _lastSignature = NoSignature;
        }

        // 대시 슬롯을 찾아 이동 컨트롤러의 쿨타임을 소스로 배선한다(플레이어 없으면 해제).
        private void WireDashCooldownSource()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null || slot.Token != ComboInputToken.Dash) continue;
                slot.SetCooldownSource(_movement != null ? SampleDashCooldown : null);
            }
        }

        private void SampleDashCooldown(out float remaining, out float duration)
        {
            if (_movement != null)
            {
                remaining = _movement.DashCooldownRemaining;
                duration  = _movement.DashCooldownDuration;
            }
            else
            {
                remaining = 0f;
                duration  = 0f;
            }
        }

        private void ApplyGaugeStates()
        {
            _hasVisibleCooldown = false;

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;
                if (slot.RequiresGauge
                    && (uint)slot.GaugeSlot < PlayerSkillLayout.Count)
                {
                    if (_abilityReader != null && _abilityReader.TryGetPlayerSlotState(
                        (PlayerSkillSlot)slot.GaugeSlot, out AbilitySlotViewState abilityState))
                    {
                        // HUD가 장착 데이터보다 먼저 열릴 수 있다. 실제 슬롯이 정해질 때 한 번만 그림과 이름을 읽는다.
                        if (_shownAbilities[slot.GaugeSlot] != abilityState.AbilityId)
                        {
                            ApplyAbilityPresentation(slot);
                            _shownAbilities[slot.GaugeSlot] = abilityState.AbilityId;
                            _lastSignature = NoSignature;
                        }
                        _hasVisibleCooldown |= slot.SetAbilityState(abilityState);
                    }
                    else if (_shownAbilities[slot.GaugeSlot] != string.Empty)
                    {
                        _shownAbilities[slot.GaugeSlot] = string.Empty;
                        slot.SetUnavailable();
                        slot.SetEmptySkill();
                        _lastSignature = NoSignature;
                    }
                }
                else
                {
                    _hasVisibleCooldown |= slot.SetGaugeState(_gauge);
                }
            }
        }

        private int _lastWeaponAnimationFrame = -1;

        // 모션 이벤트가 LateUpdate에 소모한 값까지 캔버스 갱신 직전에 반영한다.
        private void RefreshWeaponHud()
        {
            if (!IsVisible || _weaponHud == null) return;
            var player = UISvc.Party?.ActiveCharacter ?? UISvc.Actors?.Player;
            _weaponHud.Refresh(player);
            if (_lastWeaponAnimationFrame == Time.frameCount) return;
            _lastWeaponAnimationFrame = Time.frameCount;
            _weaponHud.Animate();
        }

        // ── 콤보 다음 키 강조(입력 변화 시에만) ──────────────────────
        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            RefreshLayer();

            // 접지·행동 제한 변화는 자원 이벤트 없이도 바뀌므로 제한된 주기로 실행 가능 상태를 다시 읽습니다.
            if (Time.unscaledTime >= _nextStateRefresh)
            {
                // HUD가 먼저 열리거나 실행 중 도메인이 다시 로드되어도 실제 플레이어에 재연결한다.
                var player = UISvc.Party?.ActiveCharacter ?? UISvc.Actors?.Player;
                var reader = player != null ? player.Abilities : null;
                if (_player != player || !ReferenceEquals(_abilityReader, reader))
                    Bind(player);
                ApplyGaugeStates();
                _nextStateRefresh = Time.unscaledTime + _stateRefreshInterval;
            }

            if (_player == null || _combat == null) return;

            var window  = _player.ComboInputTracker.GetWindow();
            bool grounded = IsGrounded();
            int signature = ComputeSignature(window, grounded);
            signature = signature * 31 + _combat.RouteContext.SourceMotion.GetHashCode();
            signature = signature * 31 + (_combat.RouteContext.HasHit ? 1 : 0);
            if (signature == _lastSignature) return;
            _lastSignature = signature;

            ComboRouteResolver.CollectHints(
                window, _combat.ComboRoutes, _player.Tags, grounded, _resourceFilter, _hints,
                context: _combat.RouteContext);

            ApplyComboHints();
        }

        private void ApplyComboHints()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;
                if (slot == _contextSlot) continue;
                string hintLabel = GetHintLabel(slot.Token);
                slot.SetComboHint(!string.IsNullOrEmpty(hintLabel));
                slot.SetHintLabel(hintLabel);
            }
        }

        private string GetHintLabel(ComboInputToken token)
        {
            ComboRouteResolver.ComboRouteHint? best = null;
            for (int i = 0; i < _hints.Count; i++)
            {
                var hint = _hints[i];
                if (hint.NextToken != token)
                    continue;

                if (!best.HasValue
                    || hint.MatchedLength > best.Value.MatchedLength
                    || (hint.MatchedLength == best.Value.MatchedLength
                        && hint.Route.priority > best.Value.Route.priority))
                    best = hint;
            }

            return best?.Route?.DisplayLabel;
        }

        private void ClearComboHints()
        {
            _hints.Clear();
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i]?.SetComboHint(false);
                _slots[i]?.SetHintLabel(null);
            }
        }

        private bool IsGrounded()
        {
            var controller = _player.PlayerController;
            return controller == null || controller.Motor == null
                   || controller.Motor.GroundingStatus.IsStableOnGround;
        }

        private static int ComputeSignature(IReadOnlyList<ComboInputToken> window, bool grounded)
        {
            int sig = grounded ? 1 : 2;
            for (int i = 0; i < window.Count; i++)
                sig = sig * 31 + ((int)window[i] + 1);
            return sig;
        }

        private void EnsureSlotsBound()
        {
            if (_slots.Count == 0)
            {
                var slots = GetComponentsInChildren<UISkillSlot>(true);
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null)
                        _slots.Add(slots[i]);
            }

            EnsureDashSlot();
            EnsureEquippedSlot(ComboInputToken.Equipped2, PlayerAction.SkillAbility2);
            EnsureEquippedSlot(ComboInputToken.Equipped3, PlayerAction.SkillAbility3);
            EnsureEquippedSlot(ComboInputToken.Equipped4, PlayerAction.SkillAbility4);

            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;
                slot.SetClickHandler(OnSlotClicked);
                if (slot.Token == ComboInputToken.Jump) _contextSlot = slot;
                if (slot.Token == ComboInputToken.HeavyAttack) _breakIcon = slot.DefaultIcon;
                if (slot.Token == ComboInputToken.Skill1) _chainIcon = slot.DefaultIcon;
            }
        }

        private void EnsureEquippedSlot(ComboInputToken token, string action)
        {
            if (HasSlot(token)) return;
            var template = _slots.Find(item => item != null && item.Token == ComboInputToken.Skill1);
            if (template == null) return;
            var slot = Instantiate(template, template.transform.parent);
            slot.name = "UISkillSlot_" + action;
            slot.Configure(token, null, action, true, false, true);
            slot.SetEmptySkill();
            _slots.Add(slot);
        }

        private void EnsureDashSlot()
        {
            if (!_ensureDashSlot || HasSlot(ComboInputToken.Dash))
                return;

            UISkillSlot template = FindSlotTemplate();
            if (template == null)
                return;

            Transform parent = template.transform.parent != null ? template.transform.parent : transform;
            UISkillSlot dashSlot = Instantiate(template, parent);
            dashSlot.name = "UISkillSlot_Dash";
            dashSlot.Configure(
                ComboInputToken.Dash,
                _dashIcon,
                inputActionOverride: null,
                useGaugeFeature: false,  // 대시는 게이지 비용이 없다(자원 UI 없음).
                showGaugeUi: false,
                showCooldownUi: true);   // 쿨타임은 이동 컨트롤러 소스로 표시한다.

            int index = Mathf.Clamp(_dashSlotIndex, 0, _slots.Count);
            dashSlot.transform.SetSiblingIndex(index);
            _slots.Insert(index, dashSlot);
        }

        private void ApplyAbilityPresentation(UISkillSlot slot)
        {
            if (slot == null
                || !slot.RequiresGauge
                || _abilityReader == null
                || (uint)slot.GaugeSlot >= PlayerSkillLayout.Count)
                return;

            if (_abilityReader.TryGetPlayerSlotPresentation(
                    (PlayerSkillSlot)slot.GaugeSlot,
                    out AbilitySlotPresentationState presentation))
            {
                slot.SetPresentationIcon(presentation.Icon);
                if (PlayerSkillLayout.EquippedIndex((PlayerSkillSlot)slot.GaugeSlot) >= 0)
                    slot.SetDefaultLabel(string.Empty);
            }
            else if (PlayerSkillLayout.EquippedIndex((PlayerSkillSlot)slot.GaugeSlot) >= 0)
            {
                slot.SetEmptySkill();
            }
        }

        private bool HasSlot(ComboInputToken token)
        {
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i] != null && _slots[i].Token == token)
                    return true;
            return false;
        }

        private UISkillSlot FindSlotTemplate()
        {
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i] != null)
                    return _slots[i];
            return null;
        }
    }
}
