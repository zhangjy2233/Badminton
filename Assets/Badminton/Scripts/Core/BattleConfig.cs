using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Court, movement and flight settings from GameSettings.asset,
    /// PlayerProperties.asset, ScoreModuleSettings.asset, and MainScene Shuttlecock component.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleConfig", menuName = "Badminton/Battle Config")]
    public class BattleConfig : ScriptableObject
    {
        [Header("Court Dimensions (GameSettings)")]
        public Vector3 terrainDimensions = new Vector3(5.67f, 0.05f, 6.66f);
        public Vector3 terrainCenter = new Vector3(0f, 0f, 3.37f);
        public Vector3 serviceZoneDimensions = new Vector3(2.87f, 0.05f, 4.72f);
        public Vector3 serviceZoneCenter = new Vector3(1.41f, 0f, 4.34f);
        public Vector3 terrainSwipeTargetDimensions = new Vector3(5.5f, 0.05f, 6.32f);
        public Vector3 terrainSwipeTargetCenter = new Vector3(0f, 0f, 3.47f);
        public float shuttleFloorHitWidth = 0.1f;
        public float shuttleFloorHitWidthTolerance = 0.01f;

        [Header("Match & Scoring Rules (Exact ScoreModuleSettings & GameSettings)")]
        public int matchPointsToWin = 5;
        public float serveMaxDuration = 10f;
        public float presentationDelay = 0.2f;
        public float scoreDuration = 2f;
        public float lookInOutDuration = 0.5f;

        [Header("Shuttlecock Aerodynamics (Exact MainScene Shuttlecock)")]
        public float netHeight = 1.6f;
        public float minHeight = 0.5f;
        public float maxHeight = 3.0f;
        public float gravity = 9.81f;
        public float drag = 1.8f;
        public float v0Ref = 20f;
        public float v0Delta = 8f;
        public float ballisticPrecision = 25f;
        public float shuttleCockSpeed = 1.15f;
        public float smashSpeedAmount = 0.4f;
        public float perfectSpeedAmount = 0.2f;
        public float goodSpeedAmount = 0f;
        public float failSpeedAmount = -0.1f;
        public float superAngleReduction = 4f;
        public float forceOnFall = 3f;

        [Header("8-Corner Launch Angles (Degrees)")]
        public float angleBottomNearShort = 75f;
        public float angleBottomNearLong = 57.8f;
        public float angleBottomFarShort = 32f;
        public float angleBottomFarLong = 32f;
        public float angleTopNearShort = 15f;
        public float angleTopNearLong = -15f;
        public float angleTopFarShort = 15f;
        public float angleTopFarLong = 0f;

        [Header("Diagonal Angle Optimization")]
        public bool optimizeDiags = true;
        public float diagAngleReductionMin = 10f;
        public float diagAngleReductionMax = 35f;
        public float diagsEfficiency = 0.2f;


        [Header("Swipe Controls (Exact GameSettings.adminDefaultSettings)")]
        public float swipeSensitivity = 0.75f;
        public float swipeDownSensitivityReduction = 0.15f;
        public float minSwipeDistPixels = 28f;
        public float maxSwipeDistPixels = 420f;
        public float tapMaxPixels = 30f;
        public float tapMaxDuration = 0.25f;
        public float smashMinSpeed = 0.394f;
        public float dropShotMaxSpeed = 0.198f;
        public float dropShotDistanceNet = 2.0f;

        [Header("Player Movement & Energy (Exact PlayerProperties.asset)")]
        public float movingSpeed = 3.5f;
        public float servingReplaceSpeed = 5.0f;
        public float replaceSpeedTap = 4.0f;
        public float replaceSpeed = 2.0f;
        public float replaceAtDistanceFromNet = 3.5f;
        public float rotateSpeed = 5f;
        public float stopDistance = 0.2f;
        public float goToOffsetSpeed = 5f;
        public float hitDuration = 0.4f;
        public float smashDuration = 0.4f;
        public float throwDuration = 1.35f;
        public float failShuttleHeight = 0.6f;
        public Vector3 defaultServeOffset = new Vector3(0.6f, 0f, 3.0f);

        [Header("Energy System")]
        public float baseEnergy = 100f;
        public float energyRegenPercentPerSec = 0.2f;
        public float exhaustedEnergyThresholdPercent = 10f;
        public float exhaustedEnergySlowPercent = 80f;
        public float energyCostPerSmash = 3f;
        public float energyCostPerJump = 8f;
        public float energyCostPerHit = 2f;
        public float energyCostMovingPerSec = 3f;
        public float energyCostReplacePerSec = 2f;

        [Header("Hit Boundaries (Player Local Space, Facing +Z Toward Net)")]
        public HitBoundaries[] hitFrontBoundaries = new[] { new HitBoundaries(new Vector3(-0.5f, 0f, 1.5f), new Vector3(0.5f, 2f, 3f)) };
        public HitBoundaries[] hitFrontMissBoundaries = new[] { new HitBoundaries(new Vector3(-0.5f, 0f, 3f), new Vector3(0.5f, 2f, 6f)) };
        public HitBoundaries hitSmashBoundaries = new HitBoundaries(new Vector3(-1.0f, 2.0f, -1.0f), new Vector3(1.0f, 3.7f, 2.0f));
        public HitBoundaries hitSuperSmashBoundaries = new HitBoundaries(new Vector3(-1.2f, 2.0f, -1.0f), new Vector3(1.2f, 3.6f, 2.0f));
        public HitBoundaries hitCenterBoundaries = new HitBoundaries(new Vector3(-0.2f, 0f, -1f), new Vector3(0.2f, 2f, 1.5f));
        public HitBoundaries hitRightBoundaries = new HitBoundaries(new Vector3(0.2f, 0f, -1f), new Vector3(1.4f, 2f, 1.5f));
        public HitBoundaries hitLeftBoundaries = new HitBoundaries(new Vector3(-1.4f, 0f, -1f), new Vector3(-0.2f, 2f, 1.5f));

        [Header("Local Animation Hit Offsets (Exact PlayerProperties.asset)")]
        public Vector3 smashHitOffset = new Vector3(0f, 2.72f, 0.3f);
        public Vector3 rightHitOffset = new Vector3(1.21f, 0.9f, 0f);
        public Vector3 middleHitOffset = new Vector3(0f, 0.75f, 0.57f);
        public Vector3 throwShotOffset = new Vector3(0f, 0.63f, 1.35f);
        public Vector3 leftHitOffset = new Vector3(-0.85f, 0.9f, 0f);

        [Header("Shot Depth & Out Risk")]
        public float lobDistanceFarRatio = 0.7f;
        public float lobDistanceNearRatio = 1.0f;
        public float dropShotNearEfficiency = 0.8f;
        public float dropShotFarEfficiency = 0.8f;
        public float outTerrainAmount = 0.5f;
        public float precisionScatterRadius = 0.28f;

        [Header("Original movement, energy and input settings")]
        public float energyCostReplaceManualPerSec = 2f;
        public float energyCostManualReplace = 2f;
        public float energyCostBoostMovingSpeed = 10f;
        public float accelerationDuration = 0.35f;
        public float accelerationAmount = 0.2f;
        public float decelerateAtDistanceFromTarget = 1.5f;
        public float decelerationDuration = 0.4f;
        public float inertiaMaxDuration = 1.5f;
        public float slowMovementAtDistance = 0.25f;
        public float jumpMinHeight = 2f;
        public float jumpMaxHeight = 3f;
        public float outTerrainChance = 1f;
        public bool superOnlyOnSmash = true;
        public bool superOnFailOnly = true;
        public bool energyCostDependsOnSpeed = true;
        public bool tapToMove = true;
        public bool movingToShuttlecockAuto = true;
        public float minSwipeTotalSpeedDuration = 0.05f;
        public float maxSwipeTotalSpeedDuration = 0.4f;
        public float swipeDurationDetection = 0.2f;
        public float maxDownSwipeSpeed = 500f;
        public float minSwipeDist = 0.01f;
        public float maxSwipeDist = 2f;
        public float minSwipeSpeed = 0.5f;
        public float maxSwipeSpeed = 1000f;
        public bool enablePrecision = false;
        public float tapToMoveServeZoneReducer = 0.9f;
        public float tapToMoveTerrainWidthMultiplier = 1f;
        public float minDecelerationTime = 0.3f;
        public float maxDecelerationTime = 0.6f;
        public float shortNearServeAngleReduction = 40f;
        public float shortFarServeAngleReduction = 10f;
        public float realSpeedMin = 5f;
        public float realSpeedMax = 20f;
        public float shootDelayMs = 50f;
        public Vector3 handOffset = new Vector3(0.149f, 0.2547f, -0.0146f);
        public AnimationCurve diagAngleReductionCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(0.5006567f, 0.0006785f, -0.0202614f, 0.0612935f),
            new Keyframe(1f, 1f, -0f, -0f));
        public AnimationCurve energyRegenCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 2f, 2f),
            new Keyframe(1f, 1f, 0f, 0f));
        public AnimationCurve outTerrainWidthProgression = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f),
            new Keyframe(0.8086571f, 0.3069275f, 1.349f, 1.349f),
            new Keyframe(1f, 1f, 5.8867979f, 5.8867979f));
        public AnimationCurve shortServeAngleReductionEasing = new AnimationCurve(
            new Keyframe(0f, 1.0021973f, 0f, 0f),
            new Keyframe(0.2255087f, 0.9997895f, -0.0061096f, -0.0061096f),
            new Keyframe(0.6004924f, -0.000485f, -0.0148572f, -0.0148572f),
            new Keyframe(0.9999907f, 0.0018127f, 0.046684f, 0.046684f));
        public AnimationCurve playerAcceleration = new AnimationCurve(
            new Keyframe(-2.29e-05f, 1f, 0.024219f, 0.024219f),
            new Keyframe(1.0000229f, 0f, -2.6779058f, -2.6779058f));
        public AnimationCurve playerDeceleration = new AnimationCurve(
            new Keyframe(0.0019455f, 1f, -1.5771587f, -1.5771587f),
            new Keyframe(1f, 0.4910927f, -1.53e-05f, -1.53e-05f));
        public AnimationCurve lobProgression = new AnimationCurve(
            new Keyframe(0f, -0.002533f, 0.753189f, 0.753189f),
            new Keyframe(0.9999924f, 0.7506503f, 0.753189f, 0.753189f));

        /// <summary>
        /// Half-court bounds for PlayerOne (z < 0) or PlayerTwo (z > 0).
        /// </summary>
        public Bounds GetCourtBounds(PlayerType side)
        {
            float sign = side == PlayerType.PlayerOne ? -1f : 1f;
            Vector3 center = new Vector3(terrainCenter.x, terrainCenter.y, terrainCenter.z * sign);
            return new Bounds(center, terrainDimensions);
        }

        /// <summary>
        /// Swipe target projection bounds on the opponent's half court.
        /// </summary>
        public Bounds GetSwipeTargetBounds(PlayerType targetSide)
        {
            float sign = targetSide == PlayerType.PlayerOne ? -1f : 1f;
            Vector3 center = new Vector3(terrainSwipeTargetCenter.x, terrainSwipeTargetCenter.y, terrainSwipeTargetCenter.z * sign);
            return new Bounds(center, terrainSwipeTargetDimensions);
        }

        /// <summary>
        /// Service court box on targetSide. serveSide = +1 (right of PlayerOne) or -1 (left of PlayerOne).
        /// </summary>
        public Bounds GetServiceZoneBounds(PlayerType targetSide, int serveSideSign)
        {
            float zSign = targetSide == PlayerType.PlayerOne ? -1f : 1f;
            Vector3 center = new Vector3(serviceZoneCenter.x * serveSideSign, serviceZoneCenter.y, serviceZoneCenter.z * zSign);
            return new Bounds(center, serviceZoneDimensions);
        }
    }
}
