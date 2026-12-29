using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of Player + PlayerSpeed + PlayerEnergy + PlayerState state machine
    /// driving the original AnimatorCharacter New.controller states and parameters (X, Y, SmashHeight).
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public PlayerType playerType;
        public BattleConfig config;
        public ShuttlecockController shuttlecock;
        public Transform serveHandTransform;
        public Animator animator;
        public float moveSpeedMultiplier = 1f;
        public float baseMoveSpeedOverride = -1f;
        public float baseReplaceSpeedOverride = -1f;
        public PlayerStatsProfile stats = PlayerStatsProfile.DefaultZero;
        public ComputedGadgetModifiers gadgetModifiers;
        public float preferredInterceptHeight = 1.15f;
        public bool autoReplaceAfterHit = true;
        [NonSerialized] public bool onBoardCosts, trainer;
        public void MissedSwing()
        {
            OnPlayerFeedback?.Invoke(FeedbackMessage.TooEarly, transform.position);
        }

        public PlayerStatsProfile EffectiveStats => stats.WithLevelDeltas(
            gadgetModifiers.agilityLevelDelta,
            gadgetModifiers.enduranceLevelDelta,
            gadgetModifiers.powerLevelDelta,
            gadgetModifiers.techniqueLevelDelta);

        public float EffectiveMovingSpeed =>
            ((baseMoveSpeedOverride > 0f ? baseMoveSpeedOverride : (config != null ? config.movingSpeed : 3.5f))
             + EffectiveStats.AgilitySpeed + gadgetModifiers.extraMoveSpeed) * moveSpeedMultiplier;

        public float EffectiveReplaceSpeed =>
            (baseReplaceSpeedOverride > 0f ? baseReplaceSpeedOverride : (config != null ? config.replaceSpeed : 2.0f))
            + EffectiveStats.AgilitySpeed * 0.5f + gadgetModifiers.extraMoveSpeed * 0.5f;

        public PlayerStateKind CurrentState { get; private set; } = PlayerStateKind.Idle;
        public float EnergyNormalized => config != null ? Mathf.Clamp01(_energy / config.baseEnergy) : 1f;
        public bool IsExhausted => config != null && EnergyNormalized * 100f <= config.exhaustedEnergyThresholdPercent;
        public float CurrentSpeed { get; private set; }

        public event Action<ShootDetails> OnPlayerHitShuttle;
        public event Action<FeedbackMessage, Vector3> OnPlayerFeedback;
        public event Action<float> OnEnergyChanged;

        private float _energy = 100f;
        private Vector3 _moveTarget;
        private bool _hasManualTarget;
        private float _stateTimer;
        private float _hitLockDuration;
        private Vector3 _inertiaVelocity;
        private Vector2 _animMoveBlend;
        private float _jumpPeakHeight;
        private bool _isJumpSmashing;
        private Vector3 _hitGlideTarget;
        private bool _hasHitGlide;
        private Quaternion _hitFacingRot;
        private bool _lockHitFacing;

        // Visible 3D equipment mounts (survive SwapCharacterSkin)
        private Transform _activeSkinRoot;
        private GameObject _equippedRacketPrefab;
        private GameObject _equippedHeadPrefab;
        private GameObject _equippedBackPrefab;
        private GameObject _mountedRacketInst;
        private GameObject _mountedHeadInst;
        private GameObject _mountedBackInst;
        private bool _racketTrailEnabled = true;

        private static readonly int HashX = Animator.StringToHash("X");
        private static readonly int HashY = Animator.StringToHash("Y");
        private static readonly int HashSmashHeight = Animator.StringToHash("SmashHeight");

        public void Initialize(PlayerType type, BattleConfig battleConfig, ShuttlecockController shuttle)
        {
            playerType = type;
            config = battleConfig;
            shuttlecock = shuttle;
            _energy = config != null ? config.baseEnergy : 100f;

            _activeSkinRoot = FindActiveSkinRoot();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (animator != null)
                animator.applyRootMotion = false;

            if (serveHandTransform == null)
                serveHandTransform = FindChildRecursive(transform, "hand.l") ?? FindChildRecursive(transform, "hand.r") ?? transform;

            // Keep authentic soft circular TargetZone ground shadow active during battle (uses procedural TargetZoneShader)
            Transform tz = FindChildRecursive(transform, "TargetZone");
            if (tz != null) tz.gameObject.SetActive(true);

            FaceNetImmediate();
        }

        /// <summary>
        /// Hot-swaps this player's 3D character skin renderer prefab at runtime,
        /// re-attaching the badminton racket to RacketSlot, re-binding Animator & serve hand,
        /// and seamlessly resuming the current state animation.
        /// </summary>
        public void SwapCharacterSkin(GameObject rendererPrefab, GameObject racketPrefab)
        {
            if (rendererPrefab == null) return;

            // Remove existing character renderer child (any child carrying an Animator or SkinnedMeshRenderer)
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.GetComponentInChildren<Animator>() != null ||
                    child.GetComponentInChildren<SkinnedMeshRenderer>() != null ||
                    child.name.IndexOf("Renderer", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            // Preserve each original *_Renderer.prefab's authored local TRS (all 34 original skins use root scale 1.25!)
            GameObject skinInstance = Instantiate(rendererPrefab, transform, false);
            skinInstance.name = rendererPrefab.name;
            skinInstance.transform.localPosition = Vector3.zero;
            skinInstance.transform.localRotation = Quaternion.identity;

            // Track live active skin root explicitly so RemountAllGearOnActiveSkin NEVER mounts onto
            // an old inactive skin still awaiting Unity's end-of-frame Destroy()!
            _activeSkinRoot = skinInstance.transform;
            _mountedRacketInst = null;
            _mountedHeadInst = null;
            _mountedBackInst = null;
            if (_equippedRacketPrefab == null && racketPrefab != null)
            {
                _equippedRacketPrefab = racketPrefab;
            }
            RemountAllGearOnActiveSkin();

            // Keep authentic soft circular TargetZone ground shadow active during battle
            Transform tz = FindChildRecursive(skinInstance.transform, "TargetZone");
            if (tz != null) tz.gameObject.SetActive(true);

            animator = skinInstance.GetComponentInChildren<Animator>();
            if (animator != null)
                animator.applyRootMotion = false;
            serveHandTransform = FindChildRecursive(skinInstance.transform, "hand.l")
                ?? FindChildRecursive(skinInstance.transform, "hand.r")
                ?? transform;

            // Resume current state animation immediately and force one pose evaluate even while paused (timeScale=0)
            SetState(CurrentState);
            if (animator != null)
            {
                animator.Update(0f);
            }
        }

        /// <summary>
        /// Mounts visible 3D Racket, Head Accessory, and Back Accessory onto the character's exact
        /// original bone slots (RacketSlot / HeadSlot / BackSlot), preserving each prefab's authored local TRS!
        /// </summary>
        public void ApplyEquippedGear(GameObject racketPrefab, GameObject headPrefab, GameObject backPrefab)
        {
            if (racketPrefab != null) _equippedRacketPrefab = racketPrefab;
            _equippedHeadPrefab = headPrefab;
            _equippedBackPrefab = backPrefab;
            RemountAllGearOnActiveSkin();
        }

        public void SetRacketTrailEnabled(bool enabled)
        {
            _racketTrailEnabled = enabled;
            ApplyRacketTrailState(_mountedRacketInst, enabled);
        }

        private Transform FindActiveSkinRoot()
        {
            if (_activeSkinRoot != null && _activeSkinRoot.gameObject.activeSelf && _activeSkinRoot.parent == transform)
                return _activeSkinRoot;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = transform.GetChild(i);
                if (!ch.gameObject.activeSelf) continue;
                if (ch.GetComponentInChildren<SkinnedMeshRenderer>() != null ||
                    ch.GetComponentInChildren<Animator>() != null ||
                    ch.name.IndexOf("Renderer", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return ch;
                }
            }
            return transform;
        }

        private void RemountAllGearOnActiveSkin()
        {
            Transform searchRoot = FindActiveSkinRoot();
            if (searchRoot == null) return;

            // 1. RacketSlot (under hand.r)
            Transform racketSlot = FindChildRecursive(searchRoot, "RacketSlot");
            if (racketSlot != null && _equippedRacketPrefab != null)
            {
                for (int i = racketSlot.childCount - 1; i >= 0; i--)
                {
                    Transform ch = racketSlot.GetChild(i);
                    ch.gameObject.SetActive(false);
                    Destroy(ch.gameObject);
                }
                _mountedRacketInst = Instantiate(_equippedRacketPrefab, racketSlot, false);
                _mountedRacketInst.name = _equippedRacketPrefab.name;
                ApplyRacketTrailState(_mountedRacketInst, _racketTrailEnabled);
            }

            // 2. HeadSlot (under head.x) — preserve any baked skin headgear (e.g. Maboroshi mask) by toggling visibility
            Transform headSlot = FindChildRecursive(searchRoot, "HeadSlot");
            if (headSlot != null)
            {
                if (_mountedHeadInst != null)
                {
                    _mountedHeadInst.SetActive(false);
                    Destroy(_mountedHeadInst);
                    _mountedHeadInst = null;
                }
                for (int i = 0; i < headSlot.childCount; i++)
                {
                    GameObject baked = headSlot.GetChild(i).gameObject;
                    if (baked != _mountedHeadInst)
                        baked.SetActive(_equippedHeadPrefab == null);
                }
                if (_equippedHeadPrefab != null)
                {
                    _mountedHeadInst = Instantiate(_equippedHeadPrefab, headSlot, false);
                    _mountedHeadInst.name = _equippedHeadPrefab.name;
                    EnsureSkinnedMeshesAlwaysVisible(_mountedHeadInst);
                }
            }

            // 3. BackSlot (under spine_03.x)
            Transform backSlot = FindChildRecursive(searchRoot, "BackSlot");
            if (backSlot != null)
            {
                if (_mountedBackInst != null)
                {
                    _mountedBackInst.SetActive(false);
                    Destroy(_mountedBackInst);
                    _mountedBackInst = null;
                }
                if (_equippedBackPrefab != null)
                {
                    _mountedBackInst = Instantiate(_equippedBackPrefab, backSlot, false);
                    _mountedBackInst.name = _equippedBackPrefab.name;
                    EnsureSkinnedMeshesAlwaysVisible(_mountedBackInst);
                }
            }
        }

        private static void EnsureSkinnedMeshesAlwaysVisible(GameObject inst)
        {
            if (inst == null) return;
            SkinnedMeshRenderer[] smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                if (smrs[i] != null) smrs[i].updateWhenOffscreen = true;
            }
        }

        private static void ApplyRacketTrailState(GameObject racketInst, bool enabled)
        {
            if (racketInst == null) return;
            TrailRenderer[] trails = racketInst.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                if (trails[i] == null) continue;
                trails[i].emitting = enabled;
                if (!enabled) trails[i].Clear();
            }
        }

        /// <summary>
        /// Swaps the T-Shirt and/or Shorts material slots on customizable-clothes character meshes (BoyBody.005).
        /// Matches slots dynamically by original material name prefix ("Tshirt" / "Short") so Lucas/Eleanor/Josh/Harvey/Suki
        /// all work cleanly regardless of differing material slot order.
        /// </summary>
        public void ApplyClothingMaterials(Material topMaterial, Material shortMaterial)
        {
            if (topMaterial == null && shortMaterial == null) return;
            Transform root = FindActiveSkinRoot();
            if (root == null) return;
            SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                SkinnedMeshRenderer smr = renderers[r];
                if (smr == null) continue;
                Material[] mats = smr.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (topMaterial != null && n.StartsWith("Tshirt", System.StringComparison.OrdinalIgnoreCase))
                    {
                        mats[i] = topMaterial;
                        changed = true;
                    }
                    else if (shortMaterial != null && n.StartsWith("Short", System.StringComparison.OrdinalIgnoreCase))
                    {
                        mats[i] = shortMaterial;
                        changed = true;
                    }
                }
                if (changed) smr.sharedMaterials = mats;
            }
        }

        public void ResetForPoint(Vector3 spawnPos, bool isServer)
        {
            transform.position = new Vector3(spawnPos.x, 0f, spawnPos.z);
            _moveTarget = transform.position;
            _hasManualTarget = false;
            _inertiaVelocity = Vector3.zero;
            _isJumpSmashing = false;
            _jumpPeakHeight = 0f;
            _hasHitGlide = false;
            _lockHitFacing = false;
            CurrentSpeed = 0f;
            OnEnergyChanged?.Invoke(EnergyNormalized);

            FaceNetImmediate();
            SetState(isServer ? PlayerStateKind.Serving : PlayerStateKind.ReceivingService);
        }

        public void ResetFullEnergy()
        {
            _energy = config != null ? config.baseEnergy : 100f;
            OnEnergyChanged?.Invoke(EnergyNormalized);
        }

        public void SetState(PlayerStateKind nextState)
        {
            CurrentState = nextState;
            _stateTimer = 0f;

            // Never allow airborne jump-smash height or dive inertia to leak into any non-Hit state!
            if (nextState != PlayerStateKind.Hit)
            {
                _isJumpSmashing = false;
                _jumpPeakHeight = 0f;
                _hasHitGlide = false;
                _lockHitFacing = false;
                _inertiaVelocity = Vector3.zero;
                if (Mathf.Abs(transform.position.y) > 0.0001f)
                {
                    transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                }
            }

            switch (nextState)
            {
                case PlayerStateKind.Idle:
                    PlayAnim("Offensive Idle", 0.12f);
                    break;
                case PlayerStateKind.Serving:
                    PlayAnim("ServeIdle", 0.1f);
                    break;
                case PlayerStateKind.ReceivingService:
                    PlayAnim("ReceiveServeIdle", 0.1f);
                    break;
                case PlayerStateKind.MovingToShuttlecock:
                    _hasManualTarget=false;
                    PlayAnim("Moving",.08f);
                    break;
                case PlayerStateKind.Replacing:
                    PlayAnim("Moving", 0.08f);
                    break;
                case PlayerStateKind.PointEnded:
                    PlayAnim("Offensive Idle", 0.15f);
                    break;
                case PlayerStateKind.MatchOver:
                    break;
            }
        }

        public void PlayMatchResultAnim(bool won)
        {
            SetState(PlayerStateKind.MatchOver);
            PlayAnim(won ? "Victory" : "Defeat", 0.15f);
        }

        public void SetHomeShowcasePose(Vector3 pos, float yawDeg)
        {
            _isJumpSmashing = false;
            _jumpPeakHeight = 0f;
            _hasHitGlide = false;
            _lockHitFacing = false;
            _inertiaVelocity = Vector3.zero;
            transform.position = new Vector3(pos.x, 0f, pos.z);
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            if (_activeSkinRoot != null)
                _activeSkinRoot.localPosition = Vector3.zero;
            CurrentState = PlayerStateKind.MatchOver; // Freeze auto-chase while idling on Home screen
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.SetFloat(HashX, 0f);
                animator.SetFloat(HashY, 0f);
            }
            // Exact 1:1 original HomeScene default state: "Offensive Idle" (Offensive idle rework_0.anim, 10.57s Home/Store idle loop!)
            // (Moving@(0,0) plays Idle Prev_0.anim which is the 0.5s crouching in-match ready stance.)
            PlayAnim("Offensive Idle", 0.08f);
        }

        private const float NetSafetyMargin = 0.58f;

        public bool MovingToTap => _hasManualTarget;
        private bool ServicePosition => CurrentState==PlayerStateKind.Serving || CurrentState==PlayerStateKind.ReceivingService;
        public Vector3 ClampTapTarget(Vector3 point)
        {
            var bounds=ServicePosition
                ? config.GetServiceZoneBounds(playerType,transform.position.x<0f?-1:1)
                : config.GetCourtBounds(playerType);
            if (ServicePosition) bounds.size*=config.tapToMoveServeZoneReducer;
            else bounds.size=new Vector3(bounds.size.x*config.tapToMoveTerrainWidthMultiplier,bounds.size.y,bounds.size.z);
            float margin=ServicePosition?0f:config.stopDistance;
            point.x=Mathf.Clamp(point.x,bounds.min.x+margin,bounds.max.x-margin);
            point.z=Mathf.Clamp(point.z,bounds.min.z+margin,bounds.max.z-margin);
            point.z=playerType==PlayerType.PlayerOne?Mathf.Min(-NetSafetyMargin,point.z):Mathf.Max(NetSafetyMargin,point.z);
            point.y=0f;
            return point;
        }

        public void CommandTapToMove(Vector3 courtPoint,bool continuous=false)
        {
            if (!config.tapToMove || CurrentState==PlayerStateKind.Hit || CurrentState==PlayerStateKind.MatchOver || CurrentState==PlayerStateKind.PointEnded)
                return;
            courtPoint=ClampTapTarget(courtPoint);
            if ((courtPoint-transform.position).sqrMagnitude <= config.stopDistance*config.stopDistance) return;
            if (_hasManualTarget && (_moveTarget-courtPoint).sqrMagnitude < 0.0001f) return;
            _moveTarget = courtPoint;
            _hasManualTarget = true;
            if(!continuous)
                ConsumeEnergy(config.energyCostManualReplace * EffectiveStats.EnergyCostMultiplier *
                    (1f - Mathf.Clamp01(gadgetModifiers.manualReplaceEnergyReduction)));
            if(ServicePosition) PlayAnim("Moving",.08f);
            else SetState(PlayerStateKind.Replacing);
        }

        public void CommandCenterReplace()
        {
            float zSign = playerType == PlayerType.PlayerOne ? -1f : 1f;
            CommandAutoReplace(new Vector3(0f, 0f, zSign * config.replaceAtDistanceFromNet));
        }

        public void CommandAutoReplace(Vector3 next)
        {
            if (CurrentState==PlayerStateKind.MatchOver || CurrentState==PlayerStateKind.PointEnded) return;
            _moveTarget=ClampTapTarget(next);
            _hasManualTarget = false;
            SetState(PlayerStateKind.Replacing);
        }

        public bool TryShoot(ShouldShootDetails request, int serveSideSign)
        {
            if (CurrentState == PlayerStateKind.Hit || CurrentState == PlayerStateKind.MatchOver || CurrentState == PlayerStateKind.PointEnded)
                return false;

            if (CurrentState == PlayerStateKind.Serving)
                request.isServe = true;

            if (!ShotZoneEvaluator.CanShoot(this, shuttlecock, request, config, out ShootDetails details))
            {
                if (details.feedback == FeedbackMessage.TooEarly && !request.isServe)
                {
                    MissedSwing();
                }
                return false;
            }

            ExecuteHit(details, serveSideSign);
            return true;
        }

        public float HitEnergyCost(ShootDetails details)
        {
            float cost = onBoardCosts ? 1f : config.energyCostPerHit;
            if (details.shotType == ShotType.Smash) cost = (onBoardCosts ? 2f : config.energyCostPerSmash) + config.energyCostPerJump;
            else if (details.shotType == ShotType.ThrowShot) cost = config.energyCostPerJump;
            if (details.feedback == FeedbackMessage.Perfect)
                cost *= 1f - Mathf.Clamp01(gadgetModifiers.perfectShotEnergyReduction);
            return cost * EffectiveStats.EnergyCostMultiplier;
        }

        private void ExecuteHit(ShootDetails details, int serveSideSign)
        {
            CurrentState = PlayerStateKind.Hit;
            _stateTimer = 0f;
            _hasManualTarget = false;

            // Apply 4-stat speed bonuses (including active Gadget Buffs & opponent Sabotages!)
            // matching Player.ApplyStatsAndSpecials (RVA 0x4B85978):
            // Original adds SmashSpeed twice on ShotType.Smash (Lv0 = -0.04, Lv25 = +0.48!)
            PlayerStatsProfile effStats = EffectiveStats;
            if ((details.shotType & ShotType.Smash) != 0)
            {
                details.speedBonus += effStats.SmashSpeed * 2f;
            }
            else if ((details.shotType & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0)
            {
                details.speedBonus += effStats.DropShotSpeed;
            }
            else if (!details.isServe)
            {
                details.speedBonus += effStats.LobSpeed * 2f;
            }

            ConsumeEnergy(HitEnergyCost(details));

            // Trigger exact original animation clip + physical Jump Smash arc / Side-Dive lunge / Hit Offset glide
            _isJumpSmashing = false;
            _jumpPeakHeight = 0f;
            _hasHitGlide = false;
            _lockHitFacing = false;

            Vector3 shuttleFlat = shuttlecock != null ? new Vector3(shuttlecock.transform.position.x, 0f, shuttlecock.transform.position.z) : transform.position;
            Vector3 toShuttleFlat = shuttleFlat - new Vector3(transform.position.x, 0f, transform.position.z);
            toShuttleFlat.y = 0f;

            string animName;
            if (details.isServe)
            {
                FaceNetImmediate();
                animName = "ServeHit";
                _hitLockDuration = config.hitDuration;
            }
            else if ((details.shotType & ShotType.Smash) != 0)
            {
                FaceNetImmediate();
                // True upward power Smash: blend SmashLow (0.23) -> SmashHigh (1.0) by shuttle height (exact libil2cpp HitState.ExecuteAnimateLogic)
                animName = "Smash";
                _hitLockDuration = config.smashDuration;
                float shuttleY = shuttlecock != null ? shuttlecock.transform.position.y : 2.4f;
                float heightT = Mathf.InverseLerp(config.jumpMinHeight, config.jumpMaxHeight, shuttleY);
                if (animator != null)
                {
                    animator.SetFloat(HashSmashHeight, heightT);
                }
                _isJumpSmashing = true;
                _jumpPeakHeight = Mathf.Lerp(0.18f, 0.42f, heightT);
                if (details.isSuper) _jumpPeakHeight += 0.08f;

                if (toShuttleFlat.sqrMagnitude > 0.04f)
                {
                    _hitGlideTarget = shuttleFlat - transform.forward * 0.28f;
                    _hasHitGlide = true;
                }
            }
            else if (details.shotZone == ShotZone.Up)
            {
                FaceNetImmediate();
                // Overhead HighDropShot (swipe down) or gentle overhead Shot: NEVER jump-smash!
                float shuttleY = shuttlecock != null ? shuttlecock.transform.position.y : 2.1f;
                Vector3 localShuttle = shuttlecock != null ? transform.InverseTransformPoint(shuttlecock.transform.position) : Vector3.zero;
                if (details.isDropSwipe && shuttleY < 2.45f)
                {
                    // Mid-high drop shot: clean grounded forehand/backhand/center soft drop
                    animName = localShuttle.x > 0.22f ? "HitRight" : (localShuttle.x < -0.22f ? "HitLeft" : "HitCenter");
                    _hitLockDuration = config.hitDuration;
                }
                else
                {
                    // Very high overhead drop/clear: standing SmashLow (SmashHeight = 0) with feet planted on ground (no airborne jump!)
                    animName = "Smash";
                    _hitLockDuration = config.hitDuration;
                    if (animator != null)
                    {
                        animator.SetFloat(HashSmashHeight, 0f);
                    }
                }
            }
            else if ((details.shotType & ShotType.ThrowShot) != 0 || details.shotZone == ShotZone.Front)
            {
                animName = "ThrowRight";
                // Original ThrowRight Prev.anim is 0.92s; Agility & Juicy Power speed up recovery
                _hitLockDuration = Mathf.Max(config.hitDuration, config.throwDuration + effStats.AgilityThrowDuration + gadgetModifiers.extraThrowDurationDelta);

                // Face the shuttlecock direction for forward/diagonal/sideways diving saves,
                // while clamping net-axis Z >= 0.15 so the player NEVER turns back-to-net / face-to-camera.
                float netSign = playerType == PlayerType.PlayerOne ? 1f : -1f;
                Vector3 diveDir = toShuttleFlat.sqrMagnitude > 0.01f ? toShuttleFlat.normalized : new Vector3(0f, 0f, netSign);
                if (diveDir.z * netSign < 0.15f)
                {
                    diveDir = new Vector3(diveDir.x, 0f, netSign * 0.15f).normalized;
                }
                _hitFacingRot = Quaternion.LookRotation(diveDir, Vector3.up);
                transform.rotation = _hitFacingRot;
                _lockHitFacing = true;
                _inertiaVelocity = diveDir * 4.4f;
            }
            else if (details.shotZone == ShotZone.Left)
            {
                FaceNetImmediate();
                animName = "HitLeft";
                _hitLockDuration = config.hitDuration;
                if (toShuttleFlat.sqrMagnitude > 0.04f)
                {
                    _hitGlideTarget = shuttleFlat - transform.TransformDirection(new Vector3(config.leftHitOffset.x, 0f, config.leftHitOffset.z));
                    _hasHitGlide = true;
                }
            }
            else if (details.shotZone == ShotZone.Right)
            {
                FaceNetImmediate();
                animName = "HitRight";
                _hitLockDuration = config.hitDuration;
                if (toShuttleFlat.sqrMagnitude > 0.04f)
                {
                    _hitGlideTarget = shuttleFlat - transform.TransformDirection(new Vector3(config.rightHitOffset.x, 0f, config.rightHitOffset.z));
                    _hasHitGlide = true;
                }
            }
            else
            {
                FaceNetImmediate();
                animName = "HitCenter";
                _hitLockDuration = config.hitDuration;
            }

            PlayAnim(animName, 0.04f);

            // Launch shuttlecock and capture resolved targetPosition / startPosition
            details = shuttlecock.Shoot(details, serveSideSign);
            OnPlayerHitShuttle?.Invoke(details);

            if (!details.isServe && details.feedback != FeedbackMessage.None)
            {
                OnPlayerFeedback?.Invoke(details.feedback, transform.position);
            }
        }

        private void FixedUpdate()
        {
            if (config == null) return;

            _stateTimer += Time.fixedDeltaTime;

            // Passive energy regeneration scaled by Effective Endurance stat
            if (CurrentState == PlayerStateKind.Idle || CurrentState == PlayerStateKind.Serving || CurrentState == PlayerStateKind.ReceivingService || CurrentState == PlayerStateKind.PointEnded)
            {
                PlayerStatsProfile effStats = EffectiveStats;
                float regenRate = Mathf.Lerp(effStats.EnduranceMinRegen, effStats.EnduranceMaxRegen,
                    onBoardCosts ? 1f-EnergyNormalized : config.energyRegenCurve.Evaluate(1f-EnergyNormalized));
                RegainEnergy(regenRate * Time.fixedDeltaTime);
            }

            // Hard ground invariant: feet ALWAYS stay on y = 0 outside an active jump-smash!
            if (CurrentState != PlayerStateKind.Hit || !_isJumpSmashing)
            {
                if (Mathf.Abs(transform.position.y) > 0.0001f)
                {
                    Vector3 grounded = transform.position;
                    transform.position = new Vector3(grounded.x, 0f, grounded.z);
                }
            }

            switch (CurrentState)
            {
                case PlayerStateKind.Hit:
                    if (_hasHitGlide && _stateTimer < 0.16f)
                    {
                        Vector3 p = transform.position;
                        Vector3 nextXZ = Vector3.MoveTowards(new Vector3(p.x, 0f, p.z), _hitGlideTarget, config.goToOffsetSpeed * Time.fixedDeltaTime);
                        transform.position = new Vector3(nextXZ.x, p.y, nextXZ.z);
                        ClampToOwnCourt(preserveY: _isJumpSmashing);
                    }
                    if (_inertiaVelocity.sqrMagnitude > 0.01f && _stateTimer <= config.inertiaMaxDuration)
                    {
                        transform.position += _inertiaVelocity * Time.fixedDeltaTime;
                        _inertiaVelocity = Vector3.Lerp(_inertiaVelocity, Vector3.zero, Time.fixedDeltaTime * 4.5f);
                        ClampToOwnCourt(preserveY: _isJumpSmashing);
                    }
                    if (_isJumpSmashing)
                    {
                        // Land cleanly at 85% of smash duration so feet are planted before recovery
                        float jumpT = Mathf.Clamp01(_stateTimer / Mathf.Max(_hitLockDuration * 0.85f, 0.22f));
                        float yArc = Mathf.Sin(jumpT * Mathf.PI) * _jumpPeakHeight;
                        Vector3 p = transform.position;
                        transform.position = new Vector3(p.x, yArc, p.z);
                    }
                    if (_lockHitFacing)
                    {
                        transform.rotation = _hitFacingRot;
                    }
                    if (_stateTimer >= _hitLockDuration)
                    {
                        _isJumpSmashing = false;
                        _jumpPeakHeight = 0f;
                        _hasHitGlide = false;
                        _lockHitFacing = false;
                        Vector3 landed = transform.position;
                        transform.position = new Vector3(landed.x, 0f, landed.z);
                        if (autoReplaceAfterHit) CommandCenterReplace();
                        else SetState(PlayerStateKind.Idle);
                    }
                    break;

                case PlayerStateKind.MovingToShuttlecock:
                    UpdateMoveToShuttlecock();
                    break;

                case PlayerStateKind.Replacing:
                    UpdateReplacing();
                    break;

                case PlayerStateKind.Idle:
                    // Auto-chase shuttlecock if it is flying toward our court
                    if (ShouldChaseShuttle())
                    {
                        SetState(PlayerStateKind.MovingToShuttlecock);
                    }
                    else
                    {
                        DecayAnimBlend();
                        FaceNetSmooth();
                    }
                    break;

                case PlayerStateKind.ReceivingService:
                    if (_hasManualTarget && !ShouldChaseShuttle()) { UpdateReplacing(); break; }
                    if (ShouldChaseShuttle())
                    {
                        SetState(PlayerStateKind.MovingToShuttlecock);
                    }
                    else
                    {
                        DecayAnimBlend();
                        FaceNetSmooth();
                    }
                    break;

                case PlayerStateKind.Serving:
                    if (_hasManualTarget) UpdateReplacing();
                    else DecayAnimBlend();
                    break;
                case PlayerStateKind.PointEnded:
                case PlayerStateKind.MatchOver:
                    DecayAnimBlend();
                    break;
            }
        }

        private bool ShouldChaseShuttle()
        {
            if (trainer || !config.movingToShuttlecockAuto || shuttlecock == null || !shuttlecock.IsInFlight || shuttlecock.HasHitFloor)
                return false;
            return shuttlecock.LastShooter != playerType;
        }

        private void UpdateMoveToShuttlecock()
        {
            if (trainer) { SetState(PlayerStateKind.Idle); return; }
            if (!ShouldChaseShuttle())
            {
                CommandCenterReplace();
                return;
            }

            Vector3 intercept = shuttlecock.GetInterceptPointOnFloor(playerType, preferredInterceptHeight);
            // Position slightly to the side of the shuttle (matching RightHitOffset / LeftHitOffset)
            // so forehand/backhand returns naturally trigger crisp HitRight & HitLeft side-swings!
            float zSign = playerType == PlayerType.PlayerOne ? -1f : 1f;
            float sideDelta = intercept.x - transform.position.x;
            float lateralOffset = 0f;
            if (Mathf.Abs(sideDelta) > 0.35f)
            {
                // Keep player ~0.60m toward center from the ball so the racket reaches out on the forehand/backhand side
                lateralOffset = sideDelta > 0f ? -0.60f : 0.60f;
            }
            Vector3 desiredPos = new Vector3(intercept.x + lateralOffset, 0f, intercept.z + zSign * 0.42f);
            MoveTowards(desiredPos, EffectiveMovingSpeed, (onBoardCosts ? 4f : config.energyCostMovingPerSec) * EffectiveStats.EnergyCostMultiplier, chasingShuttle: true);
        }

        private void UpdateReplacing()
        {
            if (ShouldChaseShuttle() && !_hasManualTarget)
            {
                SetState(PlayerStateKind.MovingToShuttlecock);
                return;
            }

            PlayerStatsProfile effStats = EffectiveStats;
            float spd = _hasManualTarget
                ? (config.replaceSpeedTap + effStats.AgilitySpeed * 0.5f + gadgetModifiers.extraMoveSpeed * 0.5f)
                : EffectiveReplaceSpeed;
            float manualRed = _hasManualTarget ? (1f - Mathf.Clamp01(gadgetModifiers.manualReplaceEnergyReduction)) : 1f;
            float rate = _hasManualTarget ? config.energyCostReplaceManualPerSec : config.energyCostReplacePerSec;
            bool arrived = MoveTowards(_moveTarget, spd, rate * effStats.EnergyCostMultiplier * manualRed);
            if (arrived)
            {
                _hasManualTarget = false;
                if(ServicePosition)PlayAnim(CurrentState==PlayerStateKind.Serving?"ServeIdle":"ReceiveServeIdle",.1f);
                else SetState(PlayerStateKind.Idle);
            }
        }

        private bool MoveTowards(Vector3 target, float baseSpeed, float energyCostPerSec, bool chasingShuttle = false)
        {
            target.y = 0f;
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist <= config.stopDistance)
            {
                CurrentSpeed = 0f;
                DecayAnimBlend();
                FaceNetSmooth();
                return true;
            }

            float speedMod = IsExhausted ? (1f - config.exhaustedEnergySlowPercent / 100f) : 1f;
            float boost = 1f;
            if (chasingShuttle && shuttlecock != null)
            {
                float acc = Mathf.Clamp01(_stateTimer / Mathf.Max(config.accelerationDuration, 0.001f));
                boost += config.accelerationAmount * config.playerAcceleration.Evaluate(acc);
                float slowAt = Mathf.Lerp(config.minDecelerationTime, config.maxDecelerationTime, shuttlecock.RealSpeedNormalized);
                if (dist < config.decelerateAtDistanceFromTarget && shuttlecock.ElapsedNormalized > slowAt)
                {
                    float approach = Mathf.InverseLerp(config.decelerateAtDistanceFromTarget, config.slowMovementAtDistance, dist);
                    float time = Mathf.Clamp01((_stateTimer-config.accelerationDuration) / Mathf.Max(config.decelerationDuration,0.001f));
                    boost *= config.playerDeceleration.Evaluate(approach * time);
                }
            }
            float speed = baseSpeed * Mathf.Clamp01(speedMod) * boost;
            float step = Mathf.Min(dist, speed * Time.fixedDeltaTime);
            Vector3 dir = toTarget / dist;

            transform.position += dir * step;
            ClampToOwnCourt();
            CurrentSpeed = step / Time.fixedDeltaTime;
            float energyFactor = config.energyCostDependsOnSpeed
                ? 1f + Mathf.Max(0f, CurrentSpeed-config.movingSpeed)*config.energyCostBoostMovingSpeed/100f
                : 1f;
            ConsumeEnergy(energyCostPerSec * energyFactor * Time.fixedDeltaTime);

            // 1:1 original MovementState.RotateTowardsNet(false): always face the net during movement
            // so the 2D running blend tree (X/Y) plays authentic backpedal & lateral strafe footwork
            // and the player never turns back-to-net / face-to-camera when retreating for deep shots.
            FaceNetSmooth();

            // Update 2D directional running blend parameters (X = strafe, Y = forward/back)
            Vector3 localDir = transform.InverseTransformDirection(dir);
            _animMoveBlend = Vector2.Lerp(_animMoveBlend, new Vector2(localDir.x, localDir.z), Time.fixedDeltaTime * 12f);
            if (animator != null)
            {
                animator.SetFloat(HashX, _animMoveBlend.x);
                animator.SetFloat(HashY, _animMoveBlend.y);
            }

            return false;
        }

        private void ClampToOwnCourt(bool preserveY = false)
        {
            Bounds court = config.GetCourtBounds(playerType);
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, court.min.x - 0.5f, court.max.x + 0.5f);
            // Strictly prevent either player from crossing or clipping into the net at z = 0
            p.z = playerType == PlayerType.PlayerOne
                ? Mathf.Clamp(p.z, court.min.z - 0.5f, -NetSafetyMargin)
                : Mathf.Clamp(p.z, NetSafetyMargin, court.max.z + 0.5f);
            if (!preserveY) p.y = 0f;
            transform.position = p;
        }

        private void FaceNetImmediate()
        {
            float yaw = playerType == PlayerType.PlayerOne ? 0f : 180f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void FaceNetSmooth()
        {
            Quaternion targetRot = Quaternion.Euler(0f, playerType == PlayerType.PlayerOne ? 0f : 180f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * config.rotateSpeed);
        }

        private void DecayAnimBlend()
        {
            _animMoveBlend = Vector2.Lerp(_animMoveBlend, Vector2.zero, Time.fixedDeltaTime * 10f);
            if (animator != null)
            {
                animator.SetFloat(HashX, _animMoveBlend.x);
                animator.SetFloat(HashY, _animMoveBlend.y);
            }
        }

        private void PlayAnim(string stateName, float crossFade)
        {
            if (animator == null || string.IsNullOrEmpty(stateName)) return;
            int hash = Animator.StringToHash(stateName);
            if (animator.HasState(0, hash))
                animator.CrossFadeInFixedTime(hash, crossFade, 0);
        }

        private void ConsumeEnergy(float amount)
        {
            if (config == null || amount <= 0f) return;
            _energy = Mathf.Clamp(_energy - amount, 0f, config.baseEnergy);
            OnEnergyChanged?.Invoke(EnergyNormalized);
        }

        private void RegainEnergy(float amount)
        {
            if (config == null || amount <= 0f || _energy >= config.baseEnergy) return;
            _energy = Mathf.Clamp(_energy + amount, 0f, config.baseEnergy);
            OnEnergyChanged?.Invoke(EnergyNormalized);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
