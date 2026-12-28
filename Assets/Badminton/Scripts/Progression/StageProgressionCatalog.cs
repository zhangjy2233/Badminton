using System;
using UnityEngine;

namespace Badminton.Battle
{
    public enum StageKind
    {
        QuickMatch = 0,     // 3-point fast 1v1
        GoldenShuttle = 1,  // 3-point 1v1 with 1 Golden Shuttlecock event round (normal +1 pt & bonus gold)
        EliteChallenge = 2, // 3-point high-coin pre-boss match
        BossFight = 3       // 5-point chapter finale Boss with visible Gadgets & title
    }

    public struct StageConfig
    {
        public int stageNumber;
        public int chapterNumber;       // 1-based (5 stages per chapter)
        public int stageInChapter;      // 1..5
        public StageKind kind;
        public bool isBossStage;
        public bool hasGoldenShuttle;

        public string stageTitle;
        public string opponentName;
        public int arenaIndex;          // 0=New York, 1=Sydney, 2=Tokyo (auto-scales when P2 adds 7 more arenas)
        public int pointsToWin;         // 3 for normal, 5 for Boss
        public int winCoins;

        public BotTier botTier;
        public int botStatLevel;        // 0..25
        public int opponentSkinIndex;   // 0..10 in CharacterSkinCatalog
        public GadgetLoadout botGadgets;

        public int rewardSkinIndex;     // -1 unless Boss milestone unlocks a character skin!
    }

    /// <summary>
    /// Data-driven infinite stage progression generator (5 stages per chapter):
    /// - Stage 1-2: 3-point fast match
    /// - Stage 3:   Golden Shuttlecock match (1 Golden Shuttle per match from Rally 2+ / Match Point fallback; normal +1 pt & scaled bonus gold!)
    /// - Stage 4:   High-reward pre-boss warm-up
    /// - Stage 5:   5-point Chapter Boss Fight (original BossFight style: legendary skin + visible Gadgets!)
    /// Stages 1..50 follow a hand-tuned difficulty curve across bot_0..bot_12; Stage 51+ loops infinitely.
    /// </summary>
    public static class StageProgressionCatalog
    {
        private static readonly string[] ChapterNames =
        {
            "纽约街头赛", "悉尼海湾杯", "东京樱花祭",
            "巴黎优雅杯", "曼谷热浪赛", "吉隆坡双塔杯",
            "台北夜市赛", "伦敦温网杯", "首尔星光赛", "世界生存赛"
        };

        private static readonly string[] NormalOpponentNames =
        {
            "见习生 埃莉诺", "球馆新人 乔什", "热血少年 哈维", "灵动少女 苏琪",
            "街头高手 卢卡斯", "网前快手 苏琪", "暴力扣手 哈维", "控球专家 埃莉诺"
        };

        private struct BossTemplate
        {
            public string title;
            public int skinIndex;
            public string shoesId;
            public string stringsId;
            public string drinkId;
            public int rewardSkinIndex;
        }

        private static readonly BossTemplate[] BossRoster =
        {
            new BossTemplate { title = "【首领】灵动之风 · 苏琪", skinIndex = 4, shoesId = "shoes_flex", stringsId = "strings_rookie", drinkId = "", rewardSkinIndex = 4 },
            new BossTemplate { title = "【首领】樱花剑圣 · 香织", skinIndex = 5, shoesId = "shoes_messenger", stringsId = "strings_wise", drinkId = "drink_coffee", rewardSkinIndex = 5 },
            new BossTemplate { title = "【首领】铁壁战神 · 鲁迪", skinIndex = 7, shoesId = "shoes_oceanic", stringsId = "strings_hothead", drinkId = "drink_soda", rewardSkinIndex = 7 },
            new BossTemplate { title = "【首领】暗影宗师 · 幻影", skinIndex = 9, shoesId = "shoes_tahtan", stringsId = "strings_sacred", drinkId = "drink_poison", rewardSkinIndex = 9 },
            new BossTemplate { title = "【首领】暗月传人 · 香织", skinIndex = 6, shoesId = "shoes_cosmic", stringsId = "strings_celestial", drinkId = "drink_smoothie", rewardSkinIndex = 6 },
            new BossTemplate { title = "【首领】雷霆霸主 · 鲁迪", skinIndex = 8, shoesId = "shoes_rollers", stringsId = "strings_blackhole", drinkId = "drink_love", rewardSkinIndex = 8 },
            new BossTemplate { title = "【首领】终极幻影 · 魔王", skinIndex = 10, shoesId = "shoes_tahtan", stringsId = "strings_sacred", drinkId = "drink_smoothie", rewardSkinIndex = 10 },
        };

        public static StageConfig GetStage(int stageNumber, int arenaCount = 3)
        {
            stageNumber = Mathf.Max(1, stageNumber);
            arenaCount = Mathf.Max(1, arenaCount);

            int chapter = (stageNumber - 1) / 5 + 1;
            int slot = (stageNumber - 1) % 5 + 1; // 1..5

            StageKind kind;
            switch (slot)
            {
                case 3: kind = StageKind.GoldenShuttle; break;
                case 4: kind = StageKind.EliteChallenge; break;
                case 5: kind = StageKind.BossFight; break;
                default: kind = StageKind.QuickMatch; break;
            }

            bool isBoss = kind == StageKind.BossFight;
            int arenaIdx;
            if (isBoss && arenaCount >= 10)
            {
                // Official Boss Arena (index 9: Deco_Back Boss)
                arenaIdx = 9;
            }
            else if (arenaCount >= 11)
            {
                // 9 world-tour cities (0..8) + Chapter 10 uses Survival Arena (10)
                int citySlot = (chapter - 1) % 10;
                arenaIdx = citySlot == 9 ? 10 : citySlot;
            }
            else
            {
                arenaIdx = (chapter - 1) % arenaCount;
            }
            int pointsToWin = isBoss ? 5 : 3;

            // Smooth hand-tuned progression from Stage 1 (bot_0 Lv.0) -> Stage 50+ (bot_12 Lv.25)
            BotTier botTier = ComputeBotTier(stageNumber, isBoss);
            int botStatLv = ComputeBotStatLevel(stageNumber, isBoss);

            // Coin reward curve aligned with SaveManager upgrade costs
            int baseCoins = 55 + (stageNumber - 1) * 18;
            if (kind == StageKind.GoldenShuttle) baseCoins = Mathf.RoundToInt(baseCoins * 1.15f);
            else if (kind == StageKind.EliteChallenge) baseCoins = Mathf.RoundToInt(baseCoins * 1.35f);
            else if (isBoss) baseCoins = Mathf.RoundToInt(baseCoins * 2.15f);

            string chapterName = ChapterNames[(chapter - 1) % ChapterNames.Length];
            int oppSkin;
            string oppName;
            GadgetLoadout botGadgets = GadgetLoadout.Empty;
            int rewardSkin = -1;

            if (isBoss)
            {
                BossTemplate boss = BossRoster[(chapter - 1) % BossRoster.Length];
                oppSkin = boss.skinIndex;
                oppName = boss.title;
                rewardSkin = chapter <= BossRoster.Length ? boss.rewardSkinIndex : -1;
                botGadgets = new GadgetLoadout
                {
                    shoesId = boss.shoesId,
                    stringsId = boss.stringsId,
                    drinkId = boss.drinkId,
                    level = Mathf.Clamp(3 + chapter * 2, 3, 13)
                };
            }
            else
            {
                // Rotate normal opponent skins (Eleanor=1, Josh=2, Harvey=3, Suki=4, Kaori=5, Rudy=7...)
                int[] normalSkins = { 1, 2, 3, 4, 1, 2, 3, 5, 7, 4 };
                oppSkin = normalSkins[(stageNumber - 1) % normalSkins.Length];
                oppName = NormalOpponentNames[(stageNumber - 1) % NormalOpponentNames.Length];

                // From Chapter 3+ (Stage 11+), non-boss opponents occasionally carry 1 visible gadget for variety
                if (stageNumber >= 11 && slot == 4)
                {
                    string[] eliteShoes = { "shoes_rookie", "shoes_flex", "shoes_oceanic", "shoes_flame" };
                    string[] eliteStrings = { "strings_rookie", "strings_training", "strings_wise", "strings_abyss" };
                    botGadgets = new GadgetLoadout
                    {
                        shoesId = eliteShoes[(chapter) % eliteShoes.Length],
                        stringsId = stageNumber >= 20 ? eliteStrings[(chapter) % eliteStrings.Length] : "",
                        drinkId = "",
                        level = Mathf.Clamp(2 + chapter, 3, 11)
                    };
                }
            }

            string kindSuffix = kind == StageKind.BossFight
                ? "首领决战"
                : (kind == StageKind.GoldenShuttle
                    ? "黄金球赏金赛"
                    : (kind == StageKind.EliteChallenge ? "精英赛" : "排位赛"));

            return new StageConfig
            {
                stageNumber = stageNumber,
                chapterNumber = chapter,
                stageInChapter = slot,
                kind = kind,
                isBossStage = isBoss,
                hasGoldenShuttle = kind == StageKind.GoldenShuttle,
                stageTitle = $"第 {stageNumber} 关 · {chapterName}（{kindSuffix}）",
                opponentName = oppName,
                arenaIndex = arenaIdx,
                pointsToWin = pointsToWin,
                winCoins = baseCoins,
                botTier = botTier,
                botStatLevel = botStatLv,
                opponentSkinIndex = oppSkin,
                botGadgets = botGadgets,
                rewardSkinIndex = rewardSkin
            };
        }

        private static BotTier ComputeBotTier(int stage, bool isBoss)
        {
            if (stage == 1) return BotTier.Bot_0;
            if (stage == 2) return BotTier.Bot_1;
            if (stage <= 4) return BotTier.Bot_2;
            if (stage == 5) return BotTier.Bot_3;
            if (stage <= 7) return BotTier.Bot_3;
            if (stage <= 9) return BotTier.Bot_4;
            if (stage == 10) return BotTier.Bot_5;
            if (stage <= 13) return BotTier.Bot_5;
            if (stage <= 15) return BotTier.Bot_6;
            if (stage <= 20) return isBoss ? BotTier.Bot_7 : BotTier.Bot_6;
            if (stage <= 25) return isBoss ? BotTier.Bot_8 : BotTier.Bot_7;
            if (stage <= 32) return isBoss ? BotTier.Bot_9 : BotTier.Bot_8;
            if (stage <= 40) return isBoss ? BotTier.Bot_10 : BotTier.Bot_9;
            if (stage <= 48) return isBoss ? BotTier.Bot_11 : BotTier.Bot_10;
            return isBoss ? BotTier.Bot_12 : BotTier.Bot_11;
        }

        private static int ComputeBotStatLevel(int stage, bool isBoss)
        {
            if (stage <= 2) return 0;
            if (stage <= 4) return 1;
            // Smooth ramp: Stage 5 = Lv2, Stage 10 = Lv5, Stage 20 = Lv10, Stage 35 = Lv18, Stage 50+ = Lv25
            int lv = Mathf.FloorToInt((stage - 2) * 0.52f);
            if (isBoss) lv += 1;
            return Mathf.Clamp(lv, 0, PlayerStatsProfile.MaxUpgradableLevel);
        }
    }
}
