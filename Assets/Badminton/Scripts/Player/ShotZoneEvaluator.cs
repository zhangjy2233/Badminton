using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of Feature.Player.ShotZoneUtils & Feature.Player.Strategy.HitStrategyV2.
    /// Evaluates which of the 7 local hit boxes contains the shuttlecock and maps it to ShotType & FeedbackMessage.
    /// </summary>
    public static class ShotZoneEvaluator
    {
        public static bool IsShuttleOnPlayerSide(PlayerType playerType, Vector3 shuttlePos)
        {
            return playerType == PlayerType.PlayerOne ? shuttlePos.z < 0.05f : shuttlePos.z > -0.05f;
        }

        public static ShotZone FindShotZone(Transform playerTransform, Vector3 shuttleWorldPos, BattleConfig config, bool isSuper, bool allowGenerousFallback = true)
        {
            if (playerTransform == null || config == null)
                return ShotZone.None;

            Vector3 localPos = playerTransform.InverseTransformPoint(shuttleWorldPos);

            // 1. Smash / Super Smash overhead zone
            HitBoundaries smashBox = isSuper ? config.hitSuperSmashBoundaries : config.hitSmashBoundaries;
            if (smashBox.Contains(localPos))
                return ShotZone.Up;

            // 2. Center / Right / Left standard swing zones
            if (config.hitCenterBoundaries.Contains(localPos))
                return ShotZone.Center;
            if (config.hitRightBoundaries.Contains(localPos))
                return ShotZone.Right;
            if (config.hitLeftBoundaries.Contains(localPos))
                return ShotZone.Left;

            // 3. Front / Side-Dive lunge zone (ThrowRight)
            if (config.hitFrontBoundaries != null)
            {
                for (int i = 0; i < config.hitFrontBoundaries.Length; i++)
                {
                    if (config.hitFrontBoundaries[i].Contains(localPos))
                        return ShotZone.Front;
                }
            }
            // Also trigger diving lunge when chasing a far wide/front ball within lunge range (1.45m..3.05m ahead along facing dir)
            if (Mathf.Abs(localPos.x) <= 0.85f && localPos.y >= 0.05f && localPos.y <= 2.0f && localPos.z >= 1.40f && localPos.z <= 3.05f)
                return ShotZone.Front;

            // 4. Front miss zone (too early lunge)
            if (config.hitFrontMissBoundaries != null)
            {
                for (int i = 0; i < config.hitFrontMissBoundaries.Length; i++)
                {
                    if (config.hitFrontMissBoundaries[i].Contains(localPos))
                        return ShotZone.FrontMiss;
                }
            }

            // 5. Tight mobile touch grace (+0.12m X on standard swing zones ONLY — never expands Smash or Front reach!)
            if (allowGenerousFallback && Mathf.Abs(localPos.x) <= 1.57f && localPos.y >= 0.05f && localPos.y < 2.0f && localPos.z >= -1.0f && localPos.z <= 1.55f)
            {
                if (localPos.x > 0.25f) return ShotZone.Right;
                if (localPos.x < -0.25f) return ShotZone.Left;
                return ShotZone.Center;
            }

            return ShotZone.None;
        }

        public static bool CanShoot(
            PlayerController player,
            ShuttlecockController shuttle,
            ShouldShootDetails request,
            BattleConfig config,
            out ShootDetails result)
        {
            result = new ShootDetails
            {
                swipeDirection = request.swipeDirection,
                normalizedSpeed = request.normalizedSpeed,
                shooter = player.playerType,
                isServe = request.isServe,
                isDropSwipe = request.isDropSwipe,
                angleModifier = request.angleModifier,
                lobFarDistance = player.EffectiveStats.LobFarDistance,
                lobNearDistance = player.EffectiveStats.LobNearDistance,
                diagsEfficiency = player.EffectiveStats.DiagsEfficiency,
                precisionEfficiency = player.EffectiveStats.PrecisionEfficiency,
                shotType = ShotType.None,
                shotZone = ShotZone.None,
                feedback = FeedbackMessage.None
            };

            if (player == null || shuttle == null || config == null)
                return false;

            // Serve bypasses normal flight checks
            if (request.isServe)
            {
                result.shotZone = ShotZone.Center;
                result.shotType = ShotType.Shot;
                result.feedback = FeedbackMessage.Good;
                return true;
            }

            if (shuttle.HasHitFloor || !shuttle.IsInFlight)
                return false;

            if (shuttle.LastShooter == player.playerType)
                return false;

            if (!IsShuttleOnPlayerSide(player.playerType, shuttle.transform.position))
                return false;

            bool wantsSuper = request.normalizedSpeed >= 0.90f;
            bool allowFallback = player.playerType == PlayerType.PlayerOne;
            ShotZone zone = FindShotZone(player.transform, shuttle.transform.position, config, wantsSuper, allowFallback);
            result.shotZone = zone;

            if (zone == ShotZone.None || (zone & ShotZone.Miss) != 0)
            {
                result.shotType = ShotType.Miss;
                result.feedback = FeedbackMessage.TooEarly;
                return false;
            }

            // Map ShotZone + swipe speed to ShotType (matching HitStrategyV2.CanShoot)
            if (zone == ShotZone.Front)
            {
                result.shotType = ShotType.ThrowShot;
            }
            else if (zone == ShotZone.Up)
            {
                // Exact HitStrategyV2.CanShoot: Up zone triggers Smash only if speed >= smashMinSpeed (0.394)
                if (request.isDropSwipe || request.normalizedSpeed <= config.dropShotMaxSpeed)
                    result.shotType = ShotType.HighDropShot;
                else if (request.normalizedSpeed < config.smashMinSpeed)
                    result.shotType = ShotType.Shot;
                else
                {
                    result.shotType = ShotType.Smash;
                }
            }
            else
            {
                if (request.isDropSwipe || request.normalizedSpeed <= config.dropShotMaxSpeed)
                {
                    result.shotType = Mathf.Abs(shuttle.transform.position.z) <= config.dropShotDistanceNet
                        ? ShotType.DropShot
                        : ShotType.LongDropShot;
                }
                else
                {
                    result.shotType = ShotType.Shot;
                }
            }

            // Evaluate timing quality (Perfect / Super / Good / TooLate) from distance to ideal hit offset
            Vector3 idealOffset = GetIdealHitOffset(zone, config);
            Vector3 localShuttle = player.transform.InverseTransformPoint(shuttle.transform.position);
            float distToIdeal = Vector3.Distance(localShuttle, idealOffset);

            if (shuttle.transform.position.y < config.failShuttleHeight && zone != ShotZone.Front)
            {
                result.feedback = FeedbackMessage.TooLate;
            }
            else if (request.allowPerfectBonus && wantsSuper && (result.shotType & ShotType.Smash) != 0 && distToIdeal <= 0.30f)
            {
                result.isSuper = true;
                result.feedback = FeedbackMessage.Super;
            }
            else if (request.allowPerfectBonus && distToIdeal <= 0.38f)
            {
                result.feedback = FeedbackMessage.Perfect;
            }
            else
            {
                result.feedback = FeedbackMessage.Good;
            }

            return true;
        }

        public static Vector3 GetIdealHitOffset(ShotZone zone, BattleConfig config)
        {
            switch (zone)
            {
                case ShotZone.Up: return config.smashHitOffset;
                case ShotZone.Right: return config.rightHitOffset;
                case ShotZone.Left: return config.leftHitOffset;
                case ShotZone.Front: return config.throwShotOffset;
                default: return config.middleHitOffset;
            }
        }
    }
}
