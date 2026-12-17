using System;
using System.Collections.Generic;

namespace UPlayGround.Data.Item
{
    public interface IItemDropRandom
    {
        double NextUnit();
        int RangeInclusive(int minimum, int maximum);
    }

    public sealed class SystemItemDropRandom : IItemDropRandom
    {
        private readonly Random _random;

        public SystemItemDropRandom()
            : this(new Random())
        {
        }

        public SystemItemDropRandom(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public double NextUnit() => _random.NextDouble();

        public int RangeInclusive(int minimum, int maximum)
        {
            if (minimum >= maximum)
                return minimum;

            // Random.Next의 상한은 exclusive라 +1이 필요하지만 int.MaxValue는 오버플로된다.
            // 이 경계에서는 long 폭과 NextDouble을 사용해 inclusive 계약을 유지한다.
            if (maximum == int.MaxValue)
            {
                long range = (long)maximum - minimum + 1L;
                return (int)(minimum + (long)(_random.NextDouble() * range));
            }

            return _random.Next(minimum, maximum + 1);
        }
    }

    /// <summary>
    /// 독립 확률 드랍과 상호 배타 가중치 드랍을 같은 규칙으로 계산한다.
    /// Unity 전역 난수에 의존하지 않아 시드 기반 테스트와 재현이 가능하다.
    /// </summary>
    public static class ItemDropResolver
    {
        public static List<ItemInstance> Resolve(
            IReadOnlyList<ItemDropList> independentDrops,
            IReadOnlyList<WeightedItemDropGroup> weightedGroups,
            IItemDropRandom random)
            => Resolve(independentDrops, weightedGroups, random, 1f);

        /// <summary>
        /// dropChanceScale(0~1)로 드랍 확률을 줄인다. 독립 드랍은 rate에 곱하고, 가중 그룹은 아무것도 안 줄 가중치를
        /// 드랍 확률이 배율만큼 줄도록 다시 환산한다. 1이면 기존 추첨과 난수 소비까지 같다.
        /// </summary>
        public static List<ItemInstance> Resolve(
            IReadOnlyList<ItemDropList> independentDrops,
            IReadOnlyList<WeightedItemDropGroup> weightedGroups,
            IItemDropRandom random,
            float dropChanceScale)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            float scale = Math.Max(0.0f, Math.Min(1.0f, dropChanceScale));
            var results = new List<ItemInstance>();
            ResolveIndependent(independentDrops, random, results, scale);
            ResolveWeighted(weightedGroups, random, results, scale);
            return results;
        }

        private static void ResolveIndependent(
            IReadOnlyList<ItemDropList> drops,
            IItemDropRandom random,
            List<ItemInstance> results,
            float scale)
        {
            if (drops == null)
                return;

            for (int i = 0; i < drops.Count; i++)
            {
                ItemDropList drop = drops[i];
                if (drop?.itemData == null)
                    continue;

                float rate = Math.Max(0.0f, Math.Min(100.0f, drop.rate)) * scale;
                if (rate <= 0.0f || (rate < 100.0f && random.NextUnit() * 100.0 >= rate))
                    continue;

                results.Add(CreateInstance(
                    drop.itemData,
                    drop.minimumDropCount,
                    drop.maximumDropCount,
                    random));
            }
        }

        private static void ResolveWeighted(
            IReadOnlyList<WeightedItemDropGroup> groups,
            IItemDropRandom random,
            List<ItemInstance> results,
            float scale)
        {
            if (groups == null)
                return;

            for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
            {
                WeightedItemDropGroup group = groups[groupIndex];
                if (group?.entries == null || group.entries.Count == 0)
                    continue;

                int rolls = Math.Max(1, group.rolls);
                HashSet<ItemSO> selectedItems = group.allowDuplicateItems ? null : new HashSet<ItemSO>();

                for (int roll = 0; roll < rolls; roll++)
                {
                    double eligibleWeight = 0.0;
                    for (int entryIndex = 0; entryIndex < group.entries.Count; entryIndex++)
                    {
                        WeightedItemDropEntry entry = group.entries[entryIndex];
                        if (IsEligible(entry, selectedItems))
                            eligibleWeight += Math.Max(0.0f, entry.weight);
                    }

                    double noDropWeight = Math.Max(0.0f, group.noDropWeight);
                    if (scale < 1.0f && eligibleWeight > 0.0)
                    {
                        // 드랍 확률 p = 후보/(후보+없음)을 p×scale로 줄이는 없음 가중치.
                        double reducedChance = eligibleWeight / (eligibleWeight + noDropWeight) * scale;
                        if (reducedChance <= 0.0)
                            continue;
                        noDropWeight = eligibleWeight * (1.0 - reducedChance) / reducedChance;
                    }

                    double totalWeight = noDropWeight + eligibleWeight;
                    if (totalWeight <= 0.0)
                        break;

                    double cursor = random.NextUnit() * totalWeight;
                    if (cursor < noDropWeight)
                        continue;

                    cursor -= noDropWeight;
                    WeightedItemDropEntry selected = null;
                    for (int entryIndex = 0; entryIndex < group.entries.Count; entryIndex++)
                    {
                        WeightedItemDropEntry entry = group.entries[entryIndex];
                        if (!IsEligible(entry, selectedItems))
                            continue;

                        float weight = Math.Max(0.0f, entry.weight);
                        if (cursor < weight)
                        {
                            selected = entry;
                            break;
                        }

                        cursor -= weight;
                    }

                    if (selected == null)
                        continue;

                    results.Add(CreateInstance(
                        selected.itemData,
                        selected.minimumDropCount,
                        selected.maximumDropCount,
                        random));
                    selectedItems?.Add(selected.itemData);
                }
            }
        }

        private static bool IsEligible(
            WeightedItemDropEntry entry,
            HashSet<ItemSO> selectedItems)
        {
            return entry?.itemData != null &&
                   entry.weight > 0.0f &&
                   (selectedItems == null || !selectedItems.Contains(entry.itemData));
        }

        private static ItemInstance CreateInstance(
            ItemSO itemData,
            int minimumDropCount,
            int maximumDropCount,
            IItemDropRandom random)
        {
            int minimum = Math.Max(1, minimumDropCount);
            int maximum = Math.Max(minimum, maximumDropCount);
            return new ItemInstance
            {
                data = itemData,
                count = random.RangeInclusive(minimum, maximum),
            };
        }
    }
}
