using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Event;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Quest;

namespace UPlayGround.Data.UI
{
    [Serializable]
    public sealed class FirstTimeGuideEntry
    {
        [SerializeField] private string _guideId;
        [SerializeField] private GameMilestoneEvent _milestoneEvent;
        [SerializeField] private GuidePopupDataSO _popup;
        [SerializeField] private string _hintText;
        [SerializeField] private string _hintInputMap;
        [SerializeField] private string _hintInputAction;
        [Tooltip("현재 장치에 기본 동작이 연결되지 않았을 때 표시할 같은 입력 맵의 동작.")]
        [SerializeField] private string _hintFallbackInputAction;
        [SerializeField] private GameMilestoneEvent _completedBy = GameMilestoneEvent.Unspecified;
        [SerializeField] private bool _allowHintInCombat;
        [SerializeField] private QuestSO _quest;
        [SerializeField] private string _activeObjective;
        [SerializeField] private bool _requiresTracking;
        [SerializeField] private bool _afterQuestCompleted;
        [SerializeField] private int _equipItemId;
        [SerializeField] private int _recipeId;
        [SerializeField] private string _nearMarkerId;
        [SerializeField, Min(0f)] private float _nearMarkerRadius;
        [SerializeField] private MotionKey _threatMotion;
        [SerializeField, Min(0f)] private float _threatLeadSeconds;
        [SerializeField] private string _blockedByFlag;
        [SerializeField, Min(0f)] private float _minimumDiveWaterDepth;
        [Tooltip("대기 중인 안내가 여러 개면 높은 값부터 표시합니다. 같은 값은 발생 순서를 유지합니다.")]
        [SerializeField] private int _priority;
        [Tooltip("연출이 끝난 위치에서 이 거리만큼 이동한 뒤 안내합니다. 0이면 이동을 요구하지 않습니다.")]
        [SerializeField, Min(0f)] private float _travelDistanceBeforeShow;
        [SerializeField] private string _worldMapId;
        [SerializeField, Min(0f)] private float _safeDelaySeconds;
        [Tooltip("지정한 월드에서는 이 이정표의 안내를 띄우지 않습니다. 월드 ID가 있어야 적용됩니다.")]
        [SerializeField] private bool _suppressInWorld;
        [Tooltip("교전 시작처럼 지금 필요한 안내는 최소 간격과 교전 중 대기를 적용하지 않습니다.")]
        [SerializeField] private bool _ignoresMinimumInterval;

        public string GuideId => _guideId?.Trim() ?? string.Empty;
        public GameMilestoneEvent MilestoneEvent => _milestoneEvent;
        public GuidePopupDataSO Popup => _popup;
        public bool IsHint => _popup == null && !string.IsNullOrWhiteSpace(_hintText);
        public string HintText => _hintText;
        public string HintInputMap => _hintInputMap;
        public string HintInputAction => _hintInputAction;
        public string HintFallbackInputAction => _hintFallbackInputAction;
        public GameMilestoneEvent CompletedBy => _completedBy;
        public bool AllowHintInCombat => _allowHintInCombat;
        public QuestSO Quest => _quest;
        public string ActiveObjective => _activeObjective;
        public bool RequiresTracking => _requiresTracking;
        public bool AfterQuestCompleted => _afterQuestCompleted;
        public int EquipItemId => _equipItemId;
        public int RecipeId => _recipeId;
        public string NearMarkerId => _nearMarkerId;
        public float NearMarkerRadius => _nearMarkerRadius;
        public MotionKey ThreatMotion => _threatMotion;
        public float ThreatLeadSeconds => _threatLeadSeconds;
        public string BlockedByFlag => _blockedByFlag;
        public float MinimumDiveWaterDepth => _minimumDiveWaterDepth;
        public int Priority => _priority;
        public float TravelDistanceBeforeShow => Mathf.Max(0f, _travelDistanceBeforeShow);
        public string WorldMapId => _worldMapId;
        public float SafeDelaySeconds => _safeDelaySeconds;
        public bool SuppressesInWorld => _suppressInWorld && !string.IsNullOrEmpty(_worldMapId);
        public bool IgnoresMinimumInterval => _ignoresMinimumInterval;
        public bool IsValid => !string.IsNullOrEmpty(GuideId)
            && (_popup != null || (IsHint && (_completedBy != GameMilestoneEvent.Unspecified
                || _equipItemId > 0 || _recipeId > 0 || !string.IsNullOrEmpty(_activeObjective))));
    }

    [CreateAssetMenu(fileName = "FirstTimeGuideConfig", menuName = "UPlayGround/UI/First Time Guide Config")]
    public sealed class FirstTimeGuideConfigSO : ScriptableObject
    {
        [SerializeField] private List<FirstTimeGuideEntry> _entries = new();

        [Tooltip("대화·연출이 끝난 뒤 가이드를 띄우기까지 기다릴 시간(초). "
                 + "실제로 대기한 연출이 있을 때만 적용하며, 연출 도중 대화가 잠깐 끊기는 구간을 보호한다.")]
        [SerializeField, Range(0f, 3f)] private float _presentationSettleSeconds = 0.5f;

        [Tooltip("안내창을 띄운 뒤 다음 안내창까지 필요한 실제 플레이 시간(초). 연출과 일시정지 시간은 세지 않는다.")]
        [SerializeField, Min(0f)] private float _minimumPopupIntervalSeconds = 90f;
        [SerializeField, Min(0f)] private float _minimumNewHintIntervalSeconds;

        public IReadOnlyList<FirstTimeGuideEntry> Entries => _entries;

        /// <summary>안내창 사이의 최소 플레이 시간(초).</summary>
        public float MinimumPopupIntervalSeconds => _minimumPopupIntervalSeconds;
        public float MinimumNewHintIntervalSeconds => _minimumNewHintIntervalSeconds;

        /// <summary>연출이 멈춘 뒤 가이드 출력을 허용하기까지의 대기 시간(초).</summary>
        public float PresentationSettleSeconds => _presentationSettleSeconds;

        public bool TryGet(
            GameMilestoneEvent milestoneEvent,
            out FirstTimeGuideEntry entry, string worldMapId = null)
        {
            entry = null;
            if (_entries == null) return false;

            for (int i = 0; i < _entries.Count; i++)
            {
                FirstTimeGuideEntry candidate = _entries[i];
                if (candidate == null || candidate.MilestoneEvent != milestoneEvent)
                    continue;
                if (candidate.SuppressesInWorld && candidate.WorldMapId == worldMapId)
                {
                    entry = null;
                    return false;
                }
                if (!candidate.IsValid)
                    continue;

                if (!string.IsNullOrEmpty(candidate.WorldMapId))
                {
                    if (candidate.WorldMapId != worldMapId) continue;
                    entry = candidate;
                    return true;
                }
                entry ??= candidate;
            }

            return entry != null;
        }
    }
}
