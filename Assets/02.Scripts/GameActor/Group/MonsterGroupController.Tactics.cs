using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.Group
{
    /// <summary>무리 전술: 공격 간격, 역할 분담, 대장이 무너졌을 때의 사기.</summary>
    public partial class MonsterGroupController
    {
        private const float SquadRefreshInterval = 1f;
        // 전원이 같은 프레임에 움찔하면 기계처럼 보인다.
        private const float ShockSpreadSeconds = 0.25f;

        private readonly Dictionary<MonsterActor, GroupMoraleShock> _moraleShocks = new();
        private readonly Dictionary<MonsterActor, GroupCombatRole> _roles = new();
        private readonly Dictionary<MonsterActor, float> _lastAttackEndTimes = new();
        private readonly List<MonsterActor> _roleCandidates = new();
        private MonsterGroupTacticsSO _tactics;
        private float _nextSquadRefreshTime = -999f;
        private float _nextAttackStartTime = -999f;
        private MonsterActor _lastAttackStarter;
        private bool _lossShockUsed;

        private float TempoBreather => _tactics != null ? _tactics.breatherSeconds : _breatherDuration;
        private float OffscreenMultiplier => _tactics != null ? _tactics.offscreenAttackMultiplier : _offscreenAggroMultiplier;
        private bool IsAttackIntervalActive => Time.time < _nextAttackStartTime;

        /// <summary>협공 간격은 다른 구성원에게만 적용한다. 방금 나선 적의 연속 공격은 끊지 않는다.</summary>
        private bool IsWaitingForInterval(MonsterActor member) => IsAttackIntervalActive && member != _lastAttackStarter;

        private float GetSlotRatio(AttackType type) => _tactics != null
            ? type == AttackType.Melee ? _tactics.meleeSlotRatio : _tactics.rangedSlotRatio
            : type == AttackType.Melee ? _meleeSlotRatio : _rangedSlotRatio;

        private int GetSlotCap(AttackType type) => _tactics != null
            ? type == AttackType.Melee ? _tactics.meleeSlotCap : _tactics.rangedSlotCap
            : type == AttackType.Melee ? _meleeSlotCap : _rangedSlotCap;

        /// <summary>구성원이 지금 맡은 몫. 소속이 아니면 None.</summary>
        public GroupCombatRole GetRole(MonsterActor member)
        {
            RefreshSquad();
            return member != null && _roles.TryGetValue(member, out var role) ? role : GroupCombatRole.None;
        }

        /// <summary>구성원의 현재 사기.</summary>
        public GroupMorale GetMorale(MonsterActor member)
        {
            if (member == null || !_priorities.ContainsKey(member)) return GroupMorale.Steady;
            RefreshSquad();
            bool hasShock = _moraleShocks.TryGetValue(member, out var shock);
            return MonsterGroupMoralePolicy.Resolve(
                hasShock, shock, Time.time, AliveCount, _peakAliveCount, _tactics != null ? _tactics.aloneCount : 0);
        }

        /// <summary>도망치는 동안 벌릴 거리. 도망치지 않으면 0.</summary>
        public float GetFleeDistance(MonsterActor member)
            => _tactics != null && GetMorale(member) == GroupMorale.Broken ? _tactics.fleeDistance : 0f;

        /// <summary>분노했을 때 다음 행동까지의 대기 시간에 곱할 값.</summary>
        public float GetActionDelayMultiplier(MonsterActor member)
            => _tactics != null && GetMorale(member) == GroupMorale.Enraged ? _tactics.enragedActionDelayMultiplier : 1f;

        private bool IsMoraleBlocked(MonsterActor member)
            => _moraleShocks.Count > 0 && MonsterGroupMoralePolicy.BlocksAttack(GetMorale(member));

        /// <summary>무리를 이끄는 순위. 0이면 이끌지 않는다. 등급과 소환자가 전략의 통솔력보다 먼저다.</summary>
        private static int ResolveLeadership(MonsterActor member, MemberPriority priority)
        {
            var strategy = ResolveStrategy(member);
            int leadership = strategy != null ? strategy.leadership : 0;
            bool ranked = priority >= MemberPriority.Summoner || member.Grade is MonsterActorGrade.Elite or MonsterActorGrade.Boss;
            return ranked ? MonsterGroupMoralePolicy.RankedLeadership + leadership : leadership;
        }

        /// <summary>전술과 역할을 다시 정한다. 구성원이 물어볼 때만 일정 간격으로 계산한다.</summary>
        private void RefreshSquad()
        {
            if (Time.time < _nextSquadRefreshTime) return;
            _nextSquadRefreshTime = Time.time + SquadRefreshInterval;
            _tactics = ResolveTactics();
            AssignRoles();
        }

        private MonsterGroupTacticsSO ResolveTactics()
        {
            MonsterGroupTacticsSO best = null;
            int bestRank = -1;
            bool hasBoss = false;
            for (int i = 0; i < _members.Count; i++)
            {
                var member = _members[i];
                if (member == null || !member.IsAlive()) continue;
                hasBoss |= member.Grade == MonsterActorGrade.Boss;
                int rank = ResolveLeadership(member, _priorities[member]);
                if (rank <= bestRank) continue;
                var tactics = ResolveGroupTactics(member);
                if (tactics == null) continue;
                best = tactics;
                bestRank = rank;
            }
            // 보스전의 호흡은 보스 데이터가 정한다. 기본 전술은 일반 무리에만 쓴다.
            if (best != null || hasBoss) return best;
            return Services.TryGet<ICombatEncounterService>(out var encounter) && encounter.EncounterProfile != null
                ? encounter.EncounterProfile.defaultGroupTactics
                : null;
        }

        private static MonsterGroupTacticsSO ResolveGroupTactics(MonsterActor member)
        {
            var strategy = ResolveStrategy(member);
            return strategy != null ? strategy.groupTactics : null;
        }

        private static EnemyCombatStrategySO ResolveStrategy(MonsterActor member)
        {
            var groundAI = member != null ? member.GroundAIController : null;
            if (groundAI == null) return null;
            var phase = groundAI.CurrentPhase;
            if (phase != null && phase.combatStrategyOverride != null) return phase.combatStrategyOverride;
            return groundAI.BehaviorData != null ? groundAI.BehaviorData.combatStrategy : null;
        }

        private void AssignRoles()
        {
            _roleCandidates.Clear();
            for (int i = 0; i < _members.Count; i++)
            {
                var member = _members[i];
                if (member == null || !member.IsAlive()) { if (member != null) _roles.Remove(member); continue; }
                if (GetMemberAttackType(member) == AttackType.Ranged) _roles[member] = GroupCombatRole.Support;
                else _roleCandidates.Add(member);
            }

            int openings = GetDynamicSlotLimit(AttackType.Melee);
            while (_roleCandidates.Count > 0)
            {
                int best = 0;
                float bestScore = float.MinValue;
                for (int i = 0; openings > 0 && i < _roleCandidates.Count; i++)
                {
                    var member = _roleCandidates[i];
                    var target = member.Detection != null && member.Detection.HasTarget ? member.Detection.CurrentTarget : null;
                    float since = _lastAttackEndTimes.TryGetValue(member, out float ended) ? Time.time - ended : float.MaxValue;
                    float score = MonsterGroupMoralePolicy.ScoreAttacker(
                        target != null ? ComputeAggroFitness(member, target) : 0f,
                        _roles.TryGetValue(member, out var current) && current == GroupCombatRole.Attacker,
                        since,
                        _tactics != null ? _tactics.attackerRotation : 0f);
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = i;
                }
                _roles[_roleCandidates[best]] = openings-- > 0 ? GroupCombatRole.Attacker : GroupCombatRole.Pressure;
                _roleCandidates.RemoveAt(best);
            }
        }

        private void ApplySquadBias(
            MonsterActor member,
            ref float attackMultiplier,
            ref float punishMultiplier,
            ref float counterMultiplier,
            ref float pressureBonus,
            ref float keepDistanceBonus,
            ref float retreatBonus)
        {
            if (_tactics != null && GetRole(member) == GroupCombatRole.Pressure)
            {
                attackMultiplier *= 0.6f;
                pressureBonus += 0.15f;
            }

            switch (GetMorale(member))
            {
                case GroupMorale.Shaken:
                case GroupMorale.Broken:
                    attackMultiplier = punishMultiplier = counterMultiplier = 0f;
                    retreatBonus += 0.4f;
                    break;
                case GroupMorale.Enraged:
                    attackMultiplier *= _tactics.enragedAttackMultiplier;
                    punishMultiplier *= _tactics.enragedAttackMultiplier;
                    keepDistanceBonus = 0f;
                    retreatBonus = 0f;
                    break;
                case GroupMorale.Regroup:
                    attackMultiplier *= 0.5f;
                    keepDistanceBonus += 0.25f;
                    break;
            }

            var strategy = ResolveStrategy(member);
            if (strategy != null) pressureBonus *= Mathf.Max(0f, strategy.groupPressureMultiplier);
        }

        private void ObserveMemberFallen(MonsterActor fallen, MemberPriority priority)
        {
            _moraleShocks.Remove(fallen);
            _roles.Remove(fallen);
            _lastAttackEndTimes.Remove(fallen);
            _nextSquadRefreshTime = -999f;
            // 저장 복원이나 씬 정리로 빠진 구성원은 쓰러진 것이 아니다.
            if (fallen.IsAlive() || !_isActivated) return;

            // 대장의 전술은 대장이 쓰러진 순간까지 유효하므로 다시 고르기 전에 반응을 정한다.
            if (_tactics == null) _tactics = ResolveGroupTactics(fallen);
            if (_tactics == null) _tactics = ResolveTactics();
            if (_tactics == null) return;
            int fallenRank = ResolveLeadership(fallen, priority);
            int livingRank = HighestLivingLeadership();
            if (fallenRank > 0 && fallenRank >= livingRank)
            {
                SpreadShock(fallen, fallenRank);
                return;
            }
            if (livingRank > 0
                || !MonsterGroupMoralePolicy.IsLossShock(AliveCount, _peakAliveCount, _tactics.lossShockRatio, _lossShockUsed))
                return;
            _lossShockUsed = true;
            SpreadShock(fallen, MonsterGroupMoralePolicy.RankedLeadership);
        }

        private void ObserveMemberBroken(MonsterActor target, GameActor source, ulong sequence)
        {
            if (target == null || !_priorities.TryGetValue(target, out var priority)) return;
            int rank = ResolveLeadership(target, priority);
            if (rank <= 0 || rank < HighestLivingLeadership()) return;
            RefreshSquad();
            if (_tactics != null) SpreadShock(target, rank);
        }

        private int HighestLivingLeadership()
        {
            int highest = 0;
            for (int i = 0; i < _members.Count; i++)
                if (_members[i] != null && _members[i].IsAlive())
                    highest = Mathf.Max(highest, ResolveLeadership(_members[i], _priorities[_members[i]]));
            return highest;
        }

        /// <summary>쓰러지거나 무너진 대장보다 아래인 구성원을 움찔하게 한다.</summary>
        private void SpreadShock(MonsterActor source, int sourceRank)
        {
            Vector3 origin = source.transform.position;
            float radiusSquared = _tactics.shockRadius * _tactics.shockRadius;
            for (int i = 0; i < _members.Count; i++)
            {
                var member = _members[i];
                if (member == null || member == source || !member.gameObject.activeInHierarchy || !member.IsAlive()
                    || (member.transform.position - origin).sqrMagnitude > radiusSquared) continue;

                bool isLeader = ResolveLeadership(member, _priorities[member]) >= sourceRank;
                // 같은 급으로 남은 대장은 움찔하거나 달아나지 않는다. 분노만 함께 나눈다.
                if (isLeader && _tactics.reaction != GroupMoraleReaction.Enrage) continue;
                float delay = Random.Range(0f, ShockSpreadSeconds);
                float shaken = isLeader ? 0f : Random.Range(
                    Mathf.Min(_tactics.shockSecondsMin, _tactics.shockSecondsMax),
                    Mathf.Max(_tactics.shockSecondsMin, _tactics.shockSecondsMax));
                float start = Time.time + delay;
                _moraleShocks[member] = new GroupMoraleShock(
                    start, start + shaken, start + shaken + _tactics.reactionSeconds, _tactics.reaction);
                if (shaken > 0f && isActiveAndEnabled) StartCoroutine(FlinchAfterDelay(member, delay, shaken));
            }
        }

        private IEnumerator FlinchAfterDelay(MonsterActor member, float delay, float duration)
        {
            yield return new WaitForSeconds(delay);
            if (member == null || !member.IsAlive() || member.Detection == null || !member.Detection.HasTarget) yield break;
            var controller = member.ActorController;
            // 이미 휘두른 공격과 피격·기절은 끊지 않는다. 공격이 끝난 뒤에는 사기가 새 공격을 막는다.
            if (controller == null || controller.CurrentState?.StateId
                is not (ActorStateId.Idle or ActorStateId.Patrol or ActorStateId.Chase or ActorStateId.Circle
                    or ActorStateId.Flank or ActorStateId.Retreat or ActorStateId.Charge)) yield break;
            ReleaseAttackSlot(member);
            controller.TransitionToState(new EnemyStunState(controller, duration));
        }
    }
}
