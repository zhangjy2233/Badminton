using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    public enum ChestSlotState
    {
        Empty = 0,
        Waiting = 1,
        Counting = 2,
        Ready = 3
    }

    [Serializable]
    public class CharacterProgressEntry
    {
        public string id;
        public bool unlocked;
        public int level = 1; // 1..5
        public int shards = 0;
    }

    [Serializable]
    public class TimedChestSlot
    {
        public int slotIndex;
        public string chestId = "";
        public string rankId = "";
        public int state; // Cast to ChestSlotState
        public long unlockEndUnixSec;

        public ChestSlotState StateEnum
        {
            get => (ChestSlotState)state;
            set => state = (int)value;
        }
    }

    [Serializable]
    public class PendingChestEntry
    {
        public string source = ""; // "rank_up" | "shop"
        public string chestId = "";
        public string rankId = "";
        public string milestoneId = "";
    }

    [Serializable]
    public class PendingPromotionEntry
    {
        public string milestoneId = "";
        public string fromRankId = "";
        public string toRankId = "";
        public string rewardType = "";
        public string rewardId = "";
        public int rewardQty = 0;
        public bool convertedDuplicateCharacter = false;
        public int convertedShards = 0;
    }

    [Serializable]
    public class DailyShardOffer
    {
        public string charId = "";
        public int qty = 0;
        public int gemCost = 0;
        public bool purchased = false;
    }

    [Serializable]
    public class InProgressMatchData
    {
        public bool active = false;
        public string rankId = "";
        public string arenaId = "";
        public int entryFee = 0;
        public bool isFreeFallback = false;
        public int startTrophies = 0;
        public int botTier = 0;
        public int botStatLv = 0;
        public long startedUnixSec = 0;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int saveVersion = 1;
        public const int Phase1SaveVersion = 3;

        // Infinite stage progression (legacy, retained for compatibility with GadgetChecks)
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

        // === Phase 1 Core Rank & Trophy Road Fields (saveVersion = 3) ===
        public int trophies = 0;
        public int peakTrophies = 0;
        public int loseStreak = 0;
        public string equippedCharacterId = "character_lucas";
        public List<string> grantedMilestoneIds = new List<string>();
        public List<PendingChestEntry> pendingOpenChests = new List<PendingChestEntry>();
        public List<PendingPromotionEntry> pendingPromotions = new List<PendingPromotionEntry>();
        public long maxSeenUnixSec = 0;
        public InProgressMatchData inProgressMatch = new InProgressMatchData();
        public List<CharacterProgressEntry> characterProgress = new List<CharacterProgressEntry>();
        public List<TimedChestSlot> chestSlots = new List<TimedChestSlot>();
        public string dailyShopDateKey = "";
        public List<DailyShardOffer> dailyShardOffers = new List<DailyShardOffer>();

        // === Phase 2/3 Reserved Fields ===
        public int totalRewardedAdsWatched = 0;
        public bool skillModeEnabled = false;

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
            if (TutorialCheck.Enabled)
            {
                _cached = CreateFreshPhase1Save();
                return;
            }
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

            // Phase 1 pure fresh save rule: saveVersion < 3 or missing => clean Phase 1 initialization
            if (_cached == null || _cached.saveVersion < PlayerSaveData.Phase1SaveVersion)
            {
                _cached = CreateFreshPhase1Save();
            }
            else
            {
                EnsurePhase1FieldsIntegrity(_cached);
            }
        }

        public static PlayerSaveData CreateFreshPhase1Save()
        {
            var cfg = RankConfigDatabase.Data;
            var d = new PlayerSaveData
            {
                saveVersion = PlayerSaveData.Phase1SaveVersion,
                coins = cfg.initialCoins,
                gems = cfg.initialGems,
                trophies = 0,
                peakTrophies = 0,
                winStreak = 0,
                bestWinStreak = 0,
                loseStreak = 0,
                totalMatchesPlayed = 0,
                totalMatchesWon = 0,
                equippedCharacterId = "character_lucas",
                equippedSkinIndex = RankConfigDatabase.GetCharacterSkinIndex("character_lucas"),
                unlockedSkinIndices = new List<int>
                {
                    RankConfigDatabase.GetCharacterSkinIndex("character_lucas"),
                    RankConfigDatabase.GetCharacterSkinIndex("character_eleanor")
                },
                equippedRacketId = "racket_classic",
                equippedHeadId = "",
                equippedBackId = "",
                equippedTopId = "top_official_blue",
                equippedBottomId = "short_blue",
                equippedShoesId = "",
                equippedStringsId = "",
                equippedDrinkId = "",
                audioSettingsSet = true
            };
            EnsurePhase1FieldsIntegrity(d);
            return d;
        }

        public static void EnsurePhase1FieldsIntegrity(PlayerSaveData d)
        {
            if (d == null) return;
            if (d.currentStage < 1) d.currentStage = 1;
            if (d.trophies < 0) d.trophies = 0;
            if (d.peakTrophies < d.trophies) d.peakTrophies = d.trophies;
            if (d.loseStreak < 0) d.loseStreak = 0;
            if (d.winStreak < 0) d.winStreak = 0;
            if (d.coins < 0) d.coins = 0;
            if (d.gems < 0) d.gems = 0;

            if (d.grantedMilestoneIds == null) d.grantedMilestoneIds = new List<string>();
            if (d.pendingOpenChests == null) d.pendingOpenChests = new List<PendingChestEntry>();
            if (d.pendingPromotions == null) d.pendingPromotions = new List<PendingPromotionEntry>();
            if (d.inProgressMatch == null) d.inProgressMatch = new InProgressMatchData();
            if (d.dailyShardOffers == null) d.dailyShardOffers = new List<DailyShardOffer>();
            if (d.characterProgress == null) d.characterProgress = new List<CharacterProgressEntry>();
            if (d.chestSlots == null) d.chestSlots = new List<TimedChestSlot>();

            // Ensure all 18 Phase 1 characters exist in characterProgress
            var chars = RankConfigDatabase.Data.characters;
            if (chars != null)
            {
                for (int i = 0; i < chars.Length; i++)
                {
                    var c = chars[i];
                    var entry = d.characterProgress.Find(x => x != null && x.id == c.id);
                    if (entry == null)
                    {
                        bool defaultUnlocked = c.id == "character_lucas" || c.id == "character_eleanor";
                        d.characterProgress.Add(new CharacterProgressEntry
                        {
                            id = c.id,
                            unlocked = defaultUnlocked,
                            level = 1,
                            shards = 0
                        });
                    }
                    else
                    {
                        entry.level = Mathf.Clamp(entry.level, 1, 5);
                        if (entry.shards < 0) entry.shards = 0;
                    }
                }
            }

            if (string.IsNullOrEmpty(d.equippedCharacterId))
                d.equippedCharacterId = "character_lucas";
            var eqEntry = d.characterProgress.Find(x => x != null && x.id == d.equippedCharacterId && x.unlocked);
            if (eqEntry == null)
            {
                d.equippedCharacterId = "character_lucas";
                var lucas = d.characterProgress.Find(x => x != null && x.id == "character_lucas");
                if (lucas != null) lucas.unlocked = true;
            }
            d.equippedSkinIndex = RankConfigDatabase.GetCharacterSkinIndex(d.equippedCharacterId);

            // Ensure exactly 4 timed chest slots (slotIndex 0..3)
            int maxSlots = Mathf.Max(4, RankConfigDatabase.Data.chestSlotsMax);
            while (d.chestSlots.Count < maxSlots)
            {
                d.chestSlots.Add(new TimedChestSlot
                {
                    slotIndex = d.chestSlots.Count,
                    chestId = "",
                    rankId = "",
                    state = (int)ChestSlotState.Empty,
                    unlockEndUnixSec = 0
                });
            }
            if (d.chestSlots.Count > maxSlots)
                d.chestSlots.RemoveRange(maxSlots, d.chestSlots.Count - maxSlots);
            for (int i = 0; i < d.chestSlots.Count; i++)
            {
                if (d.chestSlots[i] == null) d.chestSlots[i] = new TimedChestSlot();
                d.chestSlots[i].slotIndex = i;
            }

            // Phase 1 disables legacy gadgets/clothing slots on active loadout
            d.equippedShoesId = "";
            d.equippedStringsId = "";
            d.equippedDrinkId = "";
            d.equippedRacketId = "racket_classic";
            d.equippedHeadId = "";
            d.equippedBackId = "";
            d.equippedTopId = "top_official_blue";
            d.equippedBottomId = "short_blue";

            if (!d.audioSettingsSet)
            {
                d.musicMuted = d.soundMuted;
                d.audioSettingsSet = true;
            }
            if (d.unlockedSkinIndices == null) d.unlockedSkinIndices = new List<int>();
            if (d.unlockedRacketIds == null) d.unlockedRacketIds = new List<string> { "racket_classic" };
            if (d.unlockedHeadIds == null) d.unlockedHeadIds = new List<string>();
            if (d.unlockedBackIds == null) d.unlockedBackIds = new List<string>();
            if (d.gadgetCards == null) d.gadgetCards = new List<GadgetCard>();

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (now > d.maxSeenUnixSec) d.maxSeenUnixSec = now;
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
            _cached = CreateFreshPhase1Save();
            if (BattleAudioManager.Current) BattleAudioManager.Current.UpdateMute();
            Save();
        }

        public static CharacterProgressEntry GetCharacterProgress(string charId)
        {
            var d = Data;
            if (d.characterProgress == null) EnsurePhase1FieldsIntegrity(d);
            return d.characterProgress.Find(x => x != null && x.id == charId);
        }

        public static void AddGems(int amount)
        {
            if (amount == 0) return;
            Data.gems = Mathf.Max(0, Data.gems + amount);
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
