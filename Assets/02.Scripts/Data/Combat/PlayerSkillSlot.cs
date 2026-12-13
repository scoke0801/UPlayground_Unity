namespace UPlayGround.Data.Combat
{
    /// <summary>
    /// 플레이어 스킬 입력 슬롯. 장착 4칸과 궁극기·속성 부여의 직렬화 값을 고정한다.
    /// </summary>
    public enum PlayerSkillSlot
    {
        Ability = 0,
        Ultimate = 1,
        ElementalImbue = 2,
        Skill2 = 3,
        Skill3 = 4,
        Skill4 = 5,
    }

    public static class PlayerSkillLayout
    {
        public const int Count = 6;
        public const int EquippedCount = 4;

        public static PlayerSkillSlot At(int index) => index switch
        {
            0 => PlayerSkillSlot.Ability,
            1 => PlayerSkillSlot.Skill2,
            2 => PlayerSkillSlot.Skill3,
            3 => PlayerSkillSlot.Skill4,
            4 => PlayerSkillSlot.Ultimate,
            5 => PlayerSkillSlot.ElementalImbue,
            _ => throw new System.ArgumentOutOfRangeException(nameof(index)),
        };

        public static int EquippedIndex(PlayerSkillSlot slot) => slot switch
        {
            PlayerSkillSlot.Ability => 0,
            PlayerSkillSlot.Skill2 => 1,
            PlayerSkillSlot.Skill3 => 2,
            PlayerSkillSlot.Skill4 => 3,
            _ => -1,
        };
    }
}
