using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Combat;
using UPlayGround.State;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround.Data.Event
{
    /// <summary>기술의 실제 발동 프레임에서만 실행한다. 중단된 예비 동작은 발동하지 않는다.</summary>
    [System.Serializable]
    public sealed class WeaponTechniqueEvent : MotionEventBase
    {
        public enum Kind
        {
            None, Hawk, Twin, Shadow, Reversal, Disc, Ring, Cover, Roar, Blaze, Rain, Haven, Field, Haul, Unload, Judgment, RainBlades, Ram, Seed, Home, Scoop, Turn, Shoulder, Pin, OpenGuard, Wheel, Land, Flash, Hurl, Fly, Orbit, Gather, Smash, Leap, Landing, Brace,
            PrimeRotation = 36, Crescent, CatchBlade, Retreat, Bite, Wrench, Fissure, Hook, Pound, Roll, LoadRotation
        }

        public Kind technique;
        public int firstPhase;
        public float duration, delay, interval, radius, fieldRadius, range, near;
        public float ratio, regen, resistance, cap;

        /// <summary>완료된 회복 주기의 누적 시간. 종료 시 마지막 주기의 남은 분량까지 포함한다.</summary>
        public float RegenerationSeconds(float elapsed)
        {
            if (elapsed <= 0f || duration <= 0f) return 0f;
            if (elapsed >= duration) return duration;
            return interval > 0f ? Mathf.Floor(elapsed / interval) * interval : elapsed;
        }

        public int limit;
        public float chainMargin, chainDelay, chainGap;
        public float burstRadius;
        public Color shadowColor;
        public float lure, shadowWidth, shadowHeight, shadowFade, shadowSafe, tornDelay;
        public int tornGain;
        public float returnSpeed, minTravel, maxTravel, protectedEnd;
        public string markerKey, burstKey;
        public GameObject fallingVisual;
        [Tooltip("낙하 첫 판정에서 실제 범위 반경에 맞춰 재생할 효과 (반경 1m 기준)")]
        public GameObject landingParticles;
        [Tooltip("장판 또는 잔상이 사라질 때까지 유지하는 반복 효과 (반경 1m 기준)")]
        public GameObject fieldParticles;
        public string showerKey;
        public float fallHeight, visualScale;
        public bool kindle;
        public float[] damageByPower;
        public bool returnHit;
        public int turnsPerCell;
        public int[] passes;
        public float freeTravel, pastTarget;
        [Min(0)] public float aimSeconds, aimSpeed, deadZone, followRate, radiusPerCell, chantScale;

        public Vector3 RetreatVelocity(Vector3 input, float elapsed)
        {
            if (elapsed <= 0f || elapsed >= duration || input.sqrMagnitude <= deadZone * deadZone)
                return Vector3.zero;

            // 디딜 때 속도가 0이 되도록 SmoothStep의 기울기를 쓴다. 전체 이동량은 freeTravel이다.
            float t = elapsed / duration;
            return input.normalized * (6f * t * (1f - t) * freeTravel / duration);
        }

        [Tooltip("시간 제한 없이 현재 장착 칸을 놓을 때까지 조준한다.")]
        public bool holdUntilRelease;
        [Min(0)] public float aimHeight, wallGap, markerLift;
        public Color showerColor, trackingColor;

        /// <summary>버튼 해제 또는 기술별 조준 제한 시간 도달 여부를 판정한다.</summary>
        public bool KeepAiming(bool held, float elapsed) => held && (holdUntilRelease || elapsed < aimSeconds);

        [Min(0)] public int arrows;
        [Min(0)] public float fallSeconds, spreadAngle;
        [Min(0)] public float pullSpeed, pullStop, wallRadius;
        [Min(0)] public float lift, spin, peakAt, descendAt, fallPower;
        public bool invulnerable, frameLanding;
        public Vector2[] aftershocks;

        public float LeapHeight(float time)
        {
            if (time < startTime || time >= endTime) return 0f;
            if (time < peakAt)
            {
                float remaining = 1f - Mathf.InverseLerp(startTime, peakAt, time);
                return lift * (1f - remaining * remaining);
            }
            if (time < descendAt) return lift;
            return lift * (1f - Mathf.Pow(Mathf.InverseLerp(descendAt, endTime, time), fallPower));
        }

        public override string GetDisplayName() => "무기 기술";
        public override string GetShortLabel() => technique.ToString();
        public override void Execute(GameObject target)
        {
            if (target.TryGetComponent<GameActor>(out var actor))
                actor.Techniques?.Activate(this);
        }
        public override void OnCompleteEvent(GameObject target) { }
    }
}

namespace UPlayGround
{
    /// <summary>현재 출전자의 발동 기술과 접촉 보상. 공격 데이터는 발동한 히트 페이즈에서 복사한다.</summary>
    internal sealed partial class WeaponTechniqueState
    {
        private GameActor _actor;
        private PlayerActor _player;
        private CompanionActor _ally;
        private readonly int _mask = LayerMask.GetMask("Enemy");
        private readonly Collider[] _nearby = new Collider[64];
        private readonly HashSet<MonsterActor> _hits = new();
        private readonly HashSet<MonsterActor> _discHits = new();
        private readonly List<DelayedCut> _cuts = new();
        private readonly Dictionary<MonsterActor, Mark> _marks = new();
        private readonly List<MonsterActor> _expired = new();
        private struct Mark
        {
            public float End;
            public int Count;
            public uint Activation;
            public bool Active(MonsterActor target, float now) =>
                target != null && target.isActiveAndEnabled && target.IsCombatAvailable &&
                target.ActivationId == Activation && now < End;
        }

        // 한 번 정한 대상에게만 돌아가는 추가타는 새로 등장한 같은 프리팹을 추적하지 않는다.
        private readonly struct PendingTarget
        {
            private readonly MonsterActor _enemy;
            private readonly uint _activation;
            public PendingTarget(MonsterActor enemy)
            {
                _enemy = enemy;
                _activation = enemy != null ? enemy.ActivationId : 0;
            }
            public MonsterActor Current =>
                _enemy != null && _enemy.isActiveAndEnabled && _enemy.ActivationId == _activation &&
                _enemy.IsCombatAvailable ? _enemy : null;
        }

        private struct DelayedCut
        {
            public float At;
            public AttackData Attack;
            public PendingTarget Victim;
            public Vector3 Contact;
        }

        private PlayerGuardRulesSO _rules;
        private float _hawk, _twin, _roar, _ring, _ward, _blaze, _aura;
        private float _leech, _resist, _leechLeft, _wardHp, _power;
        private WeaponTechniqueEvent _regen;
        private float _regenStart, _regenPaid, _regenRate;
        private bool _spare, _ownWard, _applying;
        private AttackData _ringNormal, _ringPerfect, _release;
        private float _counterUntil, _cleanUntil, _releaseRange;
        private bool _earlyCatch, _lifted, _throwing;
        private float _side, _shoulderTime, _gap;
        private PendingTarget _caughtTarget;
        private MonsterActor CaughtFoe => _caughtTarget.Current;
        private Vector3 _axis;
        private WeaponTechniqueEvent _shoulder;
        internal int ReversalStep { get; private set; } = -1;
        internal Transform ReversalTarget => CaughtFoe != null ? CaughtFoe.transform : null;

        private bool NearFoe(float limit, float front = -1f)
        {
            if (CaughtFoe == null || !CaughtFoe.CanTakeDamage() ||
                !CombatRelationUtility.CanTarget(_actor, CaughtFoe)) return false;
            var delta = CaughtFoe.transform.position - _actor.transform.position;
            var flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            return flat.sqrMagnitude <= limit * limit && Mathf.Abs(delta.y) <= limit &&
                   Vector3.Dot(flat.normalized, _actor.transform.forward) >= front &&
                   !Physics.Linecast(_actor.transform.position + Vector3.up,
                       CaughtFoe.transform.position + Vector3.up, _obstacles, QueryTriggerInteraction.Ignore);
        }

        internal void EndReversal()
        {
            _counterUntil = 0;
            _lifted = _throwing = false;
            _caughtTarget = default;
            _shoulder = null;
            ReversalStep = -1;
        }

        internal int TakeReversalStep()
        {
            int step = ReversalStep;
            ReversalStep = -1;
            if (CaughtFoe == null || !CaughtFoe.CanTakeDamage())
            {
                EndReversal();
                return -1;
            }
            return step;
        }

        internal bool TurnVelocity(float delta, out Vector3 velocity)
        {
            velocity = default;
            var move = _shoulder;
            if (move == null || delta <= 0) return false;
            if (!NearFoe(move.range))
            {
                EndReversal();
                return false;
            }
            float t = Mathf.Clamp01((Now - _shoulderTime) / move.duration);
            if (_throwing && CaughtFoe.ActorController?.CurrentState?.StateId != ActorStateId.Airborne)
            {
                // 내리꽂은 뒤 먼저 착지하면 같은 적에 대한 찍기 판정만 남기고 더 밀지 않는다.
                if (t >= move.delay && CaughtFoe.ActorController?.CurrentState?.StateId == ActorStateId.Knockdown &&
                    Vector3.Dot(_axis, CaughtFoe.transform.position - _actor.transform.position) < 0f)
                    return true;
                EndReversal();
                return false;
            }
            float blend = Mathf.SmoothStep(0, 1, t);
            float arc = Mathf.Sin(t * Mathf.PI);
            var offset = Vector3.ProjectOnPlane(CaughtFoe.transform.position - _actor.transform.position, Vector3.up);
            if (_throwing)
            {
                Vector3 point = _axis * Mathf.Lerp(_gap, -move.near, blend)
                    + Vector3.Cross(Vector3.up, _axis) * (_side * arc * move.radius);
                var victim = CaughtFoe.ActorController;
                var current = victim.PredictedVelocity;
                Vector3 next = Vector3.ClampMagnitude((point - offset) / delta, move.returnSpeed);
                next.y = t >= move.delay ? Mathf.Min(current.y, -move.cap) : current.y;
                victim.QueueVelocityChange(next - current);
            }
            else
            {
                Vector3 radial = Quaternion.AngleAxis(-_side * move.ratio * Mathf.Rad2Deg * blend, Vector3.up) * _axis;
                float distance = Mathf.Lerp(_gap, move.near, blend) + move.fieldRadius * arc;
                velocity = Vector3.ClampMagnitude((offset - radial * distance) / delta, move.returnSpeed);
            }
            return true;
        }
        private float _twinRate, _twinDelay, _shadowUntil, _shadowRadius;
        private Vector3 _shadow;
        private AttackData _shadowCut, _tornCut, _homeCut;
        private WeaponShadowActor _decoy;
        private ParticleSystem _shadowSeal;
        private WeaponTechniqueEvent _husk, _home;
        private float _safeThrough, _tornAt, _homeUntil;
        private Vector3 _homeLast;
        private readonly HashSet<MonsterActor> _homeHits = new();
        internal bool ShadowSafe => Now < _safeThrough;
        internal Vector3 ReturnDirection => Vector3.ProjectOnPlane(ReturnPoint - _actor.transform.position, Vector3.up);
        private Vector3 ReturnPoint => FlyingToSpear ? _spearPoint : _shadow;

        internal void StopShadowTravel()
        {
            _home = null;
            _homeCut = null;
            _safeThrough = 0;
            _homeHits.Clear();
        }

        private void RemoveShadow()
        {
            if (_shadowSeal && Manager.Services.TryGet<Manager.IParticleEffectService>(out var pool))
                pool.ReturnParticles(_shadowSeal, true);
            _shadowSeal = null;
            if (_decoy != null) _decoy.Dissolve();
            _decoy = null;
            _husk = null;
            _shadowUntil = _tornAt = 0;
            _shadowId = null;
            _shadowCut = _tornCut = null;
        }

        private void BurstShadow(bool torn)
        {
            if (_decoy == null || _husk == null) return;
            var attack = torn ? _tornCut : _shadowCut;
            if (torn) Gain(_husk.tornGain * _rules.hitsPerCell);
            if (!string.IsNullOrEmpty(_husk.burstKey)) Manager.ActorSvc.Objects?.ShowFX(_husk.burstKey, _shadow);
            RemoveShadow();
            Sweep(_shadow, _shadow, _shadowRadius, attack, _hits);
        }

        internal Vector3 ReturnVelocity(Vector3 position, float delta)
        {
            if (_home == null || delta <= 0) return Vector3.zero;
            var offset = Vector3.ProjectOnPlane(ReturnPoint - position, Vector3.up);
            return Vector3.ClampMagnitude(offset / Mathf.Max(delta, _homeUntil - Now), _home.returnSpeed);
        }

        private void TickShadow()
        {
            if (_home != null)
            {
                var current = _actor.transform.position;
                Sweep(_homeLast, current, _home.radius, _homeCut, _homeHits);
                _homeLast = current;
                if (Now >= _homeUntil)
                {
                    if (FlyingToSpear) FinishFlight();
                    _home = null;
                    if (_decoy != null && !_decoy.Torn) BurstShadow(false);
                }
            }
            if (_decoy == null) return;
            if (_decoy.Torn)
            {
                if (_tornAt <= 0) _tornAt = Now + _husk.tornDelay;
                if (Now >= _tornAt) BurstShadow(true);
                return;
            }
            if (Now >= _shadowUntil)
            {
                BurstShadow(false);
                return;
            }
            int count = Physics.OverlapSphereNonAlloc(_shadow, _husk.lure, _nearby, _mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is MonsterActor enemy &&
                    enemy.IsAlive() && enemy.Detection != null)
                    enemy.Detection.NoticeShadow(_decoy, enemy.ActorController?.CurrentState?.StateId == ActorStateId.Attack,
                        enemy.Grade == MonsterActorGrade.Boss);
        }
        private string _shadowId, _wardId;
        private float _discStart, _discDuration, _discRadius;
        private Vector3 _discFrom, _discTo, _discLast;
        private bool _slingQueued;
        private bool _returning, _canThrowAgain, _pincer;
        private float _replyAt, _pursueUntil, _finishUntil;
        private PendingTarget _replyTo, _chase;
        private float _dropSince;
        private int _judgment;
        private bool _ram;
        internal bool GuardRaised => _ram && _haul != null && !ShieldAway;
        internal bool CannotCharge => RotationBlocked || UsesShield && (_player.GetCombat().DefenseController.ShieldPower <= 0 || ShieldAway) ||
            UsesThrust && !CanCoil;
        private AttackData _drop;
        internal bool UsesShield => _rules && _rules.maxPower > 0;
        internal bool CanDrop => UsesShield && _finishUntil > Now && TargetInReach(_chase.Current, _rules.finishRange);
        private bool TargetInReach(MonsterActor target, float distance) =>
            target != null && target.CanTakeDamage() &&
            (target.transform.position - _actor.transform.position).sqrMagnitude <= distance * distance;

        internal bool StartShieldHeavy()
        {
            if (!UsesShield) return false;
            float flight = Now - _discStart;
            if (CanDrop) return true;
            return _slingQueued = ShieldAway && _canThrowAgain && !_pincer &&
                flight >= _rules.discGlint && flight < _rules.discCatch;
        }

        internal void ArmDrop(AttackData attack)
        {
            _drop = attack;
            _dropSince = Now;
        }

        internal void ReleaseDrop()
        {
            if (_drop == null || !UsesShield) return;
            var attack = _drop;
            _drop = null;
            float elapsed = Now - _dropSince;
            if (elapsed < _rules.dropEarly || elapsed >= _rules.dropLate ||
                attack != _player.GetCombat().CurrentAttackData) return;
            attack.damageMultiplier *= _rules.dropBonus;
            attack.damage *= _rules.dropBonus;
            attack.preciseInput = true;
        }

        internal void RequestPincer()
        {
            if (ShieldAway && _canThrowAgain && Now - _discStart < _rules.discGlint) _pincer = true;
        }
        private AttackData _outward, _inward;
        private ParentConstraint _shield;
        private bool _wasConstrained;
        private Vector3 _shieldPosition;
        private Quaternion _shieldRotation;
        private float _progress;
        private float _coolAt;
        private readonly List<Field> _fields = new();
        private Vector3 _dodgeOrigin;
        internal void BeginDodgeStrike(Vector3 position) => _dodgeOrigin = position;
        private struct Field
        {
            public Vector3 Center;
            public float Next, Until, Radius, FieldRadius, Interval;
            public WeaponTechniqueEvent Aura;
            public AttackData First, Repeat, Burst;
            public WeaponTechniqueEvent Source;
            public int Count;
            public bool Triggered;
            public GameObject Marker;
            public GameObject Falling;
            public ParticleSystem Persistent;
            public ArrowShowerView Shower;
            public List<Vector3> Points;
        }

        internal int Cells { get; private set; }
        internal bool ShieldAway => _outward != null;
        // 표식은 대상별 정수 개수만 표시한다. 다른 축적형 자원은 남은 타격량도 보존한다.
        internal float VisibleCellFraction => _rules && _rules.resource != PlayerGuardRulesSO.Resource.Mark &&
            _rules.hitsPerCell > 0 ? Mathf.Clamp01(_progress / _rules.hitsPerCell) : 0;

        internal uint CoolingSequence { get; private set; }
        internal float CoolingRemaining => UsesStep && Cells > 0 && _rules.coolEvery > 0
            ? Mathf.Max(0, _coolAt - Now) : float.PositiveInfinity;

        // 전투 판정이 관리하는 표식만 순회한다. 다른 캐릭터와 풀의 이전 생명은 포함하지 않는다.
        internal void CopyMarks(List<PlayerCombat.TargetMark> buffer)
        {
            float now = Now;
            foreach (var pair in _marks)
            {
                var mark = pair.Value;
                if (mark.Count > 0 && mark.Active(pair.Key, now) && pair.Key.IsAlive())
                    buffer.Add(new PlayerCombat.TargetMark(pair.Key, mark.Count, mark.End - now));
            }
        }

        internal int VisibleCells
        {
            get
            {
                if (!_rules || _rules.maxResource == 0) return -1;
                if (_rules.resource != PlayerGuardRulesSO.Resource.Mark) return Cells;
                if (_player != null && _player.AimLockTarget != null)
                {
                    var target = _player.AimLockTarget.GetComponentInParent<MonsterActor>();
                    if (target != null && _marks.TryGetValue(target, out var mark) && mark.Active(target, Now))
                        return mark.Count;
                    return 0;
                }
                return _lastMarked && _marks.TryGetValue(_lastMarked, out var recent) && recent.Active(_lastMarked, Now)
                    ? recent.Count : 0;
            }
        }

        private MonsterActor _lastMarked;
        private int _steps, _links, _drawChain;
        private float _linkUntil;
        private float _swiftUntil, _resetStep, _slip, _drawUntil, _gift;
        private bool _slipped, _earned;
        // 예고는 칼집에서 뽑는 시각만 늦춘다. 받아치기 보상은 별도의 실제 접촉에서만 준다.
        internal bool ShouldHoldDraw(float range, float remaining)
        {
            return remaining > 0f &&
                EnemyThreatScanner.TryFindBestThreat(_actor.transform.position, range, _mask, remaining,
                    0f, 0f, _nearby, _hits, out var threat) && threat.Source != null && threat.Combat != null &&
                threat.Source.ResolveDefenseType(threat.Combat.CurrentSkill) != AttackDefenseType.Unblockable;
        }

        internal void StartAttack()
        {
            EndThrust();
            EndStorm();
            _earned = false;
            StopWheel();
        }

        private WeaponTechniqueEvent _wheel;
        private AttackData _wheelHit;
        private float _nextTurn, _turnSafe, _passSpeed;
        private int _remainingTurns, _passTurns, _passes;
        private Vector3 _passDirection;
        private int WheelCells { get; set; }
        internal int WheelLoops => _wheel == null ? 0 : Mathf.Max(0, _wheel.limit + WheelCells * _wheel.turnsPerCell - 1);
        internal bool WheelMotion { get; private set; }
        internal bool Rolling => _wheel != null && _remainingTurns > 0;
        internal bool WheelSafe => Rolling || Now < _turnSafe;
        internal Vector3 WheelVelocity => Rolling ? _passDirection * _passSpeed : Vector3.zero;
        internal void StopWheel()
        {
            WheelMotion = false;
            _wheel = null;
            _wheelHit = null;
            WheelCells = _remainingTurns = _passTurns = _passes = 0;
            _turnSafe = _passSpeed = 0;
        }

        private void StartPass()
        {
            var w = _wheel;
            _passTurns = Mathf.Max(1, Mathf.RoundToInt((float)_remainingTurns / Mathf.Max(1, _passes--)));
            Vector3 origin = _actor.transform.position;
            float nearest = w.range;
            _passDirection = _actor.transform.forward;
            int count = Physics.OverlapSphereNonAlloc(origin, w.range, _nearby, _mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor m || !m.CanTakeDamage()
                    || !CombatRelationUtility.CanTarget(_actor, m)) continue;
                Vector3 offset = Vector3.ProjectOnPlane(m.transform.position - origin, Vector3.up);
                float d = offset.magnitude;
                if (d <= Mathf.Epsilon || d >= nearest) continue;
                nearest = d;
                _passDirection = offset / d;
            }
            float distance = nearest < w.range ? Mathf.Clamp(nearest + w.pastTarget, w.minTravel, w.maxTravel) : w.freeTravel;
            _passSpeed = distance / (_passTurns * w.interval);
        }

        private void TickWheel()
        {
            if (!Rolling) return;
            if (_passTurns == 0 && Now >= _nextTurn - _wheel.interval) StartPass();
            while (_remainingTurns > 0 && Now >= _nextTurn)
            {
                var origin = _actor.transform.position + Vector3.up;
                Sweep(origin, origin, _wheel.radius, _wheelHit, _hits, secondaryScale: _wheel.ratio);
                if (_wheel == null) return;
                _nextTurn += _wheel.interval;
                _remainingTurns--;
                if (--_passTurns <= 0 && _remainingTurns > 0) StartPass();
            }
        }
        internal bool UsesStep => _rules && _rules.resource == PlayerGuardRulesSO.Resource.Momentum;
        internal bool UsesThrust => _rules && _rules.resource == PlayerGuardRulesSO.Resource.Fervor;
        private bool _lit;
        internal bool CanCoil => UsesThrust && _lit && Cells > 0;

        private WeaponTechniqueEvent _haul;
        private bool _ripe;
        private PendingTarget _stuck;
        private AttackData _catchHit, _grindHit, _blow;
        private float _grindAt, _haulUntil;
        private Vector3 _lastTip, _haulForward;
        private readonly HashSet<MonsterActor> _caught = new();
        internal Vector3 HaulVelocity => _haul == null || _stuck.Current != null || Now >= _haulUntil
            ? Vector3.zero : _haulForward * (_haul.range * (_ripe ? 1f : _haul.cap) / _haul.duration);

        internal int LoadFervor(bool ripe)
        {
            _ripe = ripe;
            if (Now < _blaze) return _rules.maxResource;
            _lit = false;
            return Pour(Cells);
        }

        internal void StopHaul()
        {
            _ram = false;
            _haul = null;
            _stuck = default;
            _caught.Clear();
            _catchHit = _grindHit = _blow = null;
        }

        private void StartHaul(WeaponTechniqueEvent e)
        {
            StopHaul();
            _haul = e;
            _ram = e.technique == WeaponTechniqueEvent.Kind.Ram;
            if (_ram) _ripe = true;
            _haulForward = _actor.transform.forward;
            _lastTip = _actor.transform.position + Vector3.up;
            _haulUntil = Now + e.duration;
            _catchHit = Snapshot(e.firstPhase);
            _grindHit = Snapshot(e.firstPhase + 1);
            _blow = Snapshot(e.firstPhase + 2);
            if (_blow != null && !_ripe)
            {
                _blow.damage *= e.ratio;
                _blow.breakDamage *= e.ratio;
            }
            _grindAt = Now;
        }

        private void HaulContacts(bool finish)
        {
            var e = _haul;
            if (e == null) return;
            Vector3 origin = _actor.transform.position + Vector3.up;
            Vector3 tip = origin + _haulForward * e.near;
            int n = Physics.OverlapCapsuleNonAlloc(_lastTip, tip, e.radius, _nearby, _mask,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    !enemy.CanTakeDamage() || !_caught.Add(enemy)) continue;
                if (Physics.Linecast(origin, enemy.transform.position + Vector3.up, _obstacles,
                    QueryTriggerInteraction.Ignore)) continue;
                if (!Strike(enemy, _catchHit) || !enemy.IsAlive()) continue;
                if (enemy.Grade == MonsterActorGrade.Boss) _stuck = new PendingTarget(enemy);
                else if (!finish && enemy.ActorController != null)
                    enemy.ActorController.AddImpulse(HaulVelocity, e.resistance);
            }
            _lastTip = tip;
            if (_stuck.Current is { } stuck && stuck.CanTakeDamage() &&
                (stuck.transform.position - _actor.transform.position).sqrMagnitude <=
                (e.near + e.radius) * (e.near + e.radius) && Now >= _grindAt)
            {
                Strike(stuck, _grindHit);
                _grindAt = Now + e.interval;
            }
            if (!finish) return;
            if (Physics.Linecast(origin, tip, out var wall, _obstacles, QueryTriggerInteraction.Ignore))
                tip = wall.point;
            Sweep(tip, tip, e.fieldRadius, _blow, _hits);
            StopHaul();
            if (_links > 0) Detonate();
        }
        // 충돌 판정은 베기 이벤트가 담당한다. 여기서는 작은 적의 KCC에만 밀림을 적용한다.
        internal bool PushAside(Vector3 origin, Vector3 forward, float speed, AttackExcursionEvent e)
        {
            bool blocked = false;
            origin += Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, e.pushRadius, _nearby, _mask,
                QueryTriggerInteraction.Collide);
            _hits.Clear();
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    !enemy.CanTakeDamage() || !CombatRelationUtility.CanTarget(_actor, enemy) ||
                    enemy.ActorController == null || !_hits.Add(enemy)) continue;
                Vector3 point = enemy.transform.position + Vector3.up;
                if (Vector3.Dot(point - origin, forward) <= 0 ||
                    Physics.Linecast(origin, point, _obstacles, QueryTriggerInteraction.Ignore)) continue;
                if (enemy.Grade == MonsterActorGrade.Boss)
                {
                    blocked = true;
                    continue;
                }
                float delta = speed - Vector3.Dot(enemy.ActorController.PredictedVelocity, forward);
                if (delta > 0) enemy.ActorController.AddPlanarKnockback(forward * delta, e.pushDrag);
            }
            return blocked;
        }

        private readonly int _obstacles = LayerMask.GetMask("Default", "Ground", "Terrain");
        private int _snaps;
        private float _extraWound, _snapDamage, _arrived;
        private AttackData _rupture;
        private readonly Dictionary<MonsterActor, (uint activation, int count)> _wounds = new();

        private int WoundCount(MonsterActor enemy) =>
            _wounds.TryGetValue(enemy, out var entry) && entry.activation == enemy.ActivationId ? entry.count : 0;

        private void AddWound(MonsterActor enemy) =>
            _wounds[enemy] = (enemy.ActivationId, WoundCount(enemy) + 1);

        internal void Detonate()
        {
            if (_rupture != null)
            {
                float damage = _rupture.damage + _snaps * _snapDamage;
                foreach (var pair in _wounds)
                {
                    if (pair.Key == null || pair.Key.ActivationId != pair.Value.activation) continue;
                    _rupture.damage = damage + _extraWound * (pair.Value.count - 1);
                    Strike(pair.Key, _rupture);
                }
            }
            ResetWounds();
        }

        private void ResetWounds()
        {
            _wounds.Clear();
            _rupture = null;
            _links = _snaps = 0;
            _linkUntil = _arrived = 0;
        }
        internal bool Braced => Now < _roar || Now < _hawk;
        internal bool IsStepping { get; private set; }

        internal int LightIndex(int index, int length)
        {
            if (!_rules) return -1;
            if (UsesShield)
            {
                if (_pincer)
                {
                    _pincer = _canThrowAgain = false;
                    return 6;
                }
                if (CanDrop)
                {
                    _finishUntil = 0;
                    return 5;
                }
                if (Now < _pursueUntil && _chase.Current is { } target && target.CanTakeDamage())
                {
                    _pursueUntil = 0;
                    return 4;
                }
                if (_player != null && _player.PlayerController.HasGuardInput() && !ShieldAway) return 0;
                if (Now < _replyAt && TargetInReach(_replyTo.Current, _rules.replyRange))
                {
                    _replyAt = 0;
                    return 1;
                }
            }
            if (UsesStep && Cells > 0) return (Cells - 1) * length + index;
            if (UsesThrust && _lit) return index;
            if (_rules.resource == PlayerGuardRulesSO.Resource.Mark && _rules.drawTimes?.Length > 0)
            {
                _drawChain = Mathf.Min(index + 1, _rules.drawTimes.Length - 1);
                _drawUntil = Now + _rules.quickDrawWindow;
            }
            return -1;
        }

        internal void PerfectDodge()
        {
            if (UsesThrust) Gain(_rules.perfectGain);
            RewardStar();
            if (_rules && _rules.resource == PlayerGuardRulesSO.Resource.Mark)
            {
                _gift = Now + _rules.counterWindow;
            }
        }

        private float _storedLoad, _loadLeft;
        internal float PreservedChargeTime => _loadLeft > 0 ? _storedLoad : 0f;
        internal void PreserveLoad(float load, float seconds)
        {
            _storedLoad = load;
            _loadLeft = seconds;
        }

        internal float ResumeLoad(float held)
        {
            float gain = _loadLeft > 0 ? Mathf.Max(0, _storedLoad - held) : 0;
            _storedLoad = _loadLeft = 0;
            return gain;
        }

        internal float StartDraw(float ready, out float duration)
        {
            duration = 0;
            if (!_rules || _rules.drawTimes == null || _rules.drawTimes.Length == 0) return 0f;
            int depth = Now < _drawUntil ? _drawChain : 0;
            duration = _rules.RemainingDrawTime(depth, false);
            float remaining = _rules.RemainingDrawTime(depth, Now < _gift);
            _gift = _drawUntil = 0;
            _drawChain = 0;
            return ready - remaining;
        }

        internal bool CanQuickChant => Now < _swiftUntil;

        internal bool StartChant()
        {
            bool quick = Now < _swiftUntil;
            _swiftUntil = 0;
            return quick;
        }

        internal int Pour(int amount)
        {
            int used = Mathf.Clamp(amount, 0, Cells);
            Cells -= used;
            return used;
        }

        internal bool SpendOne()
        {
            if (Cells <= 0) return false;
            Cells--;
            return true;
        }

        internal int ChooseHeavy(int fallback, int count, out float scale)
        {
            scale = 1;
            if (!_rules || _player == null || count <= 0) return fallback;
            Vector3 move = _player.PlayerController.MoveInputVector;
            float forward = Vector3.Dot(move, _actor.transform.forward);
            float side = Vector3.Dot(move, _actor.transform.right);
            int index = fallback;
            if (UsesStep)
            {
                if (Now >= _resetStep) _steps = 0;
                IsStepping = _steps < _rules.stepLimit;
                _slipped = false;
                if (IsStepping)
                {
                    _steps++;
                    _slip = Now + _rules.stepSafe;
                    _resetStep = Now + _rules.stepReset;
                }
                else scale = _rules.stepSpent;
                index = Mathf.Abs(side) > Mathf.Max(_rules.directionThreshold, Mathf.Abs(forward))
                    ? (side > 0 ? 2 : 3) : forward < -_rules.directionThreshold ? 1 : 0;
            }
            else if (UsesThrust) index = SelectThrust(forward);
            else if (_rules.resource == PlayerGuardRulesSO.Resource.Star)
                index = Cells > 0 ? 1 : 0;
            else if (UsesShield)
            {
                if (CanDrop)
                {
                    _finishUntil = 0;
                    index = 6;
                }
                else if (_slingQueued)
                {
                    _slingQueued = _canThrowAgain = false;
                    index = 7;
                }
                else index = !ShieldAway && _player.GetCombat().DefenseController.SpendBlock() ? 1 : 0;
            }
            return Mathf.Clamp(index, 0, count - 1);
        }

        internal bool BurnFlurry(float seconds, ref float spent)
        {
            if (!UsesStep || _rules.hitsPerCell <= 0 || _rules.flurryCellSeconds <= 0) return false;
            float available = Cells + _progress / _rules.hitsPerCell;
            float left = _rules.BurnMomentum(available, seconds, ref spent);
            Cells = Mathf.FloorToInt(left + 1e-5f);
            _progress = Mathf.Max(0, left - Cells) * _rules.hitsPerCell;
            return left > 1e-5f && spent < _rules.maxResource - 1e-5f;
        }

        internal void StartFlurry()
        {
            _steps = 0;
            EndStep();
        }

        internal void CancelFlurry() => _progress = 0;

        internal void EndStep()
        {
            _slip = 0;
            IsStepping = false;
        }
        private float _timeOffset;
        internal GameActor Owner => _actor;
        internal float Now => (_actor != null ? _actor.ActorTime : Time.time) + _timeOffset;
        internal float DamageScale => Now < _aura ? 1f + _power : 1f;
        internal void Detach()
        {
            if (_actor == null) return;
            EndAim();
            EndStorm();
            Interrupt();
            StopShadowTravel();
            StopHaul();
            ReleaseRotationView();
            _timeOffset = Now - Time.time;
            _actor = null;
            _player = null;
            _ally = null;
        }

        internal void Attach(GameActor actor, PlayerGuardRulesSO rules)
        {
            if (_actor == actor && _rules == rules) return;
            float clock = Now;
            if (_rules != rules)
            {
                Clear();
                _rules = rules;
                clock = actor.ActorTime;
            }
            _actor = actor;
            _player = actor as PlayerActor;
            _ally = actor as CompanionActor;
            _timeOffset = clock - actor.ActorTime;
        }

        internal void Clear()
        {
            ResetRotation();
            Breath = 1f;
            StopWheel();
            _storedLoad = _loadLeft = 0;
            StopShadowTravel();
            RemoveShadow();
            RestoreShield();
            ResetShieldChain();
            StopHaul();
            for (int i = _fields.Count - 1; i >= 0; --i) RemoveField(i);
            _marks.Clear();
            _lastMarked = null;
            _cuts.Clear();
            _falling.Clear();
            EndAim();
            _hits.Clear();
            _regen = null;
            _hawk = _twin = _roar = _ring = _ward = _blaze = _aura = 0;
            EndReversal();
            _shadowUntil = _cleanUntil = 0;
            _shadowId = _wardId = null;
            _ownWard = _spare = false;
            Cells = 0;
            _progress = 0;
            _wardHp = 0;
            _steps = _drawChain = 0;
            _lit = false;
            EndStorm();
            ClearBlaze();
            ClearSpear();
            ResetThrust();
            ResetWounds();
            _swiftUntil = _gift = _drawUntil = _resetStep = 0;
            EndStep();
        }

        private float Maximum => _player != null ? _player.MaxHealth : _ally.TechniqueHealth;
        private void Heal(float amount)
        {
            if (amount <= 0f) return;
            if (_player != null) _player.ApplyHealingEffect(amount);
            else _ally.ApplyHealingEffect(amount);
        }

        private AttackData Snapshot(int index)
        {
            var data = _player != null ? _player.GetCombat().CreateProjectileAttackData(index)
                : _ally.CopyTechniquePhase(index);
            if (data == null) return null;
            data.attacker = _actor;
            data.abilityId = _actor.Abilities?.CurrentAbilityId ?? data.abilityId;
            data.isProjectile = false;
            return data;
        }

        internal void Activate(WeaponTechniqueEvent e)
        {
            if (!_rules || !(_actor is IDamageable life && life.IsAlive())) return;
            float until = Now + e.duration;
            int phase = e.firstPhase;
            if (UsesRotation && ActivateRotation(e)) return;
            switch (e.technique)
            {
                case WeaponTechniqueEvent.Kind.OpenGuard:
                    var cross = _player != null ? _player.GetCombat().CurrentAttackData : _ally.TechniqueAttack;
                    if (cross != null && !SpendOne())
                    {
                        cross.damage *= e.ratio;
                        cross.damageMultiplier *= e.ratio;
                        cross.breakDamage *= e.ratio;
                        cross.breakDamageMultiplier *= e.ratio;
                    }
                    break;
                case WeaponTechniqueEvent.Kind.Wheel:
                    StopWheel();
                    if (!UsesStep || e.passes == null || e.passes.Length == 0 || e.interval <= 0) break;
                    WheelMotion = true;
                    _wheel = e;
                    WheelCells = Cells;
                    _steps = Cells = 0;
                    _progress = 0;
                    _wheelHit = Snapshot(phase);
                    _remainingTurns = WheelLoops + 1;
                    _nextTurn = Now + e.delay + e.interval;
                    _passes = e.passes[Mathf.Min(WheelCells, e.passes.Length - 1)];
                    break;
                case WeaponTechniqueEvent.Kind.Land:
                    StopWheel();
                    WheelMotion = true;
                    _turnSafe = until;
                    break;
                case WeaponTechniqueEvent.Kind.Judgment:
                    _judgment = SpendShieldPower();
                    if (_judgment > 0 && e.damageByPower != null && _judgment < e.damageByPower.Length &&
                        e.damageByPower[0] > 0 && (_player != null ? _player.GetCombat().CurrentAttackData : _ally.TechniqueAttack) is AttackData swing)
                    {
                        float ratio = e.damageByPower[_judgment] / e.damageByPower[0];
                        swing.damage *= ratio;
                        swing.damageMultiplier *= ratio;
                    }
                    break;
                case WeaponTechniqueEvent.Kind.RainBlades:
                    var center = _actor.transform.position + _actor.transform.forward * e.near;
                    for (int i = 0; i < _judgment; i++)
                    {
                        bool last = i + 1 == _judgment;
                        float side = last ? 0 : i == 0 ? -e.range : e.range;
                        var blade = Snapshot(phase + (_judgment - 1) * 2 + (last ? 1 : 0));
                        _fields.Add(new Field { Center = center + side * _actor.transform.right, Radius = e.radius,
                            Next = Now + (i + 1) * e.interval, First = blade });
                    }
                    _judgment = 0;
                    break;
                case WeaponTechniqueEvent.Kind.Ram:
                case WeaponTechniqueEvent.Kind.Haul:
                    StartHaul(e);
                    break;
                case WeaponTechniqueEvent.Kind.Unload:
                    HaulContacts(true);
                    break;
                case WeaponTechniqueEvent.Kind.Hawk:
                    _hawk = until;
                    break;
                case WeaponTechniqueEvent.Kind.Twin:
                    _twin = until;
                    _spare = true;
                    _twinDelay = e.delay;
                    _twinRate = e.ratio;
                    break;
                case WeaponTechniqueEvent.Kind.Shadow:
                    RemoveShadow();
                    _decoy = WeaponShadowActor.Leave(_actor, e);
                    _husk = e;
                    _safeThrough = Now + e.shadowSafe;
                    _tornCut = Snapshot(phase + 1);
                    _shadow = _actor.transform.position;
                    _shadowUntil = until;
                    _shadowCut = Snapshot(phase);
                    _shadowId = _shadowCut?.abilityId;
                    _shadowRadius = e.radius;
                    if (e.fieldParticles)
                        _shadowSeal = PlayLanding(e.fieldParticles, _shadow, _shadowRadius, persistent: true);
                    break;
                case WeaponTechniqueEvent.Kind.Home:
                    if (_decoy == null) break;
                    _home = e;
                    _homeHits.Clear();
                    _homeLast = _actor.transform.position;
                    _homeCut = Snapshot(phase);
                    _homeUntil = Now + Mathf.Clamp(ReturnDirection.magnitude / e.returnSpeed, e.minTravel, e.maxTravel);
                    _safeThrough = _homeUntil + e.protectedEnd;
                    break;
                case WeaponTechniqueEvent.Kind.Reversal:
                    _counterUntil = until;
                    _cleanUntil = Now + e.delay;
                    _side = _player != null && Vector3.Dot(_player.PlayerController.MoveInputVector,
                        _actor.transform.right) > e.ratio ? -1 : 1;
                    break;
                case WeaponTechniqueEvent.Kind.Scoop:
                    if (!NearFoe(e.range, e.ratio)) { EndReversal(); break; }
                    bool close = NearFoe(e.near);
                    var scoop = Snapshot(close ? phase : phase + 1);
                    if (CaughtFoe.Grade == MonsterActorGrade.Boss && scoop != null)
                        scoop.reactionType = AttackReactionType.Hit;
                    _lifted = Strike(CaughtFoe, scoop) && close;
                    if (!_lifted) EndReversal();
                    break;
                case WeaponTechniqueEvent.Kind.Turn:
                    if (_lifted && NearFoe(e.range)) ReversalStep = 1;
                    else EndReversal();
                    break;
                case WeaponTechniqueEvent.Kind.Shoulder:
                    if (!NearFoe(e.range)) { EndReversal(); break; }
                    _shoulder = e;
                    _shoulderTime = Now;
                    _throwing = CaughtFoe.Grade != MonsterActorGrade.Boss &&
                        CaughtFoe.ActorController?.CurrentState?.StateId == ActorStateId.Airborne;
                    var vector = Vector3.ProjectOnPlane(CaughtFoe.transform.position - _actor.transform.position, Vector3.up);
                    _axis = vector.normalized;
                    _gap = vector.magnitude;
                    break;
                case WeaponTechniqueEvent.Kind.Pin:
                    if (_shoulder != null && NearFoe(e.near, e.ratio))
                    {
                        var captured = CaughtFoe;
                        var landing = captured.transform.position + Vector3.up;
                        var pin = Snapshot(_earlyCatch ? phase + 1 : phase);
                        if (captured.Grade == MonsterActorGrade.Boss && pin != null)
                            pin.reactionType = AttackReactionType.Hit;
                        if (Strike(captured, pin) && _earlyCatch)
                            Sweep(landing, landing, e.radius, Snapshot(phase + 2), _hits, captured);
                    }
                    EndReversal();
                    break;
                case WeaponTechniqueEvent.Kind.Disc:
                    RestoreShield();
                    _outward = Snapshot(phase);
                    _canThrowAgain = e.returnHit;
                    _inward = _canThrowAgain ? Snapshot(phase + 1) : null;
                    _discStart = Now;
                    _discDuration = e.duration;
                    _discRadius = e.radius;
                    var equipment = _player != null ? _player.GetPlayerEquipment() : _ally.TechniqueEquipment;
                    _shield = equipment != null ? equipment.ShieldConstraint : null;
                    if (_shield == null || _outward == null)
                    {
                        _shield = null;
                        _outward = _inward = null;
                        break;
                    }
                    _discFrom = _discLast = _shield.transform.position;
                    _discTo = _actor.transform.position + Vector3.up + _actor.transform.forward * e.range;
                    if (Physics.Linecast(_discFrom, _discTo, out var wall, _obstacles, QueryTriggerInteraction.Ignore))
                        _discTo = wall.point;
                    _wasConstrained = _shield.constraintActive;
                    _shieldPosition = _shield.transform.localPosition;
                    _shieldRotation = _shield.transform.localRotation;
                    _shield.constraintActive = false;
                    break;
                case WeaponTechniqueEvent.Kind.Ring:
                    _ring = until;
                    _ringNormal = Snapshot(phase);
                    _ringPerfect = Snapshot(phase + 1);
                    break;
                case WeaponTechniqueEvent.Kind.Cover:
                    int cells = SpendShieldPower();
                    if (cells <= 0) break;
                    _release = Snapshot(phase);
                    if (_release == null) break;
                    _release.damage += e.cap * cells;
                    _wardId = _release.abilityId;
                    _releaseRange = e.range;
                    GrantParty(e, _actor.transform.position, cells);
                    break;
                case WeaponTechniqueEvent.Kind.Roar:
                    _roar = until;
                    _resist = e.resistance;
                    _leech = e.ratio;
                    _leechLeft = Maximum * e.cap;
                    break;
                case WeaponTechniqueEvent.Kind.Brace:
                    StormResistance = e.resistance;
                    break;
                case WeaponTechniqueEvent.Kind.Orbit:
                    StartStorm(e);
                    break;
                case WeaponTechniqueEvent.Kind.Gather:
                    GatherStorm(e);
                    break;
                case WeaponTechniqueEvent.Kind.Smash:
                    SmashStorm(e);
                    break;
                case WeaponTechniqueEvent.Kind.Leap:
                    StartLeap(e);
                    break;
                case WeaponTechniqueEvent.Kind.Landing:
                    RequestLanding(e);
                    break;
                case WeaponTechniqueEvent.Kind.Hurl:
                    ThrowSpear(e);
                    break;
                case WeaponTechniqueEvent.Kind.Fly:
                    FlyToSpear(e);
                    break;
                case WeaponTechniqueEvent.Kind.Flash:
                    BeginFlash(e);
                    break;
                case WeaponTechniqueEvent.Kind.Blaze:
                    BeginBlaze(e, until);
                    break;
                case WeaponTechniqueEvent.Kind.Rain:
                    GrantParty(e, _actor.transform.position, 0);
                    break;
                case WeaponTechniqueEvent.Kind.Haven:
                    LimitFields(e);
                    _fields.Add(new Field { Center = _actor.transform.position, Next = Now,
                        Until = until, Radius = e.radius, Aura = e, Source = e, Marker = PlaceMarker(e, _actor.transform.position) });
                    break;
                case WeaponTechniqueEvent.Kind.Seed:
                    LimitFields(e);
                    _fields.Add(new Field { Center = _dodgeOrigin, Next = Now + e.delay, Until = until,
                        First = Snapshot(phase), Burst = Snapshot(phase + 1), Radius = e.radius, Source = e,
                        Marker = PlaceMarker(e, _dodgeOrigin) });
                    break;
                case WeaponTechniqueEvent.Kind.Field:
                    CastField(e);
                    break;
            }
        }

        private static GameObject PlaceMarker(WeaponTechniqueEvent source, Vector3 position, float lifetime = 0)
        {
            if (string.IsNullOrEmpty(source.markerKey)) return null;
            var marker = Manager.ActorSvc.Objects?.ShowFX(source.markerKey, position, duration: lifetime < 0 ? 0 : lifetime > 0 ? lifetime : source.duration);
            if (marker != null && marker.TryGetComponent<ParticleSystem>(out var particles))
            {
                var main = particles.main;
                main.loop = true;
            }
            return marker;
        }

        private void RemoveField(int index)
        {
            if (_fields[index].Points != null) UnityEngine.Pool.ListPool<Vector3>.Release(_fields[index].Points);
            if (_fields[index].Falling) Object.Destroy(_fields[index].Falling);
            var active = _fields[index].Persistent;
            if (active && Manager.Services.TryGet<Manager.IParticleEffectService>(out var pool))
                pool.ReturnParticles(active, true);
            var marker = _fields[index].Marker;
            if (marker != null) Object.Destroy(marker);
            _fields.RemoveAt(index);
        }

        private void BurstField(in Field field, bool chained)
        {
            if (!string.IsNullOrEmpty(field.Source.burstKey))
                Manager.ActorSvc.Objects?.ShowFX(field.Source.burstKey, field.Center);
            Sweep(field.Center, field.Center, chained ? field.Source.burstRadius : field.Radius,
                chained ? field.Burst : field.First, _hits);
        }

        private void LimitFields(WeaponTechniqueEvent source)
        {
            if (source.limit < 1) return;
            int count = 0;
            for (int i = _fields.Count - 1; i >= 0; --i)
            {
                var other = _fields[i];
                if (other.Triggered || other.Source?.technique != source.technique) continue;
                if (++count >= source.limit) RemoveField(i);
            }
        }

        private void Kindle(Vector3 origin, float radius)
        {
            int order = 0;
            for (int i = 0; i < _fields.Count; i++)
            {
                var f = _fields[i];
                if (f.Burst == null || f.Triggered || f.Source == null || Now > f.Until) continue;
                var offset = f.Center - origin;
                offset.y = 0;
                float reach = radius + f.Source.chainMargin;
                if (offset.sqrMagnitude >= reach * reach) continue;
                f.Triggered = true;
                f.Next = Now + f.Source.chainDelay + order++ * f.Source.chainGap;
                _fields[i] = f;
            }
        }

        private bool SteppedOn(Vector3 point, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(point, radius, _nearby, _mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is MonsterActor enemy && enemy.CanTakeDamage() &&
                    CombatRelationUtility.CanTarget(_actor, enemy) && Mathf.Abs(enemy.transform.position.y - point.y) < radius)
                    return true;
            return false;
        }

        private void GrantParty(WeaponTechniqueEvent e, Vector3 center, int cells)
        {
            var leader = _player != null ? _player : _ally.TechniqueLeader;
            if (leader == null) return;
            Grant(leader.Techniques, e, center, cells);
            if (leader.TechniqueParty == null) return;
            foreach (var pair in leader.TechniqueParty)
            {
                var friend = pair.Value;
                if (friend != null && friend.isActiveAndEnabled && friend.IsAlive())
                    Grant(friend.Techniques, e, center, cells);
            }
        }

        private void Grant(WeaponTechniqueState who, WeaponTechniqueEvent e, Vector3 center, int cells)
        {
            if (who == null || (e.radius > 0 && (who._actor.transform.position - center).sqrMagnitude > e.radius * e.radius))
                return;
            if (cells > 0)
            {
                who._ward = who.Now + e.duration;
                who._ownWard = who == this;
                who._wardHp = who.Maximum * e.ratio * cells;
            }
            else if (e.technique == WeaponTechniqueEvent.Kind.Haven)
            {
                who._power = e.ratio;
                who._aura = who.Now + e.delay;
            }
            else
            {
                who.Heal(who.Maximum * e.ratio);
                if (e.duration <= 0 || e.regen <= 0) return;
                who._regen = e;
                who._regenStart = who.Now;
                who._regenPaid = 0f;
                who._regenRate = who.Maximum * e.regen;
            }
        }

        internal bool TryRecast(string id)
        {
            if (string.IsNullOrEmpty(id) || !_rules || _player == null || !_player.CanTakeDamage()) return false;
            if (id == _spearId && _thrown != null && _coiled && Now < _spearUntil &&
                _player.GetCombat().CanFlyToSpear && !FlyingToSpear)
            {
                var movement = _player.PlayerController;
                if (movement?.CurrentState?.StateId is not (ActorStateId.Idle or ActorStateId.GroundMove or ActorStateId.Attack))
                    return false;
                return movement.TryTransitionToState(new State.PlayerDashAttackState(movement, returnToAnchor: true));
            }
            if (id == _shadowId && Now < _shadowUntil)
            {
                var controller = _player.PlayerController;
                if (_decoy == null || _decoy.Torn || !_player.GetCombat().CanReturnToShadow ||
                    controller?.CurrentState?.StateId is not (ActorStateId.Idle or ActorStateId.GroundMove or ActorStateId.Attack))
                    return false;
                if (!controller.TryTransitionToState(new State.PlayerDashAttackState(controller, returnToAnchor: true))) return false;
                _shadowId = null;
                return true;
            }
            if (id != _wardId || !_ownWard || Now >= _ward || _wardHp <= 0) return false;
            _wardHp = 0;
            _ownWard = false;
            var start = _actor.transform.position + Vector3.up;
            Sweep(start, start + _actor.transform.forward * _releaseRange, _releaseRange * 0.25f, _release, _hits);
            return true;
        }

        private int SpendShieldPower() => _player != null
            ? _player.GetCombat().DefenseController.SpendShieldPower() : Pour(Cells);

        // 전조는 자세를 고르는 데만 쓴다. 보상은 실제 접촉이 정면이고 막을 수 있을 때만 확정한다.
        internal bool CanCatch(in HitContext hit)
        {
            if (!UsesShield || Now >= _counterUntil || ShieldAway ||
                hit.DefenseType == AttackDefenseType.Unblockable ||
                hit.Attacker is not MonsterActor foe || !foe) return false;
            var delta = hit.IsProjectile ? -hit.AttackDirection : foe.transform.position - _actor.transform.position;
            return Vector3.Dot(_actor.transform.forward, delta) >= 0f;
        }

        internal void Catch(MonsterActor foe)
        {
            _counterUntil = 0;
            _earlyCatch = Now < _cleanUntil;
            if (_player != null) _player.GetCombat().CommitGuardOutcome(DefenseOutcome.PerfectGuard);
            else Cells = Mathf.Min(_rules.maxPower, Cells + _rules.perfectPower);
            if (Now < _ring) Strike(foe, _ringPerfect);
            _caughtTarget = new PendingTarget(foe);
            ReversalStep = 0;
        }

        internal bool Intercept(in CombatResult result, bool guarding)
        {
            if (TryRepel(result.Hit)) return true;
            TryCross(result);
            if (!_rules || result.Hit.DefenseType == AttackDefenseType.Unblockable ||
                result.DefenseOutcome == DefenseOutcome.Invincible || result.DefenseOutcome == DefenseOutcome.PerfectDodge)
                return false;
            if (IsStepping && Now < _slip)
            {
                if (!_slipped)
                {
                    _slipped = true;
                    _slip = Mathf.Max(_slip, Now + _rules.slipRewardSeconds);
                    Gain(_rules.hitsPerCell);
                }
                return true;
            }
            if (_player != null && CanCatch(result.Hit) &&
                _player.PlayerController.CurrentState is PlayerAttackState &&
                _player.GetCombat().DefenseController.CanGuard())
            {
                Catch((MonsterActor)result.Attacker);
                return true;
            }
            ConsumeWard(result.Defense.WardAbsorbed);
            if (result.DefenseOutcome == DefenseOutcome.Ward) return false;
            if (guarding && _rules.resource == PlayerGuardRulesSO.Resource.Star && Cells > 0
                && result.DefenseOutcome != DefenseOutcome.PerfectGuard)
            {
                Cells--;
                return true;
            }
            return false;
        }

        internal void RewardStar()
        {
            if (!_rules || _rules.resource != PlayerGuardRulesSO.Resource.Star) return;
            Gain(_rules.perfectGain * _rules.hitsPerCell);
            _swiftUntil = Now + _rules.quickDrawWindow;
        }

        internal void OnGuard(in CombatResult result)
        {
            if (UsesShield && result.DefenseOutcome == DefenseOutcome.PerfectGuard)
            {
                _replyAt = Now + _rules.replyWindow;
                _replyTo = new PendingTarget(result.Attacker as MonsterActor);
            }
            if (result.DefenseOutcome == DefenseOutcome.PerfectGuard) RewardStar();
            if (UsesThrust && result.DefenseOutcome == DefenseOutcome.PerfectGuard) Gain(_rules.perfectGain);
            if (Now < _ring && result.Attacker is MonsterActor foe)
                Strike(foe, result.DefenseOutcome == DefenseOutcome.PerfectGuard ? _ringPerfect : _ringNormal);
        }

        internal float WardCapacity => Now < _ward ? _wardHp : 0f;
        internal bool Regenerating => _regen != null && Now - _regenStart < _regen.duration;

        private void TickRegeneration()
        {
            if (_regen == null) return;
            // 교대와 저프레임으로 건너뛴 주기는 한 번에 지급한다. 같은 시각을 다시 평가해도 중복되지 않는다.
            float total = _regen.RegenerationSeconds(Now - _regenStart);
            if (total >= _regen.duration) _regen = null;
            if (total <= _regenPaid) return;
            float amount = (total - _regenPaid) * _regenRate;
            _regenPaid = total;
            Heal(amount);
        }
        internal void ConsumeWard(float amount)
        {
            if (amount > 0) _wardHp = Mathf.Max(0f, _wardHp - amount);
        }

        internal float TakeDamage(float damage, bool guarded, AttackDefenseType defense)
        {
            if (damage <= 0 || !_rules) return damage;
            if (_haul != null) damage *= 1f - _haul.regen;
            if (RollingBlade && defense != AttackDefenseType.Unblockable)
                return damage * (1f - _bladeMove.resistance);
            if (defense != AttackDefenseType.Unblockable) damage *= 1f - StormResistance;
            if (_actor?.ActorController?.CurrentState is PlayerAttackState attack)
                damage *= 1f - attack.PushResistance;
            if (!guarded && damage > 0)
            {
                Interrupt();
                if (UsesStep && (Cells > 0 || _progress > 0f))
                {
                    if (Now < _twin && _spare) _spare = false;
                    else
                    {
                        Cells = 0;
                        _progress = 0;
                    }
                }
            }
            return Now < _roar ? damage * (1f - _resist) : damage;
        }

        internal void Interrupt()
        {
            ResetRotation();
            StopWheel();
            _storedLoad = _loadLeft = 0;
            ResetShieldChain();
            ResetThrust();
            ResetWounds();
            EndStep();
            _cuts.Clear();
            EndReversal();
            RestoreShield();
        }

        internal bool IsHaftContact(Vector3 point) =>
            UsesThrust && (point - _actor.transform.position).sqrMagnitude < _rules.tipDistance * _rules.tipDistance;

        private bool Strike(MonsterActor target, AttackData attack, bool secondary = false)
        {
            if (attack == null || target == null || !target.isActiveAndEnabled || !target.CanTakeDamage() ||
                !CombatRelationUtility.CanTarget(_actor, target)) return false;
            attack.attacker = _actor;
            attack.hitPoint = target.transform.position + Vector3.up;
            attack.hitTarget = target.gameObject;
            attack.attackDirection = (target.transform.position - _actor.transform.position).normalized;
            _applying = true;
            try
            {
                bool grouped = _actor is PlayerActor && attack.contactFeedback != null;
                var result = target.ReceiveHit(HitRequest.FromAttackData(attack, grouped));
                if (grouped && CombatFeedbackDispatcher.IsDamageContact(result))
                {
                    CombatFeedbackDispatcher.ShowHitFx(CombatFeedbackContext.FromCombatResult(
                        result, attack.hitPoint, attack.hitParticleName));
                    if (!secondary) target.PlayGroupedImpact(result, attack.impactRole, false);
                }
                return result.DamageApplied;
            }
            finally { _applying = false; }
        }

        private void Sweep(Vector3 from, Vector3 to, float radius, AttackData attack,
            HashSet<MonsterActor> hit, MonsterActor except = null, float secondaryScale = 1, bool checkWall = false)
        {
            if (attack == null) return;
            if (hit == _hits) hit.Clear();
            int count = Physics.OverlapCapsuleNonAlloc(from, to, radius, _nearby, _mask, QueryTriggerInteraction.Collide);
            float primary = attack.damage;
            bool landed = false;
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    enemy == except || (checkWall && Blocked(from + Vector3.up, enemy.transform.position + Vector3.up)) ||
                    !hit.Add(enemy)) continue;
                attack.damage = landed ? primary * secondaryScale : primary;
                landed |= Strike(enemy, attack, landed);
            }
            attack.damage = primary;
        }

        private void ResetShieldChain()
        {
            _chase = _replyTo = default;
            _pincer = _slingQueued = _canThrowAgain = false;
            _drop = null;
            _judgment = 0;
            _replyAt = _pursueUntil = _finishUntil = 0;
        }

        private void RestoreShield()
        {
            if (_shield != null)
            {
                _shield.transform.SetLocalPositionAndRotation(_shieldPosition, _shieldRotation);
                _shield.constraintActive = _wasConstrained;
            }
            _shield = null;
            _outward = _inward = null;
            _returning = false;
            _discHits.Clear();
        }

        private Vector3 CatchPoint()
        {
            if (_shield.sourceCount > 0)
            {
                var hand = _shield.GetSource(0).sourceTransform;
                if (hand != null) return hand.position + hand.rotation * _shield.GetTranslationOffset(0);
            }
            var root = _shield.transform.parent;
            return root != null ? root.TransformPoint(_shieldPosition) : _discFrom;
        }

        private void FlyShield()
        {
            if (_shield == null || !_shield.gameObject.activeInHierarchy || _discDuration <= 0f)
            {
                RestoreShield();
                return;
            }
            float t = (Now - _discStart) / _discDuration;
            if (t >= 0.5f && !_returning)
            {
                Sweep(_discLast, _discTo, _discRadius, _outward, _discHits);
                _discLast = _discTo;
                _returning = true;
                _discHits.Clear();
            }
            Vector3 point = _returning ?
                Vector3.Lerp(_discTo, CatchPoint(), t * 2f - 1f) :
                Vector3.Lerp(_discFrom, _discTo, t * 2f);
            Sweep(_discLast, point, _discRadius, _returning ? _inward : _outward, _discHits);
            _discLast = point;
            if (_shield != null) _shield.transform.position = point;
            if (t >= 1)
            {
                _pincer = false;
                RestoreShield();
            }
        }

        internal void OnDamageDealt(MonsterActor enemy, in CombatResult result)
        {
            if (_applying || !_rules || result.FinalDamage <= 0 || !result.DamageApplied) return;
            if (UsesRotation && result.Hit.WeaponHit.pinBlade && _prey.Current == null)
                _prey = new PendingTarget(enemy);
            if (Now < _roar && _leechLeft > 0)
            {
                float amount = Mathf.Min(_leechLeft, result.FinalDamage * _leech);
                Heal(amount);
                _leechLeft -= amount;
            }
            if (UsesShield && enemy != null && enemy.IsAlive())
            {
                if (result.Hit.WeaponHit.shieldShove)
                {
                    _chase = new PendingTarget(enemy);
                    _pursueUntil = Now + _rules.pursuitWindow;
                }
                else if (result.Hit.WeaponHit.shieldLift && enemy == _chase.Current)
                    _finishUntil = Now + _rules.liftWindow;
            }
            bool light = result.Hit.AttackKind == AttackKind.NormalAttack;
            bool heavy = result.Hit.AttackKind == AttackKind.ChargeAttack || result.Hit.AttackKind == AttackKind.HeavyAttack;
            Vector3 offset = _actor.transform.position - enemy.transform.position;
            switch (_rules.resource)
            {
                case PlayerGuardRulesSO.Resource.Momentum:
                    _coolAt = Now + _rules.coolAfter;
                    if (result.Hit.AttackKind is AttackKind.JumpAttack or AttackKind.DashAttack)
                        _steps = 0;
                    if (result.Hit.WeaponHit.momentum > 0) Gain(result.Hit.WeaponHit.momentum);
                    if (light)
                    {
                        _steps = 0;
                        bool behind = Vector3.Dot(enemy.transform.forward, offset.normalized) < -Mathf.Cos(_rules.rearAngle);
                        Gain(behind ? _rules.rearBonus : 1);
                    }
                    if (Now < _twin)
                        _cuts.Add(new DelayedCut { At = Now + _twinDelay, Victim = new PendingTarget(enemy),
                            Contact = enemy.transform.position, Attack = Echo(result, _twinRate) });
                    break;
                case PlayerGuardRulesSO.Resource.Mark:
                    if (!result.Hit.IsProjectile) break;
                    if (!_marks.TryGetValue(enemy, out var mark) || !mark.Active(enemy, Now)) mark = default;
                    var weaponHit = result.Hit.WeaponHit;
                    if (weaponHit.burstDamage > 0 && mark.Count > 0)
                    {
                        int consume = weaponHit.burstLimit > 0 ? Mathf.Min(mark.Count, weaponHit.burstLimit) : mark.Count;
                        mark.Count -= consume;
                        if (mark.Count == 0) _marks.Remove(enemy);
                        else _marks[enemy] = mark;
                        var burst = Echo(result, 0);
                        burst.contactFeedback = _rules.markBurstContact;
                        burst.impactRole = PlayerImpactRole.Accent;
                        burst.damage = weaponHit.Burst(consume, _rules.maxResource, result.Hit.PreciseInput);
                        burst.breakDamage = weaponHit.burstBreak * consume;
                        Strike(enemy, burst);
                    }
                    else if (weaponHit.marks > 0)
                    {
                        mark.Count = Mathf.Min(_rules.maxResource, mark.Count + weaponHit.marks * (Now < _hawk ? _rules.hawkGain : 1));
                        mark.End = Now + _rules.markLife;
                        mark.Activation = enemy.ActivationId;
                        _marks[enemy] = mark;
                        _lastMarked = enemy;
                    }
                    break;
                case PlayerGuardRulesSO.Resource.Star:
                    if (result.Hit.IsProjectile)
                    {
                        var orb = result.Hit.WeaponHit;
                        if (orb.stars > 0 || orb.tally > 0)
                        {
                            float progress = _progress;
                            Gain(orb.stars * _rules.hitsPerCell + orb.tally);
                            if (orb.stars > 0 || progress + orb.tally >= _rules.hitsPerCell)
                                _swiftUntil = Now + _rules.quickDrawWindow;
                        }
                    }
                    break;
                case PlayerGuardRulesSO.Resource.Fervor:
                    if (_flash != null && result.Hit.WeaponHit.wound)
                    {
                        MarkFlash(enemy, result.Hit.WeaponHit);
                    }
                    else if (result.Hit.WeaponHit.wound)
                    {
                        AddWound(enemy);
                        if (!_earned)
                        {
                            _earned = true;
                            _links++;
                            _rupture = _burstPhase ?? Snapshot(result.Hit.HitPhaseIndex + 1);
                            var impact = result.Hit.WeaponHit;
                            _burstDelay = impact.ruptureDelay;
                            _linkUntil = Now + _burstDelay;
                            if (_dart == null) _arrived = Time.unscaledTime;
                            _extraWound = impact.extraWoundDamage;
                            _snapDamage = impact.snapDamage;
                        }
                    }
                    else if (!_earned && result.Hit.WeaponHit.fervor > 0)
                    {
                        _earned = true;
                        Vector3 contact = result.Hit.HitPoint - _actor.transform.position;
                        contact.y = 0;
                        bool tip = result.Hit.WeaponHit.thrust && contact.sqrMagnitude >= _rules.tipDistance * _rules.tipDistance;
                        Gain(result.Hit.WeaponHit.fervor + (tip ? _rules.tipGain : 0));
                    }
                    if (Now < _blaze && heavy && result.Hit.WeaponHit.wound) EchoThrust(enemy, result);
                    break;
            }
        }

        private AttackData Echo(in CombatResult result, float scale) => new AttackData
        {
            attacker = _actor, damage = result.Hit.Damage * scale,
            abilityId = result.Hit.AbilityId, attackKind = AttackKind.SkillAttack, poiseDamage = 0, breakDamage = 0
        };

        private void Gain(int amount)
        {
            _coolAt = Now + _rules.coolAfter;
            if (Cells >= _rules.maxResource || _rules.hitsPerCell <= 0) return;
            _progress += amount;
            int added = Mathf.FloorToInt(_progress / _rules.hitsPerCell + 1e-5f);
            Cells = Mathf.Min(_rules.maxResource, Cells + added);
            _progress = Cells == _rules.maxResource ? 0 : Mathf.Max(0f, _progress - added * _rules.hitsPerCell);
            if (UsesThrust && Cells == _rules.maxResource) _lit = true;
            if (added > 0 && _player != null && !string.IsNullOrEmpty(_rules.cellEarnedSound))
                Manager.Svc.Sound?.PlaySfx(_rules.cellEarnedSound, _actor.transform.position);
        }

        internal void TickHidden(float delta)
        {
            if (_ally == null || delta <= 0) return;
            _timeOffset += delta;
            Tick();
        }

        private void ExpireMarks()
        {
            if (_marks.Count == 0) return;
            foreach (var pair in _marks)
                if (!pair.Value.Active(pair.Key, Now))
                    _expired.Add(pair.Key);
            foreach (var key in _expired) _marks.Remove(key);
            _expired.Clear();
            if (_lastMarked != null && !_marks.ContainsKey(_lastMarked)) _lastMarked = null;
        }

        internal void Tick()
        {
            if (!_rules || _actor == null) return;
            if (UsesRotation) TickRotation();
            ExpireMarks();
            TickFallingArrows();
            if (_decoy != null || _home != null) TickShadow();
            if (_loadLeft > 0 && _actor.ActorController?.CurrentState is not PlayerAttackState)
                _loadLeft -= _actor.DeltaTime;
            TickWheel();
            if (_haul != null) HaulContacts(false);
            if (_storm != null) TickStorm();
            if (_landing != null) LandLeap();
            if (_baitUntil > 0) TickBait();
            if (_thrown != null) TickSpear();
            if (_flower != null && Now >= _blaze) Wither();
            if (_links > 0 && !_flying && _haul == null && _actor.ActorController?.CurrentState is not PlayerChargeState &&
                Now >= _linkUntil) Detonate();
            if (ShieldAway) FlyShield();
            TickRegeneration();
            if (_rules.coolEvery > 0 && (Cells > 0 || _progress > 0))
            {
                bool defending = _actor.ActorController?.CurrentState is PlayerGuardState;
                bool crossing = _actor.ActorController?.CurrentState is PlayerAttackState { UsingFlurry: true };
                if (Now < _twin || (UsesStep && (defending || crossing))) _coolAt += _actor.DeltaTime;
                else if (Now >= _coolAt)
                {
                    _progress = 0;
                    if (UsesStep && Cells > 0) ++CoolingSequence;
                    Cells = Mathf.Max(0, Cells - 1);
                    _coolAt += _rules.coolEvery;
                }
            }
            for (int i = _cuts.Count - 1; i >= 0; i--)
            {
                var cut = _cuts[i];
                if (Now < cut.At) continue;
                _cuts.RemoveAt(i);
                var victim = cut.Victim.Current;
                if (victim != null && (victim.transform.position - cut.Contact).sqrMagnitude <=
                    _rules.echoRange * _rules.echoRange) Strike(victim, cut.Attack);
            }
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                var f = _fields[i];
                if (f.Falling)
                {
                    float left = Mathf.Clamp01((f.Next - Now) / f.Source.delay);
                    f.Falling.transform.position = f.Center + Vector3.up * (f.Source.fallHeight * left * (2 - left));
                    if (Now >= f.Next)
                    {
                        Object.Destroy(f.Falling);
                        f.Falling = null;
                        _fields[i] = f;
                    }
                }
                // 첫 낙하를 시작한 뒤에는 다음 적중 전에 후속 화살도 출발한다.
                if (Now < f.Next && f.Points == null) continue;
                if (f.Source?.technique == WeaponTechniqueEvent.Kind.Landing && !string.IsNullOrEmpty(f.Source.burstKey))
                    Manager.ActorSvc.Objects?.ShowFX(f.Source.burstKey, f.Center - Vector3.up);
                if (f.Source?.arrows > 0)
                {
                    TickShower(i, f);
                    continue;
                }
                if (f.Triggered)
                {
                    BurstField(f, true);
                    RemoveField(i);
                    continue;
                }
                if (f.Source?.technique == WeaponTechniqueEvent.Kind.Seed)
                {
                    if (Now >= f.Until) RemoveField(i);
                    else if (SteppedOn(f.Center, f.Source.near))
                    {
                        BurstField(f, false);
                        RemoveField(i);
                    }
                    continue;
                }
                if (f.First != null && f.Source?.landingParticles)
                    PlayLanding(f.Source.landingParticles, f.Center, f.Radius);
                if (f.First != null && f.Source?.fieldParticles && f.Interval > 0 && f.Until > Now)
                {
                    f.Persistent = PlayLanding(f.Source.fieldParticles, f.Center, f.FieldRadius, true);
                    _fields[i] = f;
                }
                if (f.Source?.kindle == true && f.First != null)
                {
                    Kindle(f.Center, f.Radius);
                    if (!string.IsNullOrEmpty(f.Source.burstKey))
                        Manager.ActorSvc.Objects?.ShowFX(f.Source.burstKey, f.Center);
                }
                if (f.Aura != null)
                {
                    if (Now <= f.Until) GrantParty(f.Aura, f.Center, 0);
                    else RemoveField(i);
                    continue;
                }
                do
                {
                    Sweep(f.Center, f.Center, f.First != null ? f.Radius : f.FieldRadius, f.First ?? f.Repeat, _hits);
                    f.First = null;
                    f.Next += f.Interval;
                } while (f.Interval > 0 && f.Next <= Now && f.Next <= f.Until);
                if (f.Interval <= 0 || f.Next > f.Until) RemoveField(i);
                else _fields[i] = f;
            }
        }
    }
}
