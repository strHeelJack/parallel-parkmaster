using UnityEngine;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Process-wide haptic backend picker. Game code uses <see cref="Current"/> only.
    /// </summary>
    public static class HapticService
    {
        private static IHapticService current;

        public static IHapticService Current
        {
            get
            {
                if (current == null)
                {
                    current = Create();
                }

                return current;
            }
        }

        public static void ResetForTests(IHapticService service = null)
        {
            current?.StopEngine();
            current = service;
        }

        private static IHapticService Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            var android = new AndroidHapticService();
            if (android.BackendName == "android")
            {
                return android;
            }

            Debug.LogWarning("[Haptics] Android backend unavailable — using null.");
            return new NullHapticService();
#else
            // Editor / iOS stub / desktop: no buzz (phone is required to feel).
            return new NullHapticService();
#endif
        }
    }
}
