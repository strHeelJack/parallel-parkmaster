using System;
using UnityEngine;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Player-facing haptics prefs: on/off (via mode), intensity scale, Full vs InfoOnly.
    /// Persists with PlayerPrefs so phone testers keep their choice across launches.
    /// </summary>
    public static class HapticSettings
    {
        private const string PrefMode = "parkmania.haptics.mode";
        private const string PrefIntensity = "parkmania.haptics.intensity";

        private static bool loaded;
        private static HapticMode mode = HapticMode.Full;
        private static float intensity = 0.75f;

        /// <summary>Raised when mode or intensity changes (HUD / driver can react).</summary>
        public static event Action Changed;

        public static bool Enabled => Mode != HapticMode.Off;

        public static HapticMode Mode
        {
            get
            {
                EnsureLoaded();
                return mode;
            }
            set
            {
                EnsureLoaded();
                HapticMode next = value;
                if (mode == next)
                {
                    return;
                }

                mode = next;
                PlayerPrefs.SetInt(PrefMode, (int)mode);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>0.1–1.0 global scale applied to all haptic amplitudes / durations.</summary>
        public static float Intensity
        {
            get
            {
                EnsureLoaded();
                return intensity;
            }
            set
            {
                EnsureLoaded();
                float next = Mathf.Clamp(value, 0.1f, 1f);
                if (Mathf.Abs(intensity - next) < 0.001f)
                {
                    return;
                }

                intensity = next;
                PlayerPrefs.SetFloat(PrefIntensity, intensity);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static void CycleMode()
        {
            Mode = Mode switch
            {
                HapticMode.Off => HapticMode.InfoOnly,
                HapticMode.InfoOnly => HapticMode.Full,
                _ => HapticMode.Off,
            };
        }

        public static void SetEnabled(bool on)
        {
            if (on && Mode == HapticMode.Off)
            {
                Mode = HapticMode.Full;
            }
            else if (!on)
            {
                Mode = HapticMode.Off;
            }
        }

        public static string ModeLabel => Mode switch
        {
            HapticMode.Off => "OFF",
            HapticMode.InfoOnly => "INFO",
            HapticMode.Full => "FULL",
            _ => "?",
        };

        private static void EnsureLoaded()
        {
            if (loaded)
            {
                return;
            }

            loaded = true;
            // Default Full on first install so phone testers feel something immediately.
            int m = PlayerPrefs.GetInt(PrefMode, (int)HapticMode.Full);
            if (m < 0 || m > (int)HapticMode.Full)
            {
                m = (int)HapticMode.Full;
            }

            mode = (HapticMode)m;
            intensity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefIntensity, 0.75f), 0.1f, 1f);
        }
    }
}
