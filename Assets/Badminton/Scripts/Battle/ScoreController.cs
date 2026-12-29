using System;
using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Exact 1:1 port of Runtime.Feature.Score.ScoreController.
    /// </summary>
    public class ScoreController
    {
        public int PlayerOneScore { get; private set; }
        public int PlayerTwoScore { get; private set; }
        public int MatchPointsToWin { get; private set; }
        public PlayerType Winner { get; private set; }

        public event Action<int, int> OnScoreChanged;

        public ScoreController(int matchPointsToWin = 5)
        {
            MatchPointsToWin = Mathf.Max(1, matchPointsToWin);
        }

        public void Reset(int matchPointsToWin)
        {
            MatchPointsToWin = Mathf.Max(1, matchPointsToWin);
            Winner = default;
            PlayerOneScore = 0;
            PlayerTwoScore = 0;
            OnScoreChanged?.Invoke(0, 0);
        }

        public int GetPlayerScore(PlayerType player)
        {
            return player == PlayerType.PlayerOne ? PlayerOneScore : PlayerTwoScore;
        }

        public int TotalScore => PlayerOneScore + PlayerTwoScore;

        public void IncrementScore(PlayerType scorer, int points = 1)
        {
            if (IsMatchOver()) return;
            int add = Mathf.Max(1, points);
            if (scorer == PlayerType.PlayerOne) PlayerOneScore = Mathf.Min(MatchPointsToWin, PlayerOneScore + add);
            else PlayerTwoScore = Mathf.Min(MatchPointsToWin, PlayerTwoScore + add);

            if (IsMatchOver())
                Winner = PlayerOneScore >= PlayerTwoScore ? PlayerType.PlayerOne : PlayerType.PlayerTwo;

            OnScoreChanged?.Invoke(PlayerOneScore, PlayerTwoScore);
        }

        public bool IsMatchPoint()
        {
            if (IsMatchOver()) return false;
            return PlayerOneScore == MatchPointsToWin - 1 || PlayerTwoScore == MatchPointsToWin - 1;
        }

        public bool IsMatchOver()
        {
            return PlayerOneScore >= MatchPointsToWin || PlayerTwoScore >= MatchPointsToWin;
        }
    }
}
