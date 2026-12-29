using System;
using UnityEngine;

namespace Badminton.Battle
{
    public enum PlayerType
    {
        PlayerOne = 0, // Near side (z < 0), human player
        PlayerTwo = 1  // Far side (z > 0), AI opponent
    }

    [Flags]
    public enum ShotType
    {
        Smash = 1,
        DropShot = 2,
        LongDropShot = 4,
        HighDropShot = 8,
        ThrowShot = 16,
        Shot = 32,
        Miss = 64,
        None = 65
    }

    [Flags]
    public enum ShotZone
    {
        None = 0,
        Up = 1,
        Front = 2,
        Left = 4,
        Right = 8,
        Center = 16,
        Miss = 32,
        UpMiss = 33,
        FrontMiss = 34,
        LeftMiss = 36,
        RightMiss = 40
    }

    public enum TrajectoryType
    {
        Normal = 0,
        Super = 1,
        Drop = 2,
        Fail = 3,
        Any = 4
    }

    public enum FeedbackMessage
    {
        None = 0,
        TooEarly = 1,
        TooLate = 2,
        Good = 3,
        Perfect = 4,
        Super = 5,
        In = 6,
        Out = 7,
        Fault = 8,
        MatchPoint = 9
    }

    public enum MatchPhase
    {
        NotStarted,
        Presentation,
        WaitingForServe,
        Playing,
        PointEnded,
        PrepareNextPoint,
        MatchOver
    }

    public enum PlayerStateKind
    {
        Idle,
        Serving,
        ReceivingService,
        MovingToShuttlecock,
        Replacing,
        Hit,
        PointEnded,
        MatchOver
    }

    /// <summary>
    /// Exact 13 mainline bot tiers from MatchMakingModuleSettings.allBots (bot_0 ~ bot_12).
    /// </summary>
    public enum BotTier
    {
        Bot_0 = 0,
        Bot_1 = 1,
        Bot_2 = 2,
        Bot_3 = 3,
        Bot_4 = 4,
        Bot_5 = 5,
        Bot_6 = 6,
        Bot_7 = 7,
        Bot_8 = 8,
        Bot_9 = 9,
        Bot_10 = 10,
        Bot_11 = 11,
        Bot_12 = 12
    }

    [Serializable]
    public struct HitBoundaries
    {
        public Vector3 min;
        public Vector3 max;

        public HitBoundaries(Vector3 min, Vector3 max)
        {
            this.min = min;
            this.max = max;
        }

        public Vector3 Center => (min + max) * 0.5f;
        public Vector3 Size => max - min;

        public bool Contains(Vector3 localPos)
        {
            return localPos.x >= min.x && localPos.x <= max.x
                && localPos.y >= min.y && localPos.y <= max.y
                && localPos.z >= min.z && localPos.z <= max.z;
        }
    }

    [Serializable]
    public struct BallisticStep
    {
        public Vector2 coord;
        public float tReal;
        public float tNormalized;
        public float velocityX;
        public float velocityY;
    }

    [Serializable]
    public struct ShouldShootDetails
    {
        public Vector3 swipeDirection;   // XZ world-projected direction (x = right/left, z = forward/back)
        public float normalizedSpeed;    // 0..1 swipe strength
        public bool isDropSwipe;         // true when user swiped down on screen
        public bool isServe;
        public float targetDepthRatio;   // optional override for AI/serve
        public float angleModifier;      // original PlayerStrategyDifficulty.angleModifier (+2 on bot_0/1)
        public bool allowPerfectBonus;   // natural timing bonus, separate from intentional AI aiming
    }

    [Serializable]
    public struct ShootDetails
    {
        public Vector3 swipeDirection;
        public float normalizedSpeed;
        public ShotType shotType;
        public ShotZone shotZone;
        public PlayerType shooter;
        public FeedbackMessage feedback;
        public bool isServe;
        public bool isSuper;
        public bool isDropSwipe;
        public float speedBonus;
        public float angleModifier;
        public float lobFarDistance;
        public float lobNearDistance;
        public float diagsEfficiency;
        public float precisionEfficiency;
        public float dropNearEfficiency, dropFarEfficiency, throwEfficiency, shortServeEfficiency;
        public float targetDepthRatio;
        public bool IsFail => feedback == FeedbackMessage.TooLate || feedback == FeedbackMessage.TooEarly;
        public bool IsDrop => shotType==ShotType.DropShot || shotType==ShotType.LongDropShot || shotType==ShotType.HighDropShot;
        public Vector3 startPosition;
        public Vector3 targetPosition;
    }

    [Serializable]
    public struct MatchSummaryStats
    {
        public int playerOneScore;
        public int playerTwoScore;
        public int totalRallies;
        public int longestRally;
        public int playerSmashes;
        public int playerPerfects;
        public int playerDropshots;
        public PlayerType winner;
    }
}
