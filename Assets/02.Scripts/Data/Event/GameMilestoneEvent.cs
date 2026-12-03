namespace UPlayGround.Data.Event
{
    /// <summary>
    /// 게임 진행 중 최초 도달 여부를 관측할 수 있는 주요 이정표 이벤트.
    /// 가이드 외에도 업적, 분석, 튜토리얼 시스템에서 같은 이벤트를 관측할 수 있다.
    /// </summary>
    public enum GameMilestoneEvent
    {
        CombatStarted = 0,
        CharacterUnlocked = 1,
        EquipmentAcquired = 2,
        CityRoadsOpened = 3,
        FirstSkillPointsReady = 4,
        LakesideLifeIntroduced = 5,
    }
}
