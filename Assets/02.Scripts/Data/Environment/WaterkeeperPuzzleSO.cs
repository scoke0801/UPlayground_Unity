using UnityEngine;
using UPlayGround.Data.Item;

namespace UPlayGround.Data.WorldPuzzle
{
    /// <summary>물길지기 퍼즐의 옛 수위와 발견 보상을 정의한다.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/Environment/물길지기 퍼즐")]
    public sealed class WaterkeeperPuzzleSO : ScriptableObject
    {
        [System.Serializable]
        public struct Reward
        {
            public ItemSO item;
            [Min(1)] public int count;
            [Min(0)] public int experience;
        }

        public float highWaterElevation;
        public Reward riverStonesReward;
        public Reward floodRecordReward;
        public Reward lookoutReward;
        public Reward shelterReward;
    }
}
