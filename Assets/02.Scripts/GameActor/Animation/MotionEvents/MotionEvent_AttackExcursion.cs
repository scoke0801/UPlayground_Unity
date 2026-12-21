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

        public override MotionEventEnemyExecutionPolicy EnemyExecutionPolicy => MotionEventEnemyExecutionPolicy.Ignored;
        public override string GetDisplayName() => "공격 왕복 이동";

        public override void Execute(GameObject target)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.BeginExcursion(this);
        }

        public void Tick(GameObject target, float normalizedTime, float deltaTime)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.UpdateExcursion(this, Mathf.Max(0f, forwardMeters?.Evaluate(normalizedTime) ?? 0f),
                    normalizedTime >= hiddenInterval.x && normalizedTime < hiddenInterval.y);
        }

        public override void OnCompleteEvent(GameObject target)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.EndExcursion(this);
        }
    }
}
