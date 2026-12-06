using System.Collections.Generic;

namespace UPlayGround.Data.UI
{
    /// <summary>스킬 포인트 안내를 지금 어떻게 다룰지.</summary>
    public enum SkillPointGuideDecision
    {
        Show = 0,
        /// <summary>조종 중인 캐릭터에게는 아직 보여 줄 것이 없다. 대기열에 남긴다.</summary>
        Wait = 1,
        /// <summary>이미 써 봤거나 쓸 사람이 없다. 대기열에서 지운다.</summary>
        Consume = 2,
    }

    /// <summary>안내문이 "지금 조종하는 캐릭터"를 가리키므로 출전 파티와 조종 캐릭터를 함께 본다.</summary>
    public static class SkillPointGuideRules
    {
        public static SkillPointGuideDecision Decide(
            IReadOnlyList<(int availablePoints, bool hasSpent)> battleParty, int activeAvailablePoints)
        {
            bool anyoneHasPoints = false;
            for (int i = 0; i < battleParty.Count; i++)
            {
                if (battleParty[i].hasSpent) return SkillPointGuideDecision.Consume;
                anyoneHasPoints |= battleParty[i].availablePoints > 0;
            }

            if (!anyoneHasPoints) return SkillPointGuideDecision.Consume;
            return activeAvailablePoints > 0 ? SkillPointGuideDecision.Show : SkillPointGuideDecision.Wait;
        }
    }
}
