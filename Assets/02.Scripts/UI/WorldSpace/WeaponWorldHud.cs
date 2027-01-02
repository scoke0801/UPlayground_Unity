using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using Look = UPlayGround.UI.WeaponResourceStyleSO.Appearance;
using Placement = UPlayGround.UI.WeaponResourceStyleSO.Placement;

namespace UPlayGround.UI
{
    /// <summary>체력바의 인지 여부와 독립적으로 조작자의 표식과 자세를 표시한다.</summary>
    internal sealed class WeaponWorldHud
    {
        private readonly RectTransform _root;
        private readonly WeaponResourceStyleSO _style;
        private readonly List<PlayerCombat.TargetMark> _marks = new();
        private readonly List<MarkView> _views = new();
        private PlayerActor _owner;
        private Waist _waist;

        internal WeaponWorldHud(Transform parent, WeaponResourceStyleSO style)
        {
            _style = style;
            _root = Panel(parent, "무기 상태");
        }

        internal void Dispose() => Object.Destroy(_root.gameObject);

        private static RectTransform Panel(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        private static RawImage Image(Transform parent, string name, Texture texture, Vector2 size, Vector2 pos, float angle = 0)
        {
            var rect = Panel(parent, name);
            rect.sizeDelta = size;
            rect.anchoredPosition = pos;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private static bool Project(Camera camera, RectTransform canvas, Vector3 world, out Vector2 local)
        {
            local = default;
            var screen = camera.WorldToScreenPoint(world);
            return screen.z > 0 && camera.pixelRect.Contains(screen) &&
                   RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out local);
        }

        internal void Hide()
        {
            if (!_owner && !_root.gameObject.activeSelf) return;
            _owner = null;
            _marks.Clear();
            foreach (var view in _views) view.Release();
            _root.gameObject.SetActive(false);
        }

        internal void Refresh(PlayerActor player, PlayerCombat combat, PlayerCombat.WeaponDisplay state,
            Camera camera, RectTransform canvas)
        {
            if (!camera || !canvas) { Hide(); return; }
            var look = _style.Look(state.Weapon);
            bool beside = state.Stages > 0 && (look.placement & Placement.Beside) != 0;
            bool targets = (look.placement & Placement.Target) != 0;
            if (!targets && !beside) { Hide(); return; }
            bool switched = _owner != player;
            if (switched) Hide();
            _owner = player;
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);

            if (targets) combat.CopyTargetMarks(_marks);
            else _marks.Clear();
            foreach (var view in _views) view.Used = false;
            bool reduced = UISvc.Settings?.Data?.reduceHudMotion == true;
            foreach (var mark in _marks)
            {
                var view = Acquire(mark);
                view.Used = true;
                bool visible = Project(camera, canvas, view.Position(_style), out var point);
                view.Show(_style, look, mark, point, visible, reduced, switched);
            }
            foreach (var view in _views)
                if (!view.Used && !ReferenceEquals(view.Target, null)) view.Release();

            if (beside && Project(camera, canvas, player.transform.position + Vector3.up * _style.waistHeight, out var waist))
            {
                _waist ??= new Waist(_root, _style);
                _waist.Show(_style, look, state, waist + _style.waistOffset);
            }
            else _waist?.Hide();
        }

        private MarkView Acquire(PlayerCombat.TargetMark mark)
        {
            MarkView free = null;
            foreach (var view in _views)
            {
                if (view.Target == mark.Target && view.Activation == mark.Activation) return view;
                if (!view.Target) free = view;
            }
            if (free == null)
            {
                free = new MarkView(_root, _style);
                _views.Add(free);
            }
            free.Bind(mark.Target, mark.Activation);
            return free;
        }

        // 세 칸 텍스처에서 같은 높이의 채움과 반사광을 잘라낸다.
        private sealed class Glyph
        {
            internal readonly RectTransform Root;
            private readonly RawImage _base, _rim, _fill, _light;

            internal Glyph(RectTransform parent)
            {
                Root = Panel(parent, "문양");
                _base = Layer(1);
                _rim = Layer(0);
                _fill = Layer(1);
                _light = Layer(2);
            }

            private RawImage Layer(int index)
            {
                var image = Image(Root, "획", null, Vector2.zero, Vector2.zero);
                var rect = image.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                image.uvRect = new Rect(index / 3f, 0, 1f / 3, 1);
                return image;
            }

            internal void Set(WeaponResourceStyleSO style, Look look, float amount, float size, bool white)
            {
                Root.sizeDelta = Vector2.one * size;
                _base.texture = _rim.texture = _fill.texture = _light.texture = look.cellMasks;
                _base.color = look.empty;
                _rim.color = amount >= 1 ? look.highlight : style.trim;
                _fill.color = white ? Color.white : look.tint;
                _light.color = white ? Color.white : look.highlight;
                _fill.enabled = _light.enabled = amount > 0;
                if (amount <= 0) return;
                _fill.rectTransform.anchorMax = _light.rectTransform.anchorMax = new Vector2(1, amount);
                _fill.uvRect = new Rect(1f / 3, 0, 1f / 3, amount);
                _light.uvRect = new Rect(2f / 3, 0, 1f / 3, amount);
            }
        }

        private sealed class MarkView
        {
            internal MonsterActor Target;
            internal uint Activation;
            internal bool Used;
            private bool _boss;
            private Transform _socket;
            private Collider _body;
            private int _previous;
            private readonly RectTransform _panel;
            private readonly CanvasGroup _opacity;
            private readonly Glyph[] _arrows = new Glyph[3];
            private readonly RawImage _seal, _spark, _warning;

            internal MarkView(RectTransform parent, WeaponResourceStyleSO style)
            {
                _panel = Panel(parent, "화살 표식");
                _opacity = _panel.gameObject.AddComponent<CanvasGroup>();
                _opacity.blocksRaycasts = false;
                float size = style.markSize;
                for (int i = 0; i < 3; ++i)
                {
                    var arrow = _arrows[i] = new Glyph(_panel);
                    int side = i - 1;
                    arrow.Root.localRotation = Quaternion.Euler(0, 0, 45 - side * 34);
                    arrow.Root.anchoredPosition = new Vector2(side * .45f, side == 0 ? .06f : -.07f) * size;
                }
                _seal = Image(_panel, "매듭", null, Vector2.one * (size * .14f), Vector2.down * (size * .44f), 45);
                _seal.color = style.trim;
                _spark = Image(_panel, "빛", style.glint, Vector2.one * size, Vector2.up * (size * .57f));
                _warning = Image(_panel, "만료", null, Vector2.zero, Vector2.down * (size * .64f));
                _warning.color = style.warning;
            }

            internal void Bind(MonsterActor enemy, uint activation)
            {
                Target = enemy;
                Activation = activation;
                _previous = 0;
                _boss = enemy.Grade == MonsterActorGrade.Boss;
                _socket = enemy.GetSocket(ActorSocketType.UI_HpBar);
                _body = _boss && !_socket ? enemy.ActorController?.Motor?.Capsule : null;
            }

            internal Vector3 Position(WeaponResourceStyleSO style)
            {
                if (_socket) return _socket.position;
                if (_body)
                {
                    var bounds = _body.bounds;
                    return bounds.center + Vector3.up * bounds.extents.y;
                }
                return Target.transform.position + Vector3.up * style.fallbackHeight;
            }

            internal void Release()
            {
                Target = null;
                _socket = null;
                _body = null;
                _panel.gameObject.SetActive(false);
            }

            internal void Show(WeaponResourceStyleSO style, Look look, PlayerCombat.TargetMark mark,
                Vector2 point, bool visible, bool reduced, bool switched)
            {
                bool full = mark.Count == 3;
                if (!switched && visible && full && _previous < 3 && !string.IsNullOrEmpty(style.fullMarkSound))
                    Svc.Sound?.Play(style.fullMarkSound, Target.transform.position, style.cueVolume);
                _previous = mark.Count;
                if (_panel.gameObject.activeSelf != visible) _panel.gameObject.SetActive(visible);
                if (!visible) return;
                _panel.anchoredPosition = point + (_boss ? style.bossOffset : style.markOffset);
                _panel.localScale = Vector3.one * (full ? 1.04f : .88f);
                for (int i = 0; i < 3; i++)
                {
                    bool on = full || (mark.Count == 1 ? i == 1 : i != 1);
                    _arrows[i].Set(style, look, on ? 1 : 0, style.markSize * (i == 1 ? 1 : .9f), full);
                }
                _seal.enabled = _spark.enabled = full;
                bool expiring = mark.Remaining < style.expirySeconds;
                _opacity.alpha = expiring && !reduced
                    ? .76f + .24f * Mathf.Cos(mark.Remaining * Mathf.PI * 2 * style.pulseFrequency) : 1;
                _warning.enabled = reduced && expiring;
                if (_warning.enabled)
                    _warning.rectTransform.sizeDelta = new Vector2(style.markSize * mark.Remaining / style.expirySeconds, 4);
            }
        }

        private sealed class Waist
        {
            private readonly RectTransform _panel, _column, _meter;
            private readonly List<Glyph> _cells = new();
            private readonly RawImage _ink, _fill, _tick, _shine;
            private readonly RawImage[] _hatch = new RawImage[7];
            private readonly TextMeshProUGUI _blocked;
            private readonly WeaponDrawArc _arc;

            internal Waist(RectTransform root, WeaponResourceStyleSO style)
            {
                _panel = Panel(root, "허리 옆");
                _column = Panel(_panel, "단계");
                _ink = Image(_column, "먹선", style.background, Vector2.zero, Vector2.zero, 93);
                _ink.uvRect = new Rect(0, .355f, 1, .28f);
                _meter = Panel(_column, "잔량");
                _meter.anchoredPosition = Vector2.right * (style.spacing * .95f);
                float h = style.spacing * 3;
                Image(_meter, "테", null, new Vector2(19, h + 4), Vector2.zero).color = style.trim;
                Image(_meter, "속", null, new Vector2(16, h), Vector2.zero).color = style.unlit;
                _fill = Image(_meter, "남은 양", null, Vector2.zero, Vector2.down * (h * .5f));
                _fill.rectTransform.pivot = new Vector2(.5f, 0);
                _tick = Image(_meter, "기준", null, new Vector2(32, 4), Vector2.zero);
                _tick.color = Color.white;
                for (int i = 0; i < _hatch.Length; i++)
                    _hatch[i] = Image(_meter, "빗금", null, new Vector2(23, 4),
                        Vector2.up * ((i - 3) * h / 7), 35);
                var label = Panel(_column, "회전 불가");
                label.sizeDelta = new Vector2(190, 42);
                label.anchoredPosition = new Vector2(15, -h * .72f);
                _blocked = label.gameObject.AddComponent<TextMeshProUGUI>();
                _blocked.raycastTarget = false;
                _blocked.fontSize = 26;
                _blocked.alignment = TextAlignmentOptions.Center;
                _blocked.outlineWidth = .22f;
                var ring = Panel(_panel, "당기기");
                ring.sizeDelta = Vector2.one * (style.arcRadius * 2);
                ring.gameObject.AddComponent<CanvasRenderer>();
                _arc = ring.gameObject.AddComponent<WeaponDrawArc>();
                _arc.raycastTarget = false;
                _shine = Image(_panel, "섬광", style.glint, Vector2.zero, Vector2.zero);
            }

            internal void Hide() => _panel.gameObject.SetActive(false);

            internal void Show(WeaponResourceStyleSO style, Look look, PlayerCombat.WeaponDisplay state, Vector2 at)
            {
                _panel.gameObject.SetActive(true);
                _panel.anchoredPosition = state.Drawing ? at + Vector2.right * (style.arcRadius * .23f) : at;
                _arc.gameObject.SetActive(state.Drawing);
                _column.gameObject.SetActive(!state.Drawing);
                _shine.enabled = state.Flash;
                _shine.rectTransform.sizeDelta = Vector2.one * style.cellSize * (state.Drawing ? 1.12f : 2f);
                if (state.Drawing)
                {
                    _arc.Set(style, state.Progress, state.Meter, state.Flash);
                    _shine.rectTransform.anchoredPosition = WeaponDrawArc.Point(1, 1) * style.arcRadius;
                    return;
                }

                _shine.rectTransform.anchoredPosition = Vector2.up * style.spacing;
                _ink.rectTransform.sizeDelta = new Vector2((state.Stages + 1) * style.spacing, style.cellSize * 1.26f);
                while (_cells.Count < state.Stages) _cells.Add(new Glyph(_column));
                for (int i = 0; i < _cells.Count; i++)
                {
                    var cell = _cells[i];
                    cell.Root.gameObject.SetActive(i < state.Stages);
                    if (i >= state.Stages) continue;
                    cell.Root.anchoredPosition = Vector2.up * ((i - (state.Stages - 1) * .5f) * style.spacing);
                    float amount = Mathf.Clamp01(state.Progress - i);
                    cell.Set(style, look, amount, style.cellSize * (amount >= 1 ? 1 : .82f), state.Flash);
                }
                _meter.gameObject.SetActive(state.Meter >= 0);
                bool low = state.Progress == 0 && state.Threshold > 0 && state.Meter < state.Threshold;
                _blocked.enabled = low || state.ReleaseRequired;
                if (_blocked.enabled) _blocked.text = state.ReleaseRequired ? "버튼 떼기" : "숨 부족";
                if (state.Meter < 0) return;
                float h = style.spacing * 3;
                _fill.rectTransform.sizeDelta = new Vector2(12, h * state.Meter);
                _fill.color = state.ReleaseRequired ? style.trim : low ? style.warning :
                    look.weapon == WeaponType.GreatSword ? look.tint : style.breath;
                _tick.enabled = state.Threshold > 0;
                _tick.rectTransform.anchoredPosition = Vector2.up * ((state.Threshold - .5f) * h);
                foreach (var line in _hatch) line.enabled = state.ReleaseRequired;
            }
        }
    }
}
