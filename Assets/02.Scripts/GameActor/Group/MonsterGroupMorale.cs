using UnityEngine;
using UPlayGround.Data.Enemy;

namespace UPlayGround.Group
{
    /// <summary>무리에서 맡은 몫. 행동 트리는 Group.Role 값으로 읽는다.</summary>
    public enum GroupCombatRole { None, Attacker, Pressure, Support }

    /// <summary>무리의 사기. 행동 트리는 Group.Morale 값으로 읽는다.</summary>
    public enum GroupMorale { Steady, Shaken, Broken, Enraged, Regroup, Alone }

    /// <summary>한 구성원이 마지막으로 받은 충격.</summary>
    public readonly struct GroupMoraleShock
    {
        public GroupMoraleShock(float startsAt, float shakenUntil, float reactionUntil, GroupMoraleReaction reaction)
        {
            StartsAt = startsAt;
            ShakenUntil = shakenUntil;
            ReactionUntil = reactionUntil;
            Reaction = reaction;
        }

        public float StartsAt { get; }
        public float ShakenUntil { get; }
        public float ReactionUntil { get; }
        public GroupMoraleReaction Reaction { get; }
    }

    /// <summary>사기와 역할을 정하는 순수 규칙.</summary>
    public static class MonsterGroupMoralePolicy
    {
        /// <summary>정예·보스·소환자의 기본 통솔 순위. 전략에서 정하는 통솔력보다 항상 높다.</summary>
        public const int RankedLeadership = 10;

        private static readonly string[] s_roleNames = System.Enum.GetNames(typeof(GroupCombatRole));
        private static readonly string[] s_moraleNames = System.Enum.GetNames(typeof(GroupMorale));

        /// <summary>블랙보드에 쓸 이름. 판단마다 문자열을 새로 만들지 않는다.</summary>
        public static string NameOf(GroupCombatRole role) => s_roleNames[(int)role];
        public static string NameOf(GroupMorale morale) => s_moraleNames[(int)morale];

        /// <summary>충격 기록과 남은 인원으로 현재 사기를 정한다. 움찔함과 그 뒤의 반응이 홀로 남은 상태보다 먼저다.</summary>
        public static GroupMorale Resolve(
            bool hasShock, in GroupMoraleShock shock, float now, int aliveCount, int peakCount, int aloneCount)
        {
            if (hasShock && now >= shock.StartsAt)
            {
                if (now < shock.ShakenUntil) return GroupMorale.Shaken;
                if (now < shock.ReactionUntil)
                {
                    switch (shock.Reaction)
                    {
                        case GroupMoraleReaction.Flee: return GroupMorale.Broken;
                        case GroupMoraleReaction.Enrage: return GroupMorale.Enraged;
                        case GroupMoraleReaction.Regroup: return GroupMorale.Regroup;
                    }
                }
            }

            // 처음부터 혼자였던 적은 겁먹지 않는다.
            return peakCount > aloneCount && aliveCount <= aloneCount ? GroupMorale.Alone : GroupMorale.Steady;
        }

        /// <summary>움찔하거나 도망치는 동안에는 새 공격 순번을 받지 않는다.</summary>
        public static bool BlocksAttack(GroupMorale morale) => morale is GroupMorale.Shaken or GroupMorale.Broken;

        /// <summary>대장 없이 줄어든 무리가 이번에 처음으로 기준 아래로 내려갔는지 판정한다.</summary>
        public static bool IsLossShock(int aliveCount, int peakCount, float lossRatio, bool alreadyUsed)
            => !alreadyUsed && lossRatio > 0f && aliveCount > 0 && peakCount > 1
               && aliveCount <= peakCount * lossRatio;

        /// <summary>공격 역할을 고를 점수. 방금 공격한 구성원은 뒤로 밀고, 이미 맡은 구성원은 조금 유지한다.</summary>
        public static float ScoreAttacker(
            float fitness, bool isCurrentAttacker, float secondsSinceAttack, float rotation)
        {
            const float keepBonus = 0.1f;
            const float recentSeconds = 3f;
            float recency = Mathf.Clamp01(1f - secondsSinceAttack / recentSeconds);
            return fitness + (isCurrentAttacker ? keepBonus : 0f) - recency * Mathf.Clamp01(rotation);
        }
    }
}
