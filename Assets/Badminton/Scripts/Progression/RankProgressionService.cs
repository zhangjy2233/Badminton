using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    public struct RankMatchSetup
    {
        public RankTierConfig rank;
        public bool isFreeFallback;
        public int entryFee;
        public int startTrophies;
        public int playerExpectedWinTrophy;
        public int playerWinCoinsPreview;

        public string opponentName;
        public int opponentTrophies;
        public int opponentSkinIndex;
        public BotTier botTier;
        public PlayerStatsProfile botStats;
        public int botAvgStatLv;
        public int loseStreakAtStart;
        public string ddaRuleId;
    }

    public class RankMatchSettlement
    {
        public bool won;
        public bool isAbandon;
        public bool isFreeFallback;
        public int trophiesBefore;
        public int trophiesAfter;
        public int trophyDelta;
        public bool floorProtected;
        public bool newbieProtected;
        public int coinsEarned;
        public int newWinStreak;
        public int streakBonusTrophy;
        public string droppedChestId = "";
        public int droppedSlotIndex = -1;
        public bool chestSlotsWereFull;
        public string fromRankId = "";
        public string toRankId = "";
        public List<PendingPromotionEntry> newPromotions = new List<PendingPromotionEntry>();
    }

    public class ChestShardRevealItem
    {
        public string charId;
        public string chineseName;
        public ItemRarity rarity;
        public int totalRolledShards;
        public int grantedShards;
        public int overflowShards;
        public int overflowCoins;
        public bool wasUnlockedBefore;
        public int shardsBefore;
        public int shardsAfter;
        public int nextThreshold;
        public bool isMaxed;
        public bool becameActionable; // Can unlock or upgrade now
    }

    public class ChestOpenResult
    {
        public string chestId;
        public string displayName;
        public string openMethod;
        public int baseCoins;
        public int overflowCoinsTotal;
        public int totalCoins => baseCoins + overflowCoinsTotal;
        public List<ChestShardRevealItem> shardStacks = new List<ChestShardRevealItem>();
        public string actionableCharId; // First character made unlockable/upgradable by this chest
    }

    /// <summary>
    /// Complete Phase 1 business logic: Rank/Trophy Gate, Matchmaking &amp; DDA, 0.8s Lock &amp; Abandon Loss,
    /// 4-Slot Timed Chests, 70/30 Non-Duplicate Shard Chest Opening with Max-Level Coin Overflow,
    /// Character Shard Unlock/Upgrade, and Phase 1 Shop.
    /// </summary>
    public static class RankProgressionService
    {
        // ==================== Time & Anti-Rollback ====================

        public static long GetSafeNowUnixSec()
        {
            long sys = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var d = SaveManager.Data;
            if (sys > d.maxSeenUnixSec)
                d.maxSeenUnixSec = sys;
            return d.maxSeenUnixSec;
        }

        public static string GetSafeLocalDateKey()
        {
            long safeUnix = GetSafeNowUnixSec();
            DateTime localDt = DateTimeOffset.FromUnixTimeSeconds(safeUnix).ToLocalTime().DateTime;
            return localDt.ToString("yyyyMMdd");
        }

        // ==================== Player Character & Stats ====================

        public static CharacterGrowthConfig GetEquippedCharacterConfig()
        {
            return RankConfigDatabase.GetCharacter(SaveManager.Data.equippedCharacterId);
        }

        public static CharacterProgressEntry GetEquippedCharacterProgress()
        {
            var entry = SaveManager.GetCharacterProgress(SaveManager.Data.equippedCharacterId);
            if (entry != null) return entry;
            return SaveManager.GetCharacterProgress("character_lucas");
        }

        public static PlayerStatsProfile GetEquippedPlayerStatsProfile()
        {
            var cfg = GetEquippedCharacterConfig();
            var prog = GetEquippedCharacterProgress();
            int lv = prog != null ? Mathf.Clamp(prog.level, 1, 5) : 1;
            return cfg != null ? cfg.ToStatsProfile(lv) : PlayerStatsProfile.DefaultZero;
        }

        public static void GetEquippedDisplayStats(out int move, out int stamina, out int attack, out int control, out int power)
        {
            var cfg = GetEquippedCharacterConfig();
            var prog = GetEquippedCharacterProgress();
            int lv = prog != null ? Mathf.Clamp(prog.level, 1, 5) : 1;
            GetCharacterDisplayStats(cfg, lv, out move, out stamina, out attack, out control, out power);
        }

        public static void GetCharacterDisplayStats(CharacterGrowthConfig cfg, int level, out int move, out int stamina, out int attack, out int control, out int power)
        {
            if (cfg == null)
            {
                move = stamina = attack = control = power = 0;
                return;
            }
            cfg.GetStatsAtLevel(level, out float a, out float e, out float p, out float t);
            move = Mathf.RoundToInt(a * 100f);
            stamina = Mathf.RoundToInt(e * 100f);
            attack = Mathf.RoundToInt(p * 100f);
            control = Mathf.RoundToInt(t * 100f);
            power = move + stamina + attack + control;
        }

        public static void GetProfileDisplayStats(PlayerStatsProfile profile, out int move, out int stamina, out int attack, out int control, out int power)
        {
            // For AI profiles (integer levels in 0..25), exact ×100 linear scale
            move = profile.agilityLevel * 100;
            stamina = profile.enduranceLevel * 100;
            attack = profile.powerLevel * 100;
            control = profile.techniqueLevel * 100;
            power = move + stamina + attack + control;
        }

        public static bool IsCharacterMaxedOrFullShards(CharacterProgressEntry prog, CharacterGrowthConfig cfg)
        {
            if (prog == null || cfg == null) return false;
            if (prog.unlocked && prog.level >= 5) return true;
            int need = cfg.GetTotalShardsToMax(prog.unlocked, prog.level);
            return prog.shards >= need;
        }

        public static bool CanCharacterUnlockByShards(CharacterProgressEntry prog, CharacterGrowthConfig cfg)
        {
            return prog != null && cfg != null && !prog.unlocked && cfg.unlockShards > 0 && prog.shards >= cfg.unlockShards;
        }

        public static bool CanCharacterUpgrade(CharacterProgressEntry prog, CharacterGrowthConfig cfg, int coins)
        {
            if (prog == null || cfg == null || !prog.unlocked || prog.level >= 5) return false;
            int sNeed = cfg.GetUpgradeShardsNeeded(prog.level);
            int cNeed = cfg.GetUpgradeCoinsNeeded(prog.level);
            return prog.shards >= sNeed && coins >= cNeed;
        }

        public static int GetActionableCharacterCount()
        {
            var d = SaveManager.Data;
            var chars = RankConfigDatabase.Data.characters;
            if (chars == null) return 0;
            int count = 0;
            for (int i = 0; i < chars.Length; i++)
            {
                var p = SaveManager.GetCharacterProgress(chars[i].id);
                if (CanCharacterUnlockByShards(p, chars[i]) || CanCharacterUpgrade(p, chars[i], d.coins))
                    count++;
            }
            return count;
        }

        public static bool TryUnlockCharacterWithShards(string charId)
        {
            var cfg = RankConfigDatabase.GetCharacter(charId);
            var prog = SaveManager.GetCharacterProgress(charId);
            if (!CanCharacterUnlockByShards(prog, cfg)) return false;

            // Phase 1 confirmed: 0 coins to unlock when shards are full
            prog.shards -= cfg.unlockShards;
            prog.unlocked = true;
            prog.level = 1;
            int skinIdx = RankConfigDatabase.GetCharacterSkinIndex(charId);
            SaveManager.Data.UnlockSkin(skinIdx);
            SaveManager.Save();
            return true;
        }

        public static bool TryUpgradeCharacter(string charId, out int newPower)
        {
            newPower = 0;
            var d = SaveManager.Data;
            var cfg = RankConfigDatabase.GetCharacter(charId);
            var prog = SaveManager.GetCharacterProgress(charId);
            if (!CanCharacterUpgrade(prog, cfg, d.coins)) return false;

            int fromLv = prog.level;
            int sCost = cfg.GetUpgradeShardsNeeded(fromLv);
            int cCost = cfg.GetUpgradeCoinsNeeded(fromLv);
            prog.shards -= sCost;
            d.coins -= cCost;
            prog.level = fromLv + 1;
            newPower = cfg.GetPowerAtLevel(prog.level);
            SaveManager.Save();

            RankAnalytics.ReportCharacterUpgrade(charId, fromLv, prog.level, sCost, cCost, newPower);
            return true;
        }

        public static bool TryEquipCharacter(string charId)
        {
            var prog = SaveManager.GetCharacterProgress(charId);
            if (prog == null || !prog.unlocked) return false;
            var d = SaveManager.Data;
            d.equippedCharacterId = charId;
            d.equippedSkinIndex = RankConfigDatabase.GetCharacterSkinIndex(charId);
            SaveManager.Save();
            return true;
        }

        /// <summary>
        /// Fixed Phase 1 sorting (PRD 5.4):
        /// 0: Equipped -> 1: Unlockable/Upgradable -> 2: Owned (power DESC) ->
        /// 3: Chest/Shop Locked (shard ratio DESC) -> 4: Trophy Road Locked (requiredTrophy ASC).
        /// </summary>
        public static List<CharacterGrowthConfig> GetSortedCharacters()
        {
            var d = SaveManager.Data;
            var list = new List<CharacterGrowthConfig>(RankConfigDatabase.Data.characters ?? Array.Empty<CharacterGrowthConfig>());
            list.Sort((a, b) =>
            {
                int bucketA = GetCharSortBucket(d, a, out float keyA);
                int bucketB = GetCharSortBucket(d, b, out float keyB);
                if (bucketA != bucketB) return bucketA.CompareTo(bucketB);
                int cmp = keyA.CompareTo(keyB);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.id, b.id);
            });
            return list;
        }

        private static int GetCharSortBucket(PlayerSaveData d, CharacterGrowthConfig cfg, out float subKey)
        {
            var prog = SaveManager.GetCharacterProgress(cfg.id);
            if (d.equippedCharacterId == cfg.id)
            {
                subKey = 0f;
                return 0;
            }
            if (CanCharacterUnlockByShards(prog, cfg) || CanCharacterUpgrade(prog, cfg, d.coins))
            {
                subKey = -(prog != null && prog.unlocked ? cfg.GetPowerAtLevel(prog.level) : cfg.GetPowerAtLevel(1));
                return 1;
            }
            if (prog != null && prog.unlocked)
            {
                subKey = -cfg.GetPowerAtLevel(prog.level);
                return 2;
            }
            var milestone = RankConfigDatabase.GetMilestoneForCharacterUnlock(cfg.id);
            if (milestone == null)
            {
                float ratio = (prog != null && cfg.unlockShards > 0) ? (float)prog.shards / cfg.unlockShards : 0f;
                subKey = -ratio;
                return 3;
            }
            subKey = milestone.requiredTrophy;
            return 4;
        }

        // ==================== Rank, Matchmaking & DDA ====================

        public static RankTierConfig GetCurrentRank()
        {
            return RankConfigDatabase.GetRankForTrophies(SaveManager.Data.trophies);
        }

        public static bool IsCurrentRankFreeFallback()
        {
            var rank = GetCurrentRank();
            return rank != null && rank.entryFee > 0 && SaveManager.Data.coins < rank.entryFee;
        }

        public static RankMatchSetup PrepareMatch()
        {
            var d = SaveManager.Data;
            var cfg = RankConfigDatabase.Data;
            var rank = RankConfigDatabase.GetRankForTrophies(d.trophies);
            bool freeFallback = rank.entryFee > 0 && d.coins < rank.entryFee;

            int baseTier = UnityEngine.Random.Range(rank.botTierMin, rank.botTierMax + 1);
            int rawAgi = UnityEngine.Random.Range(rank.botStatLvMin, rank.botStatLvMax + 1);
            int rawEnd = UnityEngine.Random.Range(rank.botStatLvMin, rank.botStatLvMax + 1);
            int rawPow = UnityEngine.Random.Range(rank.botStatLvMin, rank.botStatLvMax + 1);
            int rawTech = UnityEngine.Random.Range(rank.botStatLvMin, rank.botStatLvMax + 1);

            var dda = RankConfigDatabase.GetDdaRule(d.loseStreak, d.trophies);
            int finalTier = Mathf.Clamp(baseTier + dda.tierOffset, 0, 12);
            int agi = Mathf.Clamp(rawAgi + dda.statLvOffset, 0, 25);
            int end = Mathf.Clamp(rawEnd + dda.statLvOffset, 0, 25);
            int pow = Mathf.Clamp(rawPow + dda.statLvOffset, 0, 25);
            int tech = Mathf.Clamp(rawTech + dda.statLvOffset, 0, 25);
            var botStats = new PlayerStatsProfile(agi, end, pow, tech);

            int jitter = UnityEngine.Random.Range(-cfg.botTrophyJitter, cfg.botTrophyJitter + 1);
            int oppTrophies = Mathf.Max(0, d.trophies + jitter);

            int winCoinsPreview = freeFallback
                ? (int)Math.Round(rank.winCoins * cfg.freeFallbackWinCoinRatio, MidpointRounding.AwayFromZero)
                : rank.winCoins;

            return new RankMatchSetup
            {
                rank = rank,
                isFreeFallback = freeFallback,
                entryFee = freeFallback ? 0 : rank.entryFee,
                startTrophies = d.trophies,
                playerExpectedWinTrophy = RankConfigDatabase.ComputeWinTotalTrophy(rank, d.winStreak),
                playerWinCoinsPreview = winCoinsPreview,
                opponentName = RankConfigDatabase.PickRandomBotName(),
                opponentTrophies = oppTrophies,
                opponentSkinIndex = RankConfigDatabase.PickOpponentSkinIndex(rank.majorTierIndex),
                botTier = (BotTier)finalTier,
                botStats = botStats,
                botAvgStatLv = botStats.AverageLevel,
                loseStreakAtStart = d.loseStreak,
                ddaRuleId = dda.ruleId
            };
        }

        /// <summary>
        /// Called at the 0.8s match-lock moment: deducts entry fee (if regular match) and persists inProgressMatch.
        /// Cancelling during 0~0.8s leaves coins &amp; save completely untouched.
        /// </summary>
        public static void CommitMatchLock(RankMatchSetup setup)
        {
            var d = SaveManager.Data;
            if (!setup.isFreeFallback && setup.entryFee > 0)
                d.coins = Mathf.Max(0, d.coins - setup.entryFee);

            d.inProgressMatch = new InProgressMatchData
            {
                active = true,
                rankId = setup.rank != null ? setup.rank.rankId : "R00",
                arenaId = setup.rank != null ? setup.rank.arenaId : "YM_Scene_01",
                entryFee = setup.entryFee,
                isFreeFallback = setup.isFreeFallback,
                startTrophies = setup.startTrophies,
                botTier = (int)setup.botTier,
                botStatLv = setup.botAvgStatLv,
                startedUnixSec = GetSafeNowUnixSec()
            };
            SaveManager.Save();

            RankAnalytics.ReportMatchStart(
                setup.startTrophies,
                d.inProgressMatch.rankId,
                d.inProgressMatch.arenaId,
                setup.entryFee,
                setup.isFreeFallback,
                (int)setup.botTier,
                setup.botAvgStatLv,
                setup.loseStreakAtStart);
        }

        /// <summary>
        /// Cold-start check: if an in-progress match was left unsettled (force-kill), immediately settle as abandon loss.
        /// </summary>
        public static bool ResolveAbandonedMatchIfAny(out RankMatchSettlement settlement)
        {
            settlement = null;
            var d = SaveManager.Data;
            if (d.inProgressMatch == null || !d.inProgressMatch.active)
                return false;

            var rank = RankConfigDatabase.GetRankById(d.inProgressMatch.rankId);
            var fakeSetup = new RankMatchSetup
            {
                rank = rank,
                isFreeFallback = d.inProgressMatch.isFreeFallback,
                entryFee = d.inProgressMatch.entryFee,
                startTrophies = d.inProgressMatch.startTrophies,
                botTier = (BotTier)Mathf.Clamp(d.inProgressMatch.botTier, 0, 12),
                botAvgStatLv = d.inProgressMatch.botStatLv
            };
            settlement = SettleMatch(fakeSetup, false, 0f, isAbandon: true);
            return true;
        }

        public static RankMatchSettlement SettleMatch(RankMatchSetup setup, bool won, float durationSec, bool isAbandon = false)
        {
            var d = SaveManager.Data;
            var cfg = RankConfigDatabase.Data;
            var rank = setup.rank ?? RankConfigDatabase.GetRankForTrophies(d.trophies);

            // Clear in-progress match marker
            if (d.inProgressMatch != null) d.inProgressMatch.active = false;

            d.totalMatchesPlayed++;
            var res = new RankMatchSettlement
            {
                won = won,
                isAbandon = isAbandon,
                isFreeFallback = setup.isFreeFallback,
                trophiesBefore = d.trophies,
                fromRankId = rank.rankId
            };

            if (won)
            {
                d.totalMatchesWon++;
                d.winStreak++;
                if (d.winStreak > d.bestWinStreak) d.bestWinStreak = d.winStreak;
                d.loseStreak = 0;

                int baseWin = rank.trophyMultiplier * cfg.baseWinTrophy;
                int streakBonus = RankConfigDatabase.ComputeWinStreakBonus(baseWin, d.winStreak);
                int gain = baseWin + streakBonus;

                d.trophies += gain;
                if (d.trophies > d.peakTrophies) d.peakTrophies = d.trophies;

                res.trophyDelta = gain;
                res.streakBonusTrophy = streakBonus;
                res.newWinStreak = d.winStreak;

                int coins = setup.isFreeFallback
                    ? (int)Math.Round(rank.winCoins * cfg.freeFallbackWinCoinRatio, MidpointRounding.AwayFromZero)
                    : rank.winCoins;
                d.coins += coins;
                res.coinsEarned = coins;

                // Roll timed chest into leftmost empty slot
                int emptySlot = FindFirstEmptyChestSlot(d);
                if (emptySlot >= 0)
                {
                    if (UnityEngine.Random.value <= cfg.chestDropRateWin)
                    {
                        string chestId = RollChestForRank(rank);
                        var slot = d.chestSlots[emptySlot];
                        slot.chestId = chestId;
                        slot.rankId = rank.rankId;
                        slot.StateEnum = ChestSlotState.Waiting;
                        slot.unlockEndUnixSec = 0;
                        res.droppedChestId = chestId;
                        res.droppedSlotIndex = emptySlot;
                    }
                }
                else
                {
                    res.chestSlotsWereFull = true;
                }

                // Grant newly crossed Trophy Road milestones immediately to save (anti-loss on crash)
                GrantCrossedMilestones(d, rank.rankId, res.newPromotions);
            }
            else
            {
                d.winStreak = 0;
                d.loseStreak++;
                res.newWinStreak = 0;

                int rawLose = RankConfigDatabase.ComputeLoseTrophyAmount(rank, d.trophies);
                if (d.trophies < cfg.newbieProtectTrophy)
                {
                    res.newbieProtected = true;
                    res.trophyDelta = 0;
                }
                else
                {
                    int majorFloor = RankConfigDatabase.GetMajorTierFloor(d.peakTrophies);
                    int nextTrophies = Mathf.Max(majorFloor, d.trophies - rawLose);
                    if (nextTrophies == majorFloor && (d.trophies - rawLose) < majorFloor)
                        res.floorProtected = true;
                    res.trophyDelta = nextTrophies - d.trophies;
                    d.trophies = nextTrophies;
                }

                if (isAbandon)
                {
                    res.coinsEarned = 0;
                }
                else
                {
                    int loseCoins = setup.isFreeFallback
                        ? Mathf.CeilToInt(rank.winCoins * cfg.freeFallbackLoseCoinRatio)
                        : (int)Math.Round(rank.winCoins * cfg.loseCoinsRatio, MidpointRounding.AwayFromZero);
                    d.coins += loseCoins;
                    res.coinsEarned = loseCoins;
                }
            }

            res.trophiesAfter = d.trophies;
            var newRank = RankConfigDatabase.GetRankForTrophies(d.trophies);
            res.toRankId = newRank != null ? newRank.rankId : rank.rankId;

            SaveManager.Save();

            RankAnalytics.ReportMatchEnd(
                won, res.trophyDelta, res.trophiesAfter, res.coinsEarned,
                res.droppedChestId, res.floorProtected || res.newbieProtected, durationSec);

            return res;
        }

        private static void GrantCrossedMilestones(PlayerSaveData d, string fromRankId, List<PendingPromotionEntry> outNew)
        {
            var milestones = RankConfigDatabase.Data.milestones;
            if (milestones == null) return;

            for (int i = 0; i < milestones.Length; i++)
            {
                var m = milestones[i];
                if (m.requiredTrophy > d.peakTrophies) continue;
                if (d.grantedMilestoneIds.Contains(m.milestoneId)) continue;

                d.grantedMilestoneIds.Add(m.milestoneId);

                var promo = new PendingPromotionEntry
                {
                    milestoneId = m.milestoneId,
                    fromRankId = fromRankId,
                    toRankId = m.rankId,
                    rewardType = m.rewardType,
                    rewardId = m.rewardId,
                    rewardQty = m.rewardQty
                };

                switch (m.rewardType)
                {
                    case "Coins":
                        d.coins += m.rewardQty;
                        break;
                    case "Gems":
                        d.gems += m.rewardQty;
                        break;
                    case "Chest":
                        d.pendingOpenChests.Add(new PendingChestEntry
                        {
                            source = "rank_up",
                            chestId = m.rewardId,
                            rankId = m.rankId,
                            milestoneId = m.milestoneId
                        });
                        break;
                    case "UnlockCharacter":
                        var charCfg = RankConfigDatabase.GetCharacter(m.rewardId);
                        var prog = SaveManager.GetCharacterProgress(m.rewardId);
                        if (prog != null)
                        {
                            if (!prog.unlocked)
                            {
                                prog.unlocked = true;
                                prog.level = 1;
                                d.UnlockSkin(RankConfigDatabase.GetCharacterSkinIndex(m.rewardId));
                            }
                            else
                            {
                                int dupShards = RankConfigDatabase.GetDuplicateUnlockShards(charCfg != null ? charCfg.RarityEnum : ItemRarity.Rare);
                                prog.shards += dupShards;
                                promo.convertedDuplicateCharacter = true;
                                promo.convertedShards = dupShards;
                            }
                        }
                        break;
                }

                d.pendingPromotions.Add(promo);
                outNew.Add(promo);

                var toRank = RankConfigDatabase.GetRankById(m.rankId);
                RankAnalytics.ReportTierUp(
                    fromRankId,
                    m.rankId,
                    toRank != null ? toRank.arenaId : "",
                    m.rewardType,
                    m.rewardId,
                    m.rewardQty,
                    d.totalMatchesPlayed);
            }
        }

        public static void ConsumePromotionPopup(string milestoneId)
        {
            var d = SaveManager.Data;
            if (d.pendingPromotions == null) return;
            d.pendingPromotions.RemoveAll(x => x != null && x.milestoneId == milestoneId);
            SaveManager.Save();
        }

        // ==================== 4-Slot Timed Chests ====================

        public static void RefreshChestTimers()
        {
            long now = GetSafeNowUnixSec();
            var slots = SaveManager.Data.chestSlots;
            bool changed = false;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s != null && s.StateEnum == ChestSlotState.Counting && now >= s.unlockEndUnixSec)
                {
                    s.StateEnum = ChestSlotState.Ready;
                    changed = true;
                }
            }
            if (changed) SaveManager.Save();
        }

        public static int FindFirstEmptyChestSlot(PlayerSaveData d = null)
        {
            d = d ?? SaveManager.Data;
            for (int i = 0; i < d.chestSlots.Count; i++)
                if (d.chestSlots[i] != null && d.chestSlots[i].StateEnum == ChestSlotState.Empty)
                    return i;
            return -1;
        }

        public static bool AreAllChestSlotsFull()
        {
            return FindFirstEmptyChestSlot() < 0;
        }

        public static int FindCountingChestSlotIndex()
        {
            RefreshChestTimers();
            var slots = SaveManager.Data.chestSlots;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i] != null && slots[i].StateEnum == ChestSlotState.Counting)
                    return i;
            return -1;
        }

        public static bool TryStartChestCountdown(int slotIndex)
        {
            RefreshChestTimers();
            var slots = SaveManager.Data.chestSlots;
            if (slotIndex < 0 || slotIndex >= slots.Count) return false;
            var slot = slots[slotIndex];
            if (slot == null || slot.StateEnum != ChestSlotState.Waiting) return false;
            if (FindCountingChestSlotIndex() >= 0) return false;

            var chest = RankConfigDatabase.GetChest(slot.chestId);
            int durationSec = Mathf.Max(1, (chest != null ? chest.slotDurationMinutes : 5) * 60);
            slot.StateEnum = ChestSlotState.Counting;
            slot.unlockEndUnixSec = GetSafeNowUnixSec() + durationSec;
            SaveManager.Save();
            return true;
        }

        public static long GetSlotRemainingSeconds(TimedChestSlot slot)
        {
            if (slot == null || slot.StateEnum != ChestSlotState.Counting) return 0;
            long rem = slot.unlockEndUnixSec - GetSafeNowUnixSec();
            return rem > 0 ? rem : 0;
        }

        /// <summary>Returns gem cost for epic counting chest: ceil(remMin / 3), min 1. Returns -1 if disallowed.</summary>
        public static int GetSlotInstantOpenGemCost(TimedChestSlot slot)
        {
            if (slot == null || slot.StateEnum != ChestSlotState.Counting) return -1;
            var chest = RankConfigDatabase.GetChest(slot.chestId);
            if (chest == null || !chest.allowGemInstantOpen) return -1;
            long remSec = GetSlotRemainingSeconds(slot);
            if (remSec <= 0) return 0;
            float remMin = remSec / 60f;
            return Mathf.Max(1, Mathf.CeilToInt(remMin / 3f));
        }

        public static bool TryOpenSlotChest(int slotIndex, bool useGems, out ChestOpenResult result)
        {
            result = null;
            RefreshChestTimers();
            var d = SaveManager.Data;
            if (slotIndex < 0 || slotIndex >= d.chestSlots.Count) return false;
            var slot = d.chestSlots[slotIndex];
            if (slot == null) return false;

            string method;
            if (slot.StateEnum == ChestSlotState.Ready)
            {
                method = "timer";
            }
            else if (useGems && slot.StateEnum == ChestSlotState.Counting)
            {
                int cost = GetSlotInstantOpenGemCost(slot);
                if (cost < 0 || d.gems < cost) return false;
                d.gems -= cost;
                method = "gems";
            }
            else
            {
                return false;
            }

            string chestId = slot.chestId;
            slot.chestId = "";
            slot.rankId = "";
            slot.StateEnum = ChestSlotState.Empty;
            slot.unlockEndUnixSec = 0;

            result = OpenChestCore(chestId, method);
            SaveManager.Save();
            return true;
        }

        public static bool TryOpenPendingChest(int pendingIndex, out ChestOpenResult result)
        {
            result = null;
            var d = SaveManager.Data;
            if (d.pendingOpenChests == null || pendingIndex < 0 || pendingIndex >= d.pendingOpenChests.Count)
                return false;
            var entry = d.pendingOpenChests[pendingIndex];
            d.pendingOpenChests.RemoveAt(pendingIndex);
            string method = entry.source == "shop" ? "shop" : "rank_up";
            result = OpenChestCore(entry.chestId, method);
            SaveManager.Save();
            return true;
        }

        public static string RollChestForRank(RankTierConfig rank)
        {
            if (rank == null) return "chest_common";
            float r = UnityEngine.Random.value;
            if (r < rank.commonChestWeight) return "chest_common";
            r -= rank.commonChestWeight;
            if (r < rank.rareChestWeight) return "chest_rare";
            r -= rank.rareChestWeight;
            if (r < rank.epicChestWeight) return "chest_epic";
            return "chest_common";
        }

        // ==================== Chest Opening Algorithm (70/30, Non-Dup Stacks, Max Overflow) ====================

        public static ChestOpenResult OpenChestCore(string chestId, string openMethod)
        {
            var d = SaveManager.Data;
            var chest = RankConfigDatabase.GetChest(chestId);
            if (chest == null) chest = RankConfigDatabase.GetChest("chest_common");

            int baseCoins = UnityEngine.Random.Range(chest.coinsMin, chest.coinsMax + 1);
            int totalShards = UnityEngine.Random.Range(chest.shardsMin, chest.shardsMax + 1);

            var result = new ChestOpenResult
            {
                chestId = chest.chestId,
                displayName = chest.displayName,
                openMethod = openMethod,
                baseCoins = baseCoins
            };
            d.coins += baseCoins;

            // Determine stack count and guaranteed stack rule
            int stackCount;
            bool hasGuarantee = false;
            int guaranteeQty = 0;
            ItemRarity guaranteeRarity = ItemRarity.Common;

            if (chest.chestId == "chest_common")
            {
                stackCount = totalShards >= 3 && UnityEngine.Random.value < 0.55f ? 2 : 1;
            }
            else if (chest.chestId == "chest_rare")
            {
                stackCount = 2;
                hasGuarantee = true;
                guaranteeRarity = ItemRarity.Rare;
                guaranteeQty = Mathf.Max(3, (int)Math.Round(totalShards * 0.45f, MidpointRounding.AwayFromZero));
            }
            else if (chest.chestId == "chest_epic")
            {
                stackCount = 2;
                hasGuarantee = true;
                guaranteeRarity = ItemRarity.Epic;
                guaranteeQty = Mathf.Max(4, (int)Math.Round(totalShards * 0.40f, MidpointRounding.AwayFromZero));
            }
            else // chest_legend
            {
                stackCount = totalShards >= 21 && UnityEngine.Random.value < 0.55f ? 3 : 2;
                hasGuarantee = true;
                // Legend/Mythical split proportionally from chest weights (0.38 vs 0.12)
                float lmSum = chest.legendWeight + chest.mythicalWeight;
                guaranteeRarity = (lmSum > 0f && UnityEngine.Random.value < chest.mythicalWeight / lmSum)
                    ? ItemRarity.Mythical : ItemRarity.Legendary;
                guaranteeQty = Mathf.Max(6, (int)Math.Round(totalShards * 0.35f, MidpointRounding.AwayFromZero));
            }

            // Allocate quantities across stacks (each stack >= 1)
            var stackQtys = new List<int>(stackCount);
            if (hasGuarantee)
            {
                int maxForGuarantee = totalShards - (stackCount - 1);
                guaranteeQty = Mathf.Clamp(guaranteeQty, 1, Mathf.Max(1, maxForGuarantee));
                int rem = totalShards - guaranteeQty;
                int otherCount = stackCount - 1;
                for (int i = 0; i < otherCount; i++)
                {
                    if (i == otherCount - 1)
                    {
                        stackQtys.Add(Mathf.Max(1, rem));
                    }
                    else
                    {
                        int minPart = 1;
                        int maxPart = Mathf.Max(1, rem - (otherCount - 1 - i));
                        int part = UnityEngine.Random.Range(minPart, maxPart + 1);
                        stackQtys.Add(part);
                        rem -= part;
                    }
                }
                // Put guaranteed highest-rarity stack last as climax card!
                stackQtys.Add(guaranteeQty);
            }
            else
            {
                int rem = totalShards;
                for (int i = 0; i < stackCount; i++)
                {
                    if (i == stackCount - 1) stackQtys.Add(Mathf.Max(1, rem));
                    else
                    {
                        int part = UnityEngine.Random.Range(1, Mathf.Max(1, rem - (stackCount - 1 - i)) + 1);
                        stackQtys.Add(part);
                        rem -= part;
                    }
                }
            }

            var usedCharIds = new HashSet<string>(StringComparer.Ordinal);
            var rawStacks = new List<(CharacterGrowthConfig cfg, int qty)>(stackCount);

            for (int i = 0; i < stackCount; i++)
            {
                bool isGuaranteeSlot = hasGuarantee && i == stackCount - 1;
                ItemRarity targetRarity = isGuaranteeSlot ? guaranteeRarity : RollRarityFromChest(chest);
                var picked = PickCharacterWith7030(d, targetRarity, usedCharIds);
                if (picked == null)
                    picked = PickAnyUnusedCharacter(usedCharIds);
                if (picked != null)
                {
                    usedCharIds.Add(picked.id);
                    rawStacks.Add((picked, stackQtys[i]));
                }
            }

            // Sort stacks ascending by rarity so highest-rarity card always lands last (climax reveal)
            rawStacks.Sort((a, b) => a.cfg.rarity.CompareTo(b.cfg.rarity));

            for (int i = 0; i < rawStacks.Count; i++)
            {
                var (charCfg, qty) = rawStacks[i];
                var item = GrantCharacterShardsWithOverflow(d, charCfg, qty);
                result.overflowCoinsTotal += item.overflowCoins;
                result.shardStacks.Add(item);
                if (string.IsNullOrEmpty(result.actionableCharId) && item.becameActionable)
                    result.actionableCharId = charCfg.id;

                RankAnalytics.ReportChestOpen(chest.chestId, openMethod, i == 0 ? baseCoins : 0, charCfg.id, qty);
            }

            return result;
        }

        private static ItemRarity RollRarityFromChest(ChestConfig chest)
        {
            float r = UnityEngine.Random.value;
            if (r < chest.commonWeight) return ItemRarity.Common;
            r -= chest.commonWeight;
            if (r < chest.rareWeight) return ItemRarity.Rare;
            r -= chest.rareWeight;
            if (r < chest.epicWeight) return ItemRarity.Epic;
            r -= chest.epicWeight;
            if (r < chest.legendWeight) return ItemRarity.Legendary;
            if (chest.mythicalWeight > 0f) return ItemRarity.Mythical;
            return ItemRarity.Common;
        }

        private static CharacterGrowthConfig PickCharacterWith7030(PlayerSaveData d, ItemRarity rarity, HashSet<string> exclude)
        {
            var chars = RankConfigDatabase.Data.characters;
            if (chars == null) return null;

            var owned = new List<CharacterGrowthConfig>();
            var unowned = new List<CharacterGrowthConfig>();
            for (int i = 0; i < chars.Length; i++)
            {
                var c = chars[i];
                if (c.RarityEnum != rarity || exclude.Contains(c.id)) continue;
                var p = SaveManager.GetCharacterProgress(c.id);
                if (p != null && p.unlocked) owned.Add(c);
                else unowned.Add(c);
            }

            if (owned.Count == 0 && unowned.Count == 0) return null;
            List<CharacterGrowthConfig> pool;
            if (owned.Count > 0 && unowned.Count > 0)
                pool = UnityEngine.Random.value < 0.70f ? owned : unowned;
            else
                pool = owned.Count > 0 ? owned : unowned;

            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        private static CharacterGrowthConfig PickAnyUnusedCharacter(HashSet<string> exclude)
        {
            var chars = RankConfigDatabase.Data.characters;
            if (chars == null) return null;
            var all = new List<CharacterGrowthConfig>();
            for (int i = 0; i < chars.Length; i++)
                if (!exclude.Contains(chars[i].id)) all.Add(chars[i]);
            return all.Count > 0 ? all[UnityEngine.Random.Range(0, all.Count)] : null;
        }

        private static ChestShardRevealItem GrantCharacterShardsWithOverflow(PlayerSaveData d, CharacterGrowthConfig cfg, int qty)
        {
            var prog = SaveManager.GetCharacterProgress(cfg.id);
            bool wasUnlocked = prog != null && prog.unlocked;
            int shardsBefore = prog != null ? prog.shards : 0;
            int totalCapNeeded = prog != null ? cfg.GetTotalShardsToMax(prog.unlocked, prog.level) : 0;
            int room = Mathf.Max(0, totalCapNeeded - shardsBefore);

            int granted = Mathf.Min(qty, room);
            int overflow = Mathf.Max(0, qty - granted);
            int overflowCoins = overflow * RankConfigDatabase.GetOverflowCoinPerShard(cfg.RarityEnum);

            if (prog != null) prog.shards += granted;
            if (overflowCoins > 0) d.coins += overflowCoins;

            int nextThreshold = 0;
            bool isMaxed = prog != null && prog.unlocked && prog.level >= 5;
            if (!isMaxed && prog != null)
                nextThreshold = prog.unlocked ? cfg.GetUpgradeShardsNeeded(prog.level) : cfg.unlockShards;

            bool actionable = CanCharacterUnlockByShards(prog, cfg) || CanCharacterUpgrade(prog, cfg, d.coins);

            return new ChestShardRevealItem
            {
                charId = cfg.id,
                chineseName = cfg.chineseName,
                rarity = cfg.RarityEnum,
                totalRolledShards = qty,
                grantedShards = granted,
                overflowShards = overflow,
                overflowCoins = overflowCoins,
                wasUnlockedBefore = wasUnlocked,
                shardsBefore = shardsBefore,
                shardsAfter = prog != null ? prog.shards : 0,
                nextThreshold = nextThreshold,
                isMaxed = isMaxed,
                becameActionable = actionable
            };
        }

        // ==================== Phase 1 Shop ====================

        public static void EnsureDailyShopRefreshed()
        {
            var d = SaveManager.Data;
            string today = GetSafeLocalDateKey();
            if (d.dailyShopDateKey == today && d.dailyShardOffers != null && d.dailyShardOffers.Count == 3)
                return;

            // Prevent rollback refresh: only refresh when date key strictly advances or offers are empty
            if (!string.IsNullOrEmpty(d.dailyShopDateKey) &&
                string.CompareOrdinal(today, d.dailyShopDateKey) < 0 &&
                d.dailyShardOffers != null && d.dailyShardOffers.Count == 3)
                return;

            d.dailyShopDateKey = today;
            d.dailyShardOffers = GenerateDailyShardOffers(d);
            SaveManager.Save();
        }

        private static List<DailyShardOffer> GenerateDailyShardOffers(PlayerSaveData d)
        {
            var cfg = RankConfigDatabase.Data;
            var offers = new List<DailyShardOffer>(3);
            var used = new HashSet<string>(StringComparer.Ordinal);

            // Eligible non-mythical characters that are NOT maxed / full-shards
            var eligibleByRarity = new Dictionary<ItemRarity, List<CharacterGrowthConfig>>
            {
                { ItemRarity.Common, new List<CharacterGrowthConfig>() },
                { ItemRarity.Rare, new List<CharacterGrowthConfig>() },
                { ItemRarity.Epic, new List<CharacterGrowthConfig>() },
                { ItemRarity.Legendary, new List<CharacterGrowthConfig>() }
            };

            if (cfg.characters != null)
            {
                for (int i = 0; i < cfg.characters.Length; i++)
                {
                    var c = cfg.characters[i];
                    if (c.RarityEnum == ItemRarity.Mythical) continue;
                    var prog = SaveManager.GetCharacterProgress(c.id);
                    if (IsCharacterMaxedOrFullShards(prog, c)) continue;
                    if (eligibleByRarity.TryGetValue(c.RarityEnum, out var bucket))
                        bucket.Add(c);
                }
            }

            for (int slot = 0; slot < 3; slot++)
            {
                CharacterGrowthConfig chosen = PickDailyOfferChar(cfg, eligibleByRarity, used);
                if (chosen == null) break;
                used.Add(chosen.id);
                RankConfigDatabase.GetDailyShopShardPricing(chosen.RarityEnum, out int qty, out int gemCost);
                offers.Add(new DailyShardOffer
                {
                    charId = chosen.id,
                    qty = qty,
                    gemCost = gemCost,
                    purchased = false
                });
            }
            return offers;
        }

        private static CharacterGrowthConfig PickDailyOfferChar(
            Phase1RankConfigData cfg,
            Dictionary<ItemRarity, List<CharacterGrowthConfig>> buckets,
            HashSet<string> used)
        {
            ItemRarity[] order = { ItemRarity.Common, ItemRarity.Rare, ItemRarity.Epic, ItemRarity.Legendary };
            float[] weights = { cfg.shopShardWeightCommon, cfg.shopShardWeightRare, cfg.shopShardWeightEpic, cfg.shopShardWeightLegend };

            float totalW = 0f;
            var available = new List<(ItemRarity r, float w, List<CharacterGrowthConfig> list)>();
            for (int i = 0; i < order.Length; i++)
            {
                var filtered = new List<CharacterGrowthConfig>();
                foreach (var c in buckets[order[i]])
                    if (!used.Contains(c.id)) filtered.Add(c);
                if (filtered.Count > 0 && weights[i] > 0f)
                {
                    available.Add((order[i], weights[i], filtered));
                    totalW += weights[i];
                }
            }
            if (available.Count == 0) return null;

            float roll = UnityEngine.Random.value * totalW;
            List<CharacterGrowthConfig> pickedList = available[available.Count - 1].list;
            for (int i = 0; i < available.Count; i++)
            {
                if (roll < available[i].w) { pickedList = available[i].list; break; }
                roll -= available[i].w;
            }
            return pickedList[UnityEngine.Random.Range(0, pickedList.Count)];
        }

        public static bool TryBuyShopChest(string chestId, out ChestOpenResult result)
        {
            result = null;
            var d = SaveManager.Data;
            var chest = RankConfigDatabase.GetChest(chestId);
            if (chest == null || chest.shopGemPrice <= 0) return false;
            if (d.gems < chest.shopGemPrice) return false;

            d.gems -= chest.shopGemPrice;
            // Persist pending chest first for crash safety, then immediately open
            d.pendingOpenChests.Add(new PendingChestEntry
            {
                source = "shop",
                chestId = chest.chestId,
                rankId = GetCurrentRank()?.rankId ?? "R00"
            });
            SaveManager.Save();

            RankAnalytics.ReportShopPurchase(chest.chestId, chest.chestId, chest.shopGemPrice);
            return TryOpenPendingChest(d.pendingOpenChests.Count - 1, out result);
        }

        public static bool TryBuyDailyShardOffer(int offerIndex)
        {
            EnsureDailyShopRefreshed();
            var d = SaveManager.Data;
            if (d.dailyShardOffers == null || offerIndex < 0 || offerIndex >= d.dailyShardOffers.Count)
                return false;
            var offer = d.dailyShardOffers[offerIndex];
            if (offer == null || offer.purchased) return false;
            if (d.gems < offer.gemCost) return false;

            var charCfg = RankConfigDatabase.GetCharacter(offer.charId);
            if (charCfg == null) return false;

            d.gems -= offer.gemCost;
            offer.purchased = true;
            GrantCharacterShardsWithOverflow(d, charCfg, offer.qty);
            SaveManager.Save();

            RankAnalytics.ReportShopPurchase("daily_shard", offer.charId, offer.gemCost);
            return true;
        }
    }
}
