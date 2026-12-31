using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Manager;
using UPlayGround.UI;
using UPlayGround.Input;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;
using UPlayGround.Debugging;

namespace UPlayGround.Components
{
    /// <summary>충돌 창 단위의 공통 피드백. 대상별 전투 결과와 자원 지급은 여기서 소비하지 않는다.</summary>
    public struct PlayerImpactWindow
    {
        private bool _spent;
        private int _rank, _id;
        private bool _preferred;
        private float _distance;

        public static int Rank(bool killed, bool exposed, bool cooperation, bool guardBreak)
            => killed ? 5 : exposed ? 4 : cooperation ? 3 : guardBreak ? 2 : 1;

        public static PlayerImpactRole ContactRole(PlayerImpactRole original, bool cooperation)
            => cooperation && original is PlayerImpactRole.Light or PlayerImpactRole.Flurry
                ? PlayerImpactRole.Accent : original;

        public bool Consider(int rank, bool preferred, float distance, int id)
        {
            if (_spent || rank <= 0 || rank < _rank) return false;
            if (rank == _rank)
            {
                if (!preferred && _preferred) return false;
                if (preferred == _preferred && (distance > _distance || (distance == _distance && id >= _id)))
                    return false;
            }
            _rank = rank;
            _preferred = preferred;
            _distance = distance;
            _id = id;
            return true;
        }

        public bool TrySpend()
        {
            if (_spent || _rank == 0) return false;
            _spent = true;
            return true;
        }
    }

    /// <summary>모션 이벤트 종료 시 임시 검출 목록이 비워져도 직격 대상은 후속 범위 판정까지 보존한다.</summary>
    internal sealed class PlayerContactHistory
    {
        private readonly HashSet<IDamageable> _direct = new();
        private AttackData _attack;
        private int _phase;
        private bool _record;

        public bool Begin(AttackData attack, int index, HitPhaseData current, HitPhaseData next,
            HashSet<IDamageable> targets)
        {
            targets.Clear();
            bool extend = attack != null && _attack == attack && index == _phase + 1
                && current?.continuesPreviousContact == true;
            if (extend)
            {
                foreach (var target in _direct) targets.Add(target);
            }
            else _direct.Clear();
            _attack = attack;
            _phase = index;
            _record = next != current && next?.continuesPreviousContact == true;
            return extend;
        }

        public void Record(IDamageable target)
        {
            if (_record) _direct.Add(target);
        }

        public IDamageable[] Capture(AttackData attack)
        {
            if (!_record || attack != _attack || _direct.Count == 0) return null;
            var result = new IDamageable[_direct.Count];
            _direct.CopyTo(result);
            return result;
        }

        public void Restore(AttackData attack, IDamageable[] targets)
        {
            _direct.Clear();
            _attack = attack;
            _phase = attack?.hitPhaseIndex ?? -1;
            _record = targets != null;
            if (_record)
                foreach (var target in targets) _direct.Add(target);
        }
    }

    public partial class PlayerCombat : PlayerActorComponent,
        UPlayGround.Combat.ICombatCollisionExecutor,
        UPlayGround.Combat.ICollisionAnchorProvider,
        IDebugGizmoProvider
    {
        #region Hit Detection

        private PlayerImpactWindow _impactWindow;
        private readonly PlayerContactHistory _contactHistory = new();
        private bool _dualBladeWindow;
        private MonsterActor _bladeContact;
        private float _bladeFollowUntil;

        // 공격 중 마지막으로 맞힌 적만 잠시 바라본다. 이동 입력, 락온, 별도 기술의 회전은 건드리지 않는다.
        internal void FollowBladeContact(ref Quaternion rotation, Vector3 position, float deltaTime)
        {
            if (Time.time >= _bladeFollowUntil || !_bladeContact || !_bladeContact.CanTakeDamage() ||
                !_equipment || _equipment.GetMainWeaponType() != WeaponType.DualBlade ||
                Svc.Party?.ExecutionPolicy is not { } policy) return;
            var rule = policy.dualBlade;
            var delta = _bladeContact.transform.position - position;
            if (Mathf.Abs(delta.y) > _attackAssistMaxHeightDifference) return;
            delta.y = 0;
            float range = rule.reach + rule.radius;
            if (delta.sqrMagnitude < Mathf.Epsilon || delta.sqrMagnitude > range * range ||
                !rule.ContainsDirection(rotation * Vector3.forward, delta)) return;
            rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(delta),
                rule.turnDegreesPerSecond * deltaTime);
        }

        public event Action UltimateStarted;
        public event Action<bool> UltimateEnded;
        private AttackData _motionUltimate;

        internal void BeginUltimateAttack(UltimateRuntimeContext context, AbilityAttackInfo info)
        {
            // 시퀀스 판정이 이전 평타의 공격 정보를 재사용하지 않도록 한다.
            ClearResidualAttackContext();
            _currentAttackData = ConvertToAttackData(info, AttackKind.SkillAttack);
            UltimateStarted?.Invoke();
        }

        internal void EndSequenceUltimate(bool completed) => UltimateEnded?.Invoke(completed);

        // _motionUltimate는 잔류 타격 판정용이라 모션이 끝나도 남으므로, 재생 구간은 따로 추적한다.
        private bool _isMotionUltimatePlaying;

        /// <summary>시퀀스형 또는 모션형 궁극기를 재생하는 중인지 여부.</summary>
        internal bool IsUltimatePlaying =>
            _isMotionUltimatePlaying
            || (_ultimateSequencePlayer != null && _ultimateSequencePlayer.IsPlaying);

        internal void EndMotionUltimate(bool completed = false)
        {
            if (!_isMotionUltimatePlaying) return;
            _isMotionUltimatePlaying = false;
            UltimateEnded?.Invoke(completed);
        }

        internal void BeginMotionUltimate(Transform target = null)
        {
            if (target != null && _playerActor.Techniques != null)
                _currentAttackPreferredTarget = target.GetComponentInParent<MonsterActor>();
            _isMotionUltimatePlaying = true;
            _motionUltimate = _currentAttackData;
            UltimateStarted?.Invoke();
        }

        private readonly List<MonsterActor> _burstTargets = new();

        /// <summary>마지막 시전자 공격력으로 적마다 한 번 타격하고 화면 충격은 한 번만 준다.</summary>
        public void ApplyUltimateBurst(Vector3 center, float radius, float multiplier)
        {
            if (radius <= 0f || multiplier <= 0f || _targetingController == null) return;
            _targetingController.CollectBurstTargets(center, radius, _targetLayerMask, _burstTargets);
            var attack = new AttackData
            {
                attacker = _playerActor, attackKind = AttackKind.SkillAttack,
                damage = multiplier, breakDamage = 0f, poiseDamage = 0f,
                useCounterHitFeedback = true
            };
            bool presented = false;
            foreach (var target in _burstTargets)
            {
                if (!target || !target.CanTakeDamage()) continue;
                attack.hitTarget = target.gameObject;
                attack.hitPoint = target.transform.position;
                attack.attackDirection = (attack.hitPoint - transform.position).normalized;
                var result = target.ReceiveHit(HitRequest.FromAttackData(attack, true));
                if (!result.DamageApplied) continue;
                ShowAttackHitFeedback(result);
                if (!presented)
                {
                    ApplyImpact(attack, result, !target.IsAlive(), false, true, cooperation: true);
                    presented = true;
                }
                else _presenter?.ApplyVictimImpact(attack, target, false);
            }
            _burstTargets.Clear();
        }

        public void ClearHitTargets() => _hitTargets.Clear();

        public void PerformHitDetection()
        {
            if (_currentAttackData == null)
            {
                Debug.LogWarning("[PlayerCombat] 현재 공격 정보가 없습니다.");
                return;
            }

            if (_actionRunner != null
                && _actionRunner.IsCollisionActive
                && _currentAttackData.hitPhaseIndex != _actionRunner.CurrentPhaseIndex)
            {
                SetHitPhaseIndex(_actionRunner.CurrentPhaseIndex);
            }

            // 판정 소스는 배타적이다 — 명시적 세션이 열려 있으면 부착형 그룹을 질의하지 않는다.
            bool explicitActive = _collisionSession.ShouldDetect();
            if (!explicitActive && (_hitboxSet == null || !_hitboxSet.IsActive))
                return;

            // 프레임당 1회만 검출한다. LateUpdate 폴링과 애니메이션 이벤트(OnAnimationEvent_HitCheck)가
            // 같은 프레임에 함께 들어오면 스윕 기준 형상이 이중 커밋되어 스윕 구간을 잃기 때문이다.
            if (_lastHitDetectionFrame == Time.frameCount)
                return;
            _lastHitDetectionFrame = Time.frameCount;

            LayerMask hitLayers = CombatHitDetector.IncludeEnvironmentTargets(_targetLayerMask);
            bool dual = !explicitActive && _dualBladeWindow;
            var policy = Svc.Party?.ExecutionPolicy;
            var reach = dual && policy != null ? policy.dualBlade : default;
            var chest = transform.position + Vector3.up * reach.height;
            if (explicitActive)
            {
                _collisionSession.Detect(
                    transform,
                    hitLayers,
                    _hitTargets,
                    _detectedHits,
                    includeInvincibleTargets: false);

                // OnceOnBegin은 시작 시점 1회로 끝난다. 이후 프레임에서 다시 질의하지 않는다.
                if (_collisionSession.Evaluation == CollisionEvaluationType.OnceOnBegin)
                    _collisionSession.MarkConsumed();
            }
            else
            {
                CombatHitboxShape? bridge = null;
                if (dual && reach.radius > 0f)
                {
                    var near = chest + transform.forward * reach.radius;
                    var far = chest + transform.forward * reach.reach;
                    bridge = CombatHitboxShape.Capsule((near + far) * .5f, near, far, reach.radius);
                }
                _hitboxSet.DetectActiveGroup(
                    transform,
                    hitLayers,
                    _hitTargets,
                    _detectedHits,
                    includeInvincibleTargets: false,
                    padding: policy?.weaponHitPadding ?? 0f, bridge: bridge);
            }

            CombatResult best = default;
            bool bestExposure = false, bestKill = false, bestCooperation = false;
            bool recoveryChecked = false;
            bool anyExposure = false;
            Vector3 exposurePoint = default;
            var preferred = CurrentAttackPreferredTarget;
            var origin = transform.position;

            _currentAttackData.attacker = _playerActor;
            MotionImpactResolver.Prepare(_currentAttackData, _playerActor.Animator, !explicitActive);

            var fang = _playerActor.PlayerController?.CurrentState as UPlayGround.State.PlayerAttackState;
            if (fang?.FangActive != true) fang = null;
            foreach (CombatHit hit in _detectedHits)
            {
                var victim = hit.Damageable as MonsterActor;
                if (dual && victim != null && hit.Collider != null)
                {
                    var center = hit.Collider.bounds.center;
                    if (!reach.ContainsDirection(transform.forward, center - chest) ||
                        Physics.Linecast(chest, center, reach.obstacles, QueryTriggerInteraction.Ignore))
                        continue;
                }
                if (fang != null && !fang.AcceptFangContact(victim)) continue;
                // 공유 AttackData에 퍼-타겟 정보 기록 (TakeDamage 및 이벤트 수신자 참조용)
                _currentAttackData.hitTarget       = hit.HitObject;
                _currentAttackData.hitPoint        = hit.HitPoint;
                _currentAttackData.attackDirection = hit.AttackDirection;

                _hitTargets.Add(hit.Damageable);
                _contactHistory.Record(hit.Damageable);
                var gauge = (hit.Damageable as MonsterActor)?.BreakGauge;
                ulong before = gauge != null ? gauge.ExposureSequence : 0;
                bool ultimate = _ultimateSequencePlayer?.RuntimeContext != null || _currentAttackData == _motionUltimate;
                var partner = !ultimate && gauge != null && gauge.LinkBonusAvailable ? gauge.LinkPartner : null;
                bool link = partner != null && partner.CanLinkWith(_playerActor);
                float damageScale = link ? gauge.LinkDamageScale : 1f;
                var reaction = _currentAttackData.reactionType;
                bool force = _currentAttackData.forceReaction;
                if (fang != null && fang.PinToFloor(victim))
                {
                    _currentAttackData.reactionType = AttackReactionType.Knockdown;
                    _currentAttackData.forceReaction = true;
                }
                var request = HitRequest.FromAttackData(_currentAttackData, true, damageScale);
                _currentAttackData.reactionType = reaction;
                _currentAttackData.forceReaction = force;
                CombatResult result = hit.Damageable.ReceiveHit(request);
                if (result.DamageApplied && result.FinalDamage > 0f)
                {
                    if (dual && victim != null && (_hitTargets.Count == 1 || victim.transform == preferred))
                    {
                        _bladeContact = victim;
                        _bladeFollowUntil = Time.time + reach.followSeconds;
                    }
                    fang?.OnFangContact(victim);
                    bool cooperation = link;
                    if (link) gauge.ConsumeLinkBonus(before);
                    bool killed = !hit.Damageable.IsAlive();
                    bool exposed = gauge != null && gauge.ExposureSequence != before;
                    if (exposed && !anyExposure)
                    {
                        anyExposure = true;
                        exposurePoint = hit.HitPoint;
                    }
                    if (!recoveryChecked)
                    {
                        recoveryChecked = true;
                        if (!killed && (!IsParryCounterAvailable || _currentAttackData.isCounterAttack
                            || _currentAttackData.useCounterHitFeedback))
                            CombatFeedbackDispatcher.TrySpawnRecovery(_currentAttackData, hit.HitPoint);
                    }
                    int rank = PlayerImpactWindow.Rank(killed, exposed, cooperation,
                        result.DefenseOutcome == DefenseOutcome.GuardBreak);
                    var actor = result.Victim;
                    bool targeted = preferred != null && actor != null && actor.transform == preferred;
                    int id = actor != null ? actor.GetInstanceID() : hit.HitObject != null ? hit.HitObject.GetInstanceID() : 0;
                    if (CombatFeedbackDispatcher.IsDamageContact(result) &&
                        _impactWindow.Consider(rank, targeted, (hit.HitPoint - origin).sqrMagnitude, id))
                    {
                        if (best.Victim != null && !bestKill)
                            _presenter?.ApplyVictimImpact(_currentAttackData, best.Victim, bestExposure);
                        best = result;
                        bestExposure = exposed;
                        bestCooperation = cooperation;
                        bestKill = killed;
                    }
                    else if (!killed && CombatFeedbackDispatcher.IsDamageContact(result))
                        _presenter?.ApplyVictimImpact(_currentAttackData, actor, exposed);
                    // 다단·광역 적중이어도 한 공격에서 한 번만 지급한다.
                    if (!_comboSourceHasHit && _currentAttackData.bladeEnergyOnHit > 0)
                        _playerActor.AbilitySystem.ApplyResourceDelta(
                            Data.Ability.AbilityResourceType.BladeEnergy,
                            _currentAttackData.bladeEnergyOnHit, "BladeEnergy.Hit");
                    _lastContact = Time.unscaledTime;
                    _comboSourceHasHit = true;
                    TryBeginSelfLaunch(result);
                    ShowAttackHitFeedback(result);
                    OnAttackHit?.Invoke(_currentAttackData);
                }
            }

            if (_impactWindow.TrySpend())
            {
                _currentAttackData.hitTarget = best.Hit.HitTarget;
                _currentAttackData.hitPoint = best.Hit.HitPoint;
                _currentAttackData.attackDirection = best.Hit.AttackDirection;
                ApplyImpact(_currentAttackData, best, bestKill, bestExposure, false, bestCooperation);
            }
            // 이미 공통 충격을 쓴 뒤 다른 적이 무너졌다면 고유한 소리만 남긴다.
            if (anyExposure && !bestExposure && policy != null
                && !string.IsNullOrEmpty(policy.exposure.sound))
                Svc.Sound?.PlaySfx(policy.exposure.sound, exposurePoint);
        }

        /// <summary>적이 실제로 떠올랐을 때만 공격자도 함께 솟는다. 여러 적을 띄워도 한 번만 솟는다.</summary>
        private void TryBeginSelfLaunch(in CombatResult result)
        {
            if (_currentAttackData.selfLaunch is not { IsEnabled: true } profile
                || !result.Reaction.ShouldEnterState
                || result.ReactionState != CombatReactionState.Airborne
                || result.Victim is not MonsterActor { ActorController: { CurrentState: State.EnemyAirborneState } })
                return;
            (_playerActor.ActorController?.CurrentState as State.PlayerAttackState)?.BeginSelfLaunch(profile);
        }

        private void ShowAttackHitFeedback(in CombatResult result)
            => _presenter?.ShowHit(result);

        private void ApplyImpact(AttackData data, in CombatResult result, bool killed, bool exposed, bool external,
            bool cooperation = false)
        {
            var role = PlayerImpactWindow.ContactRole(data.impactRole, cooperation);
            if (result.Victim is MonsterActor monster)
                monster.PlayGroupedImpact(result, role, exposed);
            _presenter?.ApplyImpact(data, IsParryCounterAvailable, result.Victim, killed, exposed, external, role);
        }

        // ── P4: 외부 소스(투사체/AOE) attacker-side 피드백 통일 ──────────────
        // 근접과 동일한 연출 정책(CombatFeedbackDispatcher)을 외부 공격이 재사용한다.
        // _currentAttackData가 아니라 전달된 attackData로 동작해 투사체/AOE의 실제 공격 정보를 반영한다.

        /// <summary>외부 소스의 단일 히트 연출 — 데미지 숫자 + 히트 VFX. 대상마다 호출한다.</summary>
        public void ShowExternalHitFeedback(in CombatResult result)
        {
            ShowAttackHitFeedback(result);
        }

        /// <summary>외부 소스의 임팩트 연출 — 히트스톱/카메라/바이탈오브/킬캠. 공격 1회당 호출(AOE는 1회로 제한).</summary>
        public bool ApplyExternalAttackImpact(AttackData attackData, in CombatResult result)
        {
            if (attackData == null || !CombatFeedbackDispatcher.IsDamageContact(result)) return false;
            bool killed = result.Victim is IDamageable victim && !victim.IsAlive();
            if (!killed && !IsParryCounterAvailable)
                CombatFeedbackDispatcher.TrySpawnRecovery(attackData, result.Hit.HitPoint);
            ApplyImpact(attackData, result, killed, false, true);
            return true;
        }

        private PlayerAttackHitFeedbackProfile CreatePlayerAttackHitFeedbackProfile()
        {
            return new PlayerAttackHitFeedbackProfile(
                _punchStrengthLight,
                _punchStrengthHeavy,
                _punchStrengthSkill,
                _punchDurationLight,
                _punchDurationHeavy,
                _punchDurationSkill,
                _shakeKeyLight,
                _shakeKeyHeavy);
        }

        #endregion
    }
}
