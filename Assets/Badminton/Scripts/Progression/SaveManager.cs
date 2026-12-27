using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    [Serializable]
    public class PlayerSaveData
    {
        public int saveVersion = 1;

        // Infinite stage progression
        public int currentStage = 1;
        public int highestStageCleared = 0;

        // Currencies & streak
        public int coins = 120;
        public int gems = 0;
        public int winStreak = 0;
        public int bestWinStreak = 0;
        public int totalMatchesPlayed = 0;
        public int totalMatchesWon = 0;

        // 4 core stats (0..25)
        public int agilityLevel = 0;
        public int enduranceLevel = 0;
        public int powerLevel = 0;
        public int techniqueLevel = 0;

        // Character skin ownership & selection
        public int equippedSkinIndex = 0;
        public List<int> unlockedSkinIndices = new List<int> { 0, 1, 2, 3 };

        // Top (T-Shirt) & Bottom (Shorts) clothing customization
        public string equippedTopId = "top_official_blue";
        public string equippedBottomId = "short_blue";
        public List<string> unlockedTopIds = new List<string> { "top_official_blue" };
        public List<string> unlockedBottomIds = new List<string> { "short_blue" };

        // Gadget loadout (34 official Gadgets)
        public string equippedShoesId = "";
        public string equippedStringsId = "";
        public string equippedDrinkId = "";
        public int gadgetLevel = 5;

        // Reserved slots for P2 3D Rackets / Back / Head bundles
        public string equippedRacketId = "default";
        public string equippedBackId = "";
        public string equippedHeadId = "";

        // Settings & FTUE flags
        public bool soundMuted = false;
        public bool ftueBattleDone = false;
        public bool ftueUpgradeDone = false;

        public PlayerStatsProfile ToStatsProfile()
        {
            return new PlayerStatsProfile(agilityLevel, enduranceLevel, powerLevel, techniqueLevel);
        }

        public GadgetLoadout ToGadgetLoadout()
        {
            return new GadgetLoadout
            {
                shoesId = equippedShoesId ?? "",
                stringsId = equippedStringsId ?? "",
                drinkId = equippedDrinkId ?? "",
                level = Mathf.Clamp(gadgetLevel <= 0 ? 5 : gadgetLevel, 1, 13)
            };
        }

        public int GetStatLevel(int statIndex)
        {
            switch (statIndex)
            {
                case 0: return agilityLevel;
                case 1: return enduranceLevel;
                case 2: return powerLevel;
                case 3: return techniqueLevel;
                default: return 0;
            }
        }

        public void SetStatLevel(int statIndex, int level)
        {
            int clamped = Mathf.Clamp(level, 0, PlayerStatsProfile.MaxUpgradableLevel);
            switch (statIndex)
            {
                case 0: agilityLevel = clamped; break;
                case 1: enduranceLevel = clamped; break;
                case 2: powerLevel = clamped; break;
                case 3: techniqueLevel = clamped; break;
            }
        }

        public bool IsSkinUnlocked(int index)
        {
            return unlockedSkinIndices != null && unlockedSkinIndices.Contains(index);
        }

        public bool UnlockSkin(int index)
        {
            if (unlockedSkinIndices == null) unlockedSkinIndices = new List<int>();
            if (unlockedSkinIndices.Contains(index)) return false;
            unlockedSkinIndices.Add(index);
            return true;
        }

        public bool IsTopUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id == "top_official_blue") return true;
            return unlockedTopIds != null && unlockedTopIds.Contains(id);
        }

        public bool IsBottomUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id == "short_blue") return true;
            return unlockedBottomIds != null && unlockedBottomIds.Contains(id);
        }
    }

    public struct MatchRewardResult
    {
        public bool won;
        public int stageNumber;
        public bool isBossStage;
        public int baseCoins;
        public int streakBonusCoins;
        public int goldenShuttleCoins;
        public int totalCoinsEarned;
        public int newWinStreak;
        public int unlockedSkinIndex; // -1 if none
        public bool advancedStage;
    }

    /// <summary>
    /// Persistent PlayerPrefs JSON save manager (WebGL / Douyin Mini-Game safe).
    /// Manages coins, infinite stage progression, 4-stat upgrades, skin unlocks, and equipment slots.
    /// </summary>
    public static class SaveManager
    {
        private const string SaveKey = "SMASH_BADMINTON_DOUYIN_SAVE_V1";
        private static PlayerSaveData _cached;

        public static event Action OnSaveChanged;

        public static PlayerSaveData Data
        {
            get
            {
                if (_cached == null) Load();
                return _cached;
            }
        }

        public static void Load()
        {
            string raw = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    _cached = JsonUtility.FromJson<PlayerSaveData>(raw);
                }
                catch
                {
                    _cached = null;
                }
            }

            if (_cached == null)
            {
                _cached = new PlayerSaveData();
            }

            if (_cached.currentStage < 1) _cached.currentStage = 1;
            if (_cached.unlockedSkinIndices == null || _cached.unlockedSkinIndices.Count == 0)
                _cached.unlockedSkinIndices = new List<int> { 0, 1, 2, 3 };
        }

        public static void Save()
        {
            if (_cached == null) return;
            string json = JsonUtility.ToJson(_cached);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
            OnSaveChanged?.Invoke();
        }

        public static void ResetSave()
        {
            _cached = new PlayerSaveData();
            Save();
        }

        public static int GetStatUpgradeCost(int currentLevel)
        {
            if (currentLevel >= PlayerStatsProfile.MaxUpgradableLevel) return -1;
            // Smooth arcade curve: Lv0=40, Lv1=69, Lv5=265, Lv10=690, Lv15=1315, Lv20=2140, Lv24=2944
            return 40 + currentLevel * 25 + currentLevel * currentLevel * 4;
        }

        public static bool CanUpgradeStat(int statIndex)
        {
            int lv = Data.GetStatLevel(statIndex);
            int cost = GetStatUpgradeCost(lv);
            return cost > 0 && Data.coins >= cost;
        }

        public static bool TryUpgradeStat(int statIndex)
        {
            int lv = Data.GetStatLevel(statIndex);
            int cost = GetStatUpgradeCost(lv);
            if (cost <= 0 || Data.coins < cost) return false;

            Data.coins -= cost;
            Data.SetStatLevel(statIndex, lv + 1);
            Save();
            return true;
        }

        public static int GetSkinUnlockCost(int skinIndex)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            if (skinIndex < 0 || skinIndex >= skins.Length) return 0;
            switch (skins[skinIndex].rarity)
            {
                case ItemRarity.Common: return 0;
                case ItemRarity.Rare: return 400;
                case ItemRarity.Epic: return 1200;
                case ItemRarity.Legendary: return 2500;
                default: return 0;
            }
        }

        public static bool TryBuyOrEquipSkin(int skinIndex)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            if (skinIndex < 0 || skinIndex >= skins.Length) return false;

            if (!Data.IsSkinUnlocked(skinIndex))
            {
                int cost = GetSkinUnlockCost(skinIndex);
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                Data.UnlockSkin(skinIndex);
            }

            Data.equippedSkinIndex = skinIndex;
            Save();
            return true;
        }

        public static bool TryBuyOrEquipTop(string topId, int cost)
        {
            if (string.IsNullOrEmpty(topId)) return false;
            if (!Data.IsTopUnlocked(topId))
            {
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                if (Data.unlockedTopIds == null) Data.unlockedTopIds = new List<string>();
                if (!Data.unlockedTopIds.Contains(topId)) Data.unlockedTopIds.Add(topId);
            }
            Data.equippedTopId = topId;
            Save();
            return true;
        }

        public static bool TryBuyOrEquipBottom(string bottomId, int cost)
        {
            if (string.IsNullOrEmpty(bottomId)) return false;
            if (!Data.IsBottomUnlocked(bottomId))
            {
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                if (Data.unlockedBottomIds == null) Data.unlockedBottomIds = new List<string>();
                if (!Data.unlockedBottomIds.Contains(bottomId)) Data.unlockedBottomIds.Add(bottomId);
            }
            Data.equippedBottomId = bottomId;
            Save();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            Save();
        }

        public static MatchRewardResult RecordMatchResult(bool won, StageConfig stage, int goldenBonusCoins, float coinBonusPercent)
        {
            PlayerSaveData d = Data;
            d.totalMatchesPlayed++;

            MatchRewardResult res = new MatchRewardResult
            {
                won = won,
                stageNumber = stage.stageNumber,
                isBossStage = stage.isBossStage,
                unlockedSkinIndex = -1
            };

            if (won)
            {
                d.totalMatchesWon++;
                d.winStreak++;
                if (d.winStreak > d.bestWinStreak) d.bestWinStreak = d.winStreak;

                res.baseCoins = stage.winCoins;
                res.streakBonusCoins = Mathf.Min(d.winStreak - 1, 5) * Mathf.RoundToInt(stage.winCoins * 0.12f);
                res.goldenShuttleCoins = goldenBonusCoins;

                int rawTotal = res.baseCoins + res.streakBonusCoins + res.goldenShuttleCoins;
                if (coinBonusPercent > 0.01f)
                    rawTotal = Mathf.RoundToInt(rawTotal * (1f + coinBonusPercent / 100f));

                res.totalCoinsEarned = rawTotal;
                res.newWinStreak = d.winStreak;
                d.coins += rawTotal;

                if (stage.stageNumber > d.highestStageCleared)
                    d.highestStageCleared = stage.stageNumber;

                if (stage.stageNumber == d.currentStage)
                {
                    d.currentStage++;
                    res.advancedStage = true;
                }

                // Boss milestone free skin reward
                if (stage.rewardSkinIndex >= 0 && d.UnlockSkin(stage.rewardSkinIndex))
                {
                    res.unlockedSkinIndex = stage.rewardSkinIndex;
                }
            }
            else
            {
                d.winStreak = 0;
                // Consolation coins on defeat so players always feel progress toward next upgrade!
                res.baseCoins = Mathf.Max(15, Mathf.RoundToInt(stage.winCoins * 0.30f));
                res.goldenShuttleCoins = goldenBonusCoins;
                res.totalCoinsEarned = res.baseCoins + res.goldenShuttleCoins;
                res.newWinStreak = 0;
                d.coins += res.totalCoinsEarned;
            }

            Save();
            return res;
        }
    }
}
