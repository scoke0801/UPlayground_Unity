using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;

namespace UPlayGround.UI.InputPrompt
{
    // 조작 안내와 생명주기를 공유한다. 획득 효과는 같은 이미지를 재사용한다.
    internal sealed class WeaponResourceHud
    {
        private readonly WeaponResourceStyleSO _style;
        private readonly RectTransform _root;
        private sealed class Cell
        {
            public RawImage rim, empty, fill, glint;
            public float amount, elapsed, duration;
            public bool spending;
        }

        private readonly RawImage _icon;
        private readonly List<Cell> _cells = new();
        private WeaponType _weapon;
        private WeaponResourceStyleSO.Appearance _look;
        private float _fraction, _diameter;
        private int _capacity, _value = -1;
        private bool _animating;
        private bool _ready;
        private readonly RawImage _upper, _lower;
        private bool _lit, _lastLit;
        private float _coolFill = 1, _lastCoolFill = 1;
        private PlayerCombat _owner;
        private uint _coolingSequence;
        private UIWorldSpaceHudLayer _world;

        public WeaponResourceHud(RectTransform parent, WeaponResourceStyleSO style)
        {
            _style = style;
            _root = new GameObject("WeaponResource", typeof(RectTransform)).GetComponent<RectTransform>();
            _root.SetParent(parent, false);
            _root.anchorMin = _root.anchorMax = Vector2.one * .5f;
            _root.anchoredPosition = style.offset;
            _root.sizeDelta = new Vector2(1f, .32f) * style.size;
            UI_HUD_WorldMarker.Avoid(_root);
            var backdrop = Layer("배경", style.background, 1, .32f);
            // 칼끝처럼 빠지는 획의 투명 여백을 제외한다.
            backdrop.uvRect = new Rect(0, .355f, 1, .28f);
            backdrop.color = new Color(.87f, .92f, 1f, .94f);
            _icon = Layer("무기", null, .31f, .31f);
            _upper = Layer("타오름 위", style.stroke, .61f, .047f);
            _lower = Layer("타오름 아래", style.stroke, .61f, .047f);
            _upper.rectTransform.anchoredPosition = new Vector2(.14f, .10f) * style.size;
            _lower.rectTransform.anchoredPosition = new Vector2(.14f, -.10f) * style.size;
            _lower.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            _upper.color = _lower.color = style.burning;
            _upper.enabled = _lower.enabled = false;
            Hide();
        }

        private RawImage Layer(string name, Texture texture, float width, float height)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.rectTransform.SetParent(_root, false);
            image.rectTransform.sizeDelta = new Vector2(width, height) * _style.size;
            image.raycastTarget = false;
            image.texture = texture;
            return image;
        }

        public void Hide()
        {
            if (_world) _world.HideWeaponDisplay();
            _owner = null;
            HideCorner();
        }

        private void HideCorner()
        {
            _root.gameObject.SetActive(false);
            _animating = false;
            foreach (var cell in _cells) cell.duration = 0;
            _value = -1;
        }

        private RawImage Mask(string name, int column)
        {
            var image = Layer(name, null, 0, 0);
            image.uvRect = new Rect(column / 3f, 0, 1f / 3, 1);
            return image;
        }

        private void Configure(WeaponType weapon, int capacity)
        {
            HideCorner();
            _weapon = weapon;
            _capacity = capacity;
            _look = _style.Look(weapon);
            if ((_look.placement & WeaponResourceStyleSO.Placement.Corner) == 0 || !_look.icon || !_look.cellMasks) return;

            _icon.texture = _look.icon;
            var icon = _icon.rectTransform;
            icon.anchoredPosition = (new Vector2(-.255f, .02f) + _look.iconOffset / 350f) * _style.size;
            icon.sizeDelta = Vector2.one * (.384f * _style.size * _look.iconScale);
            icon.localRotation = Quaternion.Euler(0, 0, _look.iconRotation);
            while (_cells.Count < capacity)
                _cells.Add(new Cell
                {
                    empty = Mask("바탕", 1), rim = Mask("음각선", 0),
                    fill = Mask("충전", 1), glint = Mask("반사광", 2)
                });

            float spacing = _style.size * Mathf.Min(.166f, .53f / capacity);
            _diameter = spacing * .965f * (_look.cellScale > 0 ? _look.cellScale : 1);
            for (int i = 0; i < _cells.Count; ++i)
            {
                var cell = _cells[i];
                cell.rim.enabled = cell.empty.enabled = i < capacity;
                cell.glint.enabled = cell.fill.enabled = false;
                if (i >= capacity) continue;
                float x = (i - (capacity - 1) * .5f) * spacing;
                var center = new Vector2(.15f * _style.size + x, x * .03f)
                    + _look.cellOffset * (_style.size / 350f);
                cell.rim.texture = cell.empty.texture = cell.fill.texture = cell.glint.texture = _look.cellMasks;
                cell.rim.rectTransform.sizeDelta = cell.empty.rectTransform.sizeDelta = Vector2.one * _diameter;
                cell.rim.rectTransform.anchoredPosition = cell.empty.rectTransform.anchoredPosition = center;
                cell.empty.color = _look.empty;
                cell.amount = -1;
            }
        }

        public void Refresh(PlayerActor player)
        {
            var combat = player && player.isActiveAndEnabled && player.IsAlive() ? player.GetCombat() : null;
            if (combat == null) { Hide(); return; }
            var state = combat.ReadWeaponDisplay();
            if (!_world) _world = UISvc.UI?.WorldSpaceHudLayer;
            if (_world) _world.RefreshWeaponDisplay(player, combat, state, _style);
            if (_owner == combat && _weapon == state.Weapon && _coolingSequence != state.CoolingSequence &&
                !string.IsNullOrEmpty(_style.coolingSound))
                Svc.Sound?.Play(_style.coolingSound, player.transform.position, _style.cueVolume);
            _owner = combat;
            _coolingSequence = state.CoolingSequence;
            _lit = state.Lit;
            _coolFill = _style.coolingSeconds > 0 ? Mathf.Clamp01(state.Cooling / _style.coolingSeconds) : 1;
            Present(state.Weapon, state.Capacity, state.Value, state.Fraction);
        }

        private void Present(WeaponType weapon, int capacity, int value, float fraction)
        {
            if (value < 0 || capacity <= 0 || weapon == WeaponType.NoWeapon)
            {
                if (_value >= 0) HideCorner();
                return;
            }
            if (_weapon != weapon || _capacity != capacity) Configure(weapon, capacity);
            if ((_look.placement & WeaponResourceStyleSO.Placement.Corner) == 0) return;
            if (!_look.icon || !_look.cellMasks) return;
            value = Mathf.Min(value, capacity);
            fraction = value == capacity ? 0 : Mathf.Clamp01(fraction);
            bool burning = _lit && value > 0;
            _upper.enabled = _lower.enabled = burning;
            bool ready = (burning || capacity == 3 && value == capacity) && UISvc.Settings?.Data?.reduceHudMotion != true;
            if (ready != _ready)
            {
                _ready = ready;
                _icon.material = ready ? _style.readyMaterial : null;
            }
            if (value == _value && fraction == _fraction && _lastLit == _lit && _lastCoolFill == _coolFill) return;

            bool animate = _value >= 0 && UISvc.Settings?.Data?.reduceHudMotion != true;
            bool full = value == capacity && _value < capacity;
            for (int i = 0; i < capacity; ++i)
            {
                var cell = _cells[i];
                float amount = i < value ? 1 : i == value ? fraction : 0;
                if (i == value - 1) amount *= _coolFill;
                if (_value >= 0 && amount == cell.amount && !full && _lastLit == _lit) continue;
                // 연속 축적 중에는 이미 완성된 칸의 연출을 다시 시작하지 않는다.
                bool spent = cell.amount >= 1 && amount < 1;
                bool gained = amount >= 1 && (cell.amount < 1 || full);
                cell.duration = animate && (spent || gained) ? (spent ? _style.spendSeconds : _style.riseSeconds) : 0;
                cell.spending = spent;
                cell.elapsed = 0;
                cell.amount = amount;
                cell.fill.enabled = cell.glint.enabled = amount > 0;
                cell.rim.enabled = true;
                cell.empty.enabled = amount < 1;
                if (amount > 0)
                {
                    // 채움과 반사광의 UV를 함께 잘라 문양이 늘어나지 않도록 한다.
                    var pos = cell.rim.rectTransform.anchoredPosition + Vector2.down * ((1 - amount) * _diameter * .5f);
                    cell.fill.rectTransform.anchoredPosition = cell.glint.rectTransform.anchoredPosition = pos;
                    cell.fill.rectTransform.sizeDelta = cell.glint.rectTransform.sizeDelta = new Vector2(_diameter, amount * _diameter);
                    cell.fill.uvRect = new Rect(1f / 3, 0, 1f / 3, amount);
                    cell.glint.uvRect = new Rect(2f / 3, 0, 1f / 3, amount);
                }
                _animating |= cell.duration > 0;
                Tint(cell, 0);
            }
            _value = value;
            _lastLit = _lit;
            _lastCoolFill = _coolFill;
            _fraction = fraction;
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
        }

        private void Tint(Cell cell, float pulse)
        {
            cell.rim.color = Color.Lerp(cell.amount >= 1 ? _look.highlight : _style.trim, cell.spending ? _look.tint : _look.highlight, pulse);
            if (cell.amount <= 0) return;
            var tint = _weapon == WeaponType.Spear ? (_lit ? _style.burning : _style.ember) : _look.tint;
            cell.fill.color = Color.Lerp(tint, _look.highlight, pulse * .45f);
            var light = _look.highlight;
            light.a *= Mathf.Lerp(_style.idleAlpha, 1, pulse);
            cell.glint.color = light;
        }

        public void Animate()
        {
            if (!_animating) return;
            _animating = false;
            bool reduced = UISvc.Settings?.Data?.reduceHudMotion == true;
            foreach (var cell in _cells)
            {
                if (cell.duration <= 0) continue;
                cell.elapsed += Time.unscaledDeltaTime;
                float t = reduced ? 1 : Mathf.Clamp01(cell.elapsed / cell.duration);
                if (t >= 1)
                {
                    cell.duration = 0;
                    Tint(cell, 0);
                    continue;
                }
                _animating = true;
                Tint(cell, _style.pulseAlpha * (cell.spending ? 1 - t : Mathf.Sin(t * Mathf.PI)));
            }
        }
    }
}
