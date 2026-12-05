using System;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Central event object. Gameplay objects raise events here; flow objects listen.
    /// Nothing else owns "what happens next" — only this bus carries the signals.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class GameplayBus : MonoBehaviour
    {
        public static GameplayBus Current { get; private set; }

        // --- Signals (subscribe in FailFlow / WinFlow / HUD) ---

        /// <summary>Player solid box hit curb or lead. Arg = "curb" | "crash".</summary>
        public event Action<string> HazardHit;

        /// <summary>Player confirmed park in the green bay.</summary>
        public event Action<ParkResult> ParkConfirmed;

        /// <summary>Request next stage geometry (after win hold).</summary>
        public event Action NextStageRequested;

        /// <summary>Request same-stage respawn (after fail with lives left).</summary>
        public event Action RetryStageRequested;

        /// <summary>Request vehicle select (game over).</summary>
        public event Action GameOverExitRequested;

        private void Awake()
        {
            // One bus per play session.
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }

            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Find or create the bus on a Systems object.</summary>
        public static GameplayBus Ensure()
        {
            if (Current != null)
            {
                return Current;
            }

            GameplayBus found = FindFirstObjectByType<GameplayBus>();
            if (found != null)
            {
                Current = found;
                return found;
            }

            GameObject systems = GameObject.Find("Systems");
            if (systems == null)
            {
                systems = new GameObject("Systems");
            }

            Current = systems.GetComponent<GameplayBus>() ?? systems.AddComponent<GameplayBus>();
            return Current;
        }

        // --- Raise helpers (call sites stay one-liners) ---

        public void RaiseHazard(string label)
        {
            string key = string.IsNullOrEmpty(label) ? "crash" : label.ToLowerInvariant();
            Debug.Log($"[Bus] HazardHit '{key}' listeners={Count(HazardHit)}");
            HazardHit?.Invoke(key);
        }

        public void RaiseParkConfirmed(ParkResult result)
        {
            Debug.Log(
                $"[Bus] ParkConfirmed score={result.Score} parks={result.ParksCompleted} " +
                $"acc={result.Accuracy:P0} listeners={Count(ParkConfirmed)}");
            ParkConfirmed?.Invoke(result);
        }

        public void RaiseNextStage()
        {
            Debug.Log($"[Bus] NextStageRequested listeners={Count(NextStageRequested)}");
            NextStageRequested?.Invoke();
        }

        public void RaiseRetryStage()
        {
            Debug.Log($"[Bus] RetryStageRequested listeners={Count(RetryStageRequested)}");
            RetryStageRequested?.Invoke();
        }

        public void RaiseGameOverExit()
        {
            Debug.Log($"[Bus] GameOverExitRequested listeners={Count(GameOverExitRequested)}");
            GameOverExitRequested?.Invoke();
        }

        private static int Count(MulticastDelegate d)
        {
            return d == null ? 0 : d.GetInvocationList().Length;
        }
    }

    /// <summary>Payload for a successful P-to-park.</summary>
    public struct ParkResult
    {
        public int Score;
        public int ParksCompleted;
        public float Accuracy;
        public int LivesRemaining;
        public ParkGrade Grade;
    }
}
