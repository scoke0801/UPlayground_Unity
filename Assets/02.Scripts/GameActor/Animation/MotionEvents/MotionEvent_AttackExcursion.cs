using System;
using UnityEngine;
using UPlayGround.State;

namespace UPlayGround.Data.Event
{
    /// <summary>제자리 공격 클립에 이동 경로를 부여한다. 거리와 속도는 모션 이벤트가 소유한다.</summary>
    [Serializable]
    [MotionEventDescriptor("AttackExcursion", "Movement / Time", 0,
        "공격 중 출발 위치 기준으로 지정한 방향과 거리를 따라 이동합니다.", "돌진", "복귀", "후퇴")]
    public sealed class AttackExcursionEvent : MotionEventBase, IMotionEventTick
    {
        [Tooltip("가로축은 구간 진행률, 세로축은 시작점에서 지정 방향으로 이동할 거리(m). 왕복 시 끝을 0으로 둔다.")]
        public AnimationCurve forwardMeters = new();
        [Tooltip("시작 방향 기준 이동 각도. 뒤로 물러날 때는 180도를 사용한다.")]
        [Range(-180, 180)] public float yawDegrees;
        [Tooltip("왕복 구간 중 몸과 무기를 숨기는 진행률 범위. 두 값이 같으면 계속 표시한다.")]
        public Vector2 hiddenInterval;
        [Min(0f)] public float maxSpeed;

        [Tooltip("직접 이동 거리를 쓰면 기존 왕복 곡선 대신 이동 구간의 감속률로 보간한다.")]
        [Min(0)] public float freeDistance, stopDistance, approachLimit, inputStep, easePower;
        [Tooltip("대상 둘레를 도는 부호 있는 각도(라디안)와 최대 호 길이")]
        public float sweep;
        [Min(0)] public float arcLength;
        [Tooltip("돌파 중 모은 단을 보존하는 시간과 밀기 범위. 0이면 기존 접근 이동을 사용한다.")]
        [Min(0)] public float keepChargeSeconds, pushRadius, pastTarget, minimumTravel, pushDrag;
        [Range(0, 1)] public float damageReduction;
        internal bool Traversal => easePower > 0;
        internal bool DirectApproach => Traversal && approachLimit > 0 && stopDistance > 0 &&
            sweep == 0 && pastTarget == 0 && pushRadius == 0 && yawDegrees == 0;

        internal float ApproachTravel(float distance) =>
            Mathf.Min(approachLimit, Mathf.Max(0, distance - stopDistance));

        [Tooltip("빠른 통과 중 KCC와 무기 스윕이 볼 최소 구간 수. 0이면 재생 속도를 제한하지 않는다.")]
        [Min(0)] public int minimumSteps;

        public float LimitAdvance(float now, float advance)
        {
            float start = globalStartTimeOffset + startTime;
            float end = globalStartTimeOffset + endTime;
            if (minimumSteps <= 0 || end <= start || now >= end || now + advance <= start) return advance;
            return Mathf.Min(advance, Mathf.Max(0f, start - now) + (end - start) / minimumSteps);
        }

        public override MotionEventEnemyExecutionPolicy EnemyExecutionPolicy => MotionEventEnemyExecutionPolicy.Ignored;
        public override string GetDisplayName() => "공격 왕복 이동";

        public override void Execute(GameObject target)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.BeginExcursion(this);
            else if (DirectApproach && target != null && target.TryGetComponent<CompanionMotionWarp>(out var ally))
                ally.BeginApproach(this);
        }

        public void Tick(GameObject target, float normalizedTime, float deltaTime)
        {
            float distance = Traversal
                ? 1f - Mathf.Pow(1f - Mathf.Clamp01(normalizedTime), easePower)
                : Mathf.Max(0f, forwardMeters?.Evaluate(normalizedTime) ?? 0f);
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.UpdateExcursion(this, distance, normalizedTime >= hiddenInterval.x && normalizedTime < hiddenInterval.y);
            else if (DirectApproach && target != null && target.TryGetComponent<CompanionMotionWarp>(out var ally))
                ally.UpdateApproach(this, distance);
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.EndExcursion(this);
            else if (DirectApproach && target != null && target.TryGetComponent<CompanionMotionWarp>(out var ally))
                ally.EndApproach(this);
        }
    }
}
