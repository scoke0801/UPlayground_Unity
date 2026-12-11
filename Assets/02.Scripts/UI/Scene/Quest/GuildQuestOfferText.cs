using System.Collections.Generic;
using UPlayGround.Data.Quest;
using UPlayGround.Manager;

namespace UPlayGround.UI
{
    internal static class GuildQuestOfferText
    {
        public static string Details(QuestSO quest)
        {
            if (quest == null)
                return string.Empty;

            QuestSO.GuildPosting posting = quest.guildPosting;
            return $"의뢰자 {Label(posting.requester, "미상")}\n"
                   + $"등급 {Label(posting.grade, "미정")}";
        }

        public static string Reward(QuestSO quest)
        {
            if (quest == null)
                return string.Empty;

            var entries = new List<string>();
            var reward = quest.reward;
            if (reward != null)
            {
                if (reward.gold > 0)
                    entries.Add($"{reward.gold:N0} 골드");
                if (reward.exp > 0)
                    entries.Add($"경험치 {reward.exp:N0}");
                if (reward.items != null)
                {
                    foreach (QuestItemReward item in reward.items)
                    {
                        if (item == null || item.count <= 0)
                            continue;

                        string itemName = Svc.Item?.GetItemData(item.itemId)?.itemName;
                        entries.Add($"{Label(itemName, "물품")} {item.count:N0}개");
                    }
                }
            }

            return entries.Count > 0 ? $"보상 {string.Join(", ", entries)}" : "보상 없음";
        }

        private static string Label(string value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
}
