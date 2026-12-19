using System;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UnityEngine;

namespace UPlayGround.Data.Event
{
    [Serializable]
    [MotionEventDescriptor("BladeSweep", "VFX / SFX", 0, "실제 주 무기 날이 이동한 면에 속성 잔광을 남긴다.", "blade", "궤적")]
    public sealed class BladeSweepEvent : MotionEventBase, IMotionEventTick
    {
        [Serializable]
        public struct Stroke
        {
            [Tooltip("클립 초 기준 발광 시작, 최대 발광, 방출 종료")]
            public float begin, peak, release;
            [Min(.01f)] public float lifetime;
            [Min(0)] public float sparks;
        }

        public Material material;
        public Vector3 bladeBase, bladeTip;
        public CombatElement fallbackElement;
        public Stroke[] strokes;

        public override string GetDisplayName() => "속성 칼날 궤적";
        public override MotionEventEnemyExecutionPolicy EnemyExecutionPolicy => MotionEventEnemyExecutionPolicy.Ignored;

        public override void Execute(GameObject target)
        {
            if (material != null && strokes != null && PlayerEquipment.TryGetForMotionEvent(target, out var equipment))
                equipment.BeginSweep(this);
        }

        public void Tick(GameObject target, float normalizedTime, float deltaTime)
        {
            if (PlayerEquipment.TryGetForMotionEvent(target, out var equipment))
                equipment.SampleSweep(this, Mathf.Lerp(startTime, endTime, normalizedTime));
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (PlayerEquipment.TryGetForMotionEvent(target, out var equipment))
                equipment.EndSweep(this);
        }
    }
}
