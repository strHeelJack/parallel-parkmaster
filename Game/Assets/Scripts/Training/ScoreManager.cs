using System;
using ExpertParkmaster.Monetization;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Tracks parking score — accuracy behind the lead car is the main grade.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] private LeaderboardManager leaderboard;
        [SerializeField] private string leaderboardId = "pp_weekly";

        private float sessionStartTime;
        private int parksCompleted;
        private int lastScore;
        private int sessionScoreTotal;
        private float lastAccuracy;

        public int LastScore => lastScore;
        public int ParksCompleted => parksCompleted;
        public int SessionScoreTotal => sessionScoreTotal;
        public float LastAccuracy => lastAccuracy;

        public event Action<int, int> ParkingScored;

        public void Configure(LeaderboardManager leaderboardManager)
        {
            leaderboard = leaderboardManager;
        }

        private void Start()
        {
            sessionStartTime = Time.time;
            sessionScoreTotal = 0;
        }

        /// <param name="accuracy01">Combined stall accuracy (overlap + angle + center).</param>
        /// <param name="finalSpeed">Speed when P was pressed.</param>
        /// <param name="overlap01">Raw bay overlap for logging.</param>
        public void CompleteParking(float accuracy01, float finalSpeed, float overlap01 = -1f)
        {
            parksCompleted++;
            lastAccuracy = Mathf.Clamp01(accuracy01);
            float stopBonus = Mathf.Clamp01(1f - finalSpeed / 0.55f);
            // Accuracy dominates — how squarely you sat behind the lead car.
            lastScore = Mathf.RoundToInt((lastAccuracy * 850f) + (stopBonus * 150f));
            sessionScoreTotal += lastScore;

            float overlapLog = overlap01 >= 0f ? overlap01 : lastAccuracy;
            Debug.Log(
                $"[Score] Park #{parksCompleted} => {lastScore} pts " +
                $"(accuracy {lastAccuracy:P0}, overlap {overlapLog:P0}, stop {stopBonus:P0}) " +
                $"listeners={(ParkingScored != null ? ParkingScored.GetInvocationList().Length : 0)}");
            leaderboard?.SubmitScore(leaderboardId, lastScore);
            ParkingScored?.Invoke(lastScore, parksCompleted);
        }
    }
}
