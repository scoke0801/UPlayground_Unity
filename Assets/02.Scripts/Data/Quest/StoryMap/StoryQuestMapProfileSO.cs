using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Balance;

namespace UPlayGround.Data.Quest.StoryMap
{
    /// <summary>계획 항목이 맡는 이야기 역할.</summary>
    public enum StoryMapEntryKind
    {
        Main = 0,
        Companion = 1,
        Side = 2,
    }

    /// <summary>
    /// 계획 항목의 설계 진척. 퀘스트 데이터가 생기면 지도는 이 값보다 실제 데이터를 우선해 "구현"으로 표시한다.
    /// </summary>
    public enum StoryMapDesignState
    {
        NotStarted = 0,
        Outline = 1,
        SceneDraft = 2,
        Confirmed = 3,
        Deferred = 4,
    }

    /// <summary>
    /// 사람이 확인한 검증 수준. 코드가 판정할 수 없어 수동으로 적는 값이며, 지도에서도 "수동 기록"으로 표시한다.
    /// </summary>
    public enum StoryMapVerification
    {
        Unknown = 0,
        AutomatedCheck = 1,
        IsolatedPlay = 2,
        UserConfirmed = 3,
    }

    [Serializable]
    public sealed class StoryMapSegment
    {
        [Min(1)] public int number = 1;
        public string title;
        [Tooltip("이 구간이 다루는 지역. 지도 상단 카드에 표시한다.")]
        public string regions;
    }

    [Serializable]
    public sealed class StoryMapPlanEntry
    {
        [Tooltip("구현된 퀘스트 ID 또는 예정 ID 후보. 같은 ID의 QuestSO가 생기면 지도에서 자동으로 구현 항목으로 바뀐다.")]
        public string questId;
        public string title;
        public StoryMapEntryKind kind;
        [Min(0), Tooltip("0이면 구간 미지정.")]
        public int segment;
        public StoryMapDesignState design;

        [Tooltip("퀘스트 데이터가 없을 때 표시할 지역 기준점(월드 X, Z). 정확한 배치가 아니라 지역 대표 위치다.")]
        public Vector2 anchorXZ;

        [Tooltip("이 이야기의 마지막 상대로 계획한 몬스터 actorId. 배치 위치와 기준점이 멀면 불일치로 표시한다.")]
        public string plannedBossActorId;

        [Tooltip("사람이 확인한 검증 수준(수동 기록).")]
        public StoryMapVerification verification;

        [TextArea(2, 5)] public string note;

        [Tooltip("근거 문서의 프로젝트 상대 경로.")]
        public string docPath;
    }

    /// <summary>
    /// 한 월드의 스토리·퀘스트 진행 지도 설정.
    /// 구현 상태(퀘스트·마커·보스 배치)는 도구가 실제 데이터에서 읽고, 이 에셋에는 사람이 정하는 계획과 수동 기록만 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "StoryQuestMap_", menuName = "UPlayGround/퀘스트/스토리 진행 지도")]
    public sealed class StoryQuestMapProfileSO : ScriptableObject
    {
        [Header("대상 월드")]
        [Tooltip("QuestSO.availableMapIds에 명시된 맵 ID. 빈 목록(전체 월드) 퀘스트는 포함하지 않는다.")]
        public string mapId;

        [Tooltip("마커·NPC가 저장된 월드 씬 경로. 이 씬이 열려 있어야 씬에 놓인 목표 지점을 찾을 수 있다.")]
        public string worldScenePath;

        [Tooltip("배경 이미지와 월드 좌표 변환을 제공하는 미니맵 설정.")]
        public UPlayGround.Data.UI.MinimapIconConfigSO minimap;

        [Tooltip("보스 배치를 읽을 배치 목록. 성장 시뮬레이션과 같은 목록을 써서 두 곳을 따로 관리하지 않는다.")]
        public RegionProgressionProfileSO placementSource;

        [Min(0f), Tooltip("계획 기준점과 실제 보스 배치가 이 거리(m)보다 멀면 불일치로 표시한다.")]
        public float mismatchDistance = 150f;

        [Tooltip("공유용 HTML을 저장할 프로젝트 상대 경로. 비우면 내보내기를 막는다.")]
        public string htmlExportPath;

        [Header("계획")]
        public List<StoryMapSegment> segments = new();
        public List<StoryMapPlanEntry> entries = new();

        [Tooltip("결정을 기다리는 항목.")]
        public List<string> pendingDecisions = new();
    }
}
