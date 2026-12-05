using System;
using System.Collections;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Always-active host so park win → next round can never soft-lock
    /// if a session component is disabled or stops receiving Update.
    /// </summary>
    public class ParkRoundTimer : MonoBehaviour
    {
        private static ParkRoundTimer instance;

        public static ParkRoundTimer Ensure()
        {
            if (instance != null)
            {
                return instance;
            }

            instance = FindFirstObjectByType<ParkRoundTimer>();
            if (instance != null)
            {
                return instance;
            }

            var go = new GameObject("ParkRoundTimer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ParkRoundTimer>();
            return instance;
        }

        private Coroutine running;
        private Action onComplete;
        private float remaining;
        private float minHoldLeft;
        private bool armed;

        /// <summary>Start (or restart) a hold; click/Enter/Space after min hold, or auto when time elapses.</summary>
        public void Arm(float seconds, float minHoldSeconds, Action complete)
        {
            onComplete = complete;
            remaining = Mathf.Max(0.25f, seconds);
            minHoldLeft = Mathf.Max(0f, minHoldSeconds);
            armed = true;

            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(Run());
            Debug.Log($"[ParkRoundTimer] Armed for {remaining:F1}s (min hold {minHoldLeft:F2}s).");
        }

        public void Cancel()
        {
            armed = false;
            onComplete = null;
            if (running != null)
            {
                StopCoroutine(running);
                running = null;
            }
        }

        private IEnumerator Run()
        {
            while (armed && remaining > 0f)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt <= 0f)
                {
                    dt = 0.02f;
                }

                if (minHoldLeft > 0f)
                {
                    minHoldLeft -= dt;
                }

                remaining -= dt;

                if (minHoldLeft <= 0f && WasConfirmPressed())
                {
                    Debug.Log("[ParkRoundTimer] Confirm pressed — completing.");
                    break;
                }

                yield return null;
            }

            running = null;
            if (!armed)
            {
                yield break;
            }

            armed = false;
            Action cb = onComplete;
            onComplete = null;
            Debug.Log("[ParkRoundTimer] Complete → next round.");
            cb?.Invoke();
        }

        private static bool WasConfirmPressed()
        {
            try
            {
                // Fully qualify — "Input" alone binds to ExpertParkmaster.Input namespace.
                return UnityEngine.Input.GetKeyDown(KeyCode.Return)
                    || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)
                    || UnityEngine.Input.GetKeyDown(KeyCode.Space)
                    || UnityEngine.Input.GetMouseButtonDown(0);
            }
            catch
            {
                return false;
            }
        }
    }
}
