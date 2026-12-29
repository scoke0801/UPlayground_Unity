using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    internal sealed partial class WeaponTechniqueState
    {
        private PlayerGuardRulesSO.RotationRules Rotation => _rules ? _rules.rotation : null;
        internal bool UsesRotation => Rotation?.enabled == true;
        internal float Breath { get; private set; } = 1;
        internal int RotationLevel { get; private set; }
        internal bool Rotating { get; private set; }
        private int _laps, _carried, _loaded, _resumeLaps;
        private float _turnTime, _warmup, _recoverAt, _primeUntil, _carryUntil;
        private bool _releaseRequired, _landed;
        private Vector3 _travel;
        private AbilityAttackInfo _rotationAttack;
        private AttackData _blade, _retaliation;
        private readonly HashSet<MonsterActor> _turnHits = new();
        internal bool RotationBlocked => UsesRotation && !Rotating && (_releaseRequired || Breath < Rotation.minimum);
        internal bool NeedsHeavyRelease => _releaseRequired;
        internal float RotationProgress
        {
            get
            {
                if (RotationLevel <= 0 || RotationLevel >= 3) return RotationLevel;
                float turn = _turnTime / Rotation.periods[RotationLevel - 1];
                return RotationLevel == 1 ? 1 + turn : 2 + (_laps - 1 + turn) * .5f;
            }
        }
        internal float BreathThreshold => !Rotating ? Rotation.minimum : RotationLevel == 3 ? Rotation.hardCost : 0;
        internal bool RotationLink => UsesRotation && !RotationBlocked && (_primeUntil > Now || _resumeLaps > 0);
        internal Vector3 SpinVelocity => Rotating && RotationLevel > 0 ? _travel * Rotation.speeds[RotationLevel - 1] : Vector3.zero;

        internal bool BeginRotation(AbilityAttackInfo attack)
        {
            if (RotationBlocked || attack?.baseInfo == null) return false;
            _rotationAttack = attack;
            // 1단은 완료한 바퀴가 0이므로 이어 돌기 여부와 바퀴 수를 구별한다.
            _laps = _resumeLaps > 0 ? _resumeLaps - 1 : (_primeUntil > Now ? 1 : 0);
            _warmup = _resumeLaps > 0 ? 0 : Rotation.warmup;
            _primeUntil = _resumeLaps = _carried = 0;
            _travel = Vector3.zero;
            Rotating = true;
            RotationLevel = 0;
            _turnTime = 0;
            return true;
        }

        private void NextTurn()
        {
            RotationLevel = Rotation.Level(_laps);
            _turnHits.Clear();
            _landed = false;
            if (_blade == null)
                _blade = PlayerAttackController.CreateFromAbility(_rotationAttack, AttackKind.ChargeAttack, RotationLevel - 1, _actor);
            else
                PlayerAttackController.ApplyHitPhase(_blade, _rotationAttack.baseInfo.GetHitPhase(RotationLevel - 1), RotationLevel - 1);
            Manager.Svc.Sound?.Play(Rotation.wind[RotationLevel - 1], _actor.transform.position, 0.55f);
        }

        private void Spin(float dt)
        {
            if (_warmup > 0)
            {
                float wait = Mathf.Min(dt, _warmup);
                _warmup -= wait;
                dt -= wait;
                if (_warmup > 0) return;
            }
            if (RotationLevel == 0) NextTurn();
            var origin = _actor.transform.position + Vector3.up;
            var input = _player != null ? _player.PlayerController.MoveInputVector :
                _ally.TechniqueTarget ? Vector3.ClampMagnitude(_ally.TechniqueTarget.position - _actor.transform.position, 1) : Vector3.zero;
            input.y = 0;
            int k = RotationLevel - 1;
            _travel = Vector3.RotateTowards(_travel, input, Rotation.steering[k] * dt, Rotation.steering[k] * dt);
            // 긴 프레임에서 넘긴 바퀴도 각각 정산하고 한 바퀴 안에서 새로 들어온 적만 더한다.
            while (dt > 0 && Breath > 0)
            {
                k = RotationLevel - 1;
                bool complete = Rotation.Advance(k, ref dt, ref _turnTime, Breath, out float breath);
                Breath = breath;
                _recoverAt = Now + Rotation.delay;
                int count = Physics.OverlapSphereNonAlloc(origin, Rotation.radii[k], _nearby, _mask, QueryTriggerInteraction.Collide);
                float damage = _blade.damage;
                for (int i = 0; i < count; i++)
                {
                    if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                        _turnHits.Contains(enemy) || Blocked(origin, enemy.transform.position + Vector3.up)) continue;
                    _blade.damage = damage * (_landed ? Rotation.spread : 1);
                    if (Strike(enemy, _blade, _landed)) { _turnHits.Add(enemy); _landed = true; }
                }
                _blade.damage = damage;
                if (!complete || Breath <= 0) break;
                _turnTime = 0;
                ++_laps;
                NextTurn();
            }
        }

        internal int EndRotation(bool transfer = false)
        {
            int level = Mathf.Max(1, RotationLevel);
            if (Rotating && transfer)
            {
                _carried = RotationLevel;
                _carryUntil = Now + Rotation.prime;
            }
            if (Rotating && Breath <= 0) _releaseRequired = true;
            RotationLevel = 0;
            Rotating = false;
            _blade = _retaliation = null;
            _turnHits.Clear();
            return level;
        }

        internal bool TryRepel(in HitContext hit)
        {
            if (!Rotating) return false;
            float change = Rotation.Repel(RotationLevel, Breath, hit.ReactionType, hit.IsProjectile,
                hit.DefenseType == AttackDefenseType.Unblockable);
            if (change == 0) return false;
            Breath = Mathf.Clamp01(Breath + change);
            var leader = _player ? _player : _ally.TechniqueLeader;
            if (leader) leader.AddSkillGaugeForCharacter(_player ? _player.CharacterType : _ally.CharacterType, Rotation.repelGauge);
            var origin = _actor.transform.position + Vector3.up;
            Manager.ActorSvc.Objects?.ShowFX(Rotation.sparks, origin);
            if (!hit.IsProjectile && hit.Attacker is MonsterActor enemy && enemy &&
                (enemy.transform.position - _actor.transform.position).sqrMagnitude < Rotation.repelDistance * Rotation.repelDistance &&
                !Blocked(origin, enemy.transform.position + Vector3.up))
            {
                // 회전 중 적중 기록은 별도로 두어 튕김이 다음 바퀴의 피해를 덮지 않게 한다.
                int phase = Rotation.replyPhase + (change < 0 ? 1 : 0);
                if (_retaliation == null)
                    _retaliation = PlayerAttackController.CreateFromAbility(_rotationAttack, AttackKind.ChargeAttack, phase, _actor);
                else
                    PlayerAttackController.ApplyHitPhase(_retaliation, _rotationAttack.baseInfo.GetHitPhase(phase), phase);
                Strike(enemy, _retaliation);
            }
            return true;
        }

        private bool Blocked(Vector3 a, Vector3 b) => Physics.Linecast(a, b, _obstacles, QueryTriggerInteraction.Ignore);

        private void TickRotation()
        {
            if (_player == null || !_player.HoldingHeavy)
            {
                _releaseRequired = false;
                _resumeLaps = 0;
            }
            if (Rotating) Spin(_actor.DeltaTime);
            else if (Now > _recoverAt) Breath = Mathf.Min(1, Breath + _actor.DeltaTime / Rotation.recovery);
            TickBlade();
            TickCracks();
            DrawRotation();
        }

        private void ResetRotation()
        {
            HideRotation();
            EndRotation();
            _primeUntil = _resumeLaps = _carried = _loaded = 0;
            _crack = null;
            FinishBlade();
        }
    }
}
