using System;
using UnityEngine;

namespace Badminton.Battle
{
    public interface IAnalyticsReporter
    {
        void Report(string eventName, string payloadJson);
    }

    public sealed class LocalLogAnalyticsReporter : IAnalyticsReporter
    {
        public void Report(string eventName, string payloadJson)
        {
            Debug.Log($"[Analytics] {eventName} {payloadJson}");
        }
    }

    /// <summary>
    /// Phase 1 structured analytics facade (6 core events).
    /// Swap Reporter to a Douyin tt.reportAnalytics adapter when platform SDK is integrated.
    /// </summary>
    public static class RankAnalytics
    {
        public static IAnalyticsReporter Reporter { get; set; } = new LocalLogAnalyticsReporter();

        public static void ReportMatchStart(
            int trophies, string rankId, string arenaId, int entryFee,
            bool isFreeFallback, int botTier, int botStatLv, int loseStreak)
        {
            string json = $"{{\"trophies\":{trophies},\"rank_id\":\"{rankId}\",\"arena_id\":\"{arenaId}\"," +
                          $"\"entry_fee\":{entryFee},\"is_free_fallback\":{(isFreeFallback ? "true" : "false")}," +
                          $"\"bot_tier\":{botTier},\"bot_stat_lv\":{botStatLv},\"lose_streak\":{loseStreak}}}";
            Reporter?.Report("rank_match_start", json);
        }

        public static void ReportMatchEnd(
            bool won, int trophyDelta, int newTrophies, int coinsEarned,
            string chestDropped, bool floorProtected, float durationSec)
        {
            string chestVal = string.IsNullOrEmpty(chestDropped) ? "" : chestDropped;
            string json = $"{{\"won\":{(won ? "true" : "false")},\"trophy_delta\":{trophyDelta}," +
                          $"\"new_trophies\":{newTrophies},\"coins_earned\":{coinsEarned}," +
                          $"\"chest_dropped\":\"{chestVal}\",\"floor_protected\":{(floorProtected ? "true" : "false")}," +
                          $"\"duration_sec\":{durationSec:F1}}}";
            Reporter?.Report("rank_match_end", json);
        }

        public static void ReportTierUp(
            string fromRankId, string toRankId, string unlockedArenaId,
            string rewardType, string rewardId, int rewardQty, int totalMatches)
        {
            string json = $"{{\"from_rank_id\":\"{fromRankId}\",\"to_rank_id\":\"{toRankId}\"," +
                          $"\"unlocked_arena_id\":\"{unlockedArenaId}\",\"reward_type\":\"{rewardType}\"," +
                          $"\"reward_id\":\"{rewardId}\",\"reward_qty\":{rewardQty},\"total_matches\":{totalMatches}}}";
            Reporter?.Report("rank_tier_up", json);
        }

        public static void ReportChestOpen(
            string chestId, string openMethod, int coins, string shardCharId, int shardQty)
        {
            string json = $"{{\"chest_id\":\"{chestId}\",\"open_method\":\"{openMethod}\"," +
                          $"\"coins\":{coins},\"shard_char_id\":\"{shardCharId}\",\"shard_qty\":{shardQty}}}";
            Reporter?.Report("chest_open", json);
        }

        public static void ReportCharacterUpgrade(
            string charId, int fromLv, int toLv, int shardsCost, int coinsCost, int newPower)
        {
            string json = $"{{\"char_id\":\"{charId}\",\"from_lv\":{fromLv},\"to_lv\":{toLv}," +
                          $"\"shards_cost\":{shardsCost},\"coins_cost\":{coinsCost},\"new_power\":{newPower}}}";
            Reporter?.Report("character_upgrade", json);
        }

        public static void ReportShopPurchase(string itemType, string itemId, int gemCost)
        {
            string json = $"{{\"item_type\":\"{itemType}\",\"item_id\":\"{itemId}\",\"gem_cost\":{gemCost}}}";
            Reporter?.Report("shop_purchase", json);
        }
    }
}
