using UnityEngine;
using UPlayGround.Data.Item;

namespace UPlayGround.Data.Merchant
{
    /// <summary>오퍼가 없는 장비의 상인 매입가 계산. 품목별 오퍼 대신 아이템의 기준가와 확정된 옵션 랭크를 쓴다.</summary>
    public static class MerchantEquipmentPricing
    {
        /// <summary>
        /// 매입가 = 기준가 × (1 + 랭크 합 × 랭크당 가산) × 매입 비율, 최소 1. 장비가 아니거나 기준가가 0이면 매입하지 않는다.
        /// </summary>
        public static bool TryGetSellPrice(ItemInstance instance, float buyRatio, float bonusPerRank, out int price)
        {
            price = 0;
            if (instance?.data is not EquipmentSO equipment || equipment.vendorValue <= 0 || buyRatio <= 0f)
                return false;

            int rankSum = 0;
            if (instance.growthAttributeRolls != null)
            {
                for (int i = 0; i < instance.growthAttributeRolls.Count; i++)
                    rankSum += Mathf.Max(0, instance.growthAttributeRolls[i].rank);
            }

            double value = equipment.vendorValue * (1.0 + Mathf.Max(0f, bonusPerRank) * rankSum) * Mathf.Clamp01(buyRatio);
            price = (int)System.Math.Max(1.0, System.Math.Round(value, System.MidpointRounding.AwayFromZero));
            return true;
        }
    }
}
