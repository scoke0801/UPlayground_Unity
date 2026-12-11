using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Data.Quest
{
    /// <summary>
    /// 퀘스트 정의 ScriptableObject.
    ///
    /// 사용 예시:
    ///   - QuestManager.Instance.AcceptQuest(questSO.questId)
    ///   - QuestManager.Instance.CompleteQuest(questSO.questId)
    ///
    /// 목표 타입별 호출 포인트:
    ///   ItemCollect  → QuestManager.Instance.NotifyItemCollected(itemId, count)
    ///   ItemDeliver  → QuestManager.Instance.NotifyItemDelivered(npcId, itemId, count)
    ///   ItemUse      → QuestManager.Instance.NotifyItemUsed(itemId, count)
    ///   MonsterKill  → QuestManager.Instance.NotifyMonsterKill(actorId)
    ///   StoryProgress→ QuestManager.Instance.NotifyStoryProgress(progress)
    ///   ItemCraft    → QuestManager.Instance.NotifyItemCrafted(recipeId, quantity)
    ///   ItemEnhance  → QuestManager.Instance.NotifyItemEnhanced(itemId)
    ///   ReachLocation→ QuestManager.Instance.NotifyLocationReached(locationId)
    ///   StoryEvent   → QuestManager.Instance.NotifyStoryEvent(eventId)
    /// </summary>
    [CreateAssetMenu(fileName = "QuestSO", menuName = "UPlayGround/퀘스트/Quest")]
    public class QuestSO : ScriptableObject
    {
        [System.Serializable]
        public struct GuildPosting
        {
            public string requester;
            public string grade;
        }

        [Header("기본 정보")]
        [Tooltip("퀘스트 고유 ID. 전체 DB에서 유일해야 함.")]
        public string questId;
        public string questName;
        [Tooltip("메인/서브 구분. UI 슬롯 아이콘 등에 사용.")]
        public QuestType questType = QuestType.Sub;
        [Tooltip("퀘스트 슬롯에 표시되는 짧은 한 줄 부제(요약). 비우면 questDescription로 대체.")]
        public string shortSummary;
        [TextArea] public string questDescription;

        [Header("길드 의뢰서")]
        [Tooltip("접수대에서 보여 줄 의뢰자와 평가 정보입니다.")]
        public GuildPosting guildPosting;

        [Header("콘텐츠 상태")]
        [Tooltip("현재 플레이어 빌드의 QuestDatabase에 포함할지 여부. 미완성·레거시 초안은 에셋과 GUID를 보존한 채 끌 수 있다.")]
        public bool isContentEnabled = true;
        [Tooltip("퀘스트 창의 '수락 가능' 목록에 노출할 월드의 맵 ID(SceneContext.MapID). 비우면 모든 월드에서 노출한다. 수락·진행·저장은 제한하지 않는다.")]
        public List<string> availableMapIds = new List<string>();

        [Header("선행 조건")]
        [Tooltip("이 퀘스트를 수락하기 위해 완료해야 하는 퀘스트 ID 목록")]
        public List<string> requiredQuestIds = new List<string>();
        [Tooltip("이 퀘스트를 수락하기 위해 필요한 스토리 진행도 (0이면 조건 없음)")]
        public int requiredStoryProgress = 0;

        [Header("자동 연계")]
        [Tooltip("새 게임 시작 시 자동으로 수락할 퀘스트")]
        public bool autoAcceptOnNewGame = false;
        [Tooltip("이 퀘스트 완료 직후 자동으로 수락할 후속 퀘스트 ID 목록")]
        public List<string> autoAcceptNextQuestIds = new List<string>();

        [Header("목표")]
        public List<QuestObjectiveData> objectives = new List<QuestObjectiveData>();

        [Header("보상")]
        public QuestRewardData reward = new QuestRewardData();

        [Header("설정")]
        [Tooltip("이 퀘스트를 수락·추적하거나 목표를 달성할 때 HUD에 다음 할 일을 잠시 표시한다.")]
        public bool showInHudOnUpdate;
        [Tooltip("완료 후 다시 수락할 수 있는 반복 퀘스트")]
        public bool isRepeatable = false;
        [Tooltip("모든 목표 달성 즉시 자동으로 완료 처리")]
        public bool autoComplete = false;
        [Tooltip("연속 퀘스트의 중간 단계처럼 완료 패널과 완료음을 생략해야 할 때 사용")]
        public bool suppressCompletionPresentation = false;

        /// <summary>지정한 월드의 '수락 가능' 목록에 노출할 수 있는지 반환한다.</summary>
        public bool IsListedInMap(string worldMapId) =>
            availableMapIds == null || availableMapIds.Count == 0 || availableMapIds.Contains(worldMapId);
    }
}
