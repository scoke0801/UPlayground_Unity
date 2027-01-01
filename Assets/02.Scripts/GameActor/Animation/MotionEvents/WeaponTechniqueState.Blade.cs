using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using Kind = UPlayGround.Data.Event.WeaponTechniqueEvent.Kind;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private WeaponTechniqueEvent _bladeMove, _crack;
        private Vector3 _origin, _forward, _motion, _bitePoint, _crackOrigin, _crackForward;
        private float _moveStart, _crackStart, _length;
        private PendingTarget _prey;
        private Transform _held, _grip;
        private ParentConstraint _handConstraint;
        private AimConstraint _aimConstraint;
        private bool _wasAiming;
        private Quaternion _worldGrip;
        private Vector3 _homeScale;
        private int _gripIndex;
        private float _orbitRadius;
        private Vector3 _homePosition, _lastBlade;
        private Quaternion _homeRotation;
        private bool _constrained;
        private AttackData _grind, _eruption;
        private readonly Dictionary<MonsterActor, (float time, int count)> _grinds = new();
        private readonly HashSet<MonsterActor> _split = new(), _erupted = new();
        private readonly List<PendingTarget> _hooks = new(6);
        private int _row;
        internal bool BladeAway => _held != null;
        internal bool RollingBlade => _bladeMove?.technique == Kind.Roll && Now < _moveStart + _bladeMove.duration;

        private MonsterActor ClosestBladeTarget(float range)
        {
            var origin = _actor.transform.position + Vector3.up;
            var preferred = _player != null ? _player.AimLockTarget : _ally.TechniqueTarget;
            if (preferred && preferred.GetComponentInParent<MonsterActor>() is MonsterActor locked &&
                locked.CanTakeDamage() && Vector3.Distance(_actor.transform.position, locked.transform.position) <= range &&
                !Blocked(origin, locked.transform.position + Vector3.up)) return locked;
            int count = Physics.OverlapSphereNonAlloc(origin, range, _nearby, _mask, QueryTriggerInteraction.Collide);
            MonsterActor best = null;
            float distance = range;
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    !enemy.CanTakeDamage() || !CombatRelationUtility.CanTarget(_actor, enemy)) continue;
                Vector3 point = enemy.transform.position + Vector3.up;
                float d = Vector3.Distance(point, origin);
                if (d > distance || Blocked(origin, point)) continue;
                best = enemy;
                distance = d;
            }
            return best;
        }

        internal bool WantsBlade(Kind move, MonsterActor target, bool leadersTarget)
        {
            if (target == null || !target.CanTakeDamage()) return false;
            var p = _actor.transform.position;
            float gap = Vector3.Distance(p, target.transform.position);
            bool open = target.BreakGauge?.IsExposed == true || target.CurrentReactionState == CombatReactionState.Stun;
            bool boss = target.Grade == MonsterActorGrade.Boss;
            int n = Physics.OverlapSphereNonAlloc(p, Rotation.groupRange, _nearby, _mask, QueryTriggerInteraction.Collide);
            _hits.Clear();
            for (int i = 0; i < n; i++)
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is MonsterActor enemy && enemy.CanTakeDamage() &&
                    !Blocked(p + Vector3.up, enemy.transform.position + Vector3.up)) _hits.Add(enemy);
            return move switch
            {
                Kind.Hook => boss ? gap > Rotation.hookGap : _hits.Count > 1 && !leadersTarget,
                Kind.Crescent => gap < Rotation.groupRange,
                Kind.Retreat => gap > Rotation.biteGap || _carried > 0,
                Kind.Wrench => target.Combat?.IsGuarding == true || open || boss,
                Kind.Fissure => open || _hits.Count > 2 || boss && _carried > 1,
                Kind.Roll => _hits.Count > 1 || open,
                _ => true
            };
        }

        internal bool SteerBlade(ref Quaternion rotation, float dt)
        {
            if (!RollingBlade || _player == null) return false;
            Vector3 input = _player.PlayerController.MoveInputVector;
            if (input.sqrMagnitude > 0.01f)
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(input), _bladeMove.followRate * Mathf.Rad2Deg * dt);
            return true;
        }

        private bool ActivateRotation(WeaponTechniqueEvent e)
        {
            if (e.technique < Kind.PrimeRotation) return false;
            var pos = _actor.transform.position;
            var facing = _actor.transform.forward;
            switch (e.technique)
            {
                case Kind.PrimeRotation:
                    _primeUntil = Now + Rotation.prime;
                    break;
                case Kind.LoadRotation:
                    _loaded = Now <= _carryUntil ? _carried : 0;
                    _carried = 0;
                    _resumeLaps = e.returnHit && _loaded > 0 ? _laps + 1 : 0;
                    var attack = _player != null ? _player.GetCombat().CurrentAttackData : _ally.TechniqueAttack;
                    if (attack != null && !e.returnHit)
                    {
                        float scale = 1 + _loaded * Rotation.lend;
                        attack.damageMultiplier *= scale;
                        attack.damage *= scale;
                    }
                    break;
                case Kind.Crescent:
                    if (!_actor.TryGetSocket(ActorSocketType.Weapon, out _held) || !_held)
                    {
                        var model = _actor.Animator.GetComponentInParent<Components.CharacterModelData>();
                        if (model) model.TryGetSocket(ActorSocketType.Weapon, out _held);
                    }
                    if (_held && _held != _actor.transform)
                    {
                        _grip = _held.parent;
                        _gripIndex = _held.GetSiblingIndex();
                        _homePosition = _held.localPosition;
                        _homeRotation = _held.localRotation;
                        _worldGrip = _held.rotation;
                        _homeScale = _held.localScale;
                        _handConstraint = _held.GetComponent<ParentConstraint>();
                        _aimConstraint = _held.GetComponent<AimConstraint>();
                        _constrained = _handConstraint && _handConstraint.constraintActive;
                        _wasAiming = _aimConstraint && _aimConstraint.constraintActive;
                        if (_constrained) _handConstraint.constraintActive = false;
                        if (_wasAiming) _aimConstraint.constraintActive = false;
                        _held.SetParent(_actor.transform, true);
                    }
                    else _held = null;
                    _grinds.Clear();
                    _lastBlade = pos + Vector3.up;
                    _grind = Snapshot(e.firstPhase);
                    StartBlade(e);
                    var aimed = ClosestBladeTarget(e.range);
                    var aim = aimed ? Vector3.ProjectOnPlane(aimed.transform.position - pos, Vector3.up) : Vector3.zero;
                    if (aim.sqrMagnitude > 0.01f) _forward = aim.normalized;
                    _orbitRadius = aimed ? Mathf.Clamp(aim.magnitude, e.near, e.range) : e.range * e.ratio;
                    break;
                case Kind.CatchBlade:
                    FinishBlade();
                    var cut = Snapshot(e.firstPhase);
                    int n = Physics.OverlapSphereNonAlloc(pos, e.radius, _nearby, _mask, QueryTriggerInteraction.Collide);
                    _hits.Clear();
                    for (int i = 0; i < n; i++)
                        if (CombatHitDetector.ResolveDamageable(_nearby[i]) is MonsterActor foe && _hits.Add(foe) &&
                            Vector3.Dot(foe.transform.position - pos, facing) > 0 &&
                            !Blocked(pos + Vector3.up, foe.transform.position + Vector3.up)) Strike(foe, cut);
                    break;
                case Kind.Retreat:
                    _prey = new PendingTarget(ClosestBladeTarget(e.range));
                    _bitePoint = _prey.Current ? _prey.Current.transform.position : pos + facing * e.range;
                    StartBlade(e);
                    // 발동 순간의 방향만 쓴다. 중립이면 제자리에서 두 번 물고, 동료는 거리를 벌린다.
                    _motion = _player != null ? _player.PlayerController.MoveInputVector : -facing;
                    break;
                case Kind.Bite:
                    if (_prey.Current)
                    {
                        var next = _prey.Current.transform.position;
                        if (Blocked(_bitePoint + Vector3.up, next + Vector3.up)) break;
                        _bitePoint = next;
                    }
                    if (!Blocked(_origin, _bitePoint + Vector3.up) && Floor(_bitePoint, out var point))
                    {
                        // 한 번의 물기는 맞은 적 수와 무관하게 판정 중심에서 한 번만 재생한다.
                        if (e.landingParticles)
                            PlayLanding(e.landingParticles, point, e.radius, rotation: _actor.transform.rotation);
                        Sweep(point, point + Vector3.up * e.radius * 3, e.radius, Snapshot(e.firstPhase), _hits, checkWall: true);
                    }
                    break;
                case Kind.Wrench:
                    if (e.firstPhase == 1 && _prey.Current == null) break;
                    var victim = _prey.Current;
                    if (victim && Vector3.Distance(pos, victim.transform.position) <= e.range && !Blocked(pos + Vector3.up, victim.transform.position + Vector3.up) &&
                        Strike(victim, Snapshot(e.firstPhase)))
                    {
                        Manager.ActorSvc.Objects?.ShowFX(Rotation.sparks, victim.transform.position + Vector3.up);
                        if (e.duration > 0) victim.Rend(e.duration, e.ratio);
                        else if (victim.Grade != MonsterActorGrade.Boss)
                            victim.ActorController?.AddPlanarKnockback(pos + facing * e.range * 0.6f - victim.transform.position, 1);
                    }
                    break;
                case Kind.Fissure:
                    _crack = e;
                    _crackOrigin = pos;
                    _crackForward = facing;
                    _crackStart = Now;
                    _length = e.damageByPower[_loaded];
                    _eruption = Snapshot(e.firstPhase + 1 + _loaded);
                    _split.Clear();
                    _erupted.Clear();
                    _row = 1;
                    var split = Snapshot(e.firstPhase);
                    for (int j = 1; j <= Mathf.CeilToInt(_length); j++) CrackRow(j, split, false);
                    break;
                case Kind.Hook:
                    StartBlade(e);
                    _hooks.Clear();
                    int count = Physics.OverlapSphereNonAlloc(pos, e.range, _nearby, _mask, QueryTriggerInteraction.Collide);
                    _hits.Clear();
                    var hook = Snapshot(e.firstPhase);
                    for (int i = 0; i < count && _hooks.Count < e.limit; i++)
                    {
                        if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy || !_hits.Add(enemy)) continue;
                        var d = enemy.transform.position - pos;
                        if (Vector3.Dot(d.normalized, facing) < Mathf.Cos(e.spreadAngle) ||
                            Blocked(pos + Vector3.up, enemy.transform.position + Vector3.up) || !Strike(enemy, hook)) continue;
                        _hooks.Add(new PendingTarget(enemy));
                        if (_ally != null && enemy.Grade != MonsterActorGrade.Boss &&
                            _ally.IsLeaderTarget(enemy)) continue;
                        if (enemy.Grade == MonsterActorGrade.Boss)
                            _motion = d.normalized * (Mathf.Max(0, d.magnitude - e.near) / e.duration);
                        else
                        {
                            Vector3 pull = pos + facing * e.near - enemy.transform.position;
                            if (Floor(pos + facing * e.near, out _) && !Blocked(enemy.transform.position + Vector3.up, pos + facing * e.near + Vector3.up))
                                enemy.ActorController?.AddLaunch(e.lift, pull / e.duration, pull.magnitude / (e.duration * e.duration));
                        }
                    }
                    break;
                case Kind.Pound:
                    Vector3 center = pos + facing * e.near;
                    Sweep(center, center + Vector3.up * e.radius, e.radius, Snapshot(e.firstPhase), _hits, checkWall: true);
                    Manager.ActorSvc.Objects?.ShowFX(Rotation.pillar, center);
                    FinishBlade();
                    break;
                case Kind.Roll:
                    StartBlade(e);
                    break;
            }
            return true;
        }

        private void StartBlade(WeaponTechniqueEvent e)
        {
            _moveStart = Now;
            _origin = _actor.transform.position + Vector3.up;
            _forward = _actor.transform.forward;
            _motion = Vector3.zero;
            _bladeMove = e;
        }

        internal void FinishBlade()
        {
            if (_held != null)
            {
                if (_grip)
                {
                    _held.SetParent(_grip, false);
                    _held.SetSiblingIndex(_gripIndex);
                    _held.SetLocalPositionAndRotation(_homePosition, _homeRotation);
                    _held.localScale = _homeScale;
                }
                if (_handConstraint) _handConstraint.constraintActive = _constrained;
                if (_aimConstraint) _aimConstraint.constraintActive = _wasAiming;
            }
            _held = _grip = null;
            _handConstraint = null;
            _aimConstraint = null;
            _bladeMove = null;
            _prey = default;
            _hooks.Clear();
        }

        internal bool BladeMotion(out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (_bladeMove == null || RollingBlade || _bladeMove.technique == Kind.Roll) return false;
            float elapsed = Now - _moveStart;
            if (elapsed < _bladeMove.duration)
            {
                var travel = _bladeMove.technique == Kind.Retreat
                    ? _bladeMove.RetreatVelocity(_motion, elapsed) : _motion;
                if (travel == Vector3.zero) return true;
                var p = _actor.transform.position;
                if (Floor(p + travel * _actor.DeltaTime, out var ground) && Mathf.Abs(ground.y - p.y) < 0.75f)
                    velocity = travel;
            }
            return true;
        }

        private bool Floor(Vector3 at, out Vector3 floor)
        {
            bool found = Physics.Raycast(at + Vector3.up * 2, Vector3.down, out var hit, 5, _obstacles, QueryTriggerInteraction.Ignore);
            floor = hit.point;
            return found && hit.normal.y > 0.55f;
        }

        private Vector3 OrbitPoint(float t)
        {
            var e = _bladeMove;
            float u = t + e.followRate * Mathf.Sin(2 * Mathf.PI * t) / (2 * Mathf.PI);
            float angle = Mathf.Lerp(e.minTravel, e.maxTravel, u);
            float reach = _orbitRadius * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.05f + 0.9f * u)), e.cap);
            var point = _origin + (_forward * Mathf.Cos(angle) + Vector3.Cross(Vector3.up, _forward) *
                Mathf.Sin(angle)) * reach + Vector3.up * (e.lift * Mathf.Sin(Mathf.PI * u));
            if (_grip)
            {
                float blend = Mathf.Clamp01(Mathf.Min(t, 1 - t) * e.duration / e.delay);
                point = Vector3.Lerp(_grip.TransformPoint(_homePosition), point, blend);
            }
            if (Physics.SphereCast(_origin, e.wallRadius, point - _origin, out var wall,
                    Vector3.Distance(_origin, point), _obstacles, QueryTriggerInteraction.Ignore))
                point = wall.point + wall.normal * e.wallRadius;
            return point;
        }

        private void TickBlade()
        {
            var e = _bladeMove;
            if (e == null || e.technique != Kind.Crescent) return;
            float t = Mathf.Clamp01((Now - _moveStart) / e.duration);
            var to = OrbitPoint(t);
            if (_held != null) _held.SetPositionAndRotation(to, Quaternion.AngleAxis(t * e.spin, Vector3.up) * _worldGrip);
            int n = Physics.OverlapCapsuleNonAlloc(_lastBlade, to, e.radius, _nearby, _mask, QueryTriggerInteraction.Collide);
            _lastBlade = to;
            for (int i = 0; i < n; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    Blocked(_origin, enemy.transform.position + Vector3.up)) continue;
                if (_grinds.TryGetValue(enemy, out var last) && (Now - last.time < e.interval || last.count >= e.limit)) continue;
                if (Strike(enemy, _grind)) _grinds[enemy] = (Now, last.count + 1);
            }
            if (t >= 1) FinishBlade();
        }

        private void TickCracks()
        {
            if (_crack == null) return;
            while (_row <= Mathf.CeilToInt(_length) && Now >= _crackStart + _crack.delay + (_row - 1) * _crack.interval)
                CrackRow(_row++, _eruption, true);
            if (_row > Mathf.CeilToInt(_length)) _crack = null;
        }

        private void CrackRow(int row, AttackData attack, bool burst)
        {
            for (int branch = -1; branch <= 1; branch++)
            {
                var dir = Quaternion.AngleAxis(_crack.spreadAngle * branch, Vector3.up) * _crackForward;
                if (!Floor(_crackOrigin + dir * Mathf.Min(_length, row), out var p) ||
                    Blocked(_crackOrigin + Vector3.up, p + Vector3.up)) continue;
                // 처음에는 균열만 보인다. 각 열이 실제로 터질 때 그 지면에서만 파편을 올린다.
                if (burst && _crack.landingParticles)
                    PlayLanding(_crack.landingParticles, p, _crack.radius, capacity: 3 * Mathf.CeilToInt(_length));
                Sweep(p, p + Vector3.up, _crack.radius, attack, burst ? _erupted : _split, checkWall: true);
            }
        }
    }
}
