using UnityEngine;

namespace UPlayGround.Data.Enemy
{
    /// <summary>대장이 쓰러지거나 무리가 크게 줄었을 때, 움찔한 뒤 이어질 반응.</summary>
    public enum GroupMoraleReaction { None, Flee, Enrage, Regroup }

    /// <summary>한 무리가 공격을 나누는 방식과 사기 반응. 무리에서 가장 높은 구성원의 전략이 고른다.</summary>
    [CreateAssetMenu(fileName = "GroupTactics", menuName = "UPlayGround/적/무리 전술")]
    public sealed class MonsterGroupTacticsSO : ScriptableObject
    {
        [Header("공격 나누기")]
        [Range(0.1f, 1f)] public float meleeSlotRatio = 0.5f;
        [Min(1)] public int meleeSlotCap = 2;
        [Range(0.1f, 1f)] public float rangedSlotRatio = 0.5f;
        [Min(1)] public int rangedSlotCap = 1;
        [Tooltip("한 명의 공격이 끝난 뒤 무리 전체가 새 공격을 시작하지 않는 시간(초)")]
        [Min(0f)] public float breatherSeconds = 0.8f;
        [Tooltip("두 공격의 시작 시각 사이에 두는 최소 간격(초). 협공이 겹쳐 피할 수 없게 되는 일을 막는다.")]
        [Min(0f)] public float attackIntervalSeconds = 0.7f;
        [Tooltip("화면 밖에 있는 구성원의 공격 순번 점수에 곱할 값")]
        [Range(0f, 1f)] public float offscreenAttackMultiplier = 0.3f;
        [Tooltip("방금 공격한 구성원을 공격 역할에서 뒤로 미는 정도. 0이면 같은 구성원이 계속 앞에 서고, 1에 가까울수록 번갈아 나온다.")]
        [Range(0f, 1f)] public float attackerRotation = 0.3f;

        [Header("사기")]
        [Tooltip("대장이 쓰러지거나 자세가 무너졌을 때 움찔하는 시간(초)")]
        [Min(0f)] public float shockSecondsMin = 1.5f;
        [Min(0f)] public float shockSecondsMax = 2f;
        [Tooltip("이 거리 안에 있는 구성원만 움찔한다.")]
        [Min(0f)] public float shockRadius = 14f;
        [Tooltip("대장이 없는 무리에서 생존 비율이 이 값 이하로 떨어지면 한 번 움찔한다. 0이면 쓰지 않는다.")]
        [Range(0f, 1f)] public float lossShockRatio = 0.5f;
        [Tooltip("움찔한 뒤 이어지는 반응")]
        public GroupMoraleReaction reaction = GroupMoraleReaction.None;
        [Min(0f)] public float reactionSeconds = 5f;
        [Tooltip("도망칠 때 벌리려는 거리")]
        [Min(0f)] public float fleeDistance = 8f;
        [Tooltip("처음보다 줄어든 무리의 생존 인원이 이 수 이하면 홀로 남은 것으로 본다. 0이면 쓰지 않는다.")]
        [Min(0)] public int aloneCount = 1;
        [Tooltip("분노했을 때 공격 의도에 곱할 값")]
        [Min(0f)] public float enragedAttackMultiplier = 1.25f;
        [Tooltip("분노했을 때 다음 행동까지의 대기 시간에 곱할 값")]
        [Range(0.1f, 1f)] public float enragedActionDelayMultiplier = 0.7f;
    }
}
