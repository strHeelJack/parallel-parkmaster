using UnityEngine;

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Stub for Google Play Games + Apple Game Center.
    /// Replace platform sections when you add mobile build targets.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        [SerializeField] private bool autoAuthenticate = true;

        private bool isAuthenticated;

        private void Start()
        {
            if (autoAuthenticate)
            {
                Authenticate();
            }
        }

        public void Authenticate()
        {
#if UNITY_ANDROID
            Debug.Log("[Leaderboard] TODO: Play Games authentication.");
#elif UNITY_IOS
            Debug.Log("[Leaderboard] TODO: Game Center authentication.");
#else
            Debug.Log("[Leaderboard] Editor/desktop stub — auth skipped.");
#endif
            isAuthenticated = true;
        }

        public void SubmitScore(string leaderboardId, int score)
        {
            if (!isAuthenticated)
            {
                Debug.LogWarning("[Leaderboard] Not authenticated — score kept local only.");
                return;
            }

#if UNITY_ANDROID
            Debug.Log($"[Leaderboard] TODO submit {score} to Play Games id={leaderboardId}");
#elif UNITY_IOS
            Debug.Log($"[Leaderboard] TODO submit {score} to Game Center id={leaderboardId}");
#else
            Debug.Log($"[Leaderboard] Local submit {score} ({leaderboardId})");
#endif
        }

        public void ShowLeaderboard(string leaderboardId)
        {
#if UNITY_ANDROID || UNITY_IOS
            Debug.Log($"[Leaderboard] TODO show UI for {leaderboardId}");
#else
            Debug.Log($"[Leaderboard] Show UI stub for {leaderboardId}");
#endif
        }
    }
}