using System;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Data.Event
{
    /// <summary>
    /// 직선 돌진 한 회차의 경로 탐색·예고 설정. 예고 폭과 판정 폭은 같은 값을 쓴다.
    /// </summary>
    [Serializable]
    public sealed class LinearRushPathSettings
    {
        [Tooltip("한 회차의 최대 돌진 거리(m).")]
        [Min(0f)] public float maxDistance = 12f;

        [Tooltip("이보다 짧은 경로만 확보되면 이 회차와 남은 회차를 취소한다(m).")]
        [Min(0f)] public float minDistance = 4f;

        [Tooltip("조준 시점의 대상 위치를 지나 더 나아가는 거리(m). 마지막 회차는 짧게 두어 착지점을 대상 가까이에 둔다.")]
        [Min(0f)] public float overshootDistance = 4f;

        [Tooltip("돌진 띠의 폭(m). 같은 회차 Collision 박스의 가로 폭과 맞춘다.")]
        [Min(0.1f)] public float width = 2f;

        [Tooltip("정면 경로가 막혔을 때 차례로 시도할 좌우 회전 각도(도).")]
        public float[] alternateAngles = { 30f, -30f, 60f, -60f };

        [Tooltip("벽과 지면 탐색에 쓰는 레이어.")]
        public LayerMask obstacleLayers = (1 << 0) | (1 << 3);

        [Tooltip("장애물 탐색 구의 바닥을 지면에서 띄우는 높이(m). 완만한 경사를 벽으로 읽지 않게 한다.")]
        [Min(0f)] public float probeClearance = 0.6f;

        [Tooltip("출발 지면보다 이만큼 낮아지는 지점에서 경로를 끊는다(m).")]
        [Min(0f)] public float maxDropHeight = 1.5f;

        [Tooltip("지면 예고 FX 키. 비우면 예고 없이 경로만 고정한다.")]
        public string telegraphFXKey;

        [Tooltip("예고 프리팹을 만든 기준 폭(m). 루트 스케일 X = width / 이 값.")]
        [Min(0.01f)] public float telegraphBaseWidth = 2f;

        [Tooltip("예고 프리팹을 만든 기준 길이(m). 루트 스케일 Z = 경로 길이 / 이 값. 프리팹 중심은 경로 중점이다.")]
        [Min(0.01f)] public float telegraphBaseLength = 12f;
    }

    /// <summary>
    /// 직선 돌진 회차의 조준 구간. 구간 초반에는 대상을 향해 돌고,
    /// 끝나기 lockLeadTime 전에 경로를 고정해 지면 예고를 띄운다. 예고는 구간 끝에 사라진다.
    /// </summary>
    [Serializable]
    [MotionEventDescriptor("LinearRushAim", "Combat", 0, "직선 돌진 회차의 방향을 고정하고 지면 예고를 띄웁니다.",
        "rush", "charge", "돌진", "예고")]
    public sealed class LinearRushAimEvent : MotionEventBase
    {
        [Tooltip("같은 회차 Collision 이벤트의 히트 페이즈. 경로를 확보하지 못하면 이 페이즈 판정을 열지 않는다.")]
        [Min(0)] public int hitPhaseIndex;

        [Tooltip("구간 끝보다 이 시간(초)만큼 앞서 경로를 고정하고 예고를 띄운다. 그 전에는 대상을 향해 돈다.")]
        [Min(0f)] public float lockLeadTime = 0.8f;

        public LinearRushPathSettings path = new();

        public float GlobalEndTime => globalStartTimeOffset + endTime;

        public override string GetDisplayName() => "LinearRushAim";

        public override string GetShortLabel() => $"Rush Aim [{hitPhaseIndex}]";

        public override void Execute(GameObject target)
        {
            ResolveCombat(target)?.BeginLinearRushAim(this);
        }

        public override void OnCompleteEvent(GameObject target)
        {
            ResolveCombat(target)?.EndLinearRushAim(this);
        }

        internal static EnemyCombat ResolveCombat(GameObject target)
        {
            if (target == null) return null;
            GameActor actor = target.GetComponent<GameActor>();
            if (actor == null || !actor.HasActorType(ActorType.Monster)) return null;
            return (actor as MonsterActor)?.Combat;
        }
    }

    /// <summary>
    /// 직선 돌진 회차의 이동 구간. 직전 조준 구간이 고정한 경로를 구간 끝에 맞춰 통과한다.
    /// 피해는 같은 구간의 Collision 이벤트가 담당한다.
    /// </summary>
    [Serializable]
    [MotionEventDescriptor("LinearRushMove", "Combat", 0, "고정된 직선 돌진 경로를 구간 안에 통과합니다.",
        "rush", "charge", "돌진", "이동")]
    public sealed class LinearRushMoveEvent : MotionEventBase
    {
        [Tooltip("같은 회차 LinearRushAim 이벤트의 히트 페이즈.")]
        [Min(0)] public int hitPhaseIndex;

        public float GlobalEndTime => globalStartTimeOffset + endTime;

        public override string GetDisplayName() => "LinearRushMove";

        public override string GetShortLabel() => $"Rush Move [{hitPhaseIndex}]";

        public override void Execute(GameObject target)
        {
            LinearRushAimEvent.ResolveCombat(target)?.BeginLinearRushMove(this);
        }

        public override void OnCompleteEvent(GameObject target)
        {
            LinearRushAimEvent.ResolveCombat(target)?.EndLinearRushMove(this);
        }
    }
}
