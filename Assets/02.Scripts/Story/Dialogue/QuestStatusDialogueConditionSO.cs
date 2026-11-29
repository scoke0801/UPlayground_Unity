using UnityEngine;
using UPlayGround.Data.Quest;
using UPlayGround.Manager;

namespace UPlayGround.Dialogue
{
    /// <summary>대화 분기에서 퀘스트의 현재 상태를 확인한다.</summary>
    public sealed class QuestStatusDialogueConditionSO : ConditionSO
    {
        [SerializeField] private QuestSO _quest;
        [SerializeField] private QuestStatus _expectedStatus;

        public override bool Evaluate()
            => _quest != null && Svc.QuestFlow?.GetQuestStatus(_quest.questId) == _expectedStatus;
    }
}
