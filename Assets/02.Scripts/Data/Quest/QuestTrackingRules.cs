using System.Collections.Generic;

namespace UPlayGround.Data.Quest
{
    /// <summary>HUD 추적 대상을 자동으로 고를 때 쓰는 순수 규칙.</summary>
    public static class QuestTrackingRules
    {
        /// <summary>추적하던 퀘스트가 사라졌을 때 이어받을 대상. 본선을 먼저 고르고, 없으면 첫 항목을 고른다.</summary>
        public static QuestSO SelectFallback(IEnumerable<QuestSO> activeQuests)
        {
            QuestSO first = null;
            foreach (QuestSO quest in activeQuests)
            {
                if (quest == null) continue;
                if (quest.questType == QuestType.Main) return quest;
                first ??= quest;
            }
            return first;
        }

        /// <summary>
        /// 새로 받은 본선이 추적을 가져올지 판정한다. 플레이어나 흐름이 직접 고른 추적은 바꾸지 않는다.
        /// </summary>
        public static bool ShouldMainTakeTracking(QuestSO accepted, QuestSO tracked, bool isTrackingAutoAssigned) =>
            isTrackingAutoAssigned && accepted != null && tracked != null
            && accepted.questType == QuestType.Main && tracked.questType != QuestType.Main;
    }
}
