using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.Combat;
using UPlayGround.Data.Ability;
using UPlayGround.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Data.Party;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Manager;
using UPlayGround.State;
using Priority = UPlayGround.CompanionOpportunity.Priority;

namespace UPlayGround
{
    public sealed partial class CompanionActor
    {
        private CompanionSkillUse _committedUse;
        private MonsterActor _committedTarget;
        private float _effectUntil;

        /// <summary>같은 플레이어 객체에 다른 인물이 들어왔다. 실행 전의 자리와 표적만 다시 고른다.</summary>
        public void OnControlChanged()
        {
            if (_rescueOrder == _leader.transform || RescueTarget == _leader.transform)
            {
                BeginRescuePlan();
                EndRescuePlan();
            }
            if (_attacking || Linking || Time.time < _evadingUntil || RescueTarget) return;
            ResetAttackChain();
            _hasOrder = _returning = false;
            _target = _guardTarget = null;
            _order = transform.position;
        }

        private static bool Engaged(MonsterActor enemy) => enemy && enemy.IsCombatAvailable &&
            enemy.Detection != null && enemy.Detection.HasTarget;

        private bool Near(Transform a, Transform b) =>
            (a.position - b.position).sqrMagnitude <= _settings.supportRadius * _settings.supportRadius;

        /// <summary>구조자에게 다가오는 적이 있으면 두 번째 구조자는 엄호를 우선한다.</summary>
        public bool NeedsCover(Transform victim)
        {
            foreach (var enemy in _candidates)
                if (Engaged(enemy) && (Near(enemy.transform, victim) || enemy.Detection.CurrentTarget == victim))
                    return true;
            return false;
        }

        private ActorStateId LeaderState => _leader.PlayerController?.CurrentState?.StateId ?? ActorStateId.None;
        private bool LeaderAttacking => LeaderState is ActorStateId.Attack or ActorStateId.DashAttack or
            ActorStateId.JumpAttack or ActorStateId.JumpDashAttack or ActorStateId.SpecialBreakAttack;

        private bool Focused(MonsterActor enemy)
        {
            bool aiming = _leader.IsAiming || _leader.Techniques?.ChoosingSpot == true;
            if (!LeaderAttacking && !aiming && LeaderState is not (ActorStateId.Charge or ActorStateId.Guard))
                return false;
            var focus = _leader.GetCombat()?.CurrentAttackPreferredTarget;
            if (!focus) focus = _leader.AimLockTarget;
            if (focus) return focus == enemy.transform || focus.IsChildOf(enemy.transform);
            return CompanionSteering.CanFaceThisFrame(_leader.transform.forward,
                enemy.transform.position - _leader.transform.position, CombatTurn.ForwardCone);
        }

        private static bool Channeling(MonsterActor enemy) => enemy.Combat &&
            enemy.Combat.CurrentSkill?.interruptibleByBreak == true && enemy.BreakGauge &&
            !enemy.BreakGauge.IsExposed && !enemy.BreakGauge.IsRepeatCooldown;

        private static float TimeLeft(MonsterActor enemy)
        {
            if (enemy.BreakGauge && enemy.BreakGauge.IsExposed) return enemy.BreakGauge.ExposureSeconds;
            if (!Channeling(enemy) || !enemy.Animator) return float.PositiveInfinity;
            return enemy.Animator.GetRemainingTime() / Mathf.Max(.01f, enemy.Animator.EffectiveMotionTimelineRate);
        }

        private bool ProtectAlly(MonsterActor enemy)
        {
            Transform victim = enemy.Detection.CurrentTarget;
            if (victim == _leader.transform)
                return _leader.IsAlive() && (LeaderState is ActorStateId.Charge or ActorStateId.Drink
                    or ActorStateId.Hit or ActorStateId.Knockdown or ActorStateId.Stun ||
                    _leader.IsAiming || _leader.Techniques?.ChoosingSpot == true ||
                    (LeaderAttacking && !Focused(enemy)) || _leader.RescueAvailable);
            foreach (var ally in _party.Values)
                if (ally && ally._rescueOrder && (victim == ally.transform || Near(enemy.transform, ally._rescueOrder)))
                    return true;
            return false;
        }

        // 공격 중인 동료의 다음 타격이 이미 충분하면 뒤늦게 같은 곳으로 달려가지 않는다.
        private MonsterActor SelectIntervention()
        {
            MonsterActor best = null;
            int priority = 0;
            float earliest = float.PositiveInfinity;
            foreach (var enemy in _candidates)
            {
                if (!Engaged(enemy) || !enemy.Combat) continue;
                bool channel = Channeling(enemy);
                bool guard = enemy.Combat.IsGuarding && Focused(enemy);
                int need = channel ? 3 : ProtectAlly(enemy) ? 2 : guard ? 1 : 0;
                if (need == 0 || need < priority) continue;
                float deadline = channel ? TimeLeft(enemy) : _settings.interventionWindow;
                if (!TryArrival(enemy, guard, deadline, out float arrival)) continue;
                if (need == priority && arrival >= earliest) continue;

                bool assist = true;
                int ahead = 0;
                bool join = channel && LeaderAttacking && Focused(enemy);
                foreach (var ally in _party.Values)
                {
                    if (!ally || ally == this || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                    if (ally._attacking && ally._target == enemy)
                    {
                        var attack = ally.TechniqueAttack;
                        if (channel && attack != null && enemy.BreakGauge.CanInterruptWith(
                                attack.breakDamage * attack.breakDamageMultiplier)) { assist = false; break; }
                        ahead++;
                    }
                    else if (ally.TryArrival(enemy, guard, deadline, out float other) &&
                        (other < arrival || (other == arrival && ally._partySlot < _partySlot))) ahead++;
                    if (ahead >= (join ? 2 : 1)) { assist = false; break; }
                }
                if (!assist) continue;
                earliest = arrival;
                priority = need;
                best = enemy;
            }
            return best;
        }

        private bool TryArrival(MonsterActor enemy, bool guard, float deadline, out float seconds)
        {
            seconds = float.PositiveInfinity;
            if (!CanAssist || _rescueOrder || RescueTarget || _returning || !EnsureAttackView() ||
                _view.liteComboAttackList.Count == 0 || _field.InArea(transform.position, _settings.bodyRadius))
                return false;
            var destination = enemy.transform.position;
            float distance = Vector3.Distance(transform.position, destination);
            if (!CompanionSteering.CanEngage(_settings, (destination - _leader.transform.position).sqrMagnitude,
                distance * distance, enemy == _target)) return false;
            float travel = Mathf.Max(0f, distance - ApproachReach) / Mathf.Max(.01f, _settings.runSpeed);
            float ready = Mathf.Max(travel, _nextAttack - Time.time);
            if (ready >= deadline || !CompanionTrail.ClearPath(transform.position, destination, _settings)) return false;
            if (guard)
            {
                for (int i = 0; i < PlayerSkillLayout.EquippedCount; ++i)
                {
                    var ability = Svc.Party?.ResolveSkill(CharacterType, Abilities.AbilitySet, PlayerSkillLayout.At(i));
                    var use = _settings.SkillUse(ability);
                    if ((use & (CompanionSkillUse.OpenGuard | CompanionSkillUse.Displace)) != CompanionSkillUse.OpenGuard ||
                        !Inspect(ability, enemy, out var motion, out _)) continue;
                    seconds = Mathf.Min(seconds, ready + FirstContact(motion, out _));
                }
            }
            else if (ActorAbilityMotionResolver.TryResolve(this, _view.liteComboAttackList[0], out var basic))
                seconds = ready + FirstContact(basic, out _);
            return seconds < deadline;
        }

        private bool Inspect(GameplayAbilitySO ability, MonsterActor target, out MotionSetAsset motion, out float damage)
        {
            damage = 0f;
            motion = null;
            if (!ability || ability.variants == null) return false;
            foreach (var variant in ability.variants)
            {
                if (Abilities.InspectVariant(ability, variant, true, target, out _) != AbilityActivationResult.Success ||
                    !UPlayGroundAbilityPayloadResolver.TryResolveAttackInfo(variant, out var info) ||
                    !ActorAbilityMotionResolver.TryResolve(this, info, out motion)) continue;
                damage = info.baseInfo?.breakDamage ?? 0f;
                return true;
            }
            return false;
        }

        private static float FirstContact(MotionSetAsset motion, out float radius)
        {
            float first = float.PositiveInfinity;
            radius = 0;
            if (motion?.motionSet?.motions == null) return first;
            foreach (var part in motion.motionSet.motions)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                {
                    if (evt is WeaponTechniqueEvent technique) radius = Mathf.Max(radius, technique.radius);
                    else if (evt is not BeginCollisionEvent && evt is not SpawnProjectileEvent { IsCompanionShot: true })
                        continue;
                    if (motion.motionSet.TryGetEventGlobalStart(evt, out float time))
                        first = Mathf.Min(first, time);
                }
            }
            return first;
        }

        private CompanionOpportunity ReadOpportunity(bool responding)
        {
            var gauge = _target.BreakGauge;
            var result = new CompanionOpportunity
            {
                responding = responding,
                hasCells = Techniques != null && Techniques.Cells > 0,
                opening = (gauge && gauge.IsExposed) ||
                    _target.CurrentReactionState is CombatReactionState.Stun or CombatReactionState.Knockdown,
                guarded = _target.Combat && _target.Combat.IsGuarding,
                channel = Channeling(_target),
                major = _target.Grade is MonsterActorGrade.Elite or MonsterActorGrade.Boss,
                protectAim = Focused(_target),
                underPressure = _target.Detection.CurrentTarget == transform && Near(transform, _target.transform),
                allyAttacking = LeaderAttacking,
                threatened = ProtectAlly(_target)
            };
            foreach (var enemy in _candidates)
            {
                if (!Engaged(enemy)) continue;
                if (enemy != _target && Near(enemy.transform, _target.transform)) result.clustered = true;
                if (enemy.Combat && enemy.Combat.CurrentSkill != null &&
                    enemy.Detection.CurrentTarget == _leader.transform &&
                    LeaderState is not (ActorStateId.Guard or ActorStateId.Dodge)) result.threatened = true;
            }
            foreach (var ally in _party.Values)
            {
                if (!ally || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                if (ally != this && ally._attacking) result.allyAttacking = true;
                if (Time.time < ally._effectUntil)
                    result.covered |= SharedEffects(ally._committedUse, ally._committedTarget == _target);
            }
            if (LeaderAttacking && _settings.skillRules != null)
            {
                string active = _leader.GetCombat()?.CurrentAttackData?.abilityId;
                if (!string.IsNullOrEmpty(active))
                    foreach (var rule in _settings.skillRules)
                        if (rule.ability && rule.ability.abilityId == active)
                            result.covered |= SharedEffects(rule.use, result.protectAim);
            }
            return result;
        }

        private static CompanionSkillUse SharedEffects(CompanionSkillUse use, bool same) => same ? use :
            use & (CompanionSkillUse.Heal | CompanionSkillUse.Ward | CompanionSkillUse.Sustain);

        private bool NeedsSupport(float radius, bool heal)
        {
            var origin = transform.position;
            if (_leader.IsAlive() && (radius <= 0 || (origin - _leader.transform.position).sqrMagnitude <= radius * radius) &&
                (heal ? _leader.GetHealthPercent() <= _settings.healBelow && _leader.Techniques?.Regenerating != true
                      : !(_leader.Techniques?.WardCapacity > 0f))) return true;
            foreach (var ally in _party.Values)
            {
                if (!ally || !ally.isActiveAndEnabled || !ally.IsAlive() ||
                    (radius > 0 && (origin - ally.transform.position).sqrMagnitude > radius * radius)) continue;
                if (heal ? ally.GetHealthPercent() <= _settings.healBelow && ally.Techniques?.Regenerating != true
                         : !(ally.Techniques?.WardCapacity > 0f)) return true;
            }
            return false;
        }

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        // 촬영 때도 사거리와 실제 시전 조건을 지키면서 네 칸을 한 번씩 먼저 시도한다.
        private int _filmSkillMask;
        private bool _filmRotation;
        public void SetFilmRotation(bool active)
        {
            _filmRotation = active;
            _filmSkillMask = 0;
        }
#endif
        private bool TryEquippedSkill(bool responding = false, bool urgentOnly = false)
        {
            if (Svc.Party == null || !_target || _target.Detection == null) return false;
            var situation = ReadOpportunity(responding);
            float deadline = TimeLeft(_target);
            GameplayAbilitySO chosen = null;
            int chosenSlot = -1;
            float bestBreak = 0;
            Priority best = Priority.Skip;
            const CompanionSkillUse support = CompanionSkillUse.Heal | CompanionSkillUse.Ward;
            for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
            {
                int index = (_slot + i) % PlayerSkillLayout.EquippedCount;
                var ability = Svc.Party.ResolveSkill(CharacterType, Abilities.AbilitySet, PlayerSkillLayout.At(index));
                if (!ability) continue;
                var use = _settings.SkillUse(ability);
                if (urgentOnly && (use & support) == 0) continue;
                if (!urgentOnly && (use & support) != 0) continue;
                if ((use & CompanionSkillUse.Ward) != 0 && !situation.threatened) continue;
                if (!Inspect(ability, _target, out var motion, out float damage) || !CanUseMotion(motion, responding))
                    continue;
                float delay = FirstContact(motion, out float radius);
                if ((use & CompanionSkillUse.Heal) != 0) situation.injured = NeedsSupport(radius, true);
                if ((use & CompanionSkillUse.Ward) != 0 && !NeedsSupport(radius, false)) continue;
                bool costly = (ability.cooldown?.durationSeconds ?? 0f) >= _settings.conserveCooldown;
                var priority = situation.Rank(use, costly, delay < deadline);
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
                if (_filmRotation && !urgentOnly && !responding && _filmSkillMask != 15)
                {
                    if ((_filmSkillMask & (1 << index)) != 0) continue;
                    if (priority == Priority.Skip) priority = Priority.Routine;
                }
                if (_filmRotation && priority == best && best != Priority.Skip && (_filmSkillMask & (1 << chosenSlot)) != 0
                    && (_filmSkillMask & (1 << index)) == 0) best = Priority.Skip;
#endif
                if (priority == Priority.Skip || priority < best) continue;
                float contribution = situation.channel ? damage * Svc.Party.GetAbilityScalar(CharacterType,
                    ability.abilityId, AbilityScalarKind.BreakDamage) : 0f;
                if (priority == best && (!situation.channel || contribution <= bestBreak)) continue;
                chosen = ability;
                chosenSlot = index;
                bestBreak = contribution;
                best = priority;
            }
            if (!chosen || !TryAttack(chosen, AttackKind.SkillAttack, responding: responding)) return false;
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
            if (_filmRotation)
            {
                _filmSkillMask |= 1 << chosenSlot;
                Debug.Log($"[Film] 동료 {CharacterType} {chosen.abilityId} 누적={_filmSkillMask}");
            }
#endif
            _committedUse = _settings.SkillUse(chosen);
            _committedTarget = _target;
            _effectUntil = float.PositiveInfinity;
            _slot = (chosenSlot + 1) % PlayerSkillLayout.EquippedCount;
            _step = 0;
            return true;
        }
    }
}
