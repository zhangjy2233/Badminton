using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    [Serializable]
    public class RankTierConfig
    {
        public string rankId;
        public int majorTierIndex;
        public string majorTierName;
        public string displayName;
        public int minTrophies;
        public int nextTrophies;
        public string arenaId;
        public int arenaIndex;
        public string arenaName;
        public int pointsToWin;
        public int trophyMultiplier;
        public int winTrophyBase;
        public int loseTrophyBase;
        public int entryFee;
        public int winCoins;
        public int loseCoins;
        public int botTierMin;
        public int botTierMax;
        public int botStatLvMin;
        public int botStatLvMax;
        public float commonChestWeight;
        public float rareChestWeight;
        public float epicChestWeight;
        public float legendChestWeight;
    }

    [Serializable]
    public class TrophyMilestoneConfig
    {
        public string milestoneId;
        public int requiredTrophy;
        public string rankDisplayName;
        public string rankId;
        public string rewardType; // UnlockCharacter | Gems | Coins | Chest
        public string rewardId;
        public string rewardDisplayName;
        public int rewardQty;
        public bool isMajorTierStart;
        public bool isEndReward;
        public string topPercentText;
    }

    [Serializable]
    public class CharacterGrowthConfig
    {
        public string id;
        public string chineseName;
        public int rarity; // Maps to ItemRarity
        public string rarityLabel;
        public string archetype;
        public float baseAgility;
        public float baseEndurance;
        public float basePower;
        public float baseTechnique;
        public float agilityPerLevel;
        public float endurancePerLevel;
        public float powerPerLevel;
        public float techniquePerLevel;
        public int unlockShards;
        public int[] upgradeShards; // Length 4: Lv1->2, 2->3, 3->4, 4->5
        public int[] upgradeCoins;  // Length 4
        public string sourceHint;

        public ItemRarity RarityEnum => (ItemRarity)rarity;

        public void GetStatsAtLevel(int level, out float agi, out float end, out float pow, out float tech)
        {
            int step = Mathf.Clamp(level, 1, 5) - 1;
            agi = baseAgility + agilityPerLevel * step;
            end = baseEndurance + endurancePerLevel * step;
            pow = basePower + powerPerLevel * step;
            tech = baseTechnique + techniquePerLevel * step;
        }

        public int GetPowerAtLevel(int level)
        {
            GetStatsAtLevel(level, out float a, out float e, out float p, out float t);
            return Mathf.RoundToInt((a + e + p + t) * 100f);
        }

        public PlayerStatsProfile ToStatsProfile(int level)
        {
            GetStatsAtLevel(level, out float a, out float e, out float p, out float t);
            return PlayerStatsProfile.DefaultZero.WithLevelDeltas(a, e, p, t);
        }

        public int GetUpgradeShardsNeeded(int currentLevel)
        {
            int idx = currentLevel - 1;
            if (upgradeShards == null || idx < 0 || idx >= upgradeShards.Length) return 0;
            return upgradeShards[idx];
        }

        public int GetUpgradeCoinsNeeded(int currentLevel)
        {
            int idx = currentLevel - 1;
            if (upgradeCoins == null || idx < 0 || idx >= upgradeCoins.Length) return 0;
            return upgradeCoins[idx];
        }

        public int GetTotalShardsToMax(bool unlocked, int currentLevel)
        {
            int total = unlocked ? 0 : unlockShards;
            int startLv = unlocked ? Mathf.Clamp(currentLevel, 1, 5) : 1;
            for (int lv = startLv; lv < 5; lv++)
                total += GetUpgradeShardsNeeded(lv);
            return total;
        }

        /// <summary>Returns indices (0..3) of the top 2 highest-growth stats for signature ★ badges.</summary>
        public void GetTopTwoGrowthStats(out int first, out int second)
        {
            float[] growth = { agilityPerLevel, endurancePerLevel, powerPerLevel, techniquePerLevel };
            float[] baseVals = { baseAgility, baseEndurance, basePower, baseTechnique };
            int[] order = { 0, 1, 2, 3 };
            Array.Sort(order, (a, b) =>
            {
                int cmp = growth[b].CompareTo(growth[a]);
                if (cmp != 0) return cmp;
                cmp = baseVals[b].CompareTo(baseVals[a]);
                return cmp != 0 ? cmp : a.CompareTo(b);
            });
            first = order[0];
            second = order[1];
        }
    }

    [Serializable]
    public class DdaRuleConfig
    {
        public string ruleId;
        public int minLoseStreak;
        public int tierOffset;
        public int statLvOffset;
        public int maxTrophyExclusive; // -1 = all trophies
    }

    [Serializable]
    public class ChestConfig
    {
        public string chestId;
        public string displayName;
        public int slotDurationMinutes;
        public int shopGemPrice;
        public bool allowGemInstantOpen;
        public int coinsMin;
        public int coinsMax;
        public int shardsMin;
        public int shardsMax;
        public float commonWeight;
        public float rareWeight;
        public float epicWeight;
        public float legendWeight;
        public float mythicalWeight;

        public float GetWeight(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return commonWeight;
                case ItemRarity.Rare: return rareWeight;
                case ItemRarity.Epic: return epicWeight;
                case ItemRarity.Legendary: return legendWeight;
                case ItemRarity.Mythical: return mythicalWeight;
                default: return 0f;
            }
        }
    }

    [Serializable]
    public class ChineseBotNamePool
    {
        public int version;
        public string description;
        public string[] names;
    }

    [Serializable]
    public class Phase1RankConfigData
    {
        public int configVersion;
        public int baseWinTrophy = 6;
        public int baseLoseTrophy = 3;
        public int newbieProtectTrophy = 40;
        public int streakMinCount = 3;
        public float streakBonusRatio = 0.15f;
        public float streakBonusMaxRatio = 0.30f;
        public bool majorTierTrophyFloorEnabled = true;
        public float loseCoinsRatio = 0.35f;
        public float matchCancelCutoffSec = 0.8f;
        public float matchLockDurationSec = 0.7f;
        public int botTrophyJitter = 15;
        public int loseStreakDdaStart = 2;
        public int chestSlotsMax = 4;
        public float chestDropRateWin = 1f;
        public float r21LosePenaltyFactor = 1.15f;
        public int initialCoins = 120;
        public int initialGems = 0;
        public float freeFallbackWinCoinRatio = 0.50f;
        public float freeFallbackLoseCoinRatio = 0.175f;
        public int overflowCoinCommon = 10;
        public int overflowCoinRare = 20;
        public int overflowCoinEpic = 40;
        public int overflowCoinLegend = 80;
        public int overflowCoinMythical = 120;
        public float shopShardWeightCommon = 0.40f;
        public float shopShardWeightRare = 0.35f;
        public float shopShardWeightEpic = 0.18f;
        public float shopShardWeightLegend = 0.07f;

        public RankTierConfig[] ranks;
        public TrophyMilestoneConfig[] milestones;
        public CharacterGrowthConfig[] characters;
        public DdaRuleConfig[] ddaRules;
        public ChestConfig[] chests;
    }

    /// <summary>
    /// Runtime loader and lookup helper for Phase 1 Rank, Trophy Road, Character Shard, DDA &amp; Chest configs.
    /// </summary>
    public static class RankConfigDatabase
    {
        private static Phase1RankConfigData _data;
        private static string[] _botNames;
        private static Dictionary<string, RankTierConfig> _rankById;
        private static Dictionary<string, TrophyMilestoneConfig> _milestoneById;
        private static Dictionary<string, CharacterGrowthConfig> _charById;
        private static Dictionary<string, int> _charSkinIndexById;
        private static Dictionary<string, ChestConfig> _chestById;

        public static readonly int[] MajorTierFloors = { 0, 40, 250, 1100, 4000, 12500, 32000, 68000 };
        public const int MaxMilestoneTrophy = 110000;

        public static Phase1RankConfigData Data
        {
            get
            {
                if (_data == null) Reload();
                return _data;
            }
        }

        public static void Reload()
        {
            TextAsset asset = Resources.Load<TextAsset>("Configs/Phase1RankConfig");
#if UNITY_EDITOR
            if (asset == null)
                asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Badminton/Data/Configs/Rank/Phase1RankConfig.json");
#endif
            if (asset == null || string.IsNullOrEmpty(asset.text))
            {
                Debug.LogError("[RankConfigDatabase] Missing Configs/Phase1RankConfig.json!");
                _data = new Phase1RankConfigData();
            }
            else
            {
                _data = JsonUtility.FromJson<Phase1RankConfigData>(asset.text);
            }

            _rankById = new Dictionary<string, RankTierConfig>(StringComparer.Ordinal);
            if (_data.ranks != null)
            {
                for (int i = 0; i < _data.ranks.Length; i++)
                    if (_data.ranks[i] != null && !string.IsNullOrEmpty(_data.ranks[i].rankId))
                        _rankById[_data.ranks[i].rankId] = _data.ranks[i];
            }

            _milestoneById = new Dictionary<string, TrophyMilestoneConfig>(StringComparer.Ordinal);
            if (_data.milestones != null)
            {
                for (int i = 0; i < _data.milestones.Length; i++)
                    if (_data.milestones[i] != null && !string.IsNullOrEmpty(_data.milestones[i].milestoneId))
                        _milestoneById[_data.milestones[i].milestoneId] = _data.milestones[i];
            }

            _charById = new Dictionary<string, CharacterGrowthConfig>(StringComparer.Ordinal);
            if (_data.characters != null)
            {
                for (int i = 0; i < _data.characters.Length; i++)
                    if (_data.characters[i] != null && !string.IsNullOrEmpty(_data.characters[i].id))
                        _charById[_data.characters[i].id] = _data.characters[i];
            }

            _charSkinIndexById = new Dictionary<string, int>(StringComparer.Ordinal);
            var skins = CharacterSkinCatalog.LocalSkins;
            for (int i = 0; i < skins.Length; i++)
                _charSkinIndexById[skins[i].id] = i;

            _chestById = new Dictionary<string, ChestConfig>(StringComparer.Ordinal);
            if (_data.chests != null)
            {
                for (int i = 0; i < _data.chests.Length; i++)
                    if (_data.chests[i] != null && !string.IsNullOrEmpty(_data.chests[i].chestId))
                        _chestById[_data.chests[i].chestId] = _data.chests[i];
            }

            LoadBotNames();
        }

        private static void LoadBotNames()
        {
            TextAsset nameAsset = Resources.Load<TextAsset>("Configs/ChineseBotNames");
#if UNITY_EDITOR
            if (nameAsset == null)
                nameAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Badminton/Resources/Configs/ChineseBotNames.json");
#endif
            if (nameAsset != null && !string.IsNullOrEmpty(nameAsset.text))
            {
                try
                {
                    var pool = JsonUtility.FromJson<ChineseBotNamePool>(nameAsset.text);
                    if (pool != null && pool.names != null && pool.names.Length > 0)
                    {
                        _botNames = pool.names;
                        return;
                    }
                }
                catch { }
            }
            _botNames = new[] { "网前小球王", "暴扣阿杰", "羽球老炮儿", "小区林丹", "清风搓球手", "吊球艺术家" };
        }

        public static string PickRandomBotName()
        {
            if (_botNames == null || _botNames.Length == 0) Reload();
            return _botNames[UnityEngine.Random.Range(0, _botNames.Length)];
        }

        public static string[] GetAllBotNames()
        {
            if (_botNames == null || _botNames.Length == 0) Reload();
            return _botNames;
        }

        public static RankTierConfig GetRankForTrophies(int trophies)
        {
            var ranks = Data.ranks;
            if (ranks == null || ranks.Length == 0) return null;
            int clamped = Mathf.Max(0, trophies);
            RankTierConfig chosen = ranks[0];
            for (int i = 0; i < ranks.Length; i++)
            {
                if (clamped >= ranks[i].minTrophies)
                    chosen = ranks[i];
                else
                    break;
            }
            return chosen;
        }

        public static RankTierConfig GetRankById(string rankId)
        {
            if (_rankById == null) Reload();
            if (!string.IsNullOrEmpty(rankId) && _rankById.TryGetValue(rankId, out var r))
                return r;
            return Data.ranks != null && Data.ranks.Length > 0 ? Data.ranks[0] : null;
        }

        public static int GetMajorTierFloor(int peakTrophies)
        {
            if (!Data.majorTierTrophyFloorEnabled) return 0;
            int floor = 0;
            for (int i = 0; i < MajorTierFloors.Length; i++)
            {
                if (peakTrophies >= MajorTierFloors[i]) floor = MajorTierFloors[i];
                else break;
            }
            return floor;
        }

        public static TrophyMilestoneConfig GetMilestoneById(string milestoneId)
        {
            if (_milestoneById == null) Reload();
            return !string.IsNullOrEmpty(milestoneId) && _milestoneById.TryGetValue(milestoneId, out var m) ? m : null;
        }

        /// <summary>Returns the first milestone with requiredTrophy &gt; peakTrophies, or null when maxed (&gt;= 110,000).</summary>
        public static TrophyMilestoneConfig GetNextMilestone(int peakTrophies, out int prevRequiredTrophy)
        {
            prevRequiredTrophy = 0;
            var list = Data.milestones;
            if (list == null) return null;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].requiredTrophy > peakTrophies)
                    return list[i];
                prevRequiredTrophy = list[i].requiredTrophy;
            }
            return null;
        }

        public static TrophyMilestoneConfig GetMilestoneForCharacterUnlock(string charId)
        {
            var list = Data.milestones;
            if (list == null || string.IsNullOrEmpty(charId)) return null;
            for (int i = 0; i < list.Length; i++)
                if (list[i].rewardType == "UnlockCharacter" && list[i].rewardId == charId)
                    return list[i];
            return null;
        }

        public static CharacterGrowthConfig GetCharacter(string charId)
        {
            if (_charById == null) Reload();
            if (!string.IsNullOrEmpty(charId) && _charById.TryGetValue(charId, out var c))
                return c;
            return Data.characters != null && Data.characters.Length > 0 ? Data.characters[0] : null;
        }

        public static int GetCharacterSkinIndex(string charId)
        {
            if (_charSkinIndexById == null) Reload();
            if (!string.IsNullOrEmpty(charId) && _charSkinIndexById.TryGetValue(charId, out int idx))
                return idx;
            return 0;
        }

        public static ChestConfig GetChest(string chestId)
        {
            if (_chestById == null) Reload();
            if (!string.IsNullOrEmpty(chestId) && _chestById.TryGetValue(chestId, out var c))
                return c;
            return Data.chests != null && Data.chests.Length > 0 ? Data.chests[0] : null;
        }

        public static DdaRuleConfig GetDdaRule(int loseStreak, int playerTrophies)
        {
            var rules = Data.ddaRules;
            if (rules == null || rules.Length == 0 || loseStreak < Data.loseStreakDdaStart)
                return new DdaRuleConfig { ruleId = "DDA_0", minLoseStreak = 0, tierOffset = 0, statLvOffset = 0, maxTrophyExclusive = -1 };

            DdaRuleConfig best = rules[0];
            for (int i = 0; i < rules.Length; i++)
            {
                var r = rules[i];
                if (loseStreak < r.minLoseStreak) continue;
                if (r.maxTrophyExclusive > 0 && playerTrophies >= r.maxTrophyExclusive) continue;
                best = r;
            }
            return best;
        }

        public static int GetOverflowCoinPerShard(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return Data.overflowCoinCommon;
                case ItemRarity.Rare: return Data.overflowCoinRare;
                case ItemRarity.Epic: return Data.overflowCoinEpic;
                case ItemRarity.Legendary: return Data.overflowCoinLegend;
                case ItemRarity.Mythical: return Data.overflowCoinMythical;
                default: return Data.overflowCoinCommon;
            }
        }

        public static int GetDuplicateUnlockShards(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: return 15;
                case ItemRarity.Epic: return 25;
                case ItemRarity.Legendary: return 40;
                case ItemRarity.Mythical: return 60;
                default: return 10;
            }
        }

        public static void GetDailyShopShardPricing(ItemRarity rarity, out int qty, out int gemCost)
        {
            switch (rarity)
            {
                case ItemRarity.Rare: qty = 5; gemCost = 40; break;
                case ItemRarity.Epic: qty = 3; gemCost = 60; break;
                case ItemRarity.Legendary: qty = 2; gemCost = 100; break;
                default: qty = 5; gemCost = 20; break;
            }
        }

        /// <summary>
        /// Opponent 3D skin pool by major tier:
        /// R00~R03 (major 0~1): Common + Rare
        /// R04~R09 (major 2~3): Common + Rare + Epic
        /// R10+    (major 4+):  All 18 live characters (adds Legendary + Mythical)
        /// </summary>
        public static int PickOpponentSkinIndex(int majorTierIndex)
        {
            var chars = Data.characters;
            if (chars == null || chars.Length == 0) return 1;
            var candidates = new List<string>(18);
            for (int i = 0; i < chars.Length; i++)
            {
                var r = chars[i].RarityEnum;
                bool ok = majorTierIndex <= 1
                    ? (r == ItemRarity.Common || r == ItemRarity.Rare)
                    : (majorTierIndex <= 3
                        ? (r == ItemRarity.Common || r == ItemRarity.Rare || r == ItemRarity.Epic)
                        : true);
                if (ok) candidates.Add(chars[i].id);
            }
            if (candidates.Count == 0) return 1;
            string picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            return GetCharacterSkinIndex(picked);
        }

        public static int ComputeWinStreakBonus(int baseWinTrophy, int resultingWinStreak)
        {
            if (resultingWinStreak < Data.streakMinCount) return 0;
            int step = resultingWinStreak - Data.streakMinCount + 1;
            int floorBonus = Mathf.Min(2, step);
            float ratio = Mathf.Min(Data.streakBonusMaxRatio, step * Data.streakBonusRatio);
            int ratioBonus = (int)Math.Round(baseWinTrophy * ratio, MidpointRounding.AwayFromZero);
            return Mathf.Max(floorBonus, ratioBonus);
        }

        public static int ComputeWinTotalTrophy(RankTierConfig rank, int currentWinStreakBeforeMatch)
        {
            if (rank == null) return Data.baseWinTrophy;
            int baseWin = rank.trophyMultiplier * Data.baseWinTrophy;
            int nextStreak = currentWinStreakBeforeMatch + 1;
            return baseWin + ComputeWinStreakBonus(baseWin, nextStreak);
        }

        public static int ComputeLoseTrophyAmount(RankTierConfig rank, int currentTrophies)
        {
            if (rank == null || currentTrophies < Data.newbieProtectTrophy) return 0;
            if (rank.rankId == "R21")
                return (int)Math.Round(rank.trophyMultiplier * Data.baseLoseTrophy * Data.r21LosePenaltyFactor, MidpointRounding.AwayFromZero);
            return rank.trophyMultiplier * Data.baseLoseTrophy;
        }
    }
}
