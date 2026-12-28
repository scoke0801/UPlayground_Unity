using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private AttackData _dart, _burstPhase;
        private MonsterActor _crossSource;
        private float _dartStart, _safeUntil, _baitUntil, _burstDelay;
        private Vector3 _baitOrigin;
        private bool _crossed, _answer, _flying;
        private WeaponTechniqueEvent _flash, _flower;
        private AttackData _wither, _petal;
        private int _passesLeft, _blooms;
        internal bool FlashActive => _flash != null;
        internal bool HorizontalTravel => _dart != null || _home != null || _haul != null;

        private WeaponTechniqueEvent _thrown;
        private string _spearId;
        private AttackData _spearHit, _bite, _rise;
        private readonly HashSet<MonsterActor> _pierced = new();
        private Vector3 _spearPoint, _spearTip;
        private float _spearUntil, _biteAt, _spearTick;
        private bool _coiled;
        private GameObject _spearMarker;
        internal bool FlyingToSpear => _home?.technique == WeaponTechniqueEvent.Kind.Fly;

        private void ClearSpear()
        {
            _thrown = null;
            _pierced.Clear();
            _coiled = false;
            _spearId = null;
            _spearHit = _bite = _rise = null;
            if (_spearMarker != null) Object.Destroy(_spearMarker);
            _spearMarker = null;
        }

        private void ThrowSpear(WeaponTechniqueEvent e)
        {
            ClearSpear();
            _spearHit = Snapshot(e.firstPhase);
            if (_spearHit == null) return;
            _thrown = e;
            _bite = Snapshot(e.firstPhase + 1);
            _rise = Snapshot(e.firstPhase + 2);
            _spearId = _spearHit.abilityId;
            _spearTip = _actor.transform.position + Vector3.up;
            Vector3 direction = _actor.transform.forward;
            float farthest = 0;
            int count = Physics.OverlapCapsuleNonAlloc(_spearTip, _spearTip + direction * e.range, e.radius,
                _nearby, _mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; ++i)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor foe || !foe.CanTakeDamage())
                    continue;
                float along = Vector3.Dot(foe.transform.position - _spearTip, direction);
                if (along > 0 && along < e.range)
                    farthest = Mathf.Max(farthest, along + _nearby[i].bounds.extents.x);
            }
            float reach = farthest > 0 ? Mathf.Clamp(farthest + e.pastTarget, e.near, e.range) : e.freeTravel;
            _spearPoint = _spearTip + direction * reach;
            if (Physics.SphereCast(_spearTip, e.wallRadius, direction, out var wall, reach,
                    _obstacles, QueryTriggerInteraction.Ignore))
                _spearPoint = _spearTip + direction * wall.distance;
            _spearTick = Now;
            _spearMarker = PlaceMarker(e, _spearTip, e.duration + reach / e.returnSpeed);
        }

        private void TickSpear()
        {
            var e = _thrown;
            if (FlyingToSpear) return;
            if (!_coiled)
            {
                Vector3 next = Vector3.MoveTowards(_spearTip, _spearPoint, e.returnSpeed * (Now - _spearTick));
                _spearTick = Now;
                Sweep(_spearTip, next, e.radius, _spearHit, _pierced);
                _spearTip = next;
                if (_spearMarker != null) _spearMarker.transform.position = next;
                if (next != _spearPoint) return;
                _coiled = true;
                _spearUntil = Now + e.duration;
                _biteAt = Now;
            }
            if (Now >= _spearUntil)
            {
                _rise.damage *= e.ratio;
                _rise.reactionType = AttackReactionType.Hit;
                Sweep(_spearPoint, _spearPoint, e.burstRadius * e.cap, _rise, _hits);
                ClearSpear();
                return;
            }
            bool bite = Now >= _biteAt;
            if (bite) _biteAt = Now + e.interval;
            int n = Physics.OverlapSphereNonAlloc(_spearPoint, e.fieldRadius, _nearby, _mask, QueryTriggerInteraction.Collide);
            _hits.Clear();
            for (int i = 0; i < n; ++i)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    !_hits.Add(enemy) || !enemy.CanTakeDamage() || !CombatRelationUtility.CanTarget(_actor, enemy) ||
                    Physics.Linecast(_spearPoint, enemy.transform.position + Vector3.up, _obstacles,
                        QueryTriggerInteraction.Ignore)) continue;
                var body = enemy.ActorController;
                var delta = Vector3.ProjectOnPlane(_spearPoint - enemy.transform.position, Vector3.up);
                if (body != null && !SolidTarget(enemy) && delta.sqrMagnitude > e.pullStop * e.pullStop &&
                    body.Motor != null && body.Motor.GroundingStatus.IsStableOnGround)
                {
                    float speed = Vector3.Dot(body.PredictedVelocity, delta.normalized);
                    if (speed < e.pullSpeed) body.QueueVelocityChange(delta.normalized * (e.pullSpeed - speed));
                }
                if (bite) Strike(enemy, _bite);
            }
        }

        private void FlyToSpear(WeaponTechniqueEvent e)
        {
            if (_thrown == null || !_coiled || Now >= _spearUntil) return;
            _home = e;
            _homeHits.Clear();
            _homeLast = _actor.transform.position;
            _homeCut = Snapshot(e.firstPhase);
            _homeUntil = Now + e.duration;
            _safeThrough = _homeUntil + e.protectedEnd;
        }

        private void FinishFlight()
        {
            if (_thrown == null) return;
            // 도중에 벽이나 대형 적에 막히면 도달하지 않은 지점에 강한 띄우기를 확정하지 않는다.
            if (ReturnDirection.sqrMagnitude > _home.radius * _home.radius) return;
            Sweep(_spearPoint, _spearPoint, _thrown.burstRadius, _rise, _hits);
            if (!string.IsNullOrEmpty(_thrown.burstKey))
                Manager.ActorSvc.Objects?.ShowFX(_thrown.burstKey, _spearPoint - Vector3.up);
            ClearSpear();
        }

        private void BeginFlash(WeaponTechniqueEvent e)
        {
            if (!UsesThrust) return;
            _dart = _player != null ? _player.GetCombat().CurrentAttackData : _ally.TechniqueAttack;
            if (_dart == null) return;
            _burstPhase = Snapshot(e.firstPhase);
            _flash = e;
            _crossSource = null;
            _passesLeft = e.limit;
            _flying = _player != null;
            if (!_flying) _linkUntil = Now + e.duration;
        }

        internal Transform NextPass()
        {
            if (_flash == null) return null;
            --_passesLeft;
            return ThrustTarget(null, Vector3.zero);
        }

        private void MarkFlash(MonsterActor foe, WeaponImpact impact)
        {
            AddWound(foe);
            _links = _rules.maxResource;
            _rupture = _burstPhase;
            _extraWound = impact.extraWoundDamage;
            _burstDelay = _flash.delay;
            if (!_flying) _linkUntil = Mathf.Max(_linkUntil, Now + _burstDelay);
        }

        private void BeginBlaze(WeaponTechniqueEvent e, float until)
        {
            _blaze = until;
            _flower = e;
            _wither = Snapshot(e.firstPhase);
            _petal = Snapshot(e.firstPhase + 1);
            _blooms = 0;
            Gain(_rules.maxResource * _rules.hitsPerCell);
        }

        private void ClearBlaze()
        {
            _flower = null;
            _petal = _wither = null;
            _blooms = 0;
        }

        private void EchoThrust(MonsterActor foe, in CombatResult hit)
        {
            if (_petal == null || _flower == null) return;
            _blooms = Mathf.Min(_blooms + 1, _flower.limit);
            var copy = PlayerAttackController.Copy(_petal);
            copy.damage = hit.Hit.Damage * _flower.ratio;
            _cuts.Add(new DelayedCut
            {
                Victim = new PendingTarget(foe), Attack = copy, Contact = foe.transform.position, At = Now + _flower.interval
            });
        }

        private void Wither()
        {
            if (_blooms > 0 && _wither != null && _actor is IDamageable life && life.IsAlive())
            {
                _wither.damage += _wither.weaponHit.damagePerBloom * _blooms * _wither.damageMultiplier;
                float at = Now + _flower.delay;
                _fields.Add(new Field
                {
                    Center = _actor.transform.position + Vector3.up, First = _wither,
                    Radius = _flower.radius + _flower.radiusPerCell * _blooms,
                    Next = at, Until = at, Source = _flower
                });
            }
            ClearBlaze();
        }
        private int _sideStep = 1;

        internal bool DartSafe => _flying || Now < _safeUntil;
        internal bool DartActive => _flying && _dart != null;
        internal void AnswerThrust(bool enabled) => _answer = enabled;

        private int SelectThrust(float forward)
        {
            _crossSource = null;
            if (EnemyThreatScanner.TryFindBestThreat(_actor.transform.position, _rules.thrustReach, _mask,
                    _rules.crossWindow, 0, 0, _nearby, _hits, out var danger) &&
                danger.Source != null && danger.Combat != null &&
                danger.Combat.CurrentSkill?.baseInfo?.attackType == AttackType.Melee &&
                danger.Source.ResolveDefenseType(danger.Combat.CurrentSkill) != AttackDefenseType.Unblockable &&
                !Blocked(danger.Source))
                _crossSource = danger.Source;
            if (_crossSource == null && !_answer && !CanCoil && Now >= _blaze)
                return forward < -_rules.directionThreshold ? 1 : forward > _rules.directionThreshold ? 2 : 0;
            return 3 + (_links >= _rules.maxResource ? 0 : _links);
        }

        // 장착과 비용 판정이 끝난 뒤에만 투지와 반격을 소비한다.
        internal void BeginThrust(AttackData attack, int index)
        {
            if (attack == null || !UsesThrust || _player == null) return;
            if (!attack.weaponHit.wound)
            {
                if (index == 1)
                {
                    _baitOrigin = _actor.transform.position;
                    _baitUntil = Now + _rules.baitDuration;
                }
                _answer = false;
                return;
            }
            if (_links >= _rules.maxResource) Detonate();
            _dart = attack;
            _dartStart = Now;
            _flying = true;
            _crossed = false;
            // 자체 강화와 박자 보상은 본타에만 곱한다. 자국은 다음 페이즈의 독립 수치를 쓴다.
            _burstPhase = Snapshot(attack.hitPhaseIndex + 1);
            if (_links > 0 && _rules.IsThrustBeat(_player.HeavyPressedAt - _arrived))
            {
                BoostThrust(_rules.snapScale, 1f);
                _snaps++;
            }
            if (_answer) BoostThrust(_rules.answerScale, 1f);
            if (_crossSource != null) Cross();
            else if (!_answer && Now >= _blaze)
            {
                SpendOne();
                if (Cells == 0) _lit = false;
            }
            _answer = false;
        }

        private void BoostThrust(float damage, float stagger)
        {
            _dart.damageMultiplier *= damage;
            _dart.damage *= damage;
            _dart.breakDamageMultiplier *= stagger;
            _dart.breakDamage *= stagger;
        }

        private void Cross()
        {
            if (!DartActive || _crossed) return;
            _crossed = true;
            BoostThrust(_rules.crossDamage, _rules.crossBreak);
            Gain(_rules.maxResource * _rules.hitsPerCell);
            _safeUntil = Now + _rules.crossSafe;
        }

        // 무적 처리로 넘어가기 전, 돌진 중 뒤늦게 닿은 실제 공격도 한 번만 인정한다.
        private void TryCross(in CombatResult result)
        {
            if (FlashActive || !DartActive || _crossed || Now - _dartStart >= _rules.crossLate ||
                result.Hit.DefenseType == AttackDefenseType.Unblockable || result.Hit.Damage <= 0 ||
                result.Attacker is not MonsterActor) return;
            Cross();
        }

        internal void LandThrust()
        {
            if (!DartActive || (FlashActive && _passesLeft > 0)) return;
            _flying = false;
            if (FlashActive) _safeUntil = Now + _flash.delay + _flash.protectedEnd;
            _safeUntil = Mathf.Max(_safeUntil, Now + _rules.exitSafe);
            _arrived = Time.unscaledTime;
            if (_links > 0) _linkUntil = Now + _burstDelay;
        }

        internal void EndThrust()
        {
            if (_flying && _links > 0) _linkUntil = Now + _burstDelay;
            _flash = null;
            _dart = _burstPhase = null;
            _flying = false;
            _safeUntil = 0;
        }

        private void ResetThrust()
        {
            EndThrust();
            _baitUntil = 0;
            _answer = false;
            _crossSource = null;
            _sideStep = 1;
        }

        private bool Blocked(MonsterActor foe) =>
            Physics.Linecast(_actor.transform.position + Vector3.up, foe.transform.position + Vector3.up,
                _obstacles, QueryTriggerInteraction.Ignore);

        private void TickBait()
        {
            if (_player == null || Now >= _baitUntil)
            {
                _baitUntil = 0;
                return;
            }
            var body = _player.PlayerController.Motor.Capsule;
            if (body == null) return;
            int count = Physics.OverlapSphereNonAlloc(_baitOrigin, _rules.thrustReach, _nearby, _mask,
                QueryTriggerInteraction.Collide);
            _hits.Clear();
            for (int i = 0; i < count; ++i)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor foe ||
                    !_hits.Add(foe) || foe.Combat == null || !foe.IsAlive() ||
                    !foe.Combat.MissedRetreat(body, _baitOrigin) || Blocked(foe)) continue;
                _player.GetCombat().DefenseController.OpenDodgeCounter(foe, _rules.counterWindow);
                _baitUntil = 0;
                return;
            }
        }

        internal Transform ThrustTarget(Transform locked, Vector3 input)
        {
            if (_crossSource != null && _crossSource.CanTakeDamage()) return _crossSource.transform;
            var origin = _actor.transform.position;
            int count = Physics.OverlapSphereNonAlloc(origin, _rules.thrustReach, _nearby, _mask,
                QueryTriggerInteraction.Collide);
            Transform best = null;
            int rank = int.MaxValue;
            float distance = float.PositiveInfinity;
            bool steering = input.magnitude > _rules.directionThreshold;
            var axis = input.normalized;
            _hits.Clear();
            for (int i = 0; i < count; ++i)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor foe || !_hits.Add(foe)
                    || !foe.CanTakeDamage() || !CombatRelationUtility.CanTarget(_actor, foe)) continue;
                var diff = foe.transform.position - origin;
                float d = diff.sqrMagnitude;
                if (d > _rules.thrustReach * _rules.thrustReach) continue;
                bool toward = steering && Vector3.Dot(diff.normalized, axis) >= Mathf.Cos(_rules.thrustCone);
                int wounds = WoundCount(foe);
                if (_flash != null && wounds > 0)
                {
                    float score = Mathf.Sqrt(d) + wounds * _flash.range;
                    d = score * score;
                }
                int priority = _flash != null ? 0 : toward ? 0 : locked != null && locked.IsChildOf(foe.transform) ? 1 :
                    wounds > 0 ? 3 : 2;
                if (priority > rank || (priority == rank && d >= distance) || Blocked(foe)) continue;
                best = foe.transform;
                rank = priority;
                distance = d;
            }
            return best;
        }

        internal static bool SolidTarget(MonsterActor foe) =>
            foe != null && foe.Grade is MonsterActorGrade.Elite or MonsterActorGrade.Boss;

        internal Vector3 ExitPath(MonsterActor foe, Vector3 offset, float bodyRadius, float reach)
        {
            bool solid = SolidTarget(foe);
            bool turn = solid || (foe != null && WoundCount(foe) > 0);
            if (turn) _sideStep = -_sideStep;
            var axis = offset.normalized;
            float angle = solid ? Mathf.PI - _rules.flankAngle : turn ? _rules.repeatSkew : 0;
            float clearance = bodyRadius + (solid ? _rules.flankClearance : reach);
            return offset + Quaternion.AngleAxis(angle * _sideStep * Mathf.Rad2Deg, Vector3.up) * axis * clearance;
        }
    }
}
