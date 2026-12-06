using System;
using UnityEngine;

namespace UPlayGround.Data.Event
{
    public enum BurrowWindow { Travel, Recovery, Surface, Sand }

    [Serializable]
    [MotionEventDescriptor("Burrow Window", "Combat", 0, "잠복 이동 신호, 목 노출, 지상 사망 자세와 출현 모래 구간을 설정합니다.")]
    public sealed class BurrowWindowEvent : MotionEventBase
    {
        public BurrowWindow window;
        public override string GetDisplayName() => $"Burrow {window}";
        public override void Execute(GameObject target) => SetWindow(target, true);
        public override void OnCompleteEvent(GameObject target) => SetWindow(target, false);

        private void SetWindow(GameObject target, bool open)
        {
            if (target.TryGetComponent(out BurrowExposure exposure))
                exposure.SetWindow(window, open, globalStartTimeOffset + endTime);
        }
    }
}
