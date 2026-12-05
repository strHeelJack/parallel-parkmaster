using System;
using UnityEngine;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Android VibrationEffect backend. Editor and non-Android builds fall through to no-op
    /// methods so the type can always compile into the player.
    /// </summary>
    public sealed class AndroidHapticService : IHapticService
    {
        private AndroidJavaObject vibrator;
        private AndroidJavaClass vibrationEffectClass;
        private bool hasAmplitudeControl;
        private bool ready;
        private float lastEngineIntensity = -1f;
        private float nextEnginePulseAt;
        private bool engineActive;

        public string BackendName => ready ? "android" : "android-unavailable";

        public AndroidHapticService()
        {
            TryInit();
        }

        public void Pulse(int durationMs, float amplitude01)
        {
            if (!ready || durationMs <= 0)
            {
                return;
            }

            int amp = ToAndroidAmplitude(amplitude01);
            if (amp <= 0)
            {
                return;
            }

            try
            {
                if (hasAmplitudeControl && vibrationEffectClass != null)
                {
                    // VibrationEffect.createOneShot(milliseconds, amplitude 1–255)
                    using AndroidJavaObject effect = vibrationEffectClass.CallStatic<AndroidJavaObject>(
                        "createOneShot",
                        (long)durationMs,
                        amp);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", (long)durationMs);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] Android pulse failed: {e.Message}");
            }
        }

        public void SetEngineRumble(float intensity01)
        {
            if (!ready)
            {
                return;
            }

            if (intensity01 < 0.04f)
            {
                engineActive = false;
                lastEngineIntensity = 0f;
                return;
            }

            engineActive = true;
            lastEngineIntensity = intensity01;

            // Pulse-train continuous feel (most Android motors hate true continuous restarts).
            if (Time.unscaledTime < nextEnginePulseAt)
            {
                return;
            }

            // Higher intensity → shorter gap + stronger pulse.
            float gap = Mathf.Lerp(0.09f, 0.045f, intensity01);
            int ms = Mathf.RoundToInt(Mathf.Lerp(18f, 36f, intensity01));
            nextEnginePulseAt = Time.unscaledTime + gap;
            Pulse(ms, intensity01 * 0.85f);
        }

        public void StopEngine()
        {
            engineActive = false;
            lastEngineIntensity = 0f;
            if (!ready)
            {
                return;
            }

            try
            {
                vibrator.Call("cancel");
            }
            catch
            {
                // ignore
            }
        }

        private void TryInit()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaObject context = activity.Call<AndroidJavaObject>("getApplicationContext");

                // API 31+ uses VibratorManager; older uses VIBRATOR_SERVICE.
                int sdk = GetSdkInt();
                if (sdk >= 31)
                {
                    using AndroidJavaObject vibratorManager = context.Call<AndroidJavaObject>(
                        "getSystemService",
                        "vibrator_manager");
                    vibrator = vibratorManager?.Call<AndroidJavaObject>("getDefaultVibrator");
                }
                else
                {
                    vibrator = context.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }

                if (vibrator == null)
                {
                    return;
                }

                bool hasVibrator = vibrator.Call<bool>("hasVibrator");
                if (!hasVibrator)
                {
                    return;
                }

                vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                hasAmplitudeControl = sdk >= 26 && vibrator.Call<bool>("hasAmplitudeControl");
                ready = true;
                Debug.Log($"[Haptics] Android ready sdk={sdk} amplitudeControl={hasAmplitudeControl}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Haptics] Android init failed: {e.Message}");
                ready = false;
            }
#else
            ready = false;
#endif
        }

        private static int GetSdkInt()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION");
                return version.GetStatic<int>("SDK_INT");
            }
            catch
            {
                return 0;
            }
#else
            return 0;
#endif
        }

        private static int ToAndroidAmplitude(float amplitude01)
        {
            float a = Mathf.Clamp01(amplitude01);
            if (a < 0.02f)
            {
                return 0;
            }

            // Map to 1–255; floor so soft idle is still felt on weak motors.
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(40f, 255f, a)), 1, 255);
        }
    }
}
