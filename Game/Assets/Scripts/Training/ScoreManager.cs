using System;
using ExpertParkmaster.Monetization;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Tracks parking score and pushes high scores to leaderboard hooks.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private LeaderboardManager leaderboard;
        [SerializeField] private string leaderboardId = "pp_weekly";

        private float sessionStartTime;
        private int parksCompleted;
        private int lastScore;

        public int LastScore => lastScore;
        public int ParksCompleted => parksCompleted;

        public event Action<int, int> ParkingScored;

        public void Configure(LeaderboardManager leaderboardManager)
        {
            leaderboard = leaderboardManager;
        }

        private void Start()
        {
            sessionStartTime = Time.time;
        }

        public void CompleteParking(float overlapPercent, float finalSpeed)
        {
            parksCompleted++;
            float elapsed = Time.time - sessionStartTime;
            float accuracy = Mathf.Clamp01(overlapPercent);
            float speedBonus = Mathf.Clamp01(1f - finalSpeed);
            lastScore = Mathf.RoundToInt((accuracy * 700f) + (speedBonus * 200f) + Mathf.Max(0f, 300f - elapsed));

            Debug.Log($"[Score] Park #{parksCompleted} => {lastScore} pts (accuracy {accuracy:P0})");
            leaderboard?.SubmitScore(leaderboardId, lastScore);
            ParkingScored?.Invoke(lastScore, parksCompleted);
        }
    }
}