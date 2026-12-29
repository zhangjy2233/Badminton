using System;
using System.Collections.Generic;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of Shuttlecock + AngleShootStrategy + CourtTargetCalculator.
    /// Computes aerodynamic ballistic curves, moves and orients the shuttlecock along the trajectory,
    /// updates ground shadow / landing target / hit circle, and checks court In/Out boundaries on floor impact.
    /// </summary>
    public class ShuttlecockController : MonoBehaviour
    {
        public BattleConfig config;

        [Header("Scene Visual References")]
        public Transform shuttleVisual;
        public Transform shadowTransform;
        public Transform targetIndicator;
        public GameObject hitCircleObject;
        public GameObject inIndicatorRoot;
        public GameObject outIndicatorRoot;
        public Transform inOutIndicatorTransform;
        public TrailRenderer trailRenderer;

        [Header("Original Golden Shuttle Materials (Volant Golden + Plumes Golden)")]
        public Material[] goldenMaterials;

        public event Action<ShootDetails> OnShuttleHit;
        public event Action<bool, Vector3, PlayerType> OnShuttleHitFloor; // (isOut, impactPos, lastShooter)

        public bool IsInFlight { get; private set; }
        public bool HasHitFloor { get; private set; }
        public bool IsAttachedToHand { get; private set; }
        public bool IsTutorialPaused { get; private set; }
        public bool SuppressTargetIndicator { get; set; }
        public bool IsGoingDown => Velocity.y < -0.05f;
        public PlayerType LastShooter { get; private set; }
        public ShootDetails CurrentShootDetails { get; private set; }
        public Vector3 PredictedTargetPoint { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float RealSpeedNormalized { get; private set; }
        public float ElapsedNormalized => _totalFlightTime > 0.0001f ? Mathf.Clamp01(_flightElapsed / _totalFlightTime) : 0f;

        private Transform _attachedHand;
        private float _launchDelay;

        private List<BallisticStep> _steps = new List<BallisticStep>();
        private Vector3 _startWorldPos;
        private Vector3 _horizontalDir;
        private float _flightElapsed;
        private float _totalFlightTime;
        private float _flightSpeedMultiplier = 1.15f;
        private bool _currentIsServe;
        private int _currentServeSideSign = 1;
        private PlayerType _expectedLandingSide;
        private float _netClearanceCheckDone;

        private bool _cachedVisualDefaults;
        private Renderer _volantRenderer;
        private Material[] _regularVolantMaterials;
        private GameObject _goldenShineFx;
        private GameObject _trailOriginObj;
        private GameObject _normalTrailObj;
        private GameObject _dropTrailObj;
        private GameObject _flawTrailObj;
        private GameObject _fireTrailObj;
        private bool _isGoldenActive;

        public void Initialize(BattleConfig battleConfig)
        {
            config = battleConfig;
            if (!_cachedVisualDefaults)
            {
                _cachedVisualDefaults = true;
                EnsureOriginalGoldenMaterialsLoaded();
                Transform root = shuttleVisual != null ? shuttleVisual : transform;
                _volantRenderer = root.GetComponent<Renderer>() ?? root.GetComponentInChildren<Renderer>(true);
                if (_volantRenderer != null)
                    _regularVolantMaterials = _volantRenderer.sharedMaterials;

                _goldenShineFx = FindDescendant(transform, "Shuttlecock Golden ShineFx");
                _trailOriginObj = FindDescendant(transform, "TrailOrigin");
                _normalTrailObj = FindDescendant(transform, "Trail");
                _dropTrailObj = FindDescendant(transform, "TrailDrop");
                _flawTrailObj = FindDescendant(transform, "Trail Flaw");
                _fireTrailObj = FindDescendant(transform, "FireTrail");
            }
            EnsureInOutIndicatorReady();
            // When original Shuttlecock.prefab TrailOrigin hierarchy is present, disable any legacy fallback TrailRenderer
            // so we never double-render a second ribbon on top of Trail / FireTrail / Trail Flaw!
            if (_trailOriginObj != null && trailRenderer != null)
            {
                trailRenderer.Clear();
                trailRenderer.emitting = false;
                trailRenderer.enabled = false;
            }
            SetGoldenVisual(false);
            DeactivateShotTrails();
            HideInOutIndicator();
            if (targetIndicator != null) targetIndicator.gameObject.SetActive(false);
            if (hitCircleObject != null) hitCircleObject.gameObject.SetActive(false);
        }

        private void EnsureOriginalGoldenMaterialsLoaded()
        {
#if UNITY_EDITOR
            if (goldenMaterials == null || goldenMaterials.Length < 2 || goldenMaterials[0] == null || goldenMaterials[1] == null)
            {
                string m0 = UnityEditor.AssetDatabase.GUIDToAssetPath("99eaff2924314e6488b5bbfc5c063010"); // Volant Golden.mat
                string m1 = UnityEditor.AssetDatabase.GUIDToAssetPath("b39139c6b0046254cb35e3b35f2723df"); // Plumes Golden.mat
                Material mat0 = !string.IsNullOrEmpty(m0) ? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(m0) : null;
                Material mat1 = !string.IsNullOrEmpty(m1) ? UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(m1) : null;
                if (mat0 != null && mat1 != null)
                    goldenMaterials = new[] { mat0, mat1 };
            }
#endif
        }

        /// <summary>
        /// Exact 1:1 port of original ShuttlecockGoldenSkin:
        /// swaps Volant Renderer materials to [Volant Golden.mat, Plumes Golden.mat],
        /// activates original 'Shuttlecock Golden ShineFx' (GlowTrail/Glow/Embers/Sunwheel),
        /// and hides regular TrailOrigin trails while golden.
        /// </summary>
        public void SetGoldenVisual(bool isGolden)
        {
            _isGoldenActive = isGolden;

            if (_volantRenderer != null)
            {
                if (isGolden && goldenMaterials != null && goldenMaterials.Length > 0)
                {
                    Material[] mats = new Material[_regularVolantMaterials != null ? _regularVolantMaterials.Length : goldenMaterials.Length];
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = goldenMaterials[Mathf.Min(i, goldenMaterials.Length - 1)];
                    _volantRenderer.sharedMaterials = mats;
                }
                else if (_regularVolantMaterials != null)
                {
                    _volantRenderer.sharedMaterials = _regularVolantMaterials;
                }
            }

            if (_goldenShineFx != null)
                _goldenShineFx.SetActive(isGolden);

            if (_trailOriginObj != null)
                _trailOriginObj.SetActive(!isGolden);

            if (isGolden)
                DeactivateShotTrails();

            if (trailRenderer != null && isGolden)
            {
                trailRenderer.Clear();
                trailRenderer.emitting = false;
            }
        }

        private void ActivateOriginalShotTrail(ShootDetails details)
        {
            DeactivateShotTrails();
            if (_isGoldenActive) return; // Original ShuttlecockGoldenSkin uses its own GlowTrail inside ShineFx

            if (_trailOriginObj != null) _trailOriginObj.SetActive(true);

            // Exact 1:1 match to MainScene.unity ShuttlecockRendering (fileID: 5472):
            // superTrail = FireTrail (SUPER SMASH ONLY!), failTrail = Trail Flaw, dropTrail = null, normalTrail = Trail
            bool isSuperSmash = details.isSuper || details.feedback == FeedbackMessage.Super;
            bool isFlaw = details.feedback == FeedbackMessage.TooEarly || details.feedback == FeedbackMessage.TooLate;

            GameObject activeTrail = null;
            if (isSuperSmash && _fireTrailObj != null)
                activeTrail = _fireTrailObj;
            else if (isFlaw && _flawTrailObj != null)
                activeTrail = _flawTrailObj;
            else if (_normalTrailObj != null)
                activeTrail = _normalTrailObj;

            if (activeTrail != null)
            {
                activeTrail.SetActive(true);
                RestartTrailObject(activeTrail);
            }
        }

        private void StopShotTrailEmission()
        {
            StopTrailObjectEmission(_normalTrailObj);
            StopTrailObjectEmission(_dropTrailObj);
            StopTrailObjectEmission(_flawTrailObj);
            StopTrailObjectEmission(_fireTrailObj);
        }

        private void DeactivateShotTrails()
        {
            ClearAndDisableTrailObject(_normalTrailObj);
            ClearAndDisableTrailObject(_dropTrailObj);
            ClearAndDisableTrailObject(_flawTrailObj);
            ClearAndDisableTrailObject(_fireTrailObj);
        }

        private static void RestartTrailObject(GameObject obj)
        {
            if (obj == null) return;
            TrailRenderer[] trs = obj.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                trs[i].Clear();
                trs[i].emitting = true;
            }
            ParticleSystem[] pss = obj.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < pss.Length; i++)
            {
                pss[i].Clear(true);
                pss[i].Play(true);
            }
        }

        private static void StopTrailObjectEmission(GameObject obj)
        {
            if (obj == null || !obj.activeSelf) return;
            TrailRenderer[] trs = obj.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trs.Length; i++)
                trs[i].emitting = false;
            ParticleSystem[] pss = obj.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < pss.Length; i++)
                pss[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private static void ClearAndDisableTrailObject(GameObject obj)
        {
            if (obj == null) return;
            TrailRenderer[] trs = obj.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                trs[i].emitting = false;
                trs[i].Clear();
            }
            ParticleSystem[] pss = obj.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < pss.Length; i++)
                pss[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            obj.SetActive(false);
        }

        private static GameObject FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == targetName) return c.gameObject;
                GameObject found = FindDescendant(c, targetName);
                if (found != null) return found;
            }
            return null;
        }

        public void SetTutorialPaused(bool paused)
        {
            IsTutorialPaused = paused;
        }

        public void AttachToPlayerHand(Transform handTransform, PlayerType server)
        {
            IsTutorialPaused = false;
            _attachedHand = handTransform;
            _launchDelay = 0f;
            IsAttachedToHand = true;
            IsInFlight = false;
            HasHitFloor = false;
            LastShooter = server == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne; // allow server to hit
            _steps.Clear();
            Velocity = Vector3.zero;

            DeactivateShotTrails();
            if (trailRenderer != null)
            {
                trailRenderer.Clear();
                trailRenderer.emitting = false;
            }
            if (targetIndicator != null) targetIndicator.gameObject.SetActive(false);
            if (hitCircleObject != null) hitCircleObject.SetActive(false);
            HideInOutIndicator();
            UpdateAttachedPosition();
            if (shadowTransform != null) shadowTransform.gameObject.SetActive(true);
            UpdateShadow();
        }

        public ShootDetails Shoot(ShootDetails details, int serveSideSign = 1)
        {
            if (config == null) return details;

            IsTutorialPaused = false;
            IsAttachedToHand = false;
            _attachedHand = null;
            IsInFlight = true;
            HasHitFloor = false;
            LastShooter = details.shooter;
            _currentIsServe = details.isServe;
            _currentServeSideSign = serveSideSign;
            _expectedLandingSide = details.shooter == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne;

            Vector3 startPos = transform.position;
            if (startPos.y < 0.35f) startPos.y = 0.75f;
            _startWorldPos = startPos;
            details.startPosition = startPos;

            Vector3 targetPoint = ComputeTargetPoint(details, serveSideSign);

            Vector3 flatDelta = new Vector3(targetPoint.x - startPos.x, 0f, targetPoint.z - startPos.z);
            float horizDist = Mathf.Max(flatDelta.magnitude, 0.001f);
            _horizontalDir = flatDelta / horizDist;

            float launchAngle = ComputeShootAngle(startPos, targetPoint, details);

            // Ensure trajectory clears net height (1.6m) cleanly for non-fail shots
            var origin = new Vector2(0f, startPos.y);
            // Raising a shallow shot may also change the required speed. Solve both together
            // until the actual samples clear the net and reach the selected landing point.
            for (int attempt=0; attempt<12; attempt++)
            {
                float v0 = BallisticShuttle.EstimateV0(0f, horizDist, config.v0Ref, config.v0Delta,
                    launchAngle, config.gravity, config.drag, origin, config.ballisticPrecision);
                var impact = BallisticShuttle.EvaluateBallisticCoords(0f, v0, launchAngle,
                    config.gravity, config.drag, origin, out _steps, config.ballisticPrecision);
                if (details.shotType == ShotType.Miss || (Mathf.Abs(impact.coord.x-horizDist)<0.01f &&
                    ClearsNet(startPos,_horizontalDir,config.netHeight))) break;
                launchAngle = Mathf.Min(launchAngle + 9f, 84f);
            }
            var last = _steps[_steps.Count-1];
            targetPoint = startPos + _horizontalDir * last.coord.x;
            targetPoint.y = 0f;
            details.targetPosition = PredictedTargetPoint = targetPoint;
            CurrentShootDetails = details;
            _launchDelay = config.shootDelayMs * 0.001f;
            Velocity = Vector3.zero;
            _flightElapsed = 0f;
            _totalFlightTime = _steps.Count > 0 ? Mathf.Max(_steps[_steps.Count - 1].tReal, 0.001f) : 1.0f;

            // Speed multiplier matching original Shuttlecock.Shoot + Player.ApplyStatsAndSpecials
            float spd = config.shuttleCockSpeed;
            if ((details.shotType & ShotType.Smash) != 0)
                spd += config.smashSpeedAmount * Mathf.Lerp(0.35f, 1.0f, details.normalizedSpeed);
            if (details.feedback == FeedbackMessage.Perfect || details.feedback == FeedbackMessage.Super)
                spd += config.perfectSpeedAmount;
            else if (details.feedback == FeedbackMessage.TooEarly || details.feedback == FeedbackMessage.TooLate)
                spd += config.failSpeedAmount;
            if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0)
                spd *= 0.92f;
            if (details.isServe)
                spd *= 0.9f;
            _flightSpeedMultiplier = Mathf.Clamp(spd + details.speedBonus, 0.7f, 2.5f);

            // Exact original Shuttlecock realSpeedRange = [5, 20] m/s based on actual court transit speed
            // (horizDist / effectiveFlightTime). Using raw drag-compensated v0 (~22-35 m/s) saturated at 1.0 even for Lv.0!
            float effectiveFlightSeconds = Mathf.Max(_totalFlightTime / Mathf.Max(_flightSpeedMultiplier, 0.25f), 0.15f);
            float avgTransitSpeed = horizDist / effectiveFlightSeconds;
            RealSpeedNormalized = Mathf.InverseLerp(config.realSpeedMin, config.realSpeedMax, avgTransitSpeed);

            if (shadowTransform != null) shadowTransform.gameObject.SetActive(true);
            UpdateShadow();
            if (targetIndicator != null)
            {
                // Original TargetShuttlecock: only show landing zone when Opponent shoots to PlayerOne in normal rallies (never during Tutorial or PlayerOne's own shots!)
                bool showTarget = !SuppressTargetIndicator && details.shooter == PlayerType.PlayerTwo;
                targetIndicator.gameObject.SetActive(showTarget);
                if (showTarget)
                    targetIndicator.position = new Vector3(targetPoint.x, 0.03f, targetPoint.z);
            }
            ActivateOriginalShotTrail(details);
            if (trailRenderer != null && _trailOriginObj == null)
            {
                trailRenderer.Clear();
                trailRenderer.emitting = !_isGoldenActive;
            }
            HideInOutIndicator();

            OnShuttleHit?.Invoke(details);
            return details;
        }

        private bool ClearsNet(Vector3 startPos, Vector3 flatDir, float netH)
        {
            if (Mathf.Abs(flatDir.z) < 0.001f) return true;
            float distToNet = -startPos.z / flatDir.z;
            if (distToNet <= 0f) return true;

            for (int i = 1; i < _steps.Count; i++)
            {
                if (_steps[i].coord.x >= distToNet)
                {
                    BallisticStep a = _steps[i - 1];
                    BallisticStep b = _steps[i];
                    float frac = Mathf.InverseLerp(a.coord.x, b.coord.x, distToNet);
                    float yAtNet = Mathf.Lerp(a.coord.y, b.coord.y, frac);
                    return yAtNet >= netH;
                }
            }
            return false;
        }

        /// <summary>
        /// Landing-point controls based on CourtTargetCalculator.TargetPoint & ApplyPrecision.
        /// </summary>
        private Vector3 ComputeTargetPoint(ShootDetails details, int serveSideSign)
        {
            PlayerType oppSide = details.shooter == PlayerType.PlayerOne ? PlayerType.PlayerTwo : PlayerType.PlayerOne;
            float zSign = oppSide == PlayerType.PlayerTwo ? 1f : -1f;

            // Serving targets the valid diagonal service box (or centered tutorial feed when serveSideSign == 0)
            if (details.isServe)
            {
                if (serveSideSign == 0)
                {
                    float tutZ = zSign > 0f ? 2.85f : -2.85f;
                    return new Vector3(0f, 0f, tutZ);
                }
                Bounds svc = config.GetServiceZoneBounds(oppSide, serveSideSign);
                float xBias = Mathf.Clamp(details.swipeDirection.x * 1.2f, -0.75f, 0.75f);
                float shortDepth = Mathf.Lerp(0.25f,0f,details.shortServeEfficiency);
                float depthT = Mathf.Lerp(shortDepth,1f,details.normalizedSpeed);
                float tx = Mathf.Lerp(svc.min.x + 0.35f, svc.max.x - 0.35f, (xBias + 1f) * 0.5f);
                float tz = zSign > 0f
                    ? Mathf.Lerp(svc.min.z + 0.35f, svc.max.z - 0.35f, depthT)
                    : Mathf.Lerp(svc.max.z - 0.35f, svc.min.z + 0.35f, depthT);
                return new Vector3(tx, 0f, tz);
            }

            Bounds targetBox = config.GetSwipeTargetBounds(oppSide);
            Vector3 swipeDir = details.swipeDirection;
            swipeDir.y = 0f;
            if (swipeDir.sqrMagnitude < 0.0001f)
                swipeDir = new Vector3(0f, 0f, zSign);
            else
                swipeDir.Normalize();

            // Force forward direction toward opponent half
            if (swipeDir.z * zSign < 0.25f)
            {
                swipeDir.z = zSign * 0.65f;
                swipeDir.Normalize();
            }

            // Determine depth ratio from shot type & swipe speed
            float minZ = zSign > 0f ? targetBox.min.z : targetBox.max.z; // near net
            float maxZ = zSign > 0f ? targetBox.max.z : targetBox.min.z; // far baseline

            float depthRatio;
            if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0 || details.isDropSwipe)
            {
                float efficiency = Mathf.Lerp(details.dropNearEfficiency, details.dropFarEfficiency,
                    Mathf.Clamp01(Mathf.Abs(_startWorldPos.z)/config.terrainDimensions.z));
                float power = Mathf.InverseLerp(0f,config.dropShotMaxSpeed,details.normalizedSpeed);
                depthRatio = Mathf.Lerp(0.32f,Mathf.Lerp(0.05f,0.23f,power),efficiency);
            }
            else if ((details.shotType & ShotType.Smash) != 0)
            {
                depthRatio = Mathf.Lerp(0.45f, 0.88f, details.normalizedSpeed);
            }
            else if ((details.shotType & ShotType.ThrowShot) != 0)
            {
                depthRatio = Mathf.Lerp(0.35f, details.throwEfficiency, details.normalizedSpeed);
            }
            else
            {
                float halfCourt = Mathf.Max(config.terrainDimensions.z, 1f);
                float senderDepthT = Mathf.Clamp01(Mathf.Abs(_startWorldPos.z) / halfCourt);
                float nearCap = details.lobNearDistance > 0.01f ? details.lobNearDistance : config.lobDistanceNearRatio;
                float farCap = details.lobFarDistance > 0.01f ? details.lobFarDistance : config.lobDistanceFarRatio;
                float maxLobDepth = Mathf.Lerp(nearCap, farCap, senderDepthT);
                float progress = config.lobProgression.Evaluate(details.normalizedSpeed);
                depthRatio = Mathf.Min(maxLobDepth, 1f-config.lobProgression.Evaluate(1f)+progress);
            }

            if(details.targetDepthRatio>0) depthRatio=Mathf.Clamp01(details.targetDepthRatio);
            float desiredZ = Mathf.Lerp(minZ, maxZ, depthRatio);

            // Project horizontal ray from shuttle start along swipeDir to desiredZ
            float dz = desiredZ - _startWorldPos.z;
            float rayT = Mathf.Abs(swipeDir.z) > 0.05f ? dz / swipeDir.z : 4f;
            float projectedX = _startWorldPos.x + swipeDir.x * Mathf.Max(rayT, 1f);

            // Allow slight sideline risk (outTerrainAmount) on extreme angles or poor timing
            float overflow = 0f;
            if (details.IsFail && (config.outTerrainChance>=1f || UnityEngine.Random.value<config.outTerrainChance))
                overflow = config.outTerrainAmount * config.outTerrainWidthProgression.Evaluate(Mathf.Abs(swipeDir.x));
            float maxX = targetBox.extents.x + overflow;
            float clampedX = Mathf.Clamp(projectedX, -maxX, maxX);
            float clampedZ = Mathf.Clamp(desiredZ,targetBox.min.z,targetBox.max.z);
            if(config.enablePrecision)
            {
                float scatter = config.precisionScatterRadius * details.precisionEfficiency;
                if (details.feedback == FeedbackMessage.Perfect || details.feedback == FeedbackMessage.Super) scatter *= 0.25f;
                else if (details.feedback == FeedbackMessage.Good) scatter *= 0.55f;
                clampedX += UnityEngine.Random.Range(-scatter, scatter);
                clampedZ += UnityEngine.Random.Range(-scatter * 0.6f, scatter * 0.6f);
            }
            return new Vector3(clampedX, 0f, clampedZ);
        }

        /// <summary>
        /// Exact 1:1 port of AngleShootStrategy.CurrentShootAngle (trilinear interpolation across 8 angles + diag optimization).
        /// </summary>
        private float ComputeShootAngle(Vector3 senderPos, Vector3 targetPos, ShootDetails details)
        {
            float halfLen = Mathf.Max(config.terrainDimensions.z, 1f);
            float tTarget = Mathf.Clamp01(Mathf.Abs(targetPos.z) / halfLen);
            float tSender = Mathf.Clamp01(Mathf.Abs(senderPos.z) / halfLen);
            float tHeight = Mathf.Clamp01((senderPos.y - config.minHeight) / Mathf.Max(config.maxHeight - config.minHeight, 0.1f));

            float bottomNear = Mathf.Lerp(config.angleBottomNearShort, config.angleBottomNearLong, tTarget);
            float bottomFar = Mathf.Lerp(config.angleBottomFarShort, config.angleBottomFarLong, tTarget);
            float topNear = Mathf.Lerp(config.angleTopNearShort, config.angleTopNearLong, tTarget);
            float topFar = Mathf.Lerp(config.angleTopFarShort, config.angleTopFarLong, tTarget);

            float nearAngle = Mathf.Lerp(bottomNear, topNear, tHeight);
            float farAngle = Mathf.Lerp(bottomFar, topFar, tHeight);
            float angle = Mathf.Lerp(nearAngle, farAngle, tSender) + details.angleModifier;

            // Drop shots use crisper net-skimming loft
            if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0 || details.isDropSwipe)
            {
                angle = Mathf.Lerp(angle, 22f, 0.45f);
            }
            // Smash drives steeply downward from high contact
            if ((details.shotType & ShotType.Smash) != 0)
            {
                angle = Mathf.Min(angle, -4f);
                if (details.isSuper) angle -= config.superAngleReduction;
            }
            if (details.isServe)
            {
                float reduction = Mathf.Lerp(config.shortNearServeAngleReduction,config.shortFarServeAngleReduction,tSender);
                angle -= reduction * details.shortServeEfficiency * config.shortServeAngleReductionEasing.Evaluate(details.normalizedSpeed);
            }

            if (config.optimizeDiags)
            {
                float diagEff = details.diagsEfficiency > 0.001f ? details.diagsEfficiency : config.diagsEfficiency;
                float diagAmt = Mathf.Lerp(config.diagAngleReductionMin, config.diagAngleReductionMax, diagEff);
                angle = BallisticShuttle.ApplyAngleDiagOptimization(
                    diagAmt,
                    angle,
                    tTarget,
                    tSender,
                    targetPos,
                    senderPos,
                    config.terrainDimensions.x,
                    config.diagAngleReductionCurve);
            }

            return Mathf.Clamp(angle, -24f, 75f);
        }

        private void Update()
        {
            if (IsAttachedToHand)
            {
                UpdateAttachedPosition();
                UpdateShadow();
                return;
            }

            if (!IsInFlight || HasHitFloor || _steps == null || _steps.Count < 2)
                return;

            if (IsTutorialPaused)
                return;

            float dt = Time.deltaTime;
            if (_launchDelay > 0f)
            {
                float consumed = Mathf.Min(dt,_launchDelay);
                _launchDelay -= consumed;
                dt -= consumed;
                if (dt <= 0f) return;
            }
            _flightElapsed += dt * _flightSpeedMultiplier;

            if (_flightElapsed >= _totalFlightTime)
            {
                Vector3 impact = new Vector3(PredictedTargetPoint.x, 0.04f, PredictedTargetPoint.z);
                transform.position = impact;
                HasHitFloor = true;
                IsInFlight = false;
                Velocity = Vector3.zero;
                StopShotTrailEmission();
                if (trailRenderer != null) trailRenderer.emitting = false;
                if (hitCircleObject != null) hitCircleObject.SetActive(false);
                if (targetIndicator != null) targetIndicator.gameObject.SetActive(false);

                bool isOut = CheckIsShuttleOut(impact);
                ShowInOutIndicator(isOut, impact);
                UpdateShadow();
                OnShuttleHitFloor?.Invoke(isOut, impact, LastShooter);
                return;
            }

            Vector3 pos = EvaluateWorldPositionAtTime(_flightElapsed, out Vector3 vel);
            transform.position = pos;
            Velocity = vel;

            // Orient shuttlecock cork along flight velocity vector
            if (vel.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
            }

            // Toggle visual hit circle when shuttle is in PlayerOne's hittable zone
            if (hitCircleObject != null)
            {
                bool nearPlayerOne = pos.z < -0.2f && LastShooter == PlayerType.PlayerTwo && pos.y < 3.6f;
                if (hitCircleObject.activeSelf != nearPlayerOne)
                    hitCircleObject.SetActive(nearPlayerOne);
            }

            UpdateShadow();
        }

        private void UpdateAttachedPosition()
        {
            if (_attachedHand != null)
            {
                transform.position = _attachedHand.TransformPoint(config.handOffset);
                transform.rotation = _attachedHand.rotation * new Quaternion(-0.6050258f,0.209625f,-0.2329619f,0.7319357f);
            }
        }

        private void UpdateShadow()
        {
            if (shadowTransform == null) return;
            Vector3 p = transform.position;
            shadowTransform.position = new Vector3(p.x, 0.016f, p.z);
            // Unity Plane (10m x 10m): scale 0.055 = 0.55m soft circular shadow near floor, shrinking smoothly to 0.024 (0.24m) at peak arc
            float heightT = Mathf.Clamp01(p.y / 4.2f);
            float shadowScale = Mathf.Lerp(0.055f, 0.024f, heightT);
            shadowTransform.localScale = new Vector3(shadowScale, shadowScale, shadowScale);
        }

        public Vector3 EvaluateWorldPositionAtTime(float t, out Vector3 worldVel)
        {
            if (_steps == null || _steps.Count == 0)
            {
                worldVel = Vector3.zero;
                return transform.position;
            }

            if (t <= 0f)
            {
                BallisticStep s0 = _steps[0];
                worldVel = _horizontalDir * s0.velocityX + Vector3.up * s0.velocityY;
                return _startWorldPos;
            }

            int lastIdx = _steps.Count - 1;
            if (t >= _steps[lastIdx].tReal)
            {
                worldVel = Vector3.down * 4f;
                return new Vector3(PredictedTargetPoint.x, 0.04f, PredictedTargetPoint.z);
            }

            // Binary / direct step index lookup (uniform dt = 1/precision)
            float dt = _steps.Count > 1 ? _steps[1].tReal : 0.04f;
            int idx = Mathf.Clamp(Mathf.FloorToInt(t / Mathf.Max(dt, 0.0001f)), 0, lastIdx - 1);
            BallisticStep a = _steps[idx];
            BallisticStep b = _steps[idx + 1];
            float frac = Mathf.InverseLerp(a.tReal, b.tReal, t);

            float dist2D = Mathf.Lerp(a.coord.x, b.coord.x, frac);
            float heightY = Mathf.Max(0.02f, Mathf.Lerp(a.coord.y, b.coord.y, frac));
            float vx = Mathf.Lerp(a.velocityX, b.velocityX, frac);
            float vy = Mathf.Lerp(a.velocityY, b.velocityY, frac);

            worldVel = _horizontalDir * vx + Vector3.up * vy;
            return new Vector3(
                _startWorldPos.x + _horizontalDir.x * dist2D,
                heightY,
                _startWorldPos.z + _horizontalDir.z * dist2D);
        }

        /// <summary>
        /// Finds the best intercept point on the current trajectory inside a player's court for auto-movement.
        /// </summary>
        public Vector3 GetInterceptPointOnFloor(PlayerType receiver, float preferredHitHeight = 1.15f)
        {
            if (!IsInFlight || _steps == null || _steps.Count < 2)
                return PredictedTargetPoint;

            float sideSign = receiver == PlayerType.PlayerOne ? -1f : 1f;
            Vector3 best = PredictedTargetPoint;
            float bestScore = float.MaxValue;

            for (int i = 1; i < _steps.Count; i++)
            {
                float d = _steps[i].coord.x;
                float y = _steps[i].coord.y;
                Vector3 wp = new Vector3(_startWorldPos.x + _horizontalDir.x * d, y, _startWorldPos.z + _horizontalDir.z * d);
                if (wp.z * sideSign <= 0.35f) continue; // not on receiver side yet
                if (_steps[i].velocityY > 0.5f && y < 1.8f) continue; // prefer descending arc

                float diff = Mathf.Abs(y - preferredHitHeight);
                if (diff < bestScore)
                {
                    bestScore = diff;
                    best = new Vector3(wp.x, 0f, wp.z);
                }
            }
            return best;
        }

        public bool CheckIsShuttleOut(Vector3 impact)
        {
            // Exact original libil2cpp.so CalculateShuttleOut formula (0x4B0FE34):
            // expand = shuttleFloorHitWidth / (2 - shuttleFloorHitWidthTolerance) ≈ 0.05025m (+2.5cm per side)
            float expandXZ = config.shuttleFloorHitWidth / Mathf.Max(0.1f, 2f - config.shuttleFloorHitWidthTolerance);
            Bounds court = config.GetCourtBounds(_expectedLandingSide);

            if (_currentIsServe)
            {
                Bounds svc = config.GetServiceZoneBounds(_expectedLandingSide, _currentServeSideSign);
                svc.Expand(new Vector3(expandXZ, 2f, expandXZ));
                return !svc.Contains(new Vector3(impact.x, svc.center.y, impact.z));
            }

            court.Expand(new Vector3(expandXZ, 2f, expandXZ));
            return !court.Contains(new Vector3(impact.x, court.center.y, impact.z));
        }

        private Canvas[] _inOutCanvases;

        private void EnsureInOutIndicatorReady()
        {
            // Check if the scene-assigned InOutIndicator exists AND actually has restored TMP_Text + Image components.
            // If BattleScene wasn't reloaded or held an older stripped/missing instance, cleanly instantiate from OriginalBattleUIRegistry!
            bool sceneInstanceValid = inOutIndicatorTransform != null
                && inIndicatorRoot != null
                && outIndicatorRoot != null
                && inIndicatorRoot.GetComponentInChildren<TMPro.TMP_Text>(true) != null
                && outIndicatorRoot.GetComponentInChildren<TMPro.TMP_Text>(true) != null;

            if (!sceneInstanceValid)
            {
                OriginalBattleUIRegistry reg = OriginalBattleUIRegistry.Load();
                GameObject prefab = reg != null ? reg.inOutIndicatorPrefab : null;
#if UNITY_EDITOR
                if (prefab == null)
                    prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/Gameplay/InOutIndicator.prefab");
#endif
                if (prefab != null)
                {
                    if (inOutIndicatorTransform != null)
                        inOutIndicatorTransform.gameObject.SetActive(false);

                    GameObject inst = Instantiate(prefab);
                    inst.name = "Orig_InOutIndicator";
                    inOutIndicatorTransform = inst.transform;
                    inIndicatorRoot = FindDescendant(inst.transform, "In");
                    outIndicatorRoot = FindDescendant(inst.transform, "Out");
                }
            }

            if (inOutIndicatorTransform != null)
            {
                // Disable any null-source LookAtConstraints so we billboard canvases cleanly toward Camera.main
                var constraints = inOutIndicatorTransform.GetComponentsInChildren<UnityEngine.Animations.LookAtConstraint>(true);
                for (int i = 0; i < constraints.Length; i++)
                {
                    constraints[i].constraintActive = false;
                    constraints[i].enabled = false;
                }
                _inOutCanvases = inOutIndicatorTransform.GetComponentsInChildren<Canvas>(true);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(inOutIndicatorTransform.gameObject);
            }
        }

        private void LateUpdate()
        {
            // Keep active World-Space IN/OUT badge facing the camera cleanly every frame
            if (_inOutCanvases != null && Camera.main != null &&
                ((inIndicatorRoot != null && inIndicatorRoot.activeSelf) || (outIndicatorRoot != null && outIndicatorRoot.activeSelf)))
            {
                Quaternion camRot = Camera.main.transform.rotation;
                for (int i = 0; i < _inOutCanvases.Length; i++)
                {
                    if (_inOutCanvases[i] != null && _inOutCanvases[i].gameObject.activeInHierarchy)
                        _inOutCanvases[i].transform.rotation = camRot;
                }
            }
        }

        private void ShowInOutIndicator(bool isOut, Vector3 pos)
        {
            EnsureInOutIndicatorReady();
            if (inOutIndicatorTransform != null)
            {
                inOutIndicatorTransform.gameObject.SetActive(true);
                inOutIndicatorTransform.position = new Vector3(pos.x, 0.03f, pos.z);
                BattleHUDController.EnsureTMPChineseFallbackOnTree(inOutIndicatorTransform.gameObject);
            }
            if (inIndicatorRoot != null) inIndicatorRoot.SetActive(!isOut);
            if (outIndicatorRoot != null) outIndicatorRoot.SetActive(isOut);

            GameObject activeRoot = isOut ? outIndicatorRoot : inIndicatorRoot;
            if (activeRoot != null)
            {
                Quaternion camRot = Camera.main != null ? Camera.main.transform.rotation : Quaternion.identity;
                Canvas[] canvases = activeRoot.GetComponentsInChildren<Canvas>(true);
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i].worldCamera == null)
                        canvases[i].worldCamera = Camera.main;
                    canvases[i].transform.rotation = camRot;
                }
                var back = activeRoot.transform.Find("Canvas/Back") as RectTransform;
                if (back) back.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _currentIsServe ? 95f : 75f);
                TMPro.TMP_Text[] tmps = activeRoot.GetComponentsInChildren<TMPro.TMP_Text>(true);
                for (int i = 0; i < tmps.Length; i++)
                {
                    tmps[i].fontSizeMax = _currentIsServe ? 16f : 25f;
                    tmps[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _currentIsServe ? 90f : 70f);
                    tmps[i].text = (_currentIsServe ? "发球" : "") + (isOut ? "出界" : "界内");
                    tmps[i].color = isOut ? new Color(0.95f, 0.22f, 0.20f, 1f) : new Color(0.10f, 0.78f, 0.34f, 1f);
                }
                // Replay Arrow / Vertical light animators & touch/sparkle particle bursts
                Animator[] anims = activeRoot.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    anims[i].Rebind();
                    anims[i].Update(0f);
                }
                ParticleSystem[] pss = activeRoot.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < pss.Length; i++)
                {
                    pss[i].Clear(true);
                    pss[i].Play(true);
                }
            }

            if (inOutIndicatorTransform != null)
            {
                Animator rootAnim = inOutIndicatorTransform.GetComponent<Animator>();
                if (rootAnim != null)
                {
                    rootAnim.Rebind();
                    rootAnim.Play("Indicator_activate", 0, 0f);
                }
            }
        }

        public void HideInOutIndicator()
        {
            if (inIndicatorRoot != null) inIndicatorRoot.SetActive(false);
            if (outIndicatorRoot != null) outIndicatorRoot.SetActive(false);
        }
    }
}
