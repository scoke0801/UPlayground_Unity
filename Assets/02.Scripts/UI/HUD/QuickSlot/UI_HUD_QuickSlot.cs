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
    /// 메인 초상 오른쪽의 소모품 퀵슬롯.
    /// PlayerAction의 방향별 QuickSlot 액션으로 등록 아이템을 사용한다.
    /// </summary>
    public sealed class UI_HUD_QuickSlot : UI_Base
    {

        [SerializeField] private List<UIHudQuickSlotEntry> _slots = new();
        private IInputService _input;
        private CanvasGroup _group;
        private HudGoldTrim _centerKnot;
        private readonly Image[] _links = new Image[4];
        private UIVisualThemeSO _theme;
        private InputAction _modifier;
        private float _baseAlpha = 1f;

        internal void SetInk(Texture2D ink)
        {
            foreach (var slot in _slots) slot.SetInk(ink);
        }

        private void PreparePanel()
        {
            if (_group == null)
            {
                var size = Vector2.one * 256;
                var root = (RectTransform)transform;
                if (!TryGetComponent<UISafeAreaFitter>(out var fitter)) fitter = gameObject.AddComponent<UISafeAreaFitter>();
                fitter.SetCorner(Vector2.zero);
                root.pivot = Vector2.one * .5f;
                root.anchoredPosition = new Vector2(1012, 140);
                root.localScale = Vector3.one * .78f;
                root.sizeDelta = size;
            UI_HUD_WorldMarker.Avoid(root);
                _group = new GameObject("QuickSlotGroup", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
                _group.transform.SetParent(transform, false);
                ((RectTransform)_group.transform).sizeDelta = size;
                _group.blocksRaycasts = false;
                // 반투명한 빈 칸 안으로 선이 비치지 않게 네 칸 사이의 호만 그린다.
                for (int i = 0; i < _links.Length; i++)
                {
                    var link = new GameObject("SlotLink", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    link.transform.SetParent(_group.transform, false);
                    link.rectTransform.sizeDelta = Vector2.one * 180;
                    link.rectTransform.localRotation = Quaternion.Euler(0, 0, -32 - 90 * i);
                    link.type = Image.Type.Filled;
                    link.fillMethod = Image.FillMethod.Radial360;
                    link.fillOrigin = (int)Image.Origin360.Top;
                    link.fillClockwise = true;
                    link.fillAmount = 26f / 360f;
                    link.color = new Color(1, 1, 1, .44f);
                    link.raycastTarget = false;
                    _links[i] = link;
                }
                _centerKnot = HudGoldTrim.Create(_group.transform, HudGoldTrim.Shape.Knot, Vector2.one * 28, Vector2.zero);
                for (int i = 0; i < _slots.Count; i++)
                {
                    _slots[i].transform.SetParent(_group.transform, false);
                    _slots[i].PrepareLayout(i);
                }
            }

            _theme = UIVisualThemeProvider.Current;
            var ring = _theme ? _theme.ModifierRing : null;
            foreach (var link in _links)
            {
                link.sprite = ring;
                link.enabled = ring != null;
            }
            foreach (var slot in _slots) slot.SetRing(ring);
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
            bool reduce = UISvc.Settings?.Data?.reduceHudMotion == true;
            float alpha = held || lowHealth ? 1f : Mathf.Max(.92f, _theme.QuickSlotCombatAlpha);
            float scale = reduce ? 1f : held ? _theme.QuickSlotFocusScale :
                combat || lowHealth ? 1f : _theme.QuickSlotIdleScale;
            float step = immediate || reduce ? 1f : Time.unscaledDeltaTime / _theme.FocusDuration;
            // 바탕과 슬롯을 따로 흐려야 탐험 중에도 대기 시간은 선명하게 읽힌다.
            _baseAlpha = Mathf.MoveTowards(_baseAlpha, alpha, step);
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].UpdatePresentation(_baseAlpha, lowHealth, _theme);
            _group.transform.localScale = Vector3.one * Mathf.MoveTowards(_group.transform.localScale.x, scale, step);
        }

        private void OnDeviceChanged(ActiveInputDevice device) => RefreshPrompts();

        private void RefreshPrompts()
        {
            _modifier = _input?.GetAction(InputMapNames.PlayerAction, PlayerAction.SkillModifier);
            bool gamepad = _input?.ActiveDevice == ActiveInputDevice.Gamepad;
            foreach (var slot in _slots) slot.LayoutPrompt(gamepad);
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
            // 아래 칸의 키가 가운데까지 올라오므로 장식과 겹치지 않게 한다.
            if (_centerKnot) _centerKnot.enabled = _slots.Count <= 2 || !_slots[2].HasItem;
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
