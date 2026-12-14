using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Contracts.Ability;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Manager;

namespace UPlayGround
{
    public sealed partial class CompanionActor : ICombatResolvable
    {
        private readonly Collider[] _nearby = new Collider[48];
        private Dictionary<CharacterActorType, CompanionActor> _party;
        private Transform _lock;
        private MonsterActor _target;
        private ResidualPlayerCombat _combat;
        private PlayerCombatAbilityDataView _view;
        private AbilityExecutionHandle _handle;
        private bool _attacking, _hasOrder, _drawn;
        private Vector3 _order;
        private int _step, _slot, _enemyMask;
        private static readonly ComboInputToken[] HeavyInput = { ComboInputToken.HeavyAttack };
        private float _nextAttack, _evadingUntil, _nextDodge;
        private MonsterActor _breakTarget;
        private ulong _breakSequence;
        private float _breakUntil;
        private CharacterActorType _breakLeader;

        /// <summary>다음 정상 공격 기회를 측면 응답에 쓸 수 있는지 확인한다.</summary>
        public bool CanAnswerBreak(MonsterActor target, out float distance)
        {
            distance = float.PositiveInfinity;
            if (!isActiveAndEnabled || _settings == null || _settings.breakResponseSeconds <= 0f
                || _settings.breakResponseRange <= 0f || _leader == null || !_leader.IsAlive() || !CanTakeDamage()
                || _attacking || _down || RescueTarget != null || Time.time < _riseUntil || Time.time < _evadingUntil
                || Time.time < _nextAttack || (_breakTarget != null && Time.time < _breakUntil)
                || !CanReachExposed(target)) return false;
            distance = (target.transform.position - transform.position).sqrMagnitude;
            return true;
        }

        private bool CanReachExposed(MonsterActor target)
        {
            if (target == null || target.BreakGauge == null || !target.BreakGauge.IsExposed
                || !target.CanTakeDamage() || !CombatRelationUtility.CanTarget(this, target)) return false;
            Vector3 point = target.transform.position;
            return (point - transform.position).sqrMagnitude <= _settings.breakResponseRange * _settings.breakResponseRange
                && (point - _leader.transform.position).sqrMagnitude <= _settings.radius * _settings.radius
                && CompanionTrail.ClearPath(transform.position, point, _settings);
        }

        public void AnswerBreak(MonsterActor target, ulong sequence)
        {
            _breakTarget = target;
            _breakSequence = sequence;
            _breakUntil = Time.time + _settings.breakResponseSeconds;
            _breakLeader = _leader.CharacterType;
        }

        private bool TryAnswerBreak()
        {
            if (_breakTarget == null) return false;
            if (Time.time >= _breakUntil || _breakLeader != _leader.CharacterType || !CanReachExposed(_breakTarget)
                || _breakTarget.BreakGauge.ExposureSequence != _breakSequence)
            {
                _breakTarget = null;
                return false;
            }
            var previous = _target;
            _target = _breakTarget;
            Vector3 center = _target.transform.position;
            Vector3 radial = Vector3.ProjectOnPlane(_leader.transform.position - center, Vector3.up);
            if (radial.sqrMagnitude < 0.001f) radial = -_leader.transform.forward;
            radial = radial.normalized * Mathf.Max(0f, _settings.reach - _settings.stopDistance);
            float angle = Vector3.SignedAngle(radial, transform.position - center, Vector3.up);
            float turn = angle < 0f ? -_settings.breakFlankAngle : _settings.breakFlankAngle;
            for (int side = 0; side < 2; side++, turn = -turn)
            {
                Vector3 slot = center + Quaternion.AngleAxis(turn, Vector3.up) * radial;
                if (IsCrowded(slot) || !CompanionTrail.ClearPath(transform.position, slot, _settings)) continue;
                if (Vector3.ProjectOnPlane(slot - transform.position, Vector3.up).sqrMagnitude
                    > _settings.stopDistance * _settings.stopDistance
                    || IsCrowded(transform.position))
                {
                    _hasOrder = true;
                    _order = slot;
                    return true;
                }

                // 기존 슬롯·비용·모션·재사용 대기시간을 그대로 사용하고 추가 피해를 만들지 않는다.
                _breakTarget = null;
                Engage(true);
                return true;
            }
            _target = previous;
            _breakTarget = null;
            return false;
        }

        public Transform RescueTarget { get; private set; }
        private float _maximum, _riseUntil;
        private bool _down;
        public event System.Action HealthChanged;

        private bool Rescue()
        {
            RescueTarget = null;
            if (!_leader.IsAlive()) RescueTarget = _leader.transform;
            else
            {
                float best = _settings.radius * _settings.radius;
                foreach (var ally in _party.Values)
                {
                    if (ally == this || ally.IsAlive() || !ally.isActiveAndEnabled) continue;
                    float distance = (ally.transform.position - transform.position).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    RescueTarget = ally.transform;
                }
            }
            if (RescueTarget == null) return false;
            _breakTarget = null;
            _hasOrder = true;
            _order = RescueTarget.position;
            if ((_order - transform.position).sqrMagnitude <= _settings.rescueRange * _settings.rescueRange)
                _order = transform.position;
            return true;
        }

        private void ShowDown(bool down)
        {
            if (down == _down) return;
            _breakTarget = null;
            _down = down;
            _running = true;
            RescueTarget = null;
            _hasOrder = false;
            var key = down ? Data.Actor.Animation.MotionTags.Knockdown : Data.Actor.Animation.MotionTags.Knockdown_Getup;
            if (Animator.HasMotion(key, true))
            {
                var state = Animator.PlayMotion(key, _settings.blend);
                if (!down && state != null) _riseUntil = Time.time + state.Length;
            }
        }
        public float ThreatScale => _settings.threatScale;

        private void PrepareHealth()
        {
            AbilitySystem.InitializeDefaultAttributes();
            var saved = _leader.GetAbilitySystemForCharacter(CharacterType);
            if (saved != null) Abilities.RestoreAbilitySystemStateForCharacter(saved);
            var stats = Data.Party.CharacterEffectiveStatCalculator.Calculate(CharacterType);
            if (stats != null) AbilitySystem.SetAttributeBases(stats);
            _maximum = _leader.GetMaxHealthForCharacter(CharacterType);
            SetHealth(_leader.GetHealthForCharacter(CharacterType));
            gameObject.layer = LayerMask.NameToLayer("Player");
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.center = Vector3.up * 0.9f;
            body.height = 1.8f;
            body.radius = _settings.bodyRadius;
            gameObject.AddComponent<CompanionCameraVisibility>().Bind(body);
        }

        private void SetHealth(float hp)
        {
            hp = Mathf.Clamp(hp, 0, _maximum);
            AbilitySystem.Attributes.SetBase(Data.Stat.Attributes.Vital.Health, hp);
            _leader.SetCompanionHealth(CharacterType, hp);
            HealthChanged?.Invoke();
        }

        public bool IsAlive() => _leader != null && GetCurrentHealth() > 0;
        public bool CanTakeDamage() => isActiveAndEnabled && IsAlive() && !IsCombatExcluded;
        public float GetCurrentHealth() => _leader.GetHealthForCharacter(CharacterType);
        public float GetHealthPercent() => GetCurrentHealth() / Mathf.Max(1, _maximum);
        public void ApplyHealingEffect(float amount)
        {
            if (IsAlive() && amount > 0) SetHealth(GetCurrentHealth() + amount);
        }
        public Transform GetTransform() => transform;
        public void LockOn() { }
        public void UnLockOn() { }
        public bool CanResolveHit(in HitRequest request) => CanTakeDamage();
        public CombatResult ReceiveHit(in HitRequest request) => CombatResolutionPipeline.Execute(this, request);
        public CombatResult ResolveHit(in HitRequest request)
        {
            var hit = HitContext.Create(request, this);
            return CombatResult.Build(hit, DefenseResult.None, DamageResolver.ResolvePlayerDamage(this, hit),
                ReactionDecision.None, ResourceChangeSet.Empty);
        }
        public CombatResult ApplyResolvedHit(in HitRequest request, in CombatResult resolved)
        {
            SetHealth(GetCurrentHealth() - resolved.FinalDamage);
            if (!IsAlive()) StopAttack();
            return resolved;
        }

        public void StoreForSwap()
        {
            if (_leader == null || _leader.CharacterType == CharacterType) return;
            AbilitySystem.Attributes.SetBase(Data.Stat.Attributes.Vital.Health, GetCurrentHealth());
            _leader.RestoreCharacterAbilitySystem(CharacterType, Abilities.CaptureAbilitySystemStateForCharacter());
        }

        private void PrepareCombat(GameObject view)
        {
            _enemyMask = LayerMask.GetMask("Enemy");
            _combat = gameObject.AddComponent<ResidualPlayerCombat>();
            foreach (var executor in view.GetComponentsInChildren<MotionEventExecutor>(true))
            {
                executor.SetTargetObject(gameObject);
                // 전역 시간·카메라·효과와 플레이어 입력용 이벤트는 동료가 실행하지 않는다.
                executor.EventFilter = static evt => evt is Data.Event.BeginCollisionEvent
                    or Data.Event.DisableCollisionEvent or Data.Event.WeaponGripOffsetEvent;
            }
            if (_settings.behaviorTree is BehaviorTreeAsset asset)
                gameObject.AddComponent<BehaviorTreeRunner>().SetTreeAsset(asset);
        }

        public void SetParty(Dictionary<CharacterActorType, CompanionActor> party, Transform locked)
        {
            _party = party;
            _lock = locked;
        }

        internal bool Decide(CompanionAction action)
        {
            // 처형은 플레이어의 것이다. BT가 따로 돌아도 새 공격·이동을 시작하지 않는다.
            if (IsLeaderFinishing) return action == CompanionAction.Hold;
            switch (action)
            {
                case CompanionAction.Hold:
                    return !IsAlive() || Time.time < _riseUntil || _attacking || Time.time < _evadingUntil;
                case CompanionAction.Rescue:
                    return Rescue();
                case CompanionAction.Return:
                    if (_leader.IsInCombat && (_leader.transform.position - transform.position).sqrMagnitude
                        < _settings.radius * _settings.radius) return false;
                    return FollowLeader();
                case CompanionAction.Dodge:
                    _target = SelectEnemy();
                    if (_target == null || _target.Combat == null || Time.time < _nextDodge ||
                        !_target.Combat.TryGetSwapEvadeThreat(transform.position, _settings.warning, 0,
                            _settings.stopDistance, out _)) return false;
                    _nextDodge = Time.time + _settings.rest;
                    if (Random.value >= _settings.dodgeChance) return false;
                    _breakTarget = null;
                    _order = transform.position + (transform.position - _target.transform.position).normalized
                        * _settings.dodgeDistance;
                    _evadingUntil = Time.time + _settings.dodgeDistance / Mathf.Max(0.01f, _settings.runSpeed);
                    _hasOrder = true;
                    return true;
                case CompanionAction.Attack:
                    if (TryAnswerBreak()) return true;
                    if (_target == null) return false;
                    Engage();
                    return true;
                case CompanionAction.Follow:
                    return FollowLeader();
                default:
                    return false;
            }
        }

        private bool FollowLeader()
        {
            _breakTarget = null;
            _hasOrder = false;
            _target = null;
            _step = 0;
            if (_drawn) _equipment?.ForceSyncMainWeaponState(false);
            _drawn = false;
            return true;
        }

        private MonsterActor SelectEnemy()
        {
            var center = _leader.transform.position;
            int count = Physics.OverlapSphereNonAlloc(center, _settings.radius, _nearby, _enemyMask,
                QueryTriggerInteraction.Collide);
            MonsterActor best = null;
            float highest = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                if (CombatHitDetector.ResolveDamageable(_nearby[i]) is not MonsterActor enemy ||
                    enemy == null || enemy.Detection == null || !enemy.Detection.HasTarget ||
                    !CombatRelationUtility.CanTarget(this, enemy) ||
                    (enemy.transform.position - center).sqrMagnitude > _settings.radius * _settings.radius) continue;
                if (_lock != null && _lock.IsChildOf(enemy.transform)) return enemy;
                float score = -Vector3.Distance(transform.position, enemy.transform.position);
                if (enemy.Detection.CurrentTarget == _leader.transform) score += _settings.focusBonus;
                int engaged = 0;
                foreach (var member in _party.Values)
                    if (member != this && member._target == enemy) engaged++;
                if (engaged >= 2) score -= _settings.spreadPenalty;
                if (score <= highest) continue;
                highest = score;
                best = enemy;
            }
            return best;
        }

        private bool IsCrowded(Vector3 point)
        {
            float gap = _settings.meleeSpacing * _settings.meleeSpacing;
            if (CompanionSteering.InApproach(_leader.transform.position, _target.transform.position, point,
                    _settings.meleeSpacing)) return true;
            foreach (var ally in _party.Values)
            {
                if (ally == this || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                // 먼저 공격한 동료가 자리를 지킨다. 동시 접근 시 한 사람만 양보한다.
                if (!ally._attacking && (int)ally.CharacterType > (int)CharacterType) continue;
                if ((ally.transform.position - point).sqrMagnitude < gap) return true;
            }
            return false;
        }

        private void YieldDuringAttack(int index, float delta)
        {
            Vector3 origin = transform.position;
            var player = _leader.transform;
            Vector3 shift = CompanionSteering.GiveWay(origin, player.position, player.forward,
                _settings.shoulderRoom);
            if (shift.sqrMagnitude < 0.000001f) return;
            // 판정과 모션은 유지한다. 후퇴하다 절벽이나 동료를 밀지 않는다.
            if (!_steering.TryStep(origin, shift, delta * _settings.walkSpeed, index, false, _settings, out var next))
                return;
            foreach (var ally in _party.Values)
                if (ally != this && ally.isActiveAndEnabled &&
                    Vector3.Distance(next, ally.transform.position) < _settings.bodyRadius * 2) return;
            transform.position = next;
        }

        private void Engage(bool answeringBreak = false)
        {
            if (!_drawn) _equipment?.ForceSyncMainWeaponState(true);
            _drawn = true;
            Vector3 direction = Vector3.ProjectOnPlane(_target.transform.position - transform.position, Vector3.up);
            _hasOrder = true;
            // 같은 적을 고른 인원만 부채꼴로 분산한다. 거리 순으로 정렬하면 자리 교환이 반복된다.
            int rank = 0, count = 1;
            foreach (var ally in _party.Values)
            {
                if (ally == this || ally._target != _target || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                count++;
                if ((int)ally.CharacterType < (int)CharacterType) rank++;
            }
            var towardLeader = Vector3.ProjectOnPlane(_leader.transform.position - _target.transform.position, Vector3.up);
            if (count == 1 || towardLeader.sqrMagnitude < 0.001f) towardLeader = -direction;
            float angle = (rank - (count - 1) * 0.5f) * _settings.approachAngle;
            _order = _target.transform.position + Quaternion.AngleAxis(angle, Vector3.up) *
                towardLeader.normalized * Mathf.Max(0, _settings.reach - _settings.stopDistance);
            if (direction.magnitude > _settings.reach) return;
            if (IsCrowded(transform.position))
            {
                // 목표 슬롯까지 막혔으면 적을 가로지르지 않고 가까운 빈 측면부터 찾는다.
                var radial = direction.sqrMagnitude > 0.001f ? -direction.normalized : transform.forward;
                for (int i = 1; i <= 4; i++)
                {
                    float turn = ((i + 1) / 2) * (i % 2 == 0 ? -1 : 1) * _settings.approachAngle;
                    var slot = _target.transform.position + Quaternion.AngleAxis(turn, Vector3.up) *
                        radial * (_settings.reach - _settings.stopDistance);
                    if (IsCrowded(slot) || !CompanionTrail.ClearPath(transform.position, slot, _settings)) continue;
                    _order = slot;
                    break;
                }
                return;
            }
            _order = transform.position;
            if (Time.time < _nextAttack) return;
            if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
            _view ??= PlayerCombatAbilityDataView.Build(Abilities.AbilitySet, Abilities);
            if (_view == null) return;
            if ((_step == 0 || answeringBreak) && Svc.Party != null)
            {
                for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
                {
                    var slot = PlayerSkillLayout.At(_slot);
                    _slot = (_slot + 1) % PlayerSkillLayout.EquippedCount;
                    if (TryAttack(Svc.Party.ResolveSkill(CharacterType, Abilities.AbilitySet, slot),
                        AttackKind.SkillAttack))
                    {
                        _step = 0;
                        return;
                    }
                }
            }
            if (_step < Mathf.Min(_settings.comboLength, _view.liteComboAbilities.Count) &&
                TryAttack(_view.liteComboAbilities[_step], AttackKind.NormalAttack))
            {
                _step++;
                return;
            }
            if (_step > 0)
            {
                var source = _view.liteComboAttackList[_step - 1];
                _step = 0;
                var finish = ComboRouteResolver.Resolve(HeavyInput, _view.comboRoutes, null, true,
                    context: new ComboRouteContext(source.motionKey));
                if (finish != null && TryAttack(finish.ability, AttackKind.HeavyAttack, finish.routeBreakMultiplier))
                    return;
            }
            if (_view.heavyComboAbilities.Count == 0 ||
                !TryAttack(_view.heavyComboAbilities[0], AttackKind.HeavyAttack))
                _nextAttack = Time.time + _settings.rest;
        }

        private static bool HasDirectHit(MotionSetAsset motion)
        {
            var parts = motion?.motionSet?.motions;
            if (parts == null) return false;
            foreach (var part in parts)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is Data.Event.BeginCollisionEvent) return true;
            }
            return false;
        }

        private bool TryAttack(GameplayAbilitySO ability, AttackKind kind, float breakScale = 1f)
        {
            if (ability == null || Abilities.TryPrepareAbility(ability, true, _target, out _handle, out var variant)
                != AbilityActivationResult.Success) return false;
            if (!UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(variant, out var info) ||
                !ActorAbilityMotionResolver.TryResolve(this, info, out var motion) || !HasDirectHit(motion) ||
                Abilities.Commit(_handle) != AbilityActivationResult.Success)
            {
                Abilities.EndAbility(_handle, false);
                return false;
            }
            var data = PlayerAttackController.CreateFromAbility(info, kind, 0, this);
            float scale = _settings.damageShare / Mathf.Max(1, _party.Count);
            data.damageMultiplier = data.poiseMultiplier = scale;
            data.breakDamageMultiplier = breakScale;
            PlayerAttackController.ApplyHitPhase(data, info.baseInfo.GetHitPhase(0), 0);
            _combat.PrepareCompanionAttack(info, data);
            _attacking = true;
            if (Animator.PlayMotion(motion, info.motionKey, _settings.blend) == null)
            {
                StopAttack();
                return false;
            }
            Animator.OnMotionSetCompleted += CompleteAttack;
            return true;
        }

        private void CompleteAttack() => StopAttack(true);

        private void StopAttack(bool completed = false)
        {
            if (!_attacking) return;
            Animator.OnMotionSetCompleted -= CompleteAttack;
            _combat.PrepareCompanionAttack(null, null);
            Abilities.EndAbility(_handle, completed);
            _nextAttack = Time.time + (_step == 0 ? _settings.rest : _settings.linkDelay);
            _attacking = false;
            _running = true;
        }
    }
}
