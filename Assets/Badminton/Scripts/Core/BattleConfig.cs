using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// 1:1 consolidated configuration matching original GameSettings.asset,
    /// PlayerProperties.asset, ScoreModuleSettings.asset, and MainScene Shuttlecock component.
    /// </summary>
    [CreateAssetMenu(fileName = "BattleConfig", menuName = "Badminton/Battle Config")]
    public class BattleConfig : ScriptableObject
    {
        [Header("Court Dimensions (Aligned 1:1 to Visual White Court Lines)")]
        public Vector3 terrainDimensions = new Vector3(5.28f, 0.05f, 6.60f);
        public Vector3 terrainCenter = new Vector3(0f, 0f, 3.33f);
        public Vector3 serviceZoneDimensions = new Vector3(2.64f, 0.05f, 4.65f);
        public Vector3 serviceZoneCenter = new Vector3(1.32f, 0f, 4.30f);
        public Vector3 terrainSwipeTargetDimensions = new Vector3(5.12f, 0.05f, 6.26f);
        public Vector3 terrainSwipeTargetCenter = new Vector3(0f, 0f, 3.43f);
        public float shuttleFloorHitWidth = 0.1f;
        public float shuttleFloorHitWidthTolerance = 0.01f;

        [Header("Match & Scoring Rules (Exact ScoreModuleSettings & GameSettings)")]
        public int matchPointsToWin = 5;
        public float serveMaxDuration = 10f;
        public float presentationDelay = 0.6f;
        public float scoreDuration = 1.6f;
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
        public AnimationCurve diagAngleReductionCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.5f, 0.001f),
            new Keyframe(1f, 1f)
        );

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
        public float rotateSpeed = 8.0f;
        public float stopDistance = 0.2f;
        public float goToOffsetSpeed = 5.5f;
        public float hitDuration = 0.4f;
        public float smashDuration = 0.4f;
        public float throwDuration = 0.85f;
        public float failShuttleHeight = 0.6f;
        public Vector3 defaultServeOffset = new Vector3(0.6f, 0f, 3.0f);

        [Header("Energy System")]
        public float baseEnergy = 100f;
        public float energyRegenPercentPerSec = 5.5f;
        public float exhaustedEnergyThresholdPercent = 10f;
        public float exhaustedEnergySlowPercent = 45f;
        public float energyCostPerSmash = 4f;
        public float energyCostPerJump = 8f;
        public float energyCostPerHit = 2f;
        public float energyCostMovingPerSec = 3f;
        public float energyCostReplacePerSec = 1.5f;

        [Header("Hit Boundaries (Player Local Space, Facing +Z Toward Net)")]
        public HitBoundaries[] hitFrontBoundaries = new[]
        {
            new HitBoundaries(new Vector3(-0.6f, 0f, 1.5f), new Vector3(0.6f, 2.0f, 3.0f))
        };
        public HitBoundaries[] hitFrontMissBoundaries = new[]
        {
            new HitBoundaries(new Vector3(-0.6f, 0f, 3.0f), new Vector3(0.6f, 2.0f, 6.0f))
        };
        public HitBoundaries hitSmashBoundaries = new HitBoundaries(new Vector3(-1.0f, 2.0f, -1.0f), new Vector3(1.0f, 3.7f, 2.0f));
        public HitBoundaries hitSuperSmashBoundaries = new HitBoundaries(new Vector3(-1.2f, 2.0f, -1.0f), new Vector3(1.2f, 3.6f, 2.0f));
        public HitBoundaries hitCenterBoundaries = new HitBoundaries(new Vector3(-0.25f, 0f, -1.0f), new Vector3(0.25f, 2.0f, 1.5f));
        public HitBoundaries hitRightBoundaries = new HitBoundaries(new Vector3(0.25f, 0f, -1.0f), new Vector3(1.45f, 2.0f, 1.5f));
        public HitBoundaries hitLeftBoundaries = new HitBoundaries(new Vector3(-1.45f, 0f, -1.0f), new Vector3(-0.25f, 2.0f, 1.5f));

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
        public float outTerrainAmount = 0.45f;
        public float precisionScatterRadius = 0.28f;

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
