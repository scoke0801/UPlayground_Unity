using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;

namespace UPlayGround.UI.InputPrompt
{
    // 조작 안내와 생명주기를 공유한다. 획득 효과는 같은 이미지를 재사용한다.
    internal sealed class WeaponResourceHud
    {
        private readonly WeaponResourceStyleSO _style;
        private readonly RectTransform _root;
        private sealed class Cell
        {
            public RawImage rim, fill, glint, rise;
            public float elapsed;
        }

        private readonly RawImage _icon;
        private readonly List<Cell> _cells = new();
        private WeaponType _weapon;
        private Color _tint;
        private int _capacity, _value = -1;
        private bool _animating;

        public WeaponResourceHud(RectTransform parent, WeaponResourceStyleSO style)
        {
            _style = style;
            _root = new GameObject("WeaponResource", typeof(RectTransform)).GetComponent<RectTransform>();
            _root.SetParent(parent, false);
            _root.anchorMin = _root.anchorMax = Vector2.one * .5f;
            _root.anchoredPosition = style.offset;
            _root.sizeDelta = new Vector2(1f, .32f) * style.size;
            var backdrop = Layer("배경", style.background, 1, .32f);
            // 칼끝처럼 빠지는 획의 투명 여백을 제외한다.
            backdrop.uvRect = new Rect(0, .355f, 1, .28f);
            backdrop.color = new Color(.87f, .92f, 1f, .76f);
            _icon = Layer("무기", null, .31f, .31f);
            _icon.rectTransform.anchoredPosition = new Vector2(-.21f, .02f) * style.size;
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
            _root.gameObject.SetActive(false);
            _animating = false;
            foreach (var cell in _cells) cell.rise.enabled = false;
            _value = -1;
        }

        private void Configure(WeaponType weapon, int capacity)
        {
            _weapon = weapon;
            _capacity = capacity;
            Hide();
            _icon.texture = null;
            foreach (var entry in _style.weapons)
            {
                if (entry.weapon != weapon) continue;
                _icon.texture = entry.icon;
                _tint = entry.tint;
                break;
            }
            if (_icon.texture == null) return;
            while (_cells.Count < capacity)
                _cells.Add(new Cell
                {
                    rise = Layer("획득", _style.glow, .21f, .34f),
                    rim = Layer("획 테두리", _style.stroke, 0, 0),
                    fill = Layer("단계", _style.stroke, 0, 0),
                    glint = Layer("잔광", _style.glint, .24f, .15f)
                });
            float spacing = _style.size * Mathf.Min(.155f, .49f / capacity);
            for (int i = 0; i < _cells.Count; ++i)
            {
                var cell = _cells[i];
                cell.rim.enabled = cell.fill.enabled = i < capacity;
                cell.glint.enabled = cell.rise.enabled = false;
                cell.rim.color = _style.trim;
                cell.rim.rectTransform.sizeDelta = new Vector2(.85f, .98f) * spacing + Vector2.one * 9;
                cell.fill.rectTransform.sizeDelta = new Vector2(.85f, .98f) * spacing;
                cell.rim.rectTransform.localRotation = cell.fill.rectTransform.localRotation =
                    Quaternion.Euler(0, 0, 24);
                float x = (i - (capacity - 1) * .5f) * spacing;
                cell.rim.rectTransform.anchoredPosition = cell.glint.rectTransform.anchoredPosition =
                    cell.fill.rectTransform.anchoredPosition = new Vector2(.145f * _style.size + x, x * .03f);
            }
        }

        public void Refresh(PlayerCombat combat)
        {
            if (combat == null) { if (_value >= 0) Hide(); return; }
            int value = combat.ReadWeaponResource(out var weapon, out int capacity);
            if (value < 0 || capacity <= 0 || weapon == WeaponType.NoWeapon)
            {
                if (_value >= 0) Hide();
                return;
            }
            if (_weapon != weapon || _capacity != capacity) Configure(weapon, capacity);
            if (_icon.texture == null) return;
            value = Mathf.Min(value, capacity);
            if (value == _value) return;
            bool gained = _value >= 0 && value > _value && UISvc.Settings?.Data?.reduceHudMotion != true;
            if (_value < 0) _root.gameObject.SetActive(true);
            for (int i = 0; i < capacity; ++i)
            {
                var cell = _cells[i];
                bool lit = i < value;
                cell.fill.color = lit ? _tint : _style.unlit;
                cell.glint.enabled = lit;
                cell.glint.color = new Color(1, .88f, .65f, _style.idleAlpha * value / capacity);
                if (!lit) cell.rise.enabled = false;
                else if (gained && i >= _value)
                {
                    cell.elapsed = 0;
                    cell.rise.enabled = _animating = true;
                }
            }
            _value = value;
        }

        public void Animate()
        {
            if (!_animating) return;
            _animating = false;
            bool reduced = UISvc.Settings?.Data?.reduceHudMotion == true;
            foreach (var cell in _cells)
            {
                var rise = cell.rise;
                if (!rise.enabled) continue;
                cell.elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(cell.elapsed / _style.riseSeconds);
                if (t >= 1 || reduced)
                {
                    rise.enabled = false;
                    continue;
                }
                _animating = true;
                float progress = Mathf.SmoothStep(0f, 1f, t);
                rise.rectTransform.anchoredPosition = cell.fill.rectTransform.anchoredPosition
                    + Vector2.up * ((.45f + progress) * _style.riseDistance);
                rise.rectTransform.localScale = Vector3.one * (.68f + .32f * progress);
                rise.color = new Color(_tint.r, _tint.g, _tint.b, Mathf.Sin(t * Mathf.PI) * _style.pulseAlpha);
            }
        }
    }
}
