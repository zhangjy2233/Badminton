using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Offline AI for all 13 original bot tiers (bot_0 through bot_12),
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
        private bool _returningServe, _forcePerfect, _takeHighBall;
        private float _nearNetDelay, _earlyDistance, _plannedDepth;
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
            aiPlayer.trainer = IsTutorialTrainerMode;
            aiPlayer.onBoardCosts = !IsTutorialTrainerMode && CurrentProfile.useOnBoardProperties;
            if (IsTutorialTrainerMode)
            {
                // Trainer stands still and feeds serves.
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
                    _serveDelayTimer = Random.Range(1.0f, 1.5f);
                }
                else
                {
                    BotTierProfile p = CurrentProfile;
                    _serveDelayTimer = BotTierProfile.Sample(p.serveDelayWeight,p.serveDelayMin,p.serveDelayMax);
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
            _nearNetDelay=0;
            _hitCooldown=0;
            _willMissCurrentShuttle=false;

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
                if (!details.isServe && !predictedOut && config.terrainDimensions.x*.5f-Mathf.Abs(landingPoint.x)<=p.falsePositivePrecision &&
                    Random.value < p.falsePositiveProbability)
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

            bool allowMiss = !details.isServe || p.canMissService;
            float lateMissProb = allowMiss ? p.LateMiss(realSpeedNorm) : 0f;
            float earlyMissProb = allowMiss ? p.EarlyMiss(realSpeedNorm) : 0f;
            _returningServe = details.isServe;
            _earlyDistance=Random.Range(p.earlyDistanceMin,p.earlyDistanceMax);
            _nearNetDelay=p.DelayAtNet(Mathf.Abs(landingPoint.z)/config.terrainDimensions.z);
            _forcePerfect = Random.value < (opponentPlayer.IsExhausted ? p.forcePerfectExhausted : p.forcePerfect);

            if (Random.value < lateMissProb || Random.value>p.shootProbability)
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

            bool smartDir=p.intelligentDirection && Random.value<p.intelligentDirectionProbability;
            bool smartAngle=p.intelligentShootAngle && Random.value<p.intelligentShootAngleProbability;
            bool nearCenter=Mathf.Abs(oppPos.x)<p.intelligentSendFarOnEnemyDistanceFromCenter;
            float targetX;
            if (p.targetCenter && Random.value<p.targetCenterChances)
                targetX=playerCourt.center.x;
            else if(smartDir)
            {
                float edge=nearCenter ? (Random.value<.5f?-1f:1f) : -Mathf.Sign(oppPos.x);
                if(!nearCenter && Random.value>=p.intelligentDirectionFarFromEnemyProba)edge=-edge;
                float margin=BotTierProfile.Sample(p.intelligentDirectionShootAngleInternRepartition,p.aimMarginMin,p.aimMarginMax);
                targetX=edge*Mathf.Max(0f,playerCourt.extents.x-margin);
                if(!p.intelligentDirectionExcludeCenter && nearCenter && Random.value>=p.intelligentSendFarOnEnemyNearCenterProba)
                    targetX=playerCourt.center.x;
            }
            else
            {
                float width=Mathf.Tan(Mathf.Deg2Rad*p.shootAngle)*(Mathf.Abs(aiPlayer.transform.position.z)+playerCourt.center.magnitude);
                targetX=Random.Range(-width,width);
            }
            if (Random.value < p.forceTargetInsideTerrainProba)
                targetX=Mathf.Clamp(targetX,playerCourt.min.x+.1f,playerCourt.max.x-.1f);

            bool smartPower=p.intelligentStrength && Random.value<p.intelligentStrengthProbability;
            float enemyDepth=Mathf.Abs(oppPos.z);
            float power=Random.Range(p.shootStrengthMin,p.shootStrengthMax);
            if(smartPower)
            {
                float error=BotTierProfile.Sample(p.intelligentStrengthPrecisionProbaDistribution,0,p.intelligentStrengthPrecision*.1f);
                if(p.intelligentStrengthAdaptivePrecision)error*=Mathf.Clamp01(enemyDepth/config.terrainDimensions.z);
                float intended=enemyDepth>config.replaceAtDistanceFromNet ? p.shootStrengthMin : p.shootStrengthMax;
                power=Mathf.Clamp(intended+Random.Range(-error,error),p.shootStrengthMin,p.shootStrengthMax);
            }
            _plannedPower=power;
            _plannedDropShot=power<=config.dropShotMaxSpeed;
            float depth=_plannedDropShot ? Mathf.Lerp(.08f,.27f,Mathf.InverseLerp(0,config.dropShotMaxSpeed,power))
                : Mathf.Lerp(.35f,.98f,power);
            float targetZ=Mathf.Lerp(playerCourt.max.z,playerCourt.min.z,depth);
            _plannedDepth=smartPower && !_plannedDropShot ? depth : 0;
            if(smartAngle && !smartDir)
            {
                float width=Mathf.Tan(Mathf.Deg2Rad*p.shootAngle)*Mathf.Abs(targetZ-aiPlayer.transform.position.z);
                targetX=Mathf.Clamp(targetX,-width,width);
            }
            _plannedTarget = new Vector3(targetX, 0f, targetZ);

            var weights = shuttlecock.CurrentShootDetails.IsFail ? p.failedHitHeightWeight : p.hitHeightWeight;
            _takeHighBall = p.canJump && p.attackHeightMax > config.jumpMinHeight && Random.value < p.jumpChances;
            float maxHeight = _takeHighBall ? p.attackHeightMax : Mathf.Min(p.attackHeightMax,config.jumpMinHeight-0.01f);
            float floor=Mathf.Min(maxHeight,Mathf.Max(p.attackHeightMin,config.failShuttleHeight));
            float reduction=Mathf.Clamp01(p.shootHeightProbaReductionSpeedBased.Evaluate(shuttlecock.RealSpeedNormalized));
            float preferred=BotTierProfile.Sample(weights,floor,maxHeight);
            _preferredHitHeight=Mathf.Lerp(preferred,Mathf.Min(preferred,p.shootOnMinDistanceFloor),reduction);
            if(_forcePerfect)
                _preferredHitHeight=Mathf.Clamp((aiPlayer.EffectiveStats.MinPerfectRange+aiPlayer.EffectiveStats.MaxPerfectRange)*.5f,floor,maxHeight);
        }

        private void SchedulePostHitRecovery(BotTierProfile p)
        {
            if (aiPlayer == null) return;

            bool jumped=shuttlecock.CurrentShootDetails.shotType==ShotType.Smash;
            float replaceChance = jumped ? p.replaceAtCenterAfterJumpedProbability :
                _returningServe ? p.replaceAtCenterProbabilityAfterServeReception : p.replaceAtCenterProbability;
            if (replaceChance <= 0f && p.strategicReplacementProbability <= 0f)
                return;

            if (Random.value < p.strategicReplacementProbability && opponentPlayer != null)
            {
                // Strategic defensive shade toward the side opposite our last shot
                float shadeX = Mathf.Clamp(-_plannedTarget.x * 0.35f, -1.2f, 1.2f);
                _postHitReplaceTarget = new Vector3(shadeX*p.strategicReplacementPrecision, 0f,
                    BotTierProfile.Sample(p.replaceProbaDistribution,p.replaceMinZ,p.replaceMaxZ));
                _postHitReplaceDelay = p.replaceAtCenterDelayAfterShoot;
            }
            else if (Random.value < replaceChance)
            {
                _postHitReplaceTarget = new Vector3(Random.Range(-p.replaceAtCenterDistanceRange, p.replaceAtCenterDistanceRange), 0f, BotTierProfile.Sample(p.replaceProbaDistribution,p.replaceMinZ,p.replaceMaxZ));
                _postHitReplaceDelay = p.replaceAtCenterDelayAfterShoot;
            }
        }

        private void Update()
        {
            if (Time.timeScale<=0f || matchController == null || aiPlayer == null || shuttlecock == null)
                return;

            if (_hitCooldown > 0f)
                _hitCooldown -= Time.deltaTime;

            // Execute delayed post-hit recovery (bot_7..bot_12)
            if (_postHitReplaceDelay >= 0f)
            {
                _postHitReplaceDelay -= Time.deltaTime;
                if (_postHitReplaceDelay <= 0f)
                {
                    if (aiPlayer.CurrentState==PlayerStateKind.Hit) { _postHitReplaceDelay=0f; return; }
                    _postHitReplaceDelay = -1f;
                    if (matchController.CurrentPhase == MatchPhase.Playing && shuttlecock.LastShooter == aiPlayer.playerType)
                    {
                        aiPlayer.CommandAutoReplace(_postHitReplaceTarget);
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
                        float xSpread = Mathf.Tan(p.serveAngle*Mathf.Deg2Rad);
                        float xAim = Random.Range(-xSpread, xSpread);
                        matchController.RequestPlayerShoot(aiPlayer, new ShouldShootDetails
                        {
                            swipeDirection = new Vector3(xAim, 0f, -1f).normalized,
                            normalizedSpeed = BotTierProfile.Sample(p.serveStrengthWeight,p.serveStrengthMin,p.serveStrengthMax),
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
            {
                OnOpponentHitShuttle(shuttlecock.CurrentShootDetails);
                if(_willMissCurrentShuttle)return;
            }

            if (!ShotZoneEvaluator.IsShuttleOnPlayerSide(aiPlayer.playerType, shuttlecock.transform.position))
                return;

            if (aiPlayer.CurrentState == PlayerStateKind.Idle || aiPlayer.CurrentState == PlayerStateKind.ReceivingService)
            {
                aiPlayer.SetState(PlayerStateKind.MovingToShuttlecock);
            }

            // Early miss simulation (bot swings slightly before shuttle enters hit box)
            if (_missEarlyThisShuttle && shuttlecock.transform.position.z>=aiPlayer.transform.position.z-_earlyDistance)
            {
                _missEarlyThisShuttle = false;
                aiPlayer.MissedSwing();
                _hitCooldown=Random.Range(CurrentProfile.missDelayMin,CurrentProfile.missDelayMax);
                _willMissCurrentShuttle = true;
                return;
            }

            BotTierProfile profile = CurrentProfile;
            float y = shuttlecock.transform.position.y;

            // Strictly enforce original PlayerStrategyDifficulty.attackRangeHeight:
            // bot_0 / bot_1 have attackRangeHeight = [0.2, 2.0], so they wait until shuttle drops below 2.0m (never smashing!)
            float effectiveMaxHeight = _takeHighBall ? profile.attackHeightMax : Mathf.Min(profile.attackHeightMax,config.jumpMinHeight-0.01f);
            _nearNetDelay=Mathf.Max(0,_nearNetDelay-Time.deltaTime);
            if(_nearNetDelay>0 && y>profile.shootOnMinDistanceFloor)return;
            if (y > effectiveMaxHeight || y < profile.attackHeightMin)
                return;

            ShotZone zone = ShotZoneEvaluator.FindShotZone(aiPlayer.transform, shuttlecock.transform.position, config, false);
            if (zone == ShotZone.None || (zone & ShotZone.Miss) != 0)
                return;

            bool descending = shuttlecock.Velocity.y <= 0.25f;
            bool readyToStrike = (zone == ShotZone.Up && _takeHighBall && y <= Mathf.Max(config.jumpMinHeight, _preferredHitHeight + 0.45f))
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
                isDropSwipe = _plannedDropShot,
                targetDepthRatio=zone==ShotZone.Front?0f:_plannedDepth,
                isServe = false,
                angleModifier = profile.angleModifier,
                allowPerfectBonus = true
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
