using System.Runtime.InteropServices;
using UnityEngine;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Phone browser vibration via navigator.vibrate. Android Chrome honors it.
    /// iPhone browsers do not. Editor builds compile the same type and no-op.
    /// </summary>
    public sealed class WebGlHapticService : IHapticService
    {
        private float nextRumbleAt;
        private float blockRumbleUntil;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ParkManiaVibrate(int milliseconds);

        [DllImport("__Internal")]
        private static extern void ParkManiaRumble(int onMs, int offMs, int repeats);

        [DllImport("__Internal")]
        private static extern void ParkManiaVibrateStop();
#endif

        public string BackendName => "web";

        public void Pulse(int durationMs, float amplitude01)
        {
            if (amplitude01 < 0.02f || durationMs <= 0)
            {
                return;
            }

            int ms = Mathf.Clamp(durationMs, 30, 160);
            if (amplitude01 >= 0.75f)
            {
                ms = Mathf.Max(ms, 100);
            }

            blockRumbleUntil = Time.unscaledTime + (ms / 1000f) + 0.12f;
#if UNITY_WEBGL && !UNITY_EDITOR
            ParkManiaVibrate(ms);
#endif
        }

        public void SetEngineRumble(float intensity01)
        {
            if (intensity01 < 0.04f)
            {
                return;
            }

            if (Time.unscaledTime < blockRumbleUntil || Time.unscaledTime < nextRumbleAt)
            {
                return;
            }

            // Short on, longer off: a light putter, not a solid buzz.
            int on = Mathf.RoundToInt(Mathf.Lerp(12f, 20f, intensity01));
            int off = Mathf.RoundToInt(Mathf.Lerp(84f, 56f, intensity01));
            const int repeats = 28;
            float cover = (on + off) * repeats / 1000f;
            nextRumbleAt = Time.unscaledTime + Mathf.Max(0.4f, cover * 0.55f);
#if UNITY_WEBGL && !UNITY_EDITOR
            ParkManiaRumble(on, off, repeats);
#endif
        }

        public void StopEngine()
        {
            nextRumbleAt = 0f;
            if (Time.unscaledTime < blockRumbleUntil)
            {
                return;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            ParkManiaVibrateStop();
#endif
        }
    }
}
