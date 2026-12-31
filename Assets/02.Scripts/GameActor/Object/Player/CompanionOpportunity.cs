using UPlayGround.Data.Party;

namespace UPlayGround
{
    /// <summary>이번 판단에만 유효한 전황. 동료와 조작 인물의 무기 종류에 의존하지 않는다.</summary>
    public struct CompanionOpportunity
    {
        public bool injured, threatened, guarded, opening, channel, clustered, protectAim;
        public bool underPressure, allyAttacking, hasCells, responding, major;
        public CompanionSkillUse covered;

        /// <summary>사용 불가, 평상시, 기회, 긴급 순서. 동순위 기술끼리는 장착 순서를 순환한다.</summary>
        public enum Priority { Skip, Routine, Opportunity, Interrupt, Ward, Heal, Counter }

        /// <summary>비용을 확정하기 전에 다른 동료의 효과와 남은 타격 기회를 비교한다.</summary>
        public Priority Rank(CompanionSkillUse use, bool costly, bool onTime)
        {
            const CompanionSkillUse exclusive = CompanionSkillUse.Heal | CompanionSkillUse.Ward |
                CompanionSkillUse.Sustain | CompanionSkillUse.OpenGuard | CompanionSkillUse.Provoke |
                CompanionSkillUse.Gather | CompanionSkillUse.Area | CompanionSkillUse.Punish;
            if ((use & covered & exclusive) != 0 ||
                ((use & CompanionSkillUse.SpendCells) != 0 && !hasCells)) return Priority.Skip;
            if ((use & CompanionSkillUse.Counter) != 0) return responding ? Priority.Counter : Priority.Skip;
            if (responding) return Priority.Skip;
            if ((use & CompanionSkillUse.Heal) != 0) return injured ? Priority.Heal : Priority.Skip;
            if ((use & CompanionSkillUse.Ward) != 0) return threatened ? Priority.Ward : Priority.Skip;
            if ((use & CompanionSkillUse.Sustain) != 0)
                return allyAttacking && (major || clustered || opening) ? Priority.Opportunity : Priority.Skip;
            if ((use & CompanionSkillUse.Displace) != 0 && (protectAim || opening || channel)) return Priority.Skip;
            if ((use & CompanionSkillUse.Retreat) != 0 && !underPressure) return Priority.Skip;
            if ((use & CompanionSkillUse.Provoke) != 0 && (!threatened || protectAim)) return Priority.Skip;
            if ((use & CompanionSkillUse.Gather) != 0 && !clustered) return Priority.Skip;
            if (!onTime) return Priority.Skip;
            if (guarded && (use & CompanionSkillUse.OpenGuard) != 0) return Priority.Interrupt;
            if (channel) return Priority.Interrupt;
            if ((use & CompanionSkillUse.Provoke) != 0 || (use & CompanionSkillUse.Retreat) != 0)
                return Priority.Opportunity;
            if (clustered && (use & (CompanionSkillUse.Gather | CompanionSkillUse.Area)) != 0)
                return Priority.Opportunity;
            if ((use & CompanionSkillUse.Punish) != 0 && opening) return Priority.Opportunity;
            if (costly && !major && !opening) return Priority.Skip;
            if ((use & CompanionSkillUse.Area) != 0 && !major && !opening) return Priority.Skip;
            return Priority.Routine;
        }
    }
}
