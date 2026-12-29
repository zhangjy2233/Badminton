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
        public int skillPoints;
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

        // Version 1 used gadgetLevel for all three slots.
        public string equippedShoesId = "";
        public string equippedStringsId = "";
        public string equippedDrinkId = "";
        public int gadgetLevel = 5;
        public bool gadgetAccess;
        public List<GadgetCard> gadgetCards = new List<GadgetCard>();

        // Visible 3D Gear slots (Racket -> Strings, Back -> Shoes, Head -> Drinks)
        public string equippedRacketId = "racket_classic";
        public string equippedBackId = "";
        public string equippedHeadId = "";
        public List<string> unlockedRacketIds = new List<string> { "racket_classic" };
        public List<string> unlockedBackIds = new List<string>();
        public List<string> unlockedHeadIds = new List<string>();

        // Settings & FTUE flags
        public bool soundMuted = false;
        public bool musicMuted;
        public bool audioSettingsSet;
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
                level = 1,
                shoesLevel = GadgetProgress.Find(this,equippedShoesId)?.level ?? 0,
                stringsLevel = GadgetProgress.Find(this,equippedStringsId)?.level ?? 0,
                drinkLevel = GadgetProgress.Find(this,equippedDrinkId)?.level ?? 0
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

        public bool IsRacketUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id == "racket_classic") return true;
            return unlockedRacketIds != null && unlockedRacketIds.Contains(id);
        }

        public bool IsHeadUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return true; // Empty = Unequipped
            return unlockedHeadIds != null && unlockedHeadIds.Contains(id);
        }

        public bool IsBackUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return true; // Empty = Unequipped
            return unlockedBackIds != null && unlockedBackIds.Contains(id);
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
        public string cardReward;
        public GadgetProgress.BagResult bag;
        public int coinBonus, skillPoints;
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
#if BADMINTON_TUTORIAL_TEST
            if (TutorialCheck.Enabled) { _cached = new PlayerSaveData(); return; }
#endif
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

            bool existing = _cached != null;
            if (_cached == null)
            {
                _cached = new PlayerSaveData();
            }

            if (_cached.currentStage < 1) _cached.currentStage = 1;
            if (_cached.unlockedSkinIndices == null || _cached.unlockedSkinIndices.Count == 0)
                _cached.unlockedSkinIndices = new List<int> { 0, 1, 2, 3 };
            if (string.IsNullOrEmpty(_cached.equippedRacketId) || _cached.equippedRacketId == "default")
                _cached.equippedRacketId = "racket_classic";
            if (_cached.unlockedRacketIds == null) _cached.unlockedRacketIds = new List<string>();
            if (!_cached.unlockedRacketIds.Contains("racket_classic")) _cached.unlockedRacketIds.Add("racket_classic");
            if (_cached.unlockedHeadIds == null) _cached.unlockedHeadIds = new List<string>();
            if (_cached.unlockedBackIds == null) _cached.unlockedBackIds = new List<string>();
            if (!_cached.audioSettingsSet)
            {
                _cached.musicMuted = _cached.soundMuted;
                _cached.audioSettingsSet = true;
            }
            GadgetProgress.Initialize(_cached, existing);
            _cached.skillPoints=Mathf.Max(0,_cached.skillPoints);
        }

        public static void Save()
        {
            if (_cached == null) return;
#if BADMINTON_TUTORIAL_TEST
            if (TutorialCheck.Enabled) { OnSaveChanged?.Invoke(); return; }
#endif
            string json = JsonUtility.ToJson(_cached);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
            OnSaveChanged?.Invoke();
        }

        public static void ResetSave()
        {
            _cached = new PlayerSaveData();
            _cached.audioSettingsSet=true;
            GadgetProgress.Initialize(_cached, false);
            if(BattleAudioManager.Current) BattleAudioManager.Current.UpdateMute();
            Save();
        }

        // SmashStatUpgrade.priceValue for target levels 1..25, currencyName = 6.
        static int[] SkillCosts => GadgetDatabase.Instance.skillCosts;
        public static int GetStatUpgradeCost(int level) => level<0 || level>=SkillCosts.Length ? -1 : SkillCosts[level];
        public static bool CanUpgradeStat(int statIndex)
        {
            int cost=GetStatUpgradeCost(Data.GetStatLevel(statIndex));
            return statIndex>=0 && statIndex<4 && cost>0 && Data.skillPoints>=cost;
        }

        public static bool SpendSkillPoints(PlayerSaveData data,int statIndex)
        {
            if(data==null || statIndex<0 || statIndex>3) return false;
            int level=data.GetStatLevel(statIndex);
            int cost=GetStatUpgradeCost(level);
            if(cost<=0 || data.skillPoints<cost)return false;
            data.skillPoints-=cost;
            data.SetStatLevel(statIndex,level+1);
            data.ftueUpgradeDone=true;
            return true;
        }

        public static bool TryUpgradeStat(int statIndex)
        {
            if(!SpendSkillPoints(Data,statIndex))return false;
            Save();
            return true;
        }

        // Local stage rewards use the original small / medium skill box contents.
        public static int SkillBox(bool boss,float roll)
        {
            var box=GadgetDatabase.Instance.skillBoxes[boss?1:0];
            return box.basePoints+(roll<box.chance ? box.extra : 0);
        }

        public static int GetSkinUnlockCost(int skinIndex)
        {
            var skins = CharacterSkinCatalog.LocalSkins;
            if (skinIndex < 0 || skinIndex >= skins.Length) return 0;
            switch (skins[skinIndex].rarity)
            {
                case ItemRarity.Common: return 0;
                case ItemRarity.Rare: return 400;
                case ItemRarity.SuperRare: return 800;
                case ItemRarity.Epic: return 1200;
                case ItemRarity.Legendary: return 2500;
                case ItemRarity.Mythical: return 4000;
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

        public static bool TryBuyOrEquipRacket(string racketId, int cost, string linkedGadgetId)
        {
            if (string.IsNullOrEmpty(racketId)) return false;
            if (!Data.IsRacketUnlocked(racketId))
            {
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                if (Data.unlockedRacketIds == null) Data.unlockedRacketIds = new List<string>();
                if (!Data.unlockedRacketIds.Contains(racketId)) Data.unlockedRacketIds.Add(racketId);
            }
            Data.equippedRacketId = racketId;
            Save();
            return true;
        }

        public static bool TryBuyOrEquipHead(string headId, int cost, string linkedGadgetId)
        {
            if (string.IsNullOrEmpty(headId))
            {
                Data.equippedHeadId = "";
                Save();
                return true;
            }
            if (!Data.IsHeadUnlocked(headId))
            {
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                if (Data.unlockedHeadIds == null) Data.unlockedHeadIds = new List<string>();
                if (!Data.unlockedHeadIds.Contains(headId)) Data.unlockedHeadIds.Add(headId);
            }
            Data.equippedHeadId = headId;
            Save();
            return true;
        }

        public static bool TryBuyOrEquipBack(string backId, int cost, string linkedGadgetId)
        {
            if (string.IsNullOrEmpty(backId))
            {
                Data.equippedBackId = "";
                Save();
                return true;
            }
            if (!Data.IsBackUnlocked(backId))
            {
                if (Data.coins < cost) return false;
                Data.coins -= cost;
                if (Data.unlockedBackIds == null) Data.unlockedBackIds = new List<string>();
                if (!Data.unlockedBackIds.Contains(backId)) Data.unlockedBackIds.Add(backId);
            }
            Data.equippedBackId = backId;
            Save();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            Save();
        }

        public static int GetUnlockedClothingCount()
        {
            int count = 0;
            if (Data.unlockedTopIds != null) count += Data.unlockedTopIds.Count;
            if (Data.unlockedBottomIds != null) count += Data.unlockedBottomIds.Count;
            return Mathf.Max(2, count); // Includes the 2 free default items
        }

        /// <summary>
        /// Douyin Mini-Game Collection Bonus: every purchased/collected outfit beyond the 2 free defaults
        /// grants +1% permanent match settlement coins (up to +46% when all 48 outfits are collected!).
        /// </summary>
        public static float GetClothingCollectionBonusPercent()
        {
            return Mathf.Max(0, GetUnlockedClothingCount() - 2);
        }

        public static MatchRewardResult RecordMatchResult(bool won, StageConfig stage, int goldenBonusCoins, float coinBonusPercent)
        {
            float totalCoinBonusPercent = Mathf.Max(0f, coinBonusPercent) + GetClothingCollectionBonusPercent();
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
                if (totalCoinBonusPercent > 0.01f)
                    rawTotal = Mathf.RoundToInt(rawTotal * (1f + totalCoinBonusPercent / 100f));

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

            if (!won && totalCoinBonusPercent>0)
            {
                int bonus=Mathf.RoundToInt(res.totalCoinsEarned * totalCoinBonusPercent / 100f);
                res.totalCoinsEarned+=bonus;
                d.coins+=bonus;
            }
            if(won || d.totalMatchesPlayed==1)
            {
                res.skillPoints=SkillBox(stage.isBossStage,UnityEngine.Random.value);
                d.skillPoints+=res.skillPoints;
            }
            res.coinBonus=res.totalCoinsEarned-res.baseCoins-res.streakBonusCoins-res.goldenShuttleCoins;
            if(won)
            {
                res.cardReward=GadgetProgress.Reward(d,out res.bag);
                if(res.bag!=null) res.totalCoinsEarned+=res.bag.coins;
            }
            Save();
            return res;
        }
    }
}
