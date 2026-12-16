using UnityEngine;

namespace UPlayGround.Data.Party
{
    /// <summary>새로 합류하는 캐릭터의 시작 레벨 규칙. 런타임과 권역 시뮬레이터가 같은 식을 쓴다.</summary>
    public static class PartyJoinLevelPolicy
    {
        /// <summary>
        /// 시작 레벨을 정한다. levelBelowTop이 0이면 기존처럼 initialLevel이다.
        /// 양수면 로스터 최고 레벨에서 그 값을 뺀 레벨까지 올리되 initialLevel보다 낮추지 않고 levelCap을 넘지 않는다.
        /// </summary>
        public static int ResolveJoinLevel(int initialLevel, int levelCap, int rosterTopLevel, int levelBelowTop)
        {
            int cap = Mathf.Max(1, levelCap);
            int initial = Mathf.Clamp(initialLevel, 1, cap);
            if (levelBelowTop <= 0)
                return initial;

            int followed = Mathf.Max(1, rosterTopLevel) - levelBelowTop;
            return Mathf.Clamp(Mathf.Max(initial, followed), 1, cap);
        }
    }
}
