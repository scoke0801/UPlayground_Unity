using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private WeaponTechniqueEvent _aim;
        private PendingTarget _following;
        private Vector3 _spot;
        private GameObject _reticle;
        private LineRenderer _perimeter;
        private int _aimSlot;
        private float _aimTime, _aimStarted;
        private bool _released, _aimInterrupted;
        private readonly List<FallingArrow> _falling = new();

        private struct FallingArrow
        {
            public float Time;
            public PendingTarget Target;
            public AttackData Arrow;
            public int Stack;
            public ArrowShowerView Shower;
            public WeaponTechniqueEvent Source;
        }

        internal bool ChoosingSpot => _aim != null && !_released;
        internal bool AimInterrupted => ChoosingSpot && (_aimInterrupted ||
            _player.GetCombat().LastInputInterruption >= _aimStarted);

        // 입력 계층이 꺼지는 경우에는 버튼 해제 콜백이 올 수도, 생략될 수도 있다.
        internal void InterruptAim()
        {
            if (ChoosingSpot) _aimInterrupted = true;
        }

        internal void BeginAim(WeaponTechniqueEvent source, int slot, Transform target)
        {
            EndAim();
            _aim = source;
            _aimSlot = slot;
            _aimStarted = Time.unscaledTime;
            _aimInterrupted = false;
            _released = false;
            _aimTime = 0;
            var enemy = target != null ? target.GetComponentInParent<MonsterActor>() : null;
            _following = new PendingTarget(enemy);
            _spot = DefaultPoint(source, _following.Current != null ? enemy.transform : null);
            if (enemy == null || (enemy.transform.position - _actor.transform.position).sqrMagnitude > source.range * source.range)
                _following = default;
            if (!TryPlaceSpot(_spot, out _spot))
                _spot = _actor.transform.position;
        }

        private Vector3 DefaultPoint(WeaponTechniqueEvent source, Transform target)
        {
            Vector3 from = _actor.transform.position;
            return target != null && (target.position - from).sqrMagnitude <= source.range * source.range
                ? target.position : from + _actor.transform.forward * source.near;
        }

        // 머리 위의 지붕을 지면으로 선택하지 않도록 먼저 시전자 높이에서 벽까지로 제한한다.
        private bool TryPlaceSpot(Vector3 requested, out Vector3 point)
        {
            Vector3 from = _actor.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(requested - from, Vector3.up);
            point = from + Vector3.ClampMagnitude(delta, _aim.range);
            if (!_aim.holdUntilRelease) return TryGround(point, _aim.range, out point);
            Vector3 eye = from + Vector3.up * _aim.aimHeight;
            Vector3 top = point + Vector3.up * _aim.aimHeight;
            if (Physics.Linecast(eye, top, out var wall, _obstacles, QueryTriggerInteraction.Ignore)
                && wall.normal.y < .5f)
                point = from + delta.normalized * Mathf.Max(0, wall.distance - _aim.wallGap);
            // 높은 천장 대신 현재 바닥과 이어지는 높이에서 탐색한다.
            float height = _aim.aimHeight + Mathf.Max(0, _spot.y - from.y);
            if (!Physics.Raycast(point + Vector3.up * height, Vector3.down, out var floor,
                height + _aim.range, _obstacles, QueryTriggerInteraction.Ignore)) return false;
            point = floor.point;
            return true;
        }

        private bool TryGround(Vector3 near, float height, out Vector3 point)
        {
            point = near;
            if (!Physics.Raycast(near + Vector3.up * height, Vector3.down, out var hit,
                    2 * height, _obstacles, QueryTriggerInteraction.Ignore)) return false;
            point.y = hit.point.y;
            return true;
        }

        // 지붕과 바닥을 함께 만났을 때는 원 중심의 높이에 가장 가까운 바닥을 따른다.
        private readonly RaycastHit[] _groundSamples = new RaycastHit[8];
        private Vector3 SurfacePoint(Vector3 point, float reach)
        {
            int count = Physics.RaycastNonAlloc(point + Vector3.up * reach, Vector3.down, _groundSamples,
                2 * reach, _obstacles, QueryTriggerInteraction.Ignore);
            float distance = reach;
            float y = point.y;
            for (int i = 0; i < count; i++)
            {
                ref readonly var hit = ref _groundSamples[i];
                float gap = Mathf.Abs(hit.point.y - point.y);
                if (gap >= distance || hit.normal.y < .5f) continue;
                y = hit.point.y;
                distance = gap;
            }
            point.y = y;
            return point;
        }

        private void MoveMarker()
        {
            if (!_reticle) return;
            _reticle.transform.position = _spot;
            if (!_perimeter) return;
            // 원 위 각 표본은 동일한 수평 반경을 유지하며 높이만 지형에 맞춘다.
            for (int i = 0; i < _perimeter.positionCount; i++)
            {
                float angle = 2 * Mathf.PI * i / _perimeter.positionCount;
                Vector3 rim = _spot + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * _aim.radius;
                var ground = SurfacePoint(rim, _aim.radius);
                _perimeter.SetPosition(i, ground + Vector3.up * _aim.markerLift);
            }
        }

        internal void AimStep(float deltaTime)
        {
            if (!ChoosingSpot || _player == null || !_player.Animator.IsInfiniteLooping) return;
            bool held = _player.HoldingSkill(_aimSlot);
            Vector3 requested = _spot;
            if (held)
            {
                var input = Vector3.ProjectOnPlane(_player.PlayerController.MoveInputVector, Vector3.up);
                if (input.sqrMagnitude > _aim.deadZone * _aim.deadZone)
                {
                    _following = default;
                    requested += Vector3.ClampMagnitude(input, 1f) * (_aim.aimSpeed * deltaTime);
                }
                else if (_following.Current is { } enemy)
                    requested = Vector3.Lerp(_spot, enemy.transform.position, 1f - Mathf.Exp(-_aim.followRate * deltaTime));
            }
            if (requested != _spot && TryPlaceSpot(requested, out var point))
                _spot = point;
            if (!_reticle)
            {
                _reticle = PlaceMarker(_aim, _spot, _aim.holdUntilRelease ? -1 : _aim.aimSeconds + _aim.delay);
                if (_reticle) _reticle.TryGetComponent(out _perimeter);
                MoveMarker();
            }
            else if (_reticle.transform.position != _spot) MoveMarker();
            _aimTime += deltaTime;
            if (_aim.KeepAiming(held, _aimTime)) return;
            _released = true;
            _player.Animator.BreakInfiniteLoop();
        }

        internal void EndAim()
        {
            if (_aim == null) return;
            if (_reticle != null) Object.Destroy(_reticle);
            _reticle = null;
            _perimeter = null;
            _following = default;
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

        private static ParticleSystem PlayLanding(GameObject prefab, Vector3 center, float radius,
            bool persistent = false, int capacity = 6, Quaternion? rotation = null)
        {
            if (!Manager.Services.TryGet<Manager.IParticleEffectService>(out var pool)) return null;
            var fx = pool.RentParticles(prefab, capacity);
            if (!fx) return null;
            fx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            fx.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            fx.transform.localScale = prefab.transform.localScale * radius;
            // 공격 방향을 전달하는 타격 효과는 판정 프레임에 첫 버스트를 표시한다.
            if (rotation.HasValue) fx.Simulate(.001f, true, true, false);
            fx.Play(true);
            if (!persistent) pool.ReturnAfterPlayback(fx);
            return fx;
        }

        private void CastField(WeaponTechniqueEvent source)
        {
            // 동료에게는 입력 루프가 없다. 플레이어의 중단된 예비 동작만 거절한다.
            if (_player != null && source.holdUntilRelease && (source != _aim || !_released)) return;
            LimitFields(source);
            int index = source.firstPhase;
            int spent = source.radiusPerCell > 0f ? Pour(Cells) : 0;
            var center = source == _aim ? _spot :
                DefaultPoint(source, _player != null ? _player.AimLockTarget : _ally.TechniqueTarget);
            if (source != _aim && source.holdUntilRelease) center = SurfacePoint(center, source.range);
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
            if (source.fallingVisual && source.delay > 0)
            {
                field.Falling = Object.Instantiate(source.fallingVisual,
                    center + Vector3.up * source.fallHeight, Quaternion.identity);
                field.Falling.transform.localScale *= source.visualScale;
            }
            if (source == _aim)
            {
                _reticle = null;
                EndAim();
            }
            _fields.Add(field);
        }

        // 낙하와 판정이 같은 지점을 소비한다. 추적 화살은 별도 예약이라 기본 분포를 밀지 않는다.
        private void TickShower(int index, Field field)
        {
            var e = field.Source;
            if (field.Points == null)
            {
                field.Points = UnityEngine.Pool.ListPool<Vector3>.Get();
                if (!string.IsNullOrEmpty(e.showerKey))
                {
                    var fx = Manager.ActorSvc.Objects?.ShowFX(e.showerKey, field.Center,
                        duration: e.duration + e.fallSeconds + e.delay);
                    if (fx) fx.TryGetComponent(out field.Shower);
                }
                int order = 0;
                foreach (var pair in _marks)
                {
                    MonsterActor enemy = pair.Key;
                    if (field.First == null || !pair.Value.Active(enemy, Now) || !enemy.CanTakeDamage()) continue;
                    var offset = enemy.transform.position - field.Center;
                    offset.y = 0;
                    float reach = field.Radius + e.chainMargin + (enemy.ActorController?.Motor?.Capsule.radius ?? 0f);
                    if (offset.sqrMagnitude > reach * reach) continue;
                    for (int j = 0; j < pair.Value.Count; j++)
                        _falling.Add(new FallingArrow
                        {
                            Time = field.Next + e.chainDelay + order++ * e.chainGap + e.fallSeconds,
                            Target = new PendingTarget(enemy), Arrow = field.First, Stack = pair.Value.Count,
                            Shower = field.Shower, Source = e
                        });
                }
                field.First = null;
                field.Next += e.fallSeconds;
            }

            float start = field.Next - field.Count * field.Interval - e.fallSeconds;
            while (field.Points.Count < e.arrows)
            {
                int n = field.Points.Count;
                float at = start + n * field.Interval;
                if (at > Now) break;
                float theta = Random.value * Mathf.PI * 2f + n * e.spreadAngle;
                float distance = Mathf.Sqrt((n + .5f) / e.arrows) * field.Radius;
                var point = field.Center + new Vector3(Mathf.Sin(theta), 0f, Mathf.Cos(theta)) * distance;
                var ground = SurfacePoint(point, field.Radius);
                field.Points.Add(ground);
                EmitArrow(field.Shower, e, ground, at + e.fallSeconds - Now, false);
            }
            while (field.Count < field.Points.Count && field.Next <= Now)
            {
                var point = field.Points[field.Count++];
                Sweep(point, point, field.FieldRadius, field.Repeat, _hits);
                if (field.Shower) field.Shower.Touch(point + Vector3.up * e.markerLift);
                if (!string.IsNullOrEmpty(e.burstKey)) Manager.ActorSvc.Objects?.ShowFX(e.burstKey, point);
                field.Next += field.Interval;
            }
            _fields[index] = field;
            if (field.Count >= e.arrows) RemoveField(index);
        }

        private static void EmitArrow(ArrowShowerView view, WeaponTechniqueEvent e, Vector3 point,
            float remaining, bool marked)
        {
            if (view && e.fallSeconds > 0)
                view.Launch(point, remaining, e.fallHeight / e.fallSeconds, marked ? e.trackingColor : e.showerColor);
        }

        private void TickFallingArrows()
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                var shot = _falling[i];
                var target = shot.Target.Current;
                if (target != null && Now < shot.Time)
                {
                    if (shot.Shower && Now >= shot.Time - shot.Source.fallSeconds)
                    {
                        EmitArrow(shot.Shower, shot.Source, target.transform.position, shot.Time - Now, true);
                        shot.Shower = null;
                        _falling[i] = shot;
                    }
                    continue;
                }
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
