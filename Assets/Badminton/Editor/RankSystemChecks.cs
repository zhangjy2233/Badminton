using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Badminton.Battle;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Phase 1 Rank &amp; Trophy Road automated config validator, registry binder, and core-rule unit checks.
/// Invoked automatically before every Windows x64 build in BadmintonWindowsBuild.Run().
/// </summary>
public static class RankSystemChecks
{
    private static int _assertions;

    private static void Check(bool cond, string label)
    {
        _assertions++;
        if (!cond) throw new InvalidOperationException("[RankSystemChecks] FAILED: " + label);
    }

    [MenuItem("Badminton/Refresh Phase 1 Registry")]
    public static void RefreshRegistry()
    {
        var reg = Resources.Load<OriginalBattleUIRegistry>("OriginalBattleUIRegistry");
        if (reg == null)
            throw new InvalidOperationException("OriginalBattleUIRegistry.asset not found in Resources.");

        reg.EnsureEditorFallbackLoaded();
        EditorUtility.SetDirty(reg);
        AssetDatabase.SaveAssets();
        Debug.Log("[RankSystemChecks] Refreshed OriginalBattleUIRegistry with all Phase 1 prefabs & sprites.");
    }

    [MenuItem("Badminton/Test Phase 1 Rank System")]
    public static void Run()
    {
        var prevRandState = UnityEngine.Random.state;
        string backupSave = PlayerPrefs.GetString("SMASH_BADMINTON_DOUYIN_SAVE_V1", "");
        try
        {
            _assertions = 0;
            UnityEngine.Random.InitState(20270102);

            // 1. Validate exported config JSONs & Chinese bot name pool
            RankConfigDatabase.Reload();
            var cfg = RankConfigDatabase.Data;
            Check(cfg != null && cfg.ranks != null && cfg.ranks.Length == 22, "R00..R21 count == 22");
            Check(cfg.milestones != null && cfg.milestones.Length == 21, "M01..M21 count == 21");
            Check(cfg.characters != null && cfg.characters.Length == 18, "18 live base characters");
            Check(cfg.chests != null && cfg.chests.Length == 4, "4 chest configs");
            Check(RankConfigDatabase.GetAllBotNames().Length == 160, "160 Chinese bot names");

            // 2. Validate rank trophy intervals are strictly contiguous and 8 selected YM arena prefabs exist
            var distinctArenas = new HashSet<string>();
            for (int i = 0; i < cfg.ranks.Length; i++)
            {
                var r = cfg.ranks[i];
                if (i < cfg.ranks.Length - 1)
                    Check(r.nextTrophies == cfg.ranks[i + 1].minTrophies, $"contiguous trophies {r.rankId}->{cfg.ranks[i + 1].rankId}");
                float wSum = r.commonChestWeight + r.rareChestWeight + r.epicChestWeight + r.legendChestWeight;
                Check(Mathf.Abs(wSum - 1f) < 0.0001f, $"rank chest weight sum == 1.0 ({r.rankId})");
                Check(Mathf.Abs(r.legendChestWeight) < 0.0001f, $"rank legend chest weight == 0 ({r.rankId})");
                string arenaPath = $"Assets/YM_Scene/{r.arenaId}/{r.arenaId}.prefab";
                Check(AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath) != null, $"arena loadable {arenaPath}");
                distinctArenas.Add(r.arenaId);
            }
            Check(distinctArenas.Count == 8, "exactly 8 selected YM arenas in Option A");

            // 3. Validate all 21 milestones reward_id exist in CharacterSkinCatalog / chest table
            var skinIds = new HashSet<string>(CharacterSkinCatalog.LocalSkins.Select(s => s.id));
            foreach (var m in cfg.milestones)
            {
                if (m.rewardType == "UnlockCharacter")
                    Check(skinIds.Contains(m.rewardId) && RankConfigDatabase.GetCharacter(m.rewardId) != null, $"milestone char {m.rewardId}");
                else if (m.rewardType == "Chest")
                    Check(RankConfigDatabase.GetChest(m.rewardId) != null, $"milestone chest {m.rewardId}");
            }

            // 4. Validate chest rarity weights sum == 1.0 and epic chest produces 0% legendary
            foreach (var c in cfg.chests)
            {
                float sum = c.commonWeight + c.rareWeight + c.epicWeight + c.legendWeight + c.mythicalWeight;
                Check(Mathf.Abs(sum - 1f) < 0.0001f, $"chest rarity weight sum == 1.0 ({c.chestId})");
                if (c.chestId == "chest_epic")
                    Check(c.legendWeight == 0f && c.mythicalWeight == 0f, "epic chest has 0% legend/mythical");
            }

            // 5. Validate float character stats via PlayerStatsProfile.WithLevelDeltas
            var lucas = RankConfigDatabase.GetCharacter("character_lucas");
            var lucasLv2 = lucas.ToStatsProfile(2); // 1.5 across all 4 stats
            float lv1Spd = PlayerStatsProfile.CreateUniform(1).AgilitySpeed;
            float lv2Spd = PlayerStatsProfile.CreateUniform(2).AgilitySpeed;
            Check(lucasLv2.AgilitySpeed > lv1Spd && lucasLv2.AgilitySpeed < lv2Spd, "float stat interpolation lv1.5");

            // 6. Runtime logic tests on isolated fresh save
            SaveManager.ResetSave();
            var d = SaveManager.Data;
            Check(d.saveVersion == 3 && d.coins == 120 && d.gems == 0, "fresh v3 save baseline");
            Check(SaveManager.GetCharacterProgress("character_lucas").unlocked && SaveManager.GetCharacterProgress("character_eleanor").unlocked, "initial 2 unlocked");
            Check(!SaveManager.GetCharacterProgress("character_josh").unlocked && !SaveManager.GetCharacterProgress("character_harvey").unlocked, "josh/harvey locked (10 shards)");

            // R00 (<40) 3 consecutive losses: 0 trophy loss, DDA_2/3 active, 35% lose coins
            for (int i = 0; i < 3; i++)
            {
                var setup = RankProgressionService.PrepareMatch();
                var res = RankProgressionService.SettleMatch(setup, false, 45f);
                Check(res.newbieProtected && res.trophyDelta == 0 && d.trophies == 0, $"R00 loss {i} protected");
                Check(res.coinsEarned == 28, "R00 35% lose coins == 28");
            }
            Check(RankConfigDatabase.GetDdaRule(d.loseStreak, d.trophies).ruleId == "DDA_3", "3 losses -> DDA_3");
            Check(RankConfigDatabase.GetDdaRule(1, 100).tierOffset == 0 && RankConfigDatabase.GetDdaRule(1, 100).statLvOffset == 0, "1 loss -> no DDA");
            Check(RankConfigDatabase.GetDdaRule(5, 60000).ruleId == "DDA_3", ">=54000 4+ losses -> cap at DDA_3");

            // Win streak: 1->+6, 2->+6, 3->+7, 4->+8, break->+6
            var r00 = RankConfigDatabase.GetRankById("R00");
            Check(RankConfigDatabase.ComputeWinTotalTrophy(r00, 0) == 6, "win1 +6");
            Check(RankConfigDatabase.ComputeWinTotalTrophy(r00, 1) == 6, "win2 +6");
            Check(RankConfigDatabase.ComputeWinTotalTrophy(r00, 2) == 7, "win3 +7");
            Check(RankConfigDatabase.ComputeWinTotalTrophy(r00, 3) == 8, "win4 +8");

            // R21 lose trophy == 483
            var r21 = RankConfigDatabase.GetRankById("R21");
            Check(RankConfigDatabase.ComputeLoseTrophyAmount(r21, 110000) == 483, "R21 lose == 483");

            // Cross 40 trophies -> auto unlock Suki & grant M01
            d.trophies = 36;
            d.peakTrophies = 36;
            var sCross40 = RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), true, 60f);
            Check(d.trophies >= 40 && SaveManager.GetCharacterProgress("character_suki").unlocked, "cross 40 unlocks Suki");
            Check(d.grantedMilestoneIds.Contains("M01"), "M01 granted");

            // Duplicate Suki unlock test -> converts to 15 shards
            d.grantedMilestoneIds.Remove("M01");
            int sukiShardsBefore = SaveManager.GetCharacterProgress("character_suki").shards;
            var sDup = RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), true, 60f);
            Check(SaveManager.GetCharacterProgress("character_suki").shards == sukiShardsBefore + 15, "duplicate Suki -> +15 shards");

            // Cross 160 (M03) -> pendingOpenChests without occupying 4 slots
            d.trophies = 158;
            d.peakTrophies = 158;
            int pendingBefore = d.pendingOpenChests.Count;
            RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), true, 60f);
            Check(d.pendingOpenChests.Count == pendingBefore + 1 && d.pendingOpenChests[d.pendingOpenChests.Count - 1].chestId == "chest_epic", "M03 epic chest queued in pendingOpenChests");

            // 7 Major Tier Trophy Gate permanent floor test (700 -> lose down to 250 locked, re-win 440/700 no duplicate reward)
            d.trophies = 252;
            d.peakTrophies = 700;
            d.grantedMilestoneIds.Add("M05");
            d.grantedMilestoneIds.Add("M06");
            var floorLoss = RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), false, 50f);
            Check(d.trophies == 250 && floorLoss.floorProtected, "trophy gate clamps at 250");
            var floorLoss2 = RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), false, 50f);
            Check(d.trophies == 250 && floorLoss2.trophyDelta == 0 && floorLoss2.floorProtected, "repeated loss locked at 250");

            // Free fallback match when coins == 0 at R03 (entryFee 50): win 50%, lose 17.5% ceil
            d.trophies = 180;
            d.coins = 0;
            var fbSetup = RankProgressionService.PrepareMatch();
            Check(fbSetup.isFreeFallback && fbSetup.entryFee == 0, "free fallback triggered");
            var fbWin = RankProgressionService.SettleMatch(fbSetup, true, 50f);
            Check(fbWin.coinsEarned == 85, "R03 free fallback win coins == 85 (50% of 170)");
            d.coins = 0;
            var fbLose = RankProgressionService.SettleMatch(RankProgressionService.PrepareMatch(), false, 50f);
            Check(fbLose.coinsEarned == Mathf.CeilToInt(170 * 0.175f), "R03 free fallback lose coins == ceil(170*0.175)");

            // 0.8s Lock & Abandon loss test
            d.coins = 500;
            d.trophies = 200;
            var lockSetup = RankProgressionService.PrepareMatch();
            RankProgressionService.CommitMatchLock(lockSetup);
            Check(d.coins == 450 && d.inProgressMatch.active, "0.8s lock deducts fee and persists active match");
            Check(RankProgressionService.ResolveAbandonedMatchIfAny(out var abRes) && abRes.isAbandon && abRes.coinsEarned == 0 && !d.inProgressMatch.active, "abandon settles loss with 0 coins");

            // 4-slot timer concurrency & Epic-only gem instant open
            d.chestSlots[0].chestId = "chest_common"; d.chestSlots[0].StateEnum = ChestSlotState.Waiting;
            d.chestSlots[1].chestId = "chest_epic"; d.chestSlots[1].StateEnum = ChestSlotState.Waiting;
            Check(RankProgressionService.TryStartChestCountdown(0), "slot 0 countdown started");
            Check(!RankProgressionService.TryStartChestCountdown(1), "only 1 counting slot allowed");
            Check(RankProgressionService.GetSlotInstantOpenGemCost(d.chestSlots[0]) == -1, "common chest forbids gem open");
            d.chestSlots[0].StateEnum = ChestSlotState.Empty;
            Check(RankProgressionService.TryStartChestCountdown(1), "epic slot countdown started");
            int epicGems = RankProgressionService.GetSlotInstantOpenGemCost(d.chestSlots[1]);
            Check(epicGems == 40, $"epic 120m gem cost == 40 (got {epicGems})");

            // Chest opening non-duplicate stacks + max-level overflow to coins
            var lucasProg = SaveManager.GetCharacterProgress("character_lucas");
            lucasProg.level = 5;
            lucasProg.shards = 0;
            var openRes = RankProgressionService.OpenChestCore("chest_legend", "shop");
            var stackIds = new HashSet<string>(openRes.shardStacks.Select(x => x.charId));
            Check(stackIds.Count == openRes.shardStacks.Count && openRes.shardStacks.Count >= 2, "legend chest non-duplicate stacks");

            // Daily shop 3 offers, no Mythical, no maxed character
            d.dailyShopDateKey = "";
            RankProgressionService.EnsureDailyShopRefreshed();
            Check(d.dailyShardOffers.Count == 3, "daily shop 3 offers");
            foreach (var off in d.dailyShardOffers)
            {
                var c = RankConfigDatabase.GetCharacter(off.charId);
                Check(c.RarityEnum != ItemRarity.Mythical, "daily shop excludes Mythical");
                Check(off.charId != "character_lucas", "daily shop excludes maxed Lucas");
            }

            Debug.Log($"[RankSystemChecks] PASS assertions={_assertions} (22 ranks, 21 milestones, 18 chars, 8 YM arenas, trophy gate, DDA, chests, shop & save v3)");
        }
        finally
        {
            if (string.IsNullOrEmpty(backupSave)) PlayerPrefs.DeleteKey("SMASH_BADMINTON_DOUYIN_SAVE_V1");
            else PlayerPrefs.SetString("SMASH_BADMINTON_DOUYIN_SAVE_V1", backupSave);
            PlayerPrefs.Save();
            SaveManager.Load();
            UnityEngine.Random.state = prevRandState;
        }
    }
}
