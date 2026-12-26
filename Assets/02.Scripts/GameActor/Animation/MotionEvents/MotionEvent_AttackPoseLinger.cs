using System;
using UnityEngine;
using UPlayGround.State;

namespace UPlayGround.Data.Event
{
    /// <summary>
    /// 다음 입력이 없을 때 이 구간의 벤 자세를 느리게 보여 준다.
    /// 마지막 타격 판정이 끝난 뒤에 두고, 늦어진 시간은 settleTime까지 되갚으므로 콤보 창의 실제 시간은 바뀌지 않는다.
    /// </summary>
    [Serializable]
    [MotionEventDescriptor("AttackPoseLinger", "Movement / Time", 0,
        "입력이 없을 때 벤 자세를 느리게 보여 줍니다.", "pose", "linger", "hold", "여운", "자세")]
    public sealed class AttackPoseLingerEvent : MotionEventBase
    {
        [Tooltip("여운 구간의 재생 배율")]
        [Range(0.1f, 1f)] public float lingerRate = 0.55f;
        [Tooltip("늦어진 시간을 되갚을 때 넘지 않는 재생 배율. 높으면 뒷동작이 튀어 보인다.")]
        [Range(1f, 2f)] public float catchUpRate = 1.35f;
        [Tooltip("늦어진 시간을 모두 되갚는 타임라인 시각(초). 콤보 창이 닫히는 시각에 맞춘다.")]
        [Min(0f)] public float settleTime = 1f;

        public override MotionEventEnemyExecutionPolicy EnemyExecutionPolicy => MotionEventEnemyExecutionPolicy.Ignored;
        public override string GetDisplayName() => "벤 자세의 여운";

        public override void Execute(GameObject target)
        {
            if (SignatureMotionEventTarget.ResolvePlayer(target)?.PlayerController?.CurrentState is PlayerAttackState state)
                state.BeginPoseLinger(endTime, settleTime, lingerRate, catchUpRate);
        }

        // 되갚는 구간은 이벤트가 끝난 뒤에도 이어지므로 공격 상태가 스스로 끝낸다.
        public override void OnCompleteEvent(GameObject target) { }
    }
}
