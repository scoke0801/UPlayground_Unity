namespace UPlayGround.Data.Story
{
    /// <summary>호송 대상이 이번 판정 주기에 해야 할 행동.</summary>
    public enum EscortAction
    {
        /// <summary>플레이어 쪽으로 따라간다.</summary>
        Follow = 0,
        /// <summary>제자리에서 기다린다.</summary>
        Wait,
        /// <summary>플레이어가 너무 멀어졌다. 출발 지점으로 돌아가 호송을 처음부터 다시 시작할 수 있게 한다.</summary>
        ReturnToAnchor,
    }

    /// <summary>
    /// 호송 대상의 따라가기·기다리기·복귀 판정. 거리 두 개 사이에서는 이전 행동을 유지(히스테리시스)해
    /// 경계에서 멈췄다 출발하기를 반복하지 않는다. 이동 구현과 무관한 순수 규칙이다.
    /// </summary>
    public static class EscortFollowPolicy
    {
        /// <param name="distanceToPlayer">대상과 플레이어의 수평 거리.</param>
        /// <param name="wasFollowing">직전 판정이 따라가기였는가.</param>
        /// <param name="startFollowDistance">이 거리보다 멀어지면 따라가기 시작.</param>
        /// <param name="stopDistance">이 거리 안에 들어오면 기다리기.</param>
        /// <param name="abandonDistance">이 거리보다 멀어지면 호송을 포기하고 복귀.</param>
        public static EscortAction Decide(
            float distanceToPlayer,
            bool wasFollowing,
            float startFollowDistance,
            float stopDistance,
            float abandonDistance)
        {
            // 입력 순서가 뒤바뀌어도 안전하게 stop ≤ start ≤ abandon으로 정렬한다.
            float stop = System.Math.Max(0f, stopDistance);
            float start = System.Math.Max(stop, startFollowDistance);
            float abandon = System.Math.Max(start, abandonDistance);

            if (distanceToPlayer > abandon)
                return EscortAction.ReturnToAnchor;
            if (distanceToPlayer > start)
                return EscortAction.Follow;
            if (distanceToPlayer <= stop)
                return EscortAction.Wait;
            return wasFollowing ? EscortAction.Follow : EscortAction.Wait;
        }
    }
}
