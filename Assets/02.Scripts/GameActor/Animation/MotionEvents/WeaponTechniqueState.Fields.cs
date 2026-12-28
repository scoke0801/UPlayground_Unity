using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private WeaponTechniqueEvent _aim;
        private Transform _following;
        private Vector3 _spot;
        private GameObject _reticle;
        private int _aimSlot;
        private float _aimTime;
        private bool _released;
        private readonly List<FallingArrow> _falling = new();

        private struct FallingArrow
        {
            public float Time;
            public PendingTarget Target;
            public AttackData Arrow;
            public int Stack;
        }

        internal bool ChoosingSpot => _aim != null && !_released;

        // 실제 기술을 시전한 칸을 기억한다. 같은 기술도 성장 화면의 배치에 따라 칸이 달라진다.
        internal void BeginAim(WeaponTechniqueEvent source, int slot, Transform target)
        {
            EndAim();
            _aim = source;
            _aimSlot = slot;
            _following = target;
            _spot = DefaultPoint(source, target);
            _released = false;
            _aimTime = 0;
        }

        private Vector3 DefaultPoint(WeaponTechniqueEvent source, Transform target)
        {
            Vector3 from = _actor.transform.position;
            return target != null && (target.position - from).sqrMagnitude <= source.range * source.range
                ? target.position : from + _actor.transform.forward * source.near;
        }

        internal void AimStep(float deltaTime)
        {
            if (!ChoosingSpot || _player == null || !_player.Animator.IsInfiniteLooping) return;
            var origin = _player.transform.position;
            var input = Vector3.ProjectOnPlane(_player.PlayerController.MoveInputVector, Vector3.up);
            if (input.sqrMagnitude > _aim.deadZone * _aim.deadZone)
            {
                _following = null;
                _spot += Vector3.ClampMagnitude(input, 1f) * (_aim.aimSpeed * deltaTime);
            }
            else if (_following != null && _following.gameObject.activeInHierarchy)
                _spot = Vector3.Lerp(_spot, _following.position, 1f - Mathf.Exp(-_aim.followRate * deltaTime));

            var flat = Vector3.ProjectOnPlane(_spot - origin, Vector3.up);
            _spot = origin + Vector3.ClampMagnitude(flat, _aim.range);
            if (Physics.Raycast(_spot + Vector3.up * _aim.range, Vector3.down, out var hit,
                    _aim.range * 2f, _obstacles, QueryTriggerInteraction.Ignore))
                _spot.y = hit.point.y;
            if (_reticle == null) _reticle = PlaceMarker(_aim, _spot, _aim.aimSeconds + _aim.delay);
            if (_reticle != null) _reticle.transform.position = _spot;
            _aimTime += deltaTime;
            if (_player.HoldingSkill(_aimSlot) && _aimTime < _aim.aimSeconds) return;
            _released = true;
            _player.Animator.BreakInfiniteLoop();
        }

        internal void EndAim()
        {
            if (_aim == null) return;
            if (_reticle != null) Object.Destroy(_reticle);
            _reticle = null;
            _following = null;
            _aim = null;
        }

        internal float ChantScale
        {
            get
            {
                for (int i = 0; i < _fields.Count; i++)
                {
                    var f = _fields[i];
                    if (f.Aura == null || f.Aura.chantScale <= 0f || f.Until <= Now) continue;
                    Vector3 delta = _actor.transform.position - f.Center;
                    delta.y = 0;
                    if (delta.sqrMagnitude < f.Radius * f.Radius) return f.Aura.chantScale;
                }
                return 1f;
            }
        }

        private void CastField(WeaponTechniqueEvent source)
        {
            LimitFields(source);
            int index = source.firstPhase;
            int spent = source.radiusPerCell > 0f ? Pour(Cells) : 0;
            var center = source == _aim ? _spot :
                DefaultPoint(source, _player != null ? _player.AimLockTarget : _ally.TechniqueTarget);
            var field = new Field
            {
                Center = center,
                Radius = source.radius + source.radiusPerCell * spent,
                FieldRadius = source.fieldRadius,
                Next = Now + source.delay,
                Until = Now + source.delay + source.duration,
                Interval = source.interval,
                First = Snapshot(index + spent),
                Source = source,
                Burst = source.limit > 0 ? Snapshot(index + 2) : null,
                Repeat = source.interval > 0 ? Snapshot(index + 1) : null,
                Marker = source == _aim ? _reticle : null
            };
            if (source == _aim)
            {
                _reticle = null;
                EndAim();
            }
            _fields.Add(field);
        }

        // 유성시는 표식 수만큼 추적 화살을 예약한다. 나머지 화살은 한 발마다 다른 자리에 떨어진다.
        private void TickShower(int index, Field field)
        {
            var e = field.Source;
            if (field.First != null)
            {
                int order = 0;
                foreach (var pair in _marks)
                {
                    MonsterActor enemy = pair.Key;
                    if (!pair.Value.Active(enemy, Now) || !enemy.CanTakeDamage()) continue;
                    var offset = enemy.transform.position - field.Center;
                    offset.y = 0;
                    float reach = field.Radius + e.chainMargin + (enemy.ActorController?.Motor?.Capsule.radius ?? 0f);
                    if (offset.sqrMagnitude > reach * reach) continue;
                    for (int j = 0; j < pair.Value.Count; j++)
                        _falling.Add(new FallingArrow
                        {
                            Time = field.Next + e.chainDelay + order++ * e.chainGap + e.fallSeconds,
                            Target = new PendingTarget(enemy), Arrow = field.First, Stack = pair.Value.Count
                        });
                }
                field.First = null;
                field.Next += e.fallSeconds;
            }
            while (field.Count < e.arrows && field.Next <= Now)
            {
                float theta = Random.value * Mathf.PI * 2f + field.Count * e.spreadAngle;
                float distance = Mathf.Sqrt((field.Count + .5f) / e.arrows) * field.Radius;
                var point = field.Center + new Vector3(Mathf.Sin(theta), 0f, Mathf.Cos(theta)) * distance;
                Sweep(point, point, field.FieldRadius, field.Repeat, _hits);
                if (!string.IsNullOrEmpty(e.burstKey)) Manager.ActorSvc.Objects?.ShowFX(e.burstKey, point);
                field.Count++;
                field.Next += field.Interval;
            }
            if (field.Count >= e.arrows) RemoveField(index);
            else _fields[index] = field;
        }

        private void TickFallingArrows()
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                var shot = _falling[i];
                var target = shot.Target.Current;
                if (target != null && Now < shot.Time) continue;
                _falling.RemoveAt(i);
                var arrow = shot.Arrow;
                if (target == null || !target.CanTakeDamage()) continue;
                float damage = arrow.damage, poise = arrow.poiseDamage, stagger = arrow.breakDamage;
                arrow.poiseDamage /= shot.Stack;
                arrow.breakDamage /= shot.Stack;
                bool landed = Strike(target, arrow);
                if (landed && _marks.TryGetValue(target, out var mark) && mark.Active(target, Now) && mark.Count > 0)
                {
                    mark.Count--;
                    if (mark.Count == 0) _marks.Remove(target);
                    else _marks[target] = mark;
                    arrow.damage = arrow.weaponHit.burstDamage;
                    arrow.breakDamage = arrow.weaponHit.burstBreak;
                    arrow.poiseDamage = 0;
                    Strike(target, arrow);
                }
                arrow.damage = damage;
                arrow.poiseDamage = poise;
                arrow.breakDamage = stagger;
            }
        }
    }
}
