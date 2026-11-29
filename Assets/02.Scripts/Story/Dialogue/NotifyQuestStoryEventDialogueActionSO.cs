using UnityEngine;
using UPlayGround.Manager;
using UPlayGround.Data.Quest;

namespace UPlayGround.Dialogue
{
    /// <summary>대화가 정상 종료되는 지점에서 서사 이벤트를 알려 퀘스트 목표를 갱신한다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/대화/액션/Notify Story Event", fileName = "Action_Quest_NotifyStoryEvent_")]
    public sealed class NotifyQuestStoryEventDialogueActionSO : DialogueActionSO
    {
        [SerializeField] private string _eventId;
        [SerializeField] private string _requiredFlag;
        [SerializeField] private QuestSO _questToComplete;

        public override void Execute()
        {
            var quests = QuestManager.Instance;
            if (quests == null) return;
            if (!string.IsNullOrEmpty(_requiredFlag) && GlobalFlagManager.Instance?.GetFlag(_requiredFlag) != true)
                return;

            quests.NotifyStoryEvent(_eventId);
            if (_questToComplete != null)
                quests.CompleteQuest(_questToComplete.questId);
        }
    }
}
