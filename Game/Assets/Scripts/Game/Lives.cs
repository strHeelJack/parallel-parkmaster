using System;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Lives object — only tracks remaining lives. No UI, no stage rebuild.
    /// FailFlow calls Lose; HUD listens to Changed.
    /// </summary>
    public class Lives : MonoBehaviour
    {
        [SerializeField] private int starting = 3;
        [SerializeField] private int current = 3;

        /// <summary>Lives left right now.</summary>
        public int Current => current;

        /// <summary>Configured starting lives for this run.</summary>
        public int Starting => starting;

        /// <summary>True when Current is zero.</summary>
        public bool IsDepleted => current <= 0;

        /// <summary>Fired after any change (arg = new current).</summary>
        public event Action<int> Changed;

        /// <summary>Fired once when the last life is lost.</summary>
        public event Action Depleted;

        /// <summary>Set run start lives (catalog / scene).</summary>
        public void ResetRun(int startLives)
        {
            starting = Mathf.Max(1, startLives);
            current = starting;
            Debug.Log($"[Lives] ResetRun → {current}");
            Changed?.Invoke(current);
        }

        /// <summary>
        /// Deduct one life. Returns false if already empty (no double-kill).
        /// </summary>
        public bool LoseOne()
        {
            if (current <= 0)
            {
                return false;
            }

            current--;
            Debug.Log($"[Lives] LoseOne → {current}");
            Changed?.Invoke(current);
            if (current <= 0)
            {
                Depleted?.Invoke();
            }

            return true;
        }
    }
}
