using System;
using System.Collections.Generic;

namespace UPlayGround.Data.Quest
{
    /// <summary>진행 알림 없이도 달성으로 봐야 하는 목표를 찾는 규칙.</summary>
    public static class QuestImpliedObjectives
    {
        /// <summary>
        /// 이미 성립한 상태이거나 뒤 목표를 해낸 목표를 달성 처리하고 changed에 담는다.
        /// 한 목표의 달성이 다른 목표를 다시 성립시킬 수 있어 더 바뀌지 않을 때까지 반복한다.
        /// </summary>
        public static void Apply(QuestRuntimeData runtime, Func<QuestObjectiveData, bool> isFactTrue,
            List<QuestObjectiveData> changed)
        {
            if (runtime?.QuestSO == null || changed == null) return;
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                foreach (QuestObjectiveData objective in runtime.QuestSO.objectives)
                {
                    if (objective == null || runtime.IsObjectiveComplete(objective)) continue;
                    bool isFactMet = objective.satisfiedByFact != QuestWorldFact.None
                        && isFactTrue != null && isFactTrue(objective);
                    if (!isFactMet && !IsSuperseded(runtime, objective)) continue;

                    runtime.SetProgress(objective.objectiveId, objective.requiredCount);
                    changed.Add(objective);
                    progressed = true;
                }
            }
        }

        private static bool IsSuperseded(QuestRuntimeData runtime, QuestObjectiveData objective)
        {
            List<string> later = objective.supersededByObjectiveIds;
            if (later == null) return false;
            for (int i = 0; i < later.Count; i++)
            {
                QuestObjectiveData candidate = runtime.QuestSO.objectives.Find(
                    item => item != null && item.objectiveId == later[i]);
                if (candidate != null && runtime.IsObjectiveComplete(candidate)) return true;
            }
            return false;
        }
    }
}
