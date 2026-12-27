using System;
using UnityEngine;

namespace UPlayGround.Data.Crafting
{
    /// <summary>
    /// 레시피 언락 조건
    /// conditionType에 따라 conditionValue/conditionValue2의 의미가 달라짐
    /// </summary>
    [Serializable]
    public class RecipeUnlockCondition
    {
        [Tooltip("어느 레시피의 언락 조건인지")]
        public int recipeID;

        public UnlockConditionType conditionType;

        [Tooltip("조건 값 1 (아이템ID, 레시피ID 등). MonsterKill의 숫자 ID는 레거시 호환용. QuestCompleted에서는 의뢰 대신 조제법을 배우는 동료 레벨(0은 사용 안 함).")]
        public int conditionValue;

        [Tooltip("조건 값 2 (수량, 횟수 등)")]
        public int conditionValue2;

        [Tooltip("MonsterKill의 ActorId 또는 QuestCompleted의 퀘스트 ID.")]
        public string conditionStringValue;
    }

    /// <summary>
    /// conditionValue / conditionValue2 / conditionStringValue 용도:
    ///   None        — 없음 (처음부터 언락)
    ///   MonsterKill — stringValue=ActorId(우선), value=레거시 숫자 몬스터ID, value2=처치 수 (0이면 1회)
    ///   ItemCollect — value=아이템ID, value2=수집 수량
    ///   ItemHave    — value=아이템ID, value2=소지 수량
    ///   RecipeCraft — value=레시피ID, value2=제작 횟수
    ///   QuestCompleted — stringValue=완료할 퀘스트 ID
    /// </summary>
    public enum UnlockConditionType
    {
        None        = 0,
        MonsterKill = 1,
        ItemCollect = 2,
        ItemHave    = 3,
        RecipeCraft = 4,
        QuestCompleted = 5,
    }
}
