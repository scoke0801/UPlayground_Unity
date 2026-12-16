using UPlayGround.Data.Enemy;
using UPlayGround.Data.Item;

namespace UPlayGround.Data.Balance
{
    /// <summary>드랍 표의 1회 처치 기대 개수. 실제 추첨(ItemDropResolver)의 확률 구조를 해석적으로 계산한다.</summary>
    public static class RegionDropEstimator
    {
        /// <summary>장비와 그 밖의 아이템(재료·소모품 등)의 기대 개수를 나눠 돌려준다. 표가 없으면 0이다.</summary>
        public static void Estimate(EnemyDropTableSO table, out float materials, out float equipment)
        {
            materials = 0f;
            equipment = 0f;
            if (table == null)
                return;

            if (table.dropItems != null)
            {
                foreach (ItemDropList drop in table.dropItems)
                {
                    if (drop?.itemData == null)
                        continue;
                    float expected = drop.rate / 100f * AverageCount(drop.minimumDropCount, drop.maximumDropCount);
                    Add(drop.itemData, expected, ref materials, ref equipment);
                }
            }

            if (table.weightedGroups == null)
                return;

            foreach (WeightedItemDropGroup group in table.weightedGroups)
            {
                if (group?.entries == null)
                    continue;

                float total = group.noDropWeight;
                foreach (WeightedItemDropEntry entry in group.entries)
                {
                    if (entry?.itemData != null)
                        total += entry.weight;
                }

                if (total <= 0f)
                    continue;

                // 같은 아이템 중복 금지 규칙은 회차가 1일 때만 영향이 없으므로 회차 수만큼 독립으로 근사한다.
                foreach (WeightedItemDropEntry entry in group.entries)
                {
                    if (entry?.itemData == null)
                        continue;
                    float expected = group.rolls * entry.weight / total * AverageCount(entry.minimumDropCount, entry.maximumDropCount);
                    Add(entry.itemData, expected, ref materials, ref equipment);
                }
            }
        }

        private static float AverageCount(int min, int max) => (min + System.Math.Max(min, max)) * 0.5f;

        private static void Add(ItemSO item, float expected, ref float materials, ref float equipment)
        {
            if (item is EquipmentSO)
                equipment += expected;
            else
                materials += expected;
        }
    }
}
