using System;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 verified parameter table extracted from original bot_0..bot_12,
    /// PlayerStrategyDifficulty *.asset, and PlayerPropertiesOnBoard.asset files.
    /// </summary>
    [Serializable]
    public struct BotTierProfile
    {
        public BotTier tier;
        public string botId;
        public string aliasNote;
        public int botRating;
        public float skillPointsMultiplierMean;

        // PlayerPropertiesOnBoard.asset override (bot_0 & bot_1 only)
        public bool useOnBoardProperties;
        public float baseMovingSpeed;
        public float baseReplaceSpeed;
        public float basePrecision;

        // Exact PlayerStrategyDifficulty shoot/attack limits
        public float attackHeightMin;
        public float attackHeightMax;     // bot_0/1 = 2.0m (below Smash box!), bot_2 = 2.5m, bot_3 = 3.2m, bot_4..12 = 3.3m
        public float shootStrengthMin;    // normalized 0..1 (original 0..10 / 10f)
        public float shootStrengthMax;    // bot_0..3 = 0.60, bot_4..7 = 0.70, bot_8..12 = 1.00
        public float serveStrengthMin;
        public float serveStrengthMax;
        public float angleModifier;       // bot_0/1 = +2 deg loft, bot_2..12 = 0

        public float serveDelayMin;
        public float serveDelayMax;

        public float missEarlyMaxProba;
        public float missLateMaxProba;
        public float chanceToReturnSuperSmash;

        public float replaceAtCenterProbability;
        public float replaceAtCenterDelayAfterShoot;
        public float strategicReplacementProbability;

        public float jumpChances;

        public bool intelligentShootAngle;
        public float intelligentShootAngleProbability;
        public bool intelligentDirection;
        public float intelligentDirectionProbability;
        public bool intelligentStrength;
        public float intelligentStrengthPrecision;
        public float forceTargetInsideTerrainProba;

        public bool anticipateFault;
        public float anticipateFaultProbability;
        public float falsePositiveProbability;
    }

    public static class BotTierCatalog
    {
        public const int TierCount = 13;

        private static readonly BotTierProfile[] Profiles =
        {
            // bot_0: Onboarding match 1 (PlayerStrategyDifficulty OnBoard 0 + PlayerPropertiesOnBoard, rating 50)
            new BotTierProfile
            {
                tier = BotTier.Bot_0, botId = "bot_0", aliasNote = "新手1", botRating = 50,
                skillPointsMultiplierMean = 1.00f,
                useOnBoardProperties = true, baseMovingSpeed = 3.25f, baseReplaceSpeed = 1.5f, basePrecision = 0.50f,
                attackHeightMin = 0.2f, attackHeightMax = 2.0f,
                shootStrengthMin = 0.20f, shootStrengthMax = 0.60f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 2f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.200f, missLateMaxProba = 0.80f, chanceToReturnSuperSmash = 0.000f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = false, intelligentDirectionProbability = 0.00f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = false, anticipateFaultProbability = 0.00f, falsePositiveProbability = 0.20f
            },
            // bot_1: Onboarding match 2 (PlayerStrategyDifficulty OnBoard 0 + PlayerPropertiesOnBoard, rating 100)
            new BotTierProfile
            {
                tier = BotTier.Bot_1, botId = "bot_1", aliasNote = "新手2", botRating = 100,
                skillPointsMultiplierMean = 1.00f,
                useOnBoardProperties = true, baseMovingSpeed = 3.25f, baseReplaceSpeed = 1.5f, basePrecision = 0.50f,
                attackHeightMin = 0.2f, attackHeightMax = 2.0f,
                shootStrengthMin = 0.20f, shootStrengthMax = 0.60f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 2f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.200f, missLateMaxProba = 0.80f, chanceToReturnSuperSmash = 0.000f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = false, intelligentDirectionProbability = 0.00f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = false, anticipateFaultProbability = 0.00f, falsePositiveProbability = 0.20f
            },
            // bot_2: Area 1 New York starter (PlayerStrategyDifficulty 2, rating 150)
            new BotTierProfile
            {
                tier = BotTier.Bot_2, botId = "bot_2", aliasNote = "纽约入门", botRating = 150,
                skillPointsMultiplierMean = 1.00f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.2f, attackHeightMax = 2.5f,
                shootStrengthMin = 0.20f, shootStrengthMax = 0.60f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.200f, missLateMaxProba = 0.80f, chanceToReturnSuperSmash = 0.050f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = false, intelligentDirectionProbability = 0.00f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = false, anticipateFaultProbability = 0.00f, falsePositiveProbability = 0.20f
            },
            // bot_3: Default bot / bot_easy alias (PlayerStrategyDifficulty 3, rating 200)
            new BotTierProfile
            {
                tier = BotTier.Bot_3, botId = "bot_3", aliasNote = "默认/Easy", botRating = 200,
                skillPointsMultiplierMean = 1.00f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.2f, attackHeightMax = 3.2f,
                shootStrengthMin = 0.20f, shootStrengthMax = 0.60f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.100f, missLateMaxProba = 0.80f, chanceToReturnSuperSmash = 0.050f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = false, intelligentDirectionProbability = 0.00f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = false, anticipateFaultProbability = 0.00f, falsePositiveProbability = 0.20f
            },
            // bot_4: Area 1-2 transition, unlocks intelligentDirection & anticipateFault (rating 250)
            new BotTierProfile
            {
                tier = BotTier.Bot_4, botId = "bot_4", aliasNote = "悉尼入门", botRating = 250,
                skillPointsMultiplierMean = 1.05f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.2f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.10f, shootStrengthMax = 0.70f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.050f, missLateMaxProba = 0.80f, chanceToReturnSuperSmash = 0.100f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.08f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.10f, falsePositiveProbability = 0.30f
            },
            // bot_5: Area 2 Sydney core (rating 400)
            new BotTierProfile
            {
                tier = BotTier.Bot_5, botId = "bot_5", aliasNote = "悉尼主力", botRating = 400,
                skillPointsMultiplierMean = 1.05f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 0.70f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.050f, missLateMaxProba = 0.75f, chanceToReturnSuperSmash = 0.125f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 0.90f,
                intelligentShootAngle = false, intelligentShootAngleProbability = 0.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.12f,
                intelligentStrength = false, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.15f, falsePositiveProbability = 0.30f
            },
            // bot_6: Major watershed - unlocks intelligentShootAngle & intelligentStrength (rating 500)
            new BotTierProfile
            {
                tier = BotTier.Bot_6, botId = "bot_6", aliasNote = "东京质变", botRating = 500,
                skillPointsMultiplierMean = 1.05f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 0.70f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.5f,
                missEarlyMaxProba = 0.025f, missLateMaxProba = 0.75f, chanceToReturnSuperSmash = 0.125f,
                replaceAtCenterProbability = 0.00f, replaceAtCenterDelayAfterShoot = 0.9f, strategicReplacementProbability = 0.00f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.15f,
                intelligentStrength = true, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.20f, falsePositiveProbability = 0.20f
            },
            // bot_7: Unlocks replaceAtCenter (rating 600)
            new BotTierProfile
            {
                tier = BotTier.Bot_7, botId = "bot_7", aliasNote = "解锁回中", botRating = 600,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 0.70f,
                serveStrengthMin = 0.20f, serveStrengthMax = 0.60f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.025f, missLateMaxProba = 0.75f, chanceToReturnSuperSmash = 0.200f,
                replaceAtCenterProbability = 0.10f, replaceAtCenterDelayAfterShoot = 0.5f, strategicReplacementProbability = 0.00f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.35f,
                intelligentStrength = true, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.35f, falsePositiveProbability = 0.20f
            },
            // bot_8: bot_expert alias - unlocks full 10/10 shootStrength! (rating 800)
            new BotTierProfile
            {
                tier = BotTier.Bot_8, botId = "bot_8", aliasNote = "Expert", botRating = 800,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 1.00f,
                serveStrengthMin = 0.20f, serveStrengthMax = 1.00f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.025f, missLateMaxProba = 0.50f, chanceToReturnSuperSmash = 0.350f,
                replaceAtCenterProbability = 0.20f, replaceAtCenterDelayAfterShoot = 0.4f, strategicReplacementProbability = 0.00f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.55f,
                intelligentStrength = true, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.60f, falsePositiveProbability = 0.20f
            },
            // bot_9: bot_pro alias, unlocks strategicReplacement (rating 1000)
            new BotTierProfile
            {
                tier = BotTier.Bot_9, botId = "bot_9", aliasNote = "Pro", botRating = 1000,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 1.00f,
                serveStrengthMin = 0.20f, serveStrengthMax = 1.00f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.025f, missLateMaxProba = 0.15f, chanceToReturnSuperSmash = 0.600f,
                replaceAtCenterProbability = 0.20f, replaceAtCenterDelayAfterShoot = 0.4f, strategicReplacementProbability = 0.02f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 0.95f,
                intelligentStrength = true, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.60f, falsePositiveProbability = 0.20f
            },
            // bot_10: High-league Taipei/London/Seoul (rating 1200)
            new BotTierProfile
            {
                tier = BotTier.Bot_10, botId = "bot_10", aliasNote = "高段位", botRating = 1200,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 1.00f,
                serveStrengthMin = 0.20f, serveStrengthMax = 1.00f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.010f, missLateMaxProba = 0.05f, chanceToReturnSuperSmash = 0.660f,
                replaceAtCenterProbability = 0.35f, replaceAtCenterDelayAfterShoot = 0.4f, strategicReplacementProbability = 0.05f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 1.00f,
                intelligentStrength = true, intelligentStrengthPrecision = 5f, forceTargetInsideTerrainProba = 0f,
                anticipateFault = true, anticipateFaultProbability = 0.60f, falsePositiveProbability = 0.20f
            },
            // bot_11: World Tour elite - 0% late miss, 0 scatter, force inside terrain (rating 1200)
            new BotTierProfile
            {
                tier = BotTier.Bot_11, botId = "bot_11", aliasNote = "世界巡回", botRating = 1200,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 1.00f,
                serveStrengthMin = 0.20f, serveStrengthMax = 1.00f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.010f, missLateMaxProba = 0.00f, chanceToReturnSuperSmash = 0.800f,
                replaceAtCenterProbability = 0.50f, replaceAtCenterDelayAfterShoot = 0.4f, strategicReplacementProbability = 0.20f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 1.00f,
                intelligentStrength = true, intelligentStrengthPrecision = 0f, forceTargetInsideTerrainProba = 1f,
                anticipateFault = true, anticipateFaultProbability = 0.80f, falsePositiveProbability = 0.00f
            },
            // bot_12: Ultimate tier - 90% center recovery (rating 1200)
            new BotTierProfile
            {
                tier = BotTier.Bot_12, botId = "bot_12", aliasNote = "终极", botRating = 1200,
                skillPointsMultiplierMean = 1.10f,
                useOnBoardProperties = false, baseMovingSpeed = 3.5f, baseReplaceSpeed = 2.0f, basePrecision = 0.65f,
                attackHeightMin = 0.1f, attackHeightMax = 3.3f,
                shootStrengthMin = 0.05f, shootStrengthMax = 1.00f,
                serveStrengthMin = 0.20f, serveStrengthMax = 1.00f, angleModifier = 0f,
                serveDelayMin = 1.0f, serveDelayMax = 1.2f,
                missEarlyMaxProba = 0.010f, missLateMaxProba = 0.00f, chanceToReturnSuperSmash = 0.800f,
                replaceAtCenterProbability = 0.90f, replaceAtCenterDelayAfterShoot = 0.4f, strategicReplacementProbability = 0.05f,
                jumpChances = 1.00f,
                intelligentShootAngle = true, intelligentShootAngleProbability = 1.00f,
                intelligentDirection = true, intelligentDirectionProbability = 1.00f,
                intelligentStrength = true, intelligentStrengthPrecision = 0f, forceTargetInsideTerrainProba = 1f,
                anticipateFault = true, anticipateFaultProbability = 0.80f, falsePositiveProbability = 0.00f
            }
        };

        public static BotTierProfile GetProfile(BotTier tier)
        {
            int idx = (int)tier;
            if (idx < 0 || idx >= Profiles.Length) idx = (int)BotTier.Bot_3;
            return Profiles[idx];
        }
    }
}
