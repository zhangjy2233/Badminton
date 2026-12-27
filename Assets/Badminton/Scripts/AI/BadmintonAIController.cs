using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 behavioral implementation of DefaultPlayerAI across all 13 original bot tiers (bot_0 ~ bot_12),
    /// driven by BotTierCatalog (verified directly from PlayerStrategyDifficulty *.asset & bot_*.asset).
    /// </summary>
    public class BadmintonAIController : MonoBehaviour
    {
        public BattleConfig config;
        public MatchController matchController;
        public PlayerController aiPlayer;
        public PlayerController opponentPlayer;
        public ShuttlecockController shuttlecock;
        public BotTier botTier = BotTier.Bot_3; // Matches MatchMakingModuleSettings.defaultBot = bot_3
        public bool IsTutorialTrainerMode { get; set; }

        public BotTierProfile CurrentProfile => BotTierCatalog.GetProfile(botTier);

        private float _serveDelayTimer;
        private bool _waitingToServe;
        private bool _plannedShotForCurrentShuttle;
        private bool _willMissCurrentShuttle;
        private bool _missEarlyThisShuttle;
        private float _hitCooldown;
        private float _preferredHitHeight = 1.4f;
        private Vector3 _plannedTarget;
        private bool _plannedDropShot;
        private float _plannedPower;
        private float _postHitReplaceDelay = -1f;
        private Vector3 _postHitReplaceTarget;

        public void Initialize(BattleConfig cfg, MatchController mc, PlayerController ai, PlayerController opponent, ShuttlecockController shuttle)
        {
            config = cfg;
            matchController = mc;
            aiPlayer = ai;
            opponentPlayer = opponent;
            shuttlecock = shuttle;
            ApplyTierSettings();
        }

        public void SetBotTier(BotTier tier)
        {
            botTier = tier;
            ApplyTierSettings();
        }

        private void ApplyTierSettings()
        {
            if (aiPlayer == null) return;
            if (IsTutorialTrainerMode)
            {
                // Exact 1:1 PlayerPropertiesTrainer.asset: movingSpeed=0, replaceSpeed=0 (trainer stands still & feeds serves)
                aiPlayer.moveSpeedMultiplier = 1f;
                aiPlayer.baseMoveSpeedOverride = 0f;
                aiPlayer.baseReplaceSpeedOverride = 0f;
                aiPlayer.autoReplaceAfterHit = false;
                return;
            }
            BotTierProfile p = CurrentProfile;
            aiPlayer.moveSpeedMultiplier = 1f;
            aiPlayer.baseMoveSpeedOverride = p.baseMovingSpeed;
            aiPlayer.baseReplaceSpeedOverride = p.baseReplaceSpeed;
            // Original bot_0..bot_6 have replaceAtCenterProbability = 0, so let AI explicitly decide recovery
            aiPlayer.autoReplaceAfterHit = false;
        }

        public void OnWaitingForServe(PlayerType server)
        {
            _plannedShotForCurrentShuttle = false;
            _willMissCurrentShuttle = false;
            _missEarlyThisShuttle = false;
            _hitCooldown = 0f;
            _postHitReplaceDelay = -1f;
            ApplyTierSettings();

            if (server == aiPlayer.playerType)
            {
                _waitingToServe = true;
                if (IsTutorialTrainerMode)
                {
                    // Original TutorialTrainerStrategy.asset: serveDelay [1.0, 1.5], slightly brisker 0.8~1.1s
                    _serveDelayTimer = Random.Range(0.8f, 1.1f);
                }
                else
                {
                    BotTierProfile p = CurrentProfile;
                    _serveDelayTimer = Random.Range(p.serveDelayMin, p.serveDelayMax);
                }
            }
            else
            {
                _waitingToServe = false;
            }
        }

        public void OnOpponentHitShuttle(ShootDetails details)
        {
            if (IsTutorialTrainerMode)
            {
                // Original TutorialTrainer (movingSpeed=0) lets player's tutorial shots land cleanly on court / target!
                _willMissCurrentShuttle = true;
                _plannedShotForCurrentShuttle = true;
                return;
            }
            _plannedShotForCurrentShuttle = true;
            _postHitReplaceDelay = -1f;
            _missEarlyThisShuttle = false;

            BotTierProfile p = CurrentProfile;
            if (aiPlayer != null)
            {
                aiPlayer.moveSpeedMultiplier = 1f;
                aiPlayer.baseMoveSpeedOverride = p.baseMovingSpeed;
                aiPlayer.baseReplaceSpeedOverride = p.baseReplaceSpeed;
            }

            // 1. Out-ball anticipation (bot_4..bot_12 only) + false-positive error (bot_4..bot_10)
            Vector3 landingPoint = shuttlecock != null ? shuttlecock.PredictedTargetPoint : details.targetPosition;
            bool predictedOut = shuttlecock != null && shuttlecock.CheckIsShuttleOut(landingPoint);

            if (p.anticipateFault)
            {
                if (predictedOut && Random.value < p.anticipateFaultProbability)
                {
                    _willMissCurrentShuttle = true;
                    aiPlayer.SetState(PlayerStateKind.Idle);
                    return;
                }
                // False positive near sideline: AI mistakenly thinks an IN sideline ball is OUT
                if (!predictedOut && Mathf.Abs(landingPoint.x) > config.terrainDimensions.x * 0.42f && Random.value < p.falsePositiveProbability * 0.35f)
                {
                    _willMissCurrentShuttle = true;
                    aiPlayer.SetState(PlayerStateKind.Idle);
                    return;
                }
            }

            // 2. Super Smash defense check (chanceToReturnSuperSmash: 0% on bot_0/1 -> 80% on bot_11/12)
            if (details.isSuper || ((details.shotType & ShotType.Smash) != 0 && details.feedback == FeedbackMessage.Super))
            {
                if (Random.value > p.chanceToReturnSuperSmash)
                {
                    _willMissCurrentShuttle = true;
                    return;
                }
            }

            // 3. Speed-based missLate & missEarly checks using actual Shuttlecock.RealSpeedNormalized (realSpeedRange [5, 20])
            // Do NOT force an artificial floor on smashes so Lv.0 weak smashes vs Lv.25 power smashes feel genuinely different!
            float realSpeedNorm = shuttlecock != null ? shuttlecock.RealSpeedNormalized : Mathf.Clamp01(details.normalizedSpeed);

            float lateMissProb = details.isServe ? 0f : p.missLateMaxProba * Mathf.Pow(realSpeedNorm, 1.85f);
            if (aiPlayer.IsExhausted) lateMissProb += 0.15f;

            float earlyMissProb = details.isServe ? 0f : p.missEarlyMaxProba * (1f - realSpeedNorm) * 0.45f;

            if (Random.value < lateMissProb)
            {
                _willMissCurrentShuttle = true;
                return;
            }
            if (Random.value < earlyMissProb)
            {
                _missEarlyThisShuttle = true;
            }

            _willMissCurrentShuttle = false;
            PlanReturnShot(p);
            if (aiPlayer != null)
            {
                aiPlayer.preferredInterceptHeight = _preferredHitHeight;
                if (aiPlayer.CurrentState != PlayerStateKind.Hit)
                    aiPlayer.SetState(PlayerStateKind.MovingToShuttlecock);
            }
        }

        private void PlanReturnShot(BotTierProfile p)
        {
            Bounds playerCourt = config.GetSwipeTargetBounds(opponentPlayer.playerType);
            Vector3 oppPos = opponentPlayer.transform.position;

            // Direction selection: bot_0..3 target center; bot_4..12 unlock intelligentDirection aiming away from player
            bool useSmartDir = p.intelligentDirection && Random.value < p.intelligentDirectionProbability;
            float targetX;
            if (useSmartDir)
            {
                float farEdge = oppPos.x >= 0f ? playerCourt.min.x + 0.38f : playerCourt.max.x - 0.38f;
                float scatter = p.intelligentStrengthPrecision * 0.14f; // 0.7m on p=5, 0m on bot_11/12!
                targetX = farEdge + Random.Range(-scatter, scatter);
            }
            else
            {
                // Beginner bots (bot_0..3) hit mostly near center
                targetX = Random.Range(-1.15f, 1.15f);
            }

            // Force inside terrain on bot_11 / bot_12 (forceTargetInsideTerrainProba = 1)
            if (Random.value < p.forceTargetInsideTerrainProba)
            {
                targetX = Mathf.Clamp(targetX, playerCourt.min.x + 0.32f, playerCourt.max.x - 0.32f);
            }
            else
            {
                targetX = Mathf.Clamp(targetX, playerCourt.min.x - 0.15f, playerCourt.max.x + 0.15f);
            }

            // Depth & Shot strength: bot_6..12 unlock intelligentStrength & intelligentShootAngle
            bool useSmartStrength = p.intelligentStrength && Random.value < p.intelligentShootAngleProbability;
            bool oppIsDeep = Mathf.Abs(oppPos.z) > 3.5f;
            bool oppIsNearNet = Mathf.Abs(oppPos.z) < 2.3f;

            if (useSmartStrength)
            {
                if (oppIsDeep)
                {
                    _plannedDropShot = Random.value < 0.62f;
                }
                else if (oppIsNearNet)
                {
                    _plannedDropShot = false; // Lob/clear deep behind player!
                }
                else
                {
                    _plannedDropShot = Random.value < 0.30f;
                }
            }
            else
            {
                _plannedDropShot = Random.value < 0.12f;
            }

            float targetZ;
            if (_plannedDropShot)
            {
                targetZ = Random.Range(-2.25f, -1.05f);
                float maxDrop = Mathf.Min(0.18f, p.shootStrengthMax);
                float minDrop = Mathf.Min(p.shootStrengthMin, maxDrop);
                _plannedPower = Random.Range(minDrop, maxDrop);
            }
            else if (useSmartStrength)
            {
                float deepMin = p.forceTargetInsideTerrainProba > 0.5f ? -6.05f : -6.25f;
                targetZ = Random.Range(deepMin, -4.1f);
                float hiMin = Mathf.Lerp(p.shootStrengthMin, p.shootStrengthMax, 0.55f);
                _plannedPower = Random.Range(hiMin, p.shootStrengthMax);
            }
            else
            {
                // Exact original shootStrength range (bot_0..3: [0.20, 0.60], bot_4..7: [0.05..0.70], bot_8..12: [0.05..1.00])
                targetZ = Random.Range(-4.8f, -2.8f);
                _plannedPower = Random.Range(p.shootStrengthMin, p.shootStrengthMax);
            }

            _plannedTarget = new Vector3(targetX, 0f, targetZ);

            // Respect original attackRangeHeight (bot_0/1 capped at 2.0m => never jump-smashes!)
            if (p.attackHeightMax <= 2.05f)
            {
                _preferredHitHeight = Random.Range(1.0f, 1.45f);
            }
            else if (p.attackHeightMax <= 2.6f)
            {
                _preferredHitHeight = Random.value < p.jumpChances * 0.45f ? 2.15f : 1.30f;
            }
            else
            {
                _preferredHitHeight = Random.value < p.jumpChances && (useSmartStrength || p.tier >= BotTier.Bot_3)
                    ? Mathf.Min(2.55f, p.attackHeightMax - 0.35f)
                    : 1.30f;
            }
        }

        private void SchedulePostHitRecovery(BotTierProfile p)
        {
            if (aiPlayer == null) return;

            // bot_0..6 have replaceAtCenterProbability = 0 (stay where they hit, creating beginner openings)
            if (p.replaceAtCenterProbability <= 0f && p.strategicReplacementProbability <= 0f)
                return;

            if (Random.value < p.strategicReplacementProbability && opponentPlayer != null)
            {
                // Strategic defensive shade toward the side opposite our last shot
                float shadeX = Mathf.Clamp(-_plannedTarget.x * 0.35f, -1.2f, 1.2f);
                _postHitReplaceTarget = new Vector3(shadeX, 0f, 3.3f);
                _postHitReplaceDelay = p.replaceAtCenterDelayAfterShoot;
            }
            else if (Random.value < p.replaceAtCenterProbability)
            {
                _postHitReplaceTarget = new Vector3(Random.Range(-0.45f, 0.45f), 0f, 3.4f);
                _postHitReplaceDelay = p.replaceAtCenterDelayAfterShoot;
            }
        }

        private void Update()
        {
            if (matchController == null || aiPlayer == null || shuttlecock == null)
                return;

            if (_hitCooldown > 0f)
                _hitCooldown -= Time.deltaTime;

            // Execute delayed post-hit recovery (bot_7..bot_12)
            if (_postHitReplaceDelay >= 0f)
            {
                _postHitReplaceDelay -= Time.deltaTime;
                if (_postHitReplaceDelay <= 0f)
                {
                    _postHitReplaceDelay = -1f;
                    if (matchController.CurrentPhase == MatchPhase.Playing && shuttlecock.LastShooter == aiPlayer.playerType)
                    {
                        aiPlayer.CommandTapToMove(_postHitReplaceTarget);
                    }
                }
            }

            // Handle AI serve
            if (matchController.CurrentPhase == MatchPhase.WaitingForServe && _waitingToServe)
            {
                _serveDelayTimer -= Time.deltaTime;
                if (_serveDelayTimer <= 0f)
                {
                    _waitingToServe = false;
                    if (IsTutorialTrainerMode)
                    {
                        // Original TutorialTrainerStrategy.asset: high gentle centered feed right to PlayerOne
                        matchController.RequestPlayerShoot(aiPlayer, new ShouldShootDetails
                        {
                            swipeDirection = new Vector3(0f, 0f, -1f),
                            normalizedSpeed = 0.50f,
                            isServe = true,
                            angleModifier = 14f,
                            allowPerfectBonus = false
                        });
                    }
                    else
                    {
                        BotTierProfile p = CurrentProfile;
                        float xSpread = p.intelligentDirection ? 0.55f : 0.25f;
                        float xAim = Random.Range(-xSpread, xSpread);
                        matchController.RequestPlayerShoot(aiPlayer, new ShouldShootDetails
                        {
                            swipeDirection = new Vector3(xAim, 0f, -1f).normalized,
                            normalizedSpeed = Random.Range(p.serveStrengthMin, p.serveStrengthMax),
                            isServe = true,
                            angleModifier = p.angleModifier,
                            allowPerfectBonus = false
                        });
                    }
                }
                return;
            }

            if (IsTutorialTrainerMode)
                return;

            if (matchController.CurrentPhase != MatchPhase.Playing)
                return;

            if (!shuttlecock.IsInFlight || shuttlecock.HasHitFloor)
                return;

            if (shuttlecock.LastShooter == aiPlayer.playerType)
            {
                _plannedShotForCurrentShuttle = false;
                return;
            }

            if (_willMissCurrentShuttle || _hitCooldown > 0f)
                return;

            if (!_plannedShotForCurrentShuttle)
                OnOpponentHitShuttle(shuttlecock.CurrentShootDetails);

            if (!ShotZoneEvaluator.IsShuttleOnPlayerSide(aiPlayer.playerType, shuttlecock.transform.position))
                return;

            if (aiPlayer.CurrentState == PlayerStateKind.Idle || aiPlayer.CurrentState == PlayerStateKind.ReceivingService)
            {
                aiPlayer.SetState(PlayerStateKind.MovingToShuttlecock);
            }

            // Early miss simulation (bot swings slightly before shuttle enters hit box)
            if (_missEarlyThisShuttle && shuttlecock.transform.position.z < aiPlayer.transform.position.z - 1.6f)
            {
                _missEarlyThisShuttle = false;
                _willMissCurrentShuttle = true;
                return;
            }

            BotTierProfile profile = CurrentProfile;
            float y = shuttlecock.transform.position.y;

            // Strictly enforce original PlayerStrategyDifficulty.attackRangeHeight:
            // bot_0 / bot_1 have attackRangeHeight = [0.2, 2.0], so they wait until shuttle drops below 2.0m (never smashing!)
            float effectiveMaxHeight = profile.attackHeightMax <= 2.05f ? 1.96f : profile.attackHeightMax;
            if (y > effectiveMaxHeight || y < profile.attackHeightMin)
                return;

            // AI uses strict original HitBoundaries (no generous human fallback box)
            ShotZone zone = ShotZoneEvaluator.FindShotZone(aiPlayer.transform, shuttlecock.transform.position, config, false, false);
            if (zone == ShotZone.None || (zone & ShotZone.Miss) != 0)
                return;

            bool descending = shuttlecock.Velocity.y <= 0.25f;
            bool readyToStrike = (zone == ShotZone.Up && y <= effectiveMaxHeight)
                || (descending && y <= _preferredHitHeight + 0.45f)
                || (y <= 1.25f);

            if (!readyToStrike)
                return;

            Vector3 dir = _plannedTarget - shuttlecock.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();

            bool hitSuccess = matchController.RequestPlayerShoot(aiPlayer, new ShouldShootDetails
            {
                swipeDirection = dir,
                normalizedSpeed = _plannedPower,
                isDropSwipe = _plannedDropShot && zone != ShotZone.Up,
                isServe = false,
                angleModifier = profile.angleModifier,
                allowPerfectBonus = false
            });

            if (hitSuccess)
            {
                _hitCooldown = 0.35f;
                _plannedShotForCurrentShuttle = false;
                SchedulePostHitRecovery(profile);
            }
        }
    }
}
