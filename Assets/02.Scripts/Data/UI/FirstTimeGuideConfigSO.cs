using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Event;

namespace UPlayGround.Data.UI
{
    [Serializable]
    public sealed class FirstTimeGuideEntry
    {
        [SerializeField] private string _guideId;
        [SerializeField] private GameMilestoneEvent _milestoneEvent;
        [SerializeField] private GuidePopupDataSO _popup;
        [Tooltip("대기 중인 안내가 여러 개면 높은 값부터 표시합니다. 같은 값은 발생 순서를 유지합니다.")]
        [SerializeField] private int _priority;
        [Tooltip("연출이 끝난 위치에서 이 거리만큼 이동한 뒤 안내합니다. 0이면 이동을 요구하지 않습니다.")]
        [SerializeField, Min(0f)] private float _travelDistanceBeforeShow;
        [SerializeField] private string _worldMapId;
        [SerializeField, Min(0f)] private float _safeDelaySeconds;

        public string GuideId => _guideId?.Trim() ?? string.Empty;
        public GameMilestoneEvent MilestoneEvent => _milestoneEvent;
        public GuidePopupDataSO Popup => _popup;
        public int Priority => _priority;
        public float TravelDistanceBeforeShow => Mathf.Max(0f, _travelDistanceBeforeShow);
        public string WorldMapId => _worldMapId;
        public float SafeDelaySeconds => _safeDelaySeconds;
        public bool IsValid => !string.IsNullOrEmpty(GuideId) && _popup != null;
    }

    [CreateAssetMenu(fileName = "FirstTimeGuideConfig", menuName = "UPlayGround/UI/First Time Guide Config")]
    public sealed class FirstTimeGuideConfigSO : ScriptableObject
    {
        [SerializeField] private List<FirstTimeGuideEntry> _entries = new();

        [Tooltip("대화·연출이 끝난 뒤 가이드를 띄우기까지 기다릴 시간(초). "
                 + "실제로 대기한 연출이 있을 때만 적용하며, 연출 도중 대화가 잠깐 끊기는 구간을 보호한다.")]
        [SerializeField, Range(0f, 3f)] private float _presentationSettleSeconds = 0.5f;

        public IReadOnlyList<FirstTimeGuideEntry> Entries => _entries;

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
                if (candidate?.IsValid != true || candidate.MilestoneEvent != milestoneEvent)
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
