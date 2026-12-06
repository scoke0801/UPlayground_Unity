using System;
using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.Data.Quest
{
    /// <summary>
    /// 퀘스트 단일 목표 데이터 (QuestSO에 List로 포함)
    /// </summary>
    [Serializable]
    public class QuestObjectiveData
    {
        [Tooltip("목표 고유 ID. QuestSO 내에서 유일해야 함.")]
        public string objectiveId;

        [Tooltip("플레이어에게 표시되는 목표 설명")]
        [TextArea] public string description;

        public QuestObjectiveType type;

        [Tooltip("아이템ID / 레시피ID / 스토리 진행도 값. MonsterKill의 숫자 ID는 레거시 호환용.")]
        public int targetId;

        [Tooltip("ItemDeliver 목표에서 아이템을 전달받는 NPC ID")]
        public int npcId;

        [Tooltip("위치 또는 Actor처럼 문자열로 식별하는 목표 ID")]
        public string targetStringId;

        [Tooltip("이 목표를 가리킬 지도·월드 마커 위치 ID. 비우면 목표 타입의 기본 규칙을 쓴다. 대화·서사 이벤트처럼 위치를 스스로 알 수 없는 목표에 지정한다.")]
        public string markerLocationId;

        [Tooltip("이 목표의 마커가 보여줄 행동 성격. Auto면 목표 타입의 기본 아이콘을 쓴다. 같은 타입이라도 실제 행동이 다른 목표(조사 vs 전투 조우)에 지정한다.")]
        public QuestMarkerIntent markerIntent = QuestMarkerIntent.Auto;

        [Tooltip("달성에 필요한 수량 (0이면 1회 달성)")]
        [Min(1)] public int requiredCount = 1;

        [Tooltip("이 목표를 표시하기 전에 완료되어야 하는 같은 퀘스트의 목표 ID. 진행 판정은 표시 여부와 무관하게 계속 누적됩니다.")]
        public List<string> revealAfterObjectiveIds = new List<string>();

        [Tooltip("이미 성립해 있으면 바로 달성으로 처리하는 게임 상태. 먼저 해낸 일을 다시 요구해 진행이 막히지 않게 한다.")]
        public QuestWorldFact satisfiedByFact = QuestWorldFact.None;

        [Tooltip("satisfiedByFact의 대상. CharacterInRoster는 CharacterActorType 이름, GlobalFlagSet은 플래그 키.")]
        public string factArgument;

        [Tooltip("이 중 하나라도 달성하면 이 목표도 달성으로 처리한다. 건너뛴 앞 단계와 목표가 추가되기 전의 저장이 막히지 않게 한다.")]
        public List<string> supersededByObjectiveIds = new List<string>();
    }

    /// <summary>목표 달성을 대신할 수 있는, 지금 상태만으로 판정되는 사실.</summary>
    public enum QuestWorldFact
    {
        None = 0,
        PartyGliderEquipped = 1,
        CharacterInRoster = 2,
        /// <summary>factArgument의 전역 플래그가 켜져 있다. 의뢰 전에 끝낸 조우를 인정한다.</summary>
        GlobalFlagSet = 3,
    }
}
