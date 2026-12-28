using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UPlayGround.Animation;

namespace UPlayGround.Data.Event
{
    public enum LoopEventMode
    {
        Loop,         // startTime~endTime 구간을 N회 반복
        Freeze,       // startTime 시점에서 duration만큼 정지
        InfiniteLoop, // startTime~endTime 구간을 외부에서 해제할 때까지 무한 반복
    }

    /// <summary>
    /// 모션 구간 반복 / 프리즈 이벤트.
    /// 일반 이벤트와 달리 ActorAnimator가 타임라인 흐름 자체를 제어한다.
    /// Execute/OnCompleteEvent는 사용하지 않음 — 타임라인 레벨에서 처리.
    /// </summary>
    [Serializable]
    [MovedFrom(true, sourceAssembly: "Assembly-CSharp")]
    [MotionEventDescriptor("Loop", "Movement / Time", 0, "모션 구간 반복, 정지 또는 무한 루프를 설정합니다.", "repeat", "freeze", "loop", "반복", "정지")]
    public class LoopEvent : MotionEventBase, IMotionTimelineControlEvent
    {
        public LoopEventMode mode = LoopEventMode.Loop;

        [Tooltip("Loop: 반복 횟수 (1이면 구간을 1회 추가 재생 = 총 2회)")]
        public int loopCount = 1;
        [Tooltip("현재 회전 기술이 소모한 기세로 반복 횟수를 정한다.")]
        public bool useWheelTurns;
        [Tooltip("직접 조작할 때만 등록한 기술의 버튼 해제를 기다린다.")]
        public bool waitForSkillRelease;

        [Tooltip("Freeze: 정지 시간(초). startTime 시점에서 이 시간만큼 멈춘다.")]
        public float freezeDuration = 0.5f;

        MotionTimelineControlMode IMotionTimelineControlEvent.Mode => mode switch
        {
            LoopEventMode.Freeze => MotionTimelineControlMode.Freeze,
            LoopEventMode.InfiniteLoop => MotionTimelineControlMode.InfiniteLoop,
            _ => MotionTimelineControlMode.Loop,
        };

        int IMotionTimelineControlEvent.LoopCount => loopCount;
        float IMotionTimelineControlEvent.FreezeDuration => freezeDuration;

        public override string GetDisplayName() => mode switch
        {
            LoopEventMode.Loop => "Loop",
            LoopEventMode.Freeze => "Freeze",
            LoopEventMode.InfiniteLoop => "∞ Loop",
            _ => "Loop"
        };

        public override string GetShortLabel() => mode switch
        {
            LoopEventMode.Loop => $"Loop x{loopCount}",
            LoopEventMode.Freeze => $"Freeze {freezeDuration:F2}s",
            LoopEventMode.InfiniteLoop => "∞ Loop",
            _ => "Loop"
        };

        // 타임라인 제어 이벤트이므로 Execute는 no-op
        public override void Execute(GameObject target) { }
        public override void OnCompleteEvent(GameObject target) { }
    }
}
