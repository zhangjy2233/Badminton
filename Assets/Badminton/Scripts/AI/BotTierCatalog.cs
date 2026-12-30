using System;
using UnityEngine;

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
        public float intelligentStrengthProbability, targetCenterChances, serveAngle, replaceAtCenterProbabilityAfterServeReception;
        public float replaceAtCenterDistanceRange, replaceMinZ, replaceMaxZ, forcePerfect, forcePerfectExhausted;
        public bool targetCenter, canMissService;
        public float earlySlow, earlyFast, lateSlow, lateFast;
        public AnimationCurve missEarly, missLate, serveDelayWeight, serveStrengthWeight, hitHeightWeight, failedHitHeightWeight;

        public float minShootDelayNextToNet, maxShootDelayNextToNet, shootOnMinDistanceFloor;
        public float shootProbability, chanceReturnFailedShuttlecock, replaceAtCenterAfterJumpedProbability;
        public float strategicReplacementPrecision, shootAngle, intelligentSendFarOnEnemyDistanceFromCenter;
        public float intelligentSendFarOnEnemyNearCenterProba, intelligentDirectionFarFromEnemyProba, falsePositivePrecision;
        public float earlyDistanceMin, earlyDistanceMax, aimMarginMin;
        public float aimMarginMax, missDelayMin, missDelayMax;
        public float skillMin, skillMax, skillSigma;
        public bool intelligentDirectionExcludeCenter, intelligentStrengthAdaptivePrecision, canJump;
        public AnimationCurve shootDelayIncreaseNextToNet, shootDelayProbaDistributionNextToNet, replaceProbaDistribution;
        public AnimationCurve intelligentDirectionShootAngleInternRepartition, intelligentStrengthPrecisionProbaDistribution, shootHeightProbaReductionSpeedBased;

        public float DelayAtNet(float normalizedDistance)
        {
            float delay=Sample(shootDelayProbaDistributionNextToNet,minShootDelayNextToNet,maxShootDelayNextToNet);
            return delay*Mathf.Clamp01(shootDelayIncreaseNextToNet.Evaluate(Mathf.Clamp01(normalizedDistance)));
        }

        public float EarlyMiss(float speed) => Mathf.Lerp(earlySlow,earlyFast,missEarly.Evaluate(speed));
        public float LateMiss(float speed) => Mathf.Lerp(lateSlow,lateFast,missLate.Evaluate(speed));
        public static float Sample(AnimationCurve weight,float min,float max)
        {
            // The original repertoire includes flat unit-weight curves (uniform draws).
            for(int i=0;i<24;i++)
            {
                float x=UnityEngine.Random.value;
                if(UnityEngine.Random.value <= weight.Evaluate(x)) return Mathf.Lerp(min,max,x);
            }
            return Mathf.Lerp(min,max,0.5f);
        }
    }

    public static class BotTierCatalog
    {
        public const int TierCount = 13;

        static readonly AnimationCurve Curve0 = new AnimationCurve(new Keyframe(0f,0f,0f,1f), new Keyframe(1f,1f,1f,0f));
        static readonly AnimationCurve Curve1 = new AnimationCurve(new Keyframe(0f,0f,2f,2f), new Keyframe(1f,1f,0f,0f));
        static readonly AnimationCurve Curve2 = new AnimationCurve(new Keyframe(0f,1f,0f,0f), new Keyframe(1f,1f,0f,0f));
        static readonly AnimationCurve Curve3 = new AnimationCurve(new Keyframe(0f,1.002533f,-0.707149f,-0.707149f), new Keyframe(1.0039062f,0.2926216f,-0.707149f,-0.707149f));
        static readonly AnimationCurve Curve4 = new AnimationCurve(new Keyframe(0f,0f,1f,1f), new Keyframe(1f,1f,1f,1f));
        static readonly AnimationCurve Curve5 = new AnimationCurve(new Keyframe(0f,0f,0f,0f), new Keyframe(1f,1f,2f,2f));
        static readonly AnimationCurve Curve6 = new AnimationCurve(new Keyframe(0.0019455f,0.9949036f,-0.6169688f,-0.6169688f), new Keyframe(1f,0.3791351f,-0.6169688f,-0.6169688f));
        static readonly AnimationCurve Curve7 = new AnimationCurve(new Keyframe(0f,1f,-0.5053759f,-0.5053759f), new Keyframe(1.0019531f,0.4936371f,-0.5053759f,-0.5053759f));
        static readonly AnimationCurve Curve8 = new AnimationCurve(new Keyframe(0f,1f,-0.266653f,-0.266653f), new Keyframe(1.0019531f,0.7328262f,-0.266653f,-0.266653f));
        static readonly AnimationCurve Curve9 = new AnimationCurve(new Keyframe(0f,0f,0f,0f), new Keyframe(0.8086571f,0.3069275f,1.3489999f,1.3489999f), new Keyframe(1f,1f,5.8867979f,5.8867979f));
        static readonly AnimationCurve Curve10 = new AnimationCurve(new Keyframe(0f,0f,0.3699328f,0.3699328f), new Keyframe(0.2522829f,0.0933277f,0f,0f), new Keyframe(0.7357215f,0.9111848f,0f,0f), new Keyframe(1f,1f,0.3360665f,0.3360665f));
        static readonly AnimationCurve Curve11 = new AnimationCurve(new Keyframe(0f,0f,0.2837083f,0.2837083f), new Keyframe(0.3378847f,0.0958607f,0f,0f), new Keyframe(0.6812476f,0.8781038f,0f,0f), new Keyframe(1f,1f,0.3824166f,0.3824166f));
        static readonly AnimationCurve Curve12 = new AnimationCurve(new Keyframe(0.0097275f,0.8575134f,0.1438862f,0.1438862f), new Keyframe(1f,1f,0.1438862f,0.1438862f));
        static readonly AnimationCurve Curve13 = new AnimationCurve(new Keyframe(0f,0f,0.2232873f,0.2232873f), new Keyframe(0.4293154f,0.0958607f,0f,0f), new Keyframe(0.5820349f,0.8882814f,0f,0f), new Keyframe(1f,1f,0.2672917f,0.2672917f));
        static readonly AnimationCurve Curve14 = new AnimationCurve(new Keyframe(0.0019455f,0.9002991f,0.0998953f,0.0998953f), new Keyframe(1f,1f,0.0998953f,0.0998953f));
        static readonly AnimationCurve Curve15 = new AnimationCurve(new Keyframe(0f,0f,0f,0f), new Keyframe(0.8f,0f,0.011081f,0.011081f), new Keyframe(1f,1f,5.8867979f,5.8867979f));

        static readonly AnimationCurve StrategyCurve0 = new AnimationCurve(new Keyframe(0f,1f,0f,-1f), new Keyframe(1f,0f,-1f,0f));
        static readonly AnimationCurve StrategyCurve1 = new AnimationCurve(new Keyframe(0f,1f,-3.5256109f,-3.5256109f), new Keyframe(1f,0f,-0.0533832f,-0.0533832f));

        private static readonly BotTierProfile[] Profiles =
        {
            new BotTierProfile
            {
                tier=BotTier.Bot_0, botId="bot_0", aliasNote="新手1", botRating=50,
                minShootDelayNextToNet=0.05f, maxShootDelayNextToNet=0.5f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0.05f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=10f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=1f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0.5f,
                aimMarginMax=2f, missDelayMin=1f, missDelayMax=1.2f,
                skillMin=0.9f, skillMax=1f, skillSigma=0.1f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve0, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve0, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve0,
                skillPointsMultiplierMean=1f, useOnBoardProperties=true, baseMovingSpeed=3.25f, baseReplaceSpeed=1.5f, basePrecision=0.5f,
                attackHeightMin=0.2f, attackHeightMax=2f,
                shootStrengthMin=0.2f, shootStrengthMax=0.6f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=2f, chanceToReturnSuperSmash=0f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=false, intelligentDirectionProbability=0.8f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=false, anticipateFaultProbability=0f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.95f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.2f, earlyFast=0f, missEarlyMaxProba=0.2f, missEarly=Curve0,
                lateSlow=0f, lateFast=0.8f, missLateMaxProba=0.8f, missLate=Curve1,
                serveDelayWeight=Curve2, serveStrengthWeight=Curve2, hitHeightWeight=Curve3, failedHitHeightWeight=Curve3,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_1, botId="bot_1", aliasNote="新手2", botRating=100,
                minShootDelayNextToNet=0.05f, maxShootDelayNextToNet=0.5f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0.05f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=10f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=1f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0.5f,
                aimMarginMax=2f, missDelayMin=1f, missDelayMax=1.2f,
                skillMin=0.9f, skillMax=1f, skillSigma=0.1f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve0, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve0, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve0,
                skillPointsMultiplierMean=1f, useOnBoardProperties=true, baseMovingSpeed=3.25f, baseReplaceSpeed=1.5f, basePrecision=0.5f,
                attackHeightMin=0.2f, attackHeightMax=2f,
                shootStrengthMin=0.2f, shootStrengthMax=0.6f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=2f, chanceToReturnSuperSmash=0f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=false, intelligentDirectionProbability=0.8f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=false, anticipateFaultProbability=0f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.95f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.2f, earlyFast=0f, missEarlyMaxProba=0.2f, missEarly=Curve0,
                lateSlow=0f, lateFast=0.8f, missLateMaxProba=0.8f, missLate=Curve1,
                serveDelayWeight=Curve2, serveStrengthWeight=Curve2, hitHeightWeight=Curve3, failedHitHeightWeight=Curve3,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_2, botId="bot_2", aliasNote="校园入门", botRating=150,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0.025f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=15f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=1f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.5f, missDelayMax=1f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.05f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve4, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.2f, attackHeightMax=2.5f,
                shootStrengthMin=0.2f, shootStrengthMax=0.6f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=0f, chanceToReturnSuperSmash=0.05f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=false, intelligentDirectionProbability=0.8f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=false, anticipateFaultProbability=0f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.8f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.2f, earlyFast=0f, missEarlyMaxProba=0.2f, missEarly=Curve0,
                lateSlow=0f, lateFast=0.8f, missLateMaxProba=0.8f, missLate=Curve1,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve4, hitHeightWeight=Curve3, failedHitHeightWeight=Curve3,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_3, botId="bot_3", aliasNote="默认/Easy", botRating=200,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=20f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=1f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.5f, missDelayMax=1f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.05f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve4, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.2f, attackHeightMax=3.2f,
                shootStrengthMin=0.2f, shootStrengthMax=0.6f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=0f, chanceToReturnSuperSmash=0.05f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=false, intelligentDirectionProbability=0.8f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=false, anticipateFaultProbability=0f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.65f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.1f, earlyFast=0f, missEarlyMaxProba=0.1f, missEarly=Curve0,
                lateSlow=0f, lateFast=0.8f, missLateMaxProba=0.8f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve4, hitHeightWeight=Curve6, failedHitHeightWeight=Curve6,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_4, botId="bot_4", aliasNote="街头入门", botRating=250,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=20f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=1f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=1f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve4, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.05f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.2f, attackHeightMax=3.3f,
                shootStrengthMin=0.1f, shootStrengthMax=0.7f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=0f, chanceToReturnSuperSmash=0.1f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0.05f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=true, intelligentDirectionProbability=0.08f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=true, anticipateFaultProbability=0.1f, falsePositiveProbability=0.3f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.6f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.05f, earlyFast=0f, missEarlyMaxProba=0.05f, missEarly=Curve5,
                lateSlow=0f, lateFast=0.8f, missLateMaxProba=0.8f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve4, hitHeightWeight=Curve7, failedHitHeightWeight=Curve7,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_5, botId="bot_5", aliasNote="街头主力", botRating=400,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=20f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=0.5f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=1f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve4, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.05f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=0.7f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=0f, chanceToReturnSuperSmash=0.125f, jumpChances=0.9f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=false, intelligentShootAngleProbability=0f, intelligentDirection=true, intelligentDirectionProbability=0.12f,
                intelligentStrength=false, intelligentStrengthPrecision=5f, intelligentStrengthProbability=1f,
                anticipateFault=true, anticipateFaultProbability=0.15f, falsePositiveProbability=0.3f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.4f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.05f, earlyFast=0f, missEarlyMaxProba=0.05f, missEarly=Curve5,
                lateSlow=0f, lateFast=0.75f, missLateMaxProba=0.75f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve4, hitHeightWeight=Curve8, failedHitHeightWeight=Curve8,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_6, botId="bot_6", aliasNote="公园进阶", botRating=500,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0f,
                strategicReplacementPrecision=0.2f, shootAngle=20f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=0.25f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=0.9f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=false, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.05f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=0.7f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.5f,
                angleModifier=0f, chanceToReturnSuperSmash=0.125f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0f, replaceAtCenterDelayAfterShoot=0.9f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0.2f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=0.15f,
                intelligentStrength=true, intelligentStrengthPrecision=5f, intelligentStrengthProbability=0.5f,
                anticipateFault=true, anticipateFaultProbability=0.2f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.4f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.025f, earlyFast=0f, missEarlyMaxProba=0.025f, missEarly=Curve9,
                lateSlow=0f, lateFast=0.75f, missLateMaxProba=0.75f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve10, hitHeightWeight=Curve2, failedHitHeightWeight=Curve2,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_7, botId="bot_7", aliasNote="解锁回中", botRating=600,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.1f,
                strategicReplacementPrecision=0.2f, shootAngle=10f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.5f, intelligentDirectionFarFromEnemyProba=0.25f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=0.8f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=false, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=0.7f,
                serveStrengthMin=0.2f, serveStrengthMax=0.6f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.2f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.1f, replaceAtCenterDelayAfterShoot=0.5f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=0.8f, replaceAtCenterDistanceRange=1f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=0.35f,
                intelligentStrength=true, intelligentStrengthPrecision=5f, intelligentStrengthProbability=0.55f,
                anticipateFault=true, anticipateFaultProbability=0.35f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=true, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.025f, earlyFast=0f, missEarlyMaxProba=0.025f, missEarly=Curve9,
                lateSlow=0f, lateFast=0.75f, missLateMaxProba=0.75f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve11, hitHeightWeight=Curve12, failedHitHeightWeight=Curve12,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_8, botId="bot_8", aliasNote="Expert", botRating=800,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.2f,
                strategicReplacementPrecision=0.2f, shootAngle=10f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.8f, intelligentDirectionFarFromEnemyProba=0.75f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=0.8f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=true, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=1f,
                serveStrengthMin=0.2f, serveStrengthMax=1f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.35f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.2f, replaceAtCenterDelayAfterShoot=0.4f, strategicReplacementProbability=0f,
                replaceAtCenterProbabilityAfterServeReception=1f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=0.55f,
                intelligentStrength=true, intelligentStrengthPrecision=5f, intelligentStrengthProbability=0.6f,
                anticipateFault=true, anticipateFaultProbability=0.6f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=false, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.025f, earlyFast=0f, missEarlyMaxProba=0.025f, missEarly=Curve9,
                lateSlow=0f, lateFast=0.5f, missLateMaxProba=0.5f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve13, hitHeightWeight=Curve14, failedHitHeightWeight=Curve14,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_9, botId="bot_9", aliasNote="Pro", botRating=1000,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=0.65f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.2f,
                strategicReplacementPrecision=1f, shootAngle=10f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.8f, intelligentDirectionFarFromEnemyProba=0.75f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.3f, missDelayMax=0.6f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=true, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve0, shootDelayProbaDistributionNextToNet=Curve1, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=1f,
                serveStrengthMin=0.2f, serveStrengthMax=1f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.6f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.2f, replaceAtCenterDelayAfterShoot=0.4f, strategicReplacementProbability=0.02f,
                replaceAtCenterProbabilityAfterServeReception=1f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=0.95f,
                intelligentStrength=true, intelligentStrengthPrecision=5f, intelligentStrengthProbability=0.95f,
                anticipateFault=true, anticipateFaultProbability=0.6f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=false, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0.025f, earlyFast=0f, missEarlyMaxProba=0.025f, missEarly=Curve9,
                lateSlow=0f, lateFast=0.15f, missLateMaxProba=0.15f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve13, hitHeightWeight=Curve14, failedHitHeightWeight=Curve14,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_10, botId="bot_10", aliasNote="高段位", botRating=1200,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=0.2f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.35f,
                strategicReplacementPrecision=1f, shootAngle=2f, intelligentSendFarOnEnemyDistanceFromCenter=0.5f,
                intelligentSendFarOnEnemyNearCenterProba=0.8f, intelligentDirectionFarFromEnemyProba=0.75f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1.5f, missDelayMin=0.2f, missDelayMax=0.3f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=true, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve1, shootDelayProbaDistributionNextToNet=Curve4, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=1f,
                serveStrengthMin=0.2f, serveStrengthMax=1f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.66f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.35f, replaceAtCenterDelayAfterShoot=0.4f, strategicReplacementProbability=0.05f,
                replaceAtCenterProbabilityAfterServeReception=1f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=1f,
                intelligentStrength=true, intelligentStrengthPrecision=5f, intelligentStrengthProbability=0.6f,
                anticipateFault=true, anticipateFaultProbability=0.6f, falsePositiveProbability=0.2f, forceTargetInsideTerrainProba=0f,
                targetCenter=false, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0f, earlyFast=0.01f, missEarlyMaxProba=0.01f, missEarly=Curve15,
                lateSlow=0f, lateFast=0.05f, missLateMaxProba=0.05f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve13, hitHeightWeight=Curve14, failedHitHeightWeight=Curve14,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_11, botId="bot_11", aliasNote="世界巡回", botRating=1200,
                minShootDelayNextToNet=0.1f, maxShootDelayNextToNet=0.2f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.7f,
                strategicReplacementPrecision=1f, shootAngle=0f, intelligentSendFarOnEnemyDistanceFromCenter=1f,
                intelligentSendFarOnEnemyNearCenterProba=0.85f, intelligentDirectionFarFromEnemyProba=0.85f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1f, missDelayMin=0.2f, missDelayMax=0.3f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=true, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve1, shootDelayProbaDistributionNextToNet=Curve4, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=1f,
                serveStrengthMin=0.2f, serveStrengthMax=1f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.8f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.5f, replaceAtCenterDelayAfterShoot=0.4f, strategicReplacementProbability=0.2f,
                replaceAtCenterProbabilityAfterServeReception=1f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=1f,
                intelligentStrength=true, intelligentStrengthPrecision=0f, intelligentStrengthProbability=1f,
                anticipateFault=true, anticipateFaultProbability=0.8f, falsePositiveProbability=0f, forceTargetInsideTerrainProba=1f,
                targetCenter=false, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0f, earlyFast=0.01f, missEarlyMaxProba=0.01f, missEarly=Curve15,
                lateSlow=0f, lateFast=0f, missLateMaxProba=0f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve13, hitHeightWeight=Curve14, failedHitHeightWeight=Curve14,
            },
            new BotTierProfile
            {
                tier=BotTier.Bot_12, botId="bot_12", aliasNote="终极", botRating=1200,
                minShootDelayNextToNet=0.05f, maxShootDelayNextToNet=0.1f, shootOnMinDistanceFloor=1.5f,
                shootProbability=1f, chanceReturnFailedShuttlecock=0f, replaceAtCenterAfterJumpedProbability=0.7f,
                strategicReplacementPrecision=1f, shootAngle=0f, intelligentSendFarOnEnemyDistanceFromCenter=1f,
                intelligentSendFarOnEnemyNearCenterProba=0.85f, intelligentDirectionFarFromEnemyProba=0.85f, falsePositivePrecision=0.2f,
                earlyDistanceMin=0.5f, earlyDistanceMax=1.5f, aimMarginMin=0f,
                aimMarginMax=1f, missDelayMin=0.2f, missDelayMax=0.3f,
                skillMin=0.7f, skillMax=2f, skillSigma=0.2f,
                intelligentDirectionExcludeCenter=true, intelligentStrengthAdaptivePrecision=true, canJump=true,
                shootDelayIncreaseNextToNet=StrategyCurve1, shootDelayProbaDistributionNextToNet=Curve4, replaceProbaDistribution=Curve0,
                intelligentDirectionShootAngleInternRepartition=Curve1, intelligentStrengthPrecisionProbaDistribution=Curve4, shootHeightProbaReductionSpeedBased=Curve4,
                skillPointsMultiplierMean=1.1f, useOnBoardProperties=false, baseMovingSpeed=3.5f, baseReplaceSpeed=2f, basePrecision=0.65f,
                attackHeightMin=0.1f, attackHeightMax=3.3f,
                shootStrengthMin=0.05f, shootStrengthMax=1f,
                serveStrengthMin=0.2f, serveStrengthMax=1f,
                serveDelayMin=1f, serveDelayMax=1.25f,
                angleModifier=0f, chanceToReturnSuperSmash=0.8f, jumpChances=1f, serveAngle=10f,
                replaceAtCenterProbability=0.9f, replaceAtCenterDelayAfterShoot=0.4f, strategicReplacementProbability=0.05f,
                replaceAtCenterProbabilityAfterServeReception=1f, replaceAtCenterDistanceRange=0.5f,
                intelligentShootAngle=true, intelligentShootAngleProbability=1f, intelligentDirection=true, intelligentDirectionProbability=1f,
                intelligentStrength=true, intelligentStrengthPrecision=0f, intelligentStrengthProbability=1f,
                anticipateFault=true, anticipateFaultProbability=0.8f, falsePositiveProbability=0f, forceTargetInsideTerrainProba=1f,
                targetCenter=false, targetCenterChances=0.1f, canMissService=false,
                replaceMinZ=2f, replaceMaxZ=2f, forcePerfect=0f, forcePerfectExhausted=0f,
                earlySlow=0f, earlyFast=0.01f, missEarlyMaxProba=0.01f, missEarly=Curve15,
                lateSlow=0f, lateFast=0f, missLateMaxProba=0f, missLate=Curve5,
                serveDelayWeight=Curve4, serveStrengthWeight=Curve13, hitHeightWeight=Curve14, failedHitHeightWeight=Curve14,
            },
        };

        public static BotTierProfile GetProfile(BotTier tier)
        {
            int idx = (int)tier;
            if (idx < 0 || idx >= Profiles.Length) idx = (int)BotTier.Bot_3;
            return Profiles[idx];
        }
    }
}
