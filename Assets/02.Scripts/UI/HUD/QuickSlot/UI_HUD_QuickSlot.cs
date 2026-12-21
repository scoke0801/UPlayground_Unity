using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.UI.InputPrompt;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    /// <summary>
    /// 좌하단 소비 아이템 퀵슬롯 HUD.
    /// PlayerAction의 방향별 QuickSlot 액션으로 등록 아이템을 사용한다.
    /// </summary>
    public sealed class UI_HUD_QuickSlot : UI_Base
    {

        [SerializeField] private List<UIHudQuickSlotEntry> _slots = new();
        private IInputService _input;
        private Image _panel;
        private CanvasGroup _group;
        private UIVisualThemeSO _theme;
        private InputAction _modifier;
        private Image _focusRing;
        private float _baseAlpha = 1f;
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        private static readonly string[] Actions =
        {
            PlayerAction.QuickSlot_Up, PlayerAction.QuickSlot_Right,
            PlayerAction.QuickSlot_Down, PlayerAction.QuickSlot_Left
        };
        private static readonly string[] DirectionPaths =
        {
            "<Gamepad>/dpad/up", "<Gamepad>/dpad/right", "<Gamepad>/dpad/down", "<Gamepad>/dpad/left"
        };

        // 두 HUD는 하단 기준으로 배치하고, 상태별 확대는 가운데 피벗인 내부 그룹에서만 한다.
        internal void AlignWithCombatHud(RectTransform combatHud)
        {
            var root = (RectTransform)transform;
            var position = root.anchoredPosition;
            position.y = combatHud.anchoredPosition.y + combatHud.rect.center.y - root.rect.center.y;
            root.anchoredPosition = position;
        }

        private void PreparePanel()
        {
            if (_panel == null)
            {
                var size = UI_HUD_Skill.CombatHudSize * .75f;
                ((RectTransform)transform).sizeDelta = size;
                _group = new GameObject("QuickSlotGroup", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
                _group.transform.SetParent(transform, false);
                ((RectTransform)_group.transform).sizeDelta = size;
                _group.blocksRaycasts = false;
                _panel = CreateLayer("QuickSlotInk", size);
                _focusRing = CreateLayer("QuickSlotFocus", size);
                for (int i = 0; i < _slots.Count; i++)
                {
                    _slots[i].transform.SetParent(_group.transform, false);
                    _slots[i].PrepareLayout(Directions[i], size.x);
                }
            }

            _theme = UIVisualThemeProvider.Current;
            _panel.sprite = _theme != null ? _theme.CombatPanel : null;
            _panel.enabled = _panel.sprite != null;
            _focusRing.enabled = false;
            if (_theme == null) return;
            _panel.color = new Color(1, 1, 1, _theme.HudInkOpacity);
            _focusRing.sprite = _theme.ModifierRing;
            _focusRing.color = _theme.Warning;
        }

        private Image CreateLayer(string layerName, Vector2 size)
        {
            var image = new GameObject(layerName, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(_group.transform, false);
            image.rectTransform.sizeDelta = size;
            image.raycastTarget = false;
            return image;
        }

        private void UpdatePresentation(bool immediate)
        {
            if (_theme == null) return;
            var player = UISvc.Party?.ActiveCharacter ?? UISvc.Actors?.Player;
            bool combat = player != null && player.GetCombat()?.IsInCombat == true;
            bool gamepad = _input?.ActiveDevice == ActiveInputDevice.Gamepad;
            bool lowHealth = gamepad && player != null && player.CurrentHealth > 0 &&
                player.CurrentHealth <= player.MaxHealth * _theme.QuickSlotLowHealth;
            bool held = gamepad && _modifier != null && _modifier.IsPressed() && _input.CurrentLayer == InputLayer.Level_0
                && !_input.IsPlayerActionInputSuppressed && !_input.IsRebindCaptureActive;
            _focusRing.enabled = held && _focusRing.sprite != null;
            bool reduce = UISvc.Settings?.Data?.reduceHudMotion == true;
            float alpha = held || lowHealth ? 1f : combat ? _theme.QuickSlotCombatAlpha : _theme.QuickSlotIdleAlpha;
            float scale = reduce ? 1f : held ? _theme.QuickSlotFocusScale :
                combat || lowHealth ? 1f : _theme.QuickSlotIdleScale;
            float step = immediate || reduce ? 1f : Time.unscaledDeltaTime / _theme.FocusDuration;
            // 바탕과 슬롯을 따로 흐려야 탐험 중에도 대기 시간은 선명하게 읽힌다.
            _baseAlpha = Mathf.MoveTowards(_baseAlpha, alpha, step);
            _panel.color = new Color(1, 1, 1, _theme.HudInkOpacity * _baseAlpha);
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].UpdatePresentation(_baseAlpha, lowHealth, _theme);
            _group.transform.localScale = Vector3.one * Mathf.MoveTowards(_group.transform.localScale.x, scale, step);
        }

        private bool HasSharedModifier()
        {
            if (_input == null || _input.ActiveDevice != ActiveInputDevice.Gamepad) return false;
            string shared = null;
            for (int i = 0; i < Actions.Length; i++)
            {
                var action = _input.GetAction(InputMapNames.PlayerAction, Actions[i]);
                string path = InputGlyphResolver.GetDirectionalModifier(action, DirectionPaths[i]);
                if (path == null || (i > 0 && path != shared)) return false;
                shared = path;
            }
            return true;
        }

        private void OnDeviceChanged(ActiveInputDevice device) => RefreshPrompts();

        private void RefreshPrompts()
        {
            _modifier = _input?.GetAction(InputMapNames.PlayerAction, PlayerAction.SkillModifier);
            bool shared = HasSharedModifier();
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].LayoutPrompt(Directions[i], shared);
        }

        protected override void RegisterInputEvents()
        {
            var input = Svc.Input;
            if (input == null)
                return;

            input.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Left,
                null, OnQuickSlotLeft, null, null, null, InputLayer.Level_0);
            input.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Right,
                null, OnQuickSlotRight, null, null, null, InputLayer.Level_0);
            input.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Up,
                null, OnQuickSlotUp, null, null, null, InputLayer.Level_0);
            input.RegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Down,
                null, OnQuickSlotDown, null, null, null, InputLayer.Level_0);
        }

        protected override void UnRegisterInputEvents()
        {
            var input = Svc.Input;
            if (input == null)
                return;

            input.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Left,
                null, OnQuickSlotLeft, null);
            input.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Right,
                null, OnQuickSlotRight, null);
            input.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Up,
                null, OnQuickSlotUp, null);
            input.UnRegisterInputEvent(InputMapNames.PlayerAction, PlayerAction.QuickSlot_Down,
                null, OnQuickSlotDown, null);
        }

        protected override void OnShow()
        {
            base.OnShow();
            PreparePanel();
            _input = Svc.Input;
            if (_input != null)
            {
                _input.OnActiveDeviceChanged += OnDeviceChanged;
                _input.OnBindingsChanged += RefreshPrompts;
                _input.OnBindingStructureChanged += RefreshPrompts;
            }
            RefreshPrompts();
            if (UISvc.Inventory != null)
                UISvc.Inventory.OnInventoryChanged += Refresh;
            UIQuickSlotAssignments.Changed += Refresh;
            Refresh();
            UpdatePresentation(true);
        }

        protected override void OnHide() => Unsubscribe();
        protected override void OnDispose() => Unsubscribe();

        private void Unsubscribe()
        {
            _modifier = null;
            if (_input != null)
            {
                _input.OnActiveDeviceChanged -= OnDeviceChanged;
                _input.OnBindingsChanged -= RefreshPrompts;
                _input.OnBindingStructureChanged -= RefreshPrompts;
                _input = null;
            }
            if (UISvc.Inventory != null)
                UISvc.Inventory.OnInventoryChanged -= Refresh;
            UIQuickSlotAssignments.Changed -= Refresh;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible)
                return;

            var inventory = UISvc.Inventory;
            for (int i = 0; i < _slots.Count; i++)
                _slots[i]?.RefreshCooldown(inventory);
            UpdatePresentation(false);
        }

        public void Refresh()
        {
            var inventory = UISvc.Inventory;
            UIQuickSlotAssignments.TryAssignStartingPotion(inventory);

            for (int i = 0; i < _slots.Count; i++)
                _slots[i]?.Refresh(inventory);
        }

        public void TryUseSlot(int slotIndex)
        {
            if ((uint)slotIndex >= (uint)_slots.Count)
                return;

            _slots[slotIndex]?.TryUse();
        }

        private void OnQuickSlotLeft(InputAction.CallbackContext context) => TryUseSlot(3);
        private void OnQuickSlotRight(InputAction.CallbackContext context) => TryUseSlot(1);
        private void OnQuickSlotUp(InputAction.CallbackContext context) => TryUseSlot(0);
        private void OnQuickSlotDown(InputAction.CallbackContext context) => TryUseSlot(2);
    }
}
