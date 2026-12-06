using ExpertParkmaster.Audio;
using ExpertParkmaster.Core;
using ExpertParkmaster.Game;
using UnityEngine;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Maps car motion + bus hazards into haptic cues + matching SFX.
    /// Settle (natural stop) = soft. Curb/crash = abrasive multi-hit.
    /// Full = engine/rolling + info. InfoOnly = settle / curb / crash only.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ParkingHapticsDriver : MonoBehaviour
    {
        [Header("Settle (natural stop bump)")]
        [Tooltip("Must have been above this before a settle can fire.")]
        [SerializeField] private float settleWasMovingSpeed = 0.22f;
        [Tooltip("Fire settle when speed drops below this after moving.")]
        [SerializeField] private float settleThreshold = 0.12f;
        [SerializeField] private float settleCooldownSeconds = 0.28f;

        [Header("Engine / roll (Full only)")]
        [SerializeField] private float engineMinIntensity = 0.12f;
        [SerializeField] private float engineMaxIntensity = 0.9f;
        [Tooltip("Speed at which rolling feel tops out (m/s).")]
        [SerializeField] private float rollFullSpeed = 2.4f;

        [Header("Settle pulse (soft)")]
        [SerializeField] private int settleMs = 48;
        [SerializeField] private float settleAmp = 0.55f;

        [Header("Collision pulses (abrasive — stronger than settle)")]
        [SerializeField] private int curbMs = 70;
        [SerializeField] private float curbAmp = 0.95f;
        [SerializeField] private int curbBurstCount = 2;
        [SerializeField] private float curbBurstGap = 0.045f;

        [SerializeField] private int crashMs = 110;
        [SerializeField] private float crashAmp = 1f;
        [SerializeField] private int crashBurstCount = 3;
        [SerializeField] private float crashBurstGap = 0.055f;

        private CarController car;
        private GameplayBus bus;
        private float peakSpeedSinceMove;
        private float settleCooldown;
        private bool hadMotion;
        private bool engineRumbling;
        private Coroutine burstRoutine;

        public void BindCar(CarController player)
        {
            car = player;
            peakSpeedSinceMove = 0f;
            hadMotion = false;
            HapticService.Current.StopEngine();
        }

        public void BindBus(GameplayBus gameplayBus)
        {
            if (bus != null)
            {
                bus.HazardHit -= OnHazard;
            }

            bus = gameplayBus;
            if (bus != null)
            {
                bus.HazardHit += OnHazard;
            }
        }

        private void OnDestroy()
        {
            if (bus != null)
            {
                bus.HazardHit -= OnHazard;
            }

            if (burstRoutine != null)
            {
                StopCoroutine(burstRoutine);
            }

            HapticService.Current.StopEngine();
        }

        private void OnDisable()
        {
            HapticService.Current.StopEngine();
        }

        private void Update()
        {
            if (settleCooldown > 0f)
            {
                settleCooldown -= Time.unscaledDeltaTime;
            }

            if (car == null)
            {
                GameSfx.Ensure().SetThrottle(0f);
                if (engineRumbling)
                {
                    engineRumbling = false;
                    HapticService.Current.StopEngine();
                }

                return;
            }

            float speed = car.Speed;
            float signed = car.SignedLongSpeed;
            float throttle = Mathf.Abs(car.ThrottleInput);
            float brake = car.BrakeInput;
            GameSfx.Ensure().SetThrottle(throttle);

            // Track motion for settle detection.
            if (speed > settleWasMovingSpeed)
            {
                hadMotion = true;
                peakSpeedSinceMove = Mathf.Max(peakSpeedSinceMove, speed);
            }

            // Natural settle when coast/brake energy dies into a stop (not a collision).
            if (hadMotion
                && settleCooldown <= 0f
                && speed < settleThreshold
                && peakSpeedSinceMove >= settleWasMovingSpeed)
            {
                bool intentionalStop = brake > 0.05f
                    || throttle < 0.05f
                    || Mathf.Abs(signed) < settleThreshold;
                if (intentionalStop)
                {
                    FireSettle();
                }
            }

            if (speed < 0.03f && throttle < 0.05f)
            {
                hadMotion = false;
                peakSpeedSinceMove = 0f;
            }

            if (!HapticSettings.Enabled)
            {
                HapticService.Current.StopEngine();
                return;
            }

            // Continuous engine / rolling — Full only. Sound above plays either way.
            if (HapticSettings.Mode == HapticMode.Full)
            {
                float engine = ComputeEngineIntensity(speed, throttle, brake);
                float scaled = engine * HapticSettings.Intensity;
                if (scaled < 0.04f)
                {
                    if (engineRumbling)
                    {
                        engineRumbling = false;
                        HapticService.Current.StopEngine();
                    }
                }
                else
                {
                    engineRumbling = true;
                    HapticService.Current.SetEngineRumble(scaled);
                }
            }
            else if (engineRumbling)
            {
                engineRumbling = false;
                HapticService.Current.StopEngine();
            }
        }

        private float ComputeEngineIntensity(float speed, float throttle, float brake)
        {
            float throttleFeel = Mathf.Clamp01(throttle);
            float rollFeel = Mathf.Clamp01(speed / Mathf.Max(0.2f, rollFullSpeed));

            float raw = Mathf.Max(throttleFeel * 0.85f, rollFeel * 0.55f);
            if (raw < 0.04f)
            {
                return 0f;
            }

            if (brake > 0.2f)
            {
                raw *= 0.35f;
            }

            return Mathf.Lerp(engineMinIntensity, engineMaxIntensity, raw);
        }

        private void FireSettle()
        {
            hadMotion = false;
            peakSpeedSinceMove = 0f;
            settleCooldown = settleCooldownSeconds;
            engineRumbling = false;
            HapticService.Current.StopEngine();

            // Soft single thump + soft SFX (natural stop).
            if (HapticSettings.Enabled)
            {
                PulseInfo(settleMs, settleAmp);
            }

            GameSfx.Ensure().PlaySettle();
            Debug.Log("[Feel] settle (soft stop)");
        }

        private void OnHazard(string label)
        {
            engineRumbling = false;
            HapticService.Current.StopEngine();
            string key = (label ?? string.Empty).ToLowerInvariant();
            bool curb = key.Contains("curb") || key.Contains("wall") || key.Contains("boundary");

            // Block soft settle from stacking on impact halt.
            settleCooldown = settleCooldownSeconds * 1.5f;
            hadMotion = false;
            peakSpeedSinceMove = 0f;

            if (burstRoutine != null)
            {
                StopCoroutine(burstRoutine);
            }

            if (curb)
            {
                GameSfx.Ensure().PlayCurb();
                if (HapticSettings.Enabled)
                {
                    burstRoutine = StartCoroutine(
                        AbrasiveBurst(curbBurstCount, curbMs, curbAmp, curbBurstGap));
                }

                Debug.Log("[Feel] curb (abrasive)");
            }
            else
            {
                GameSfx.Ensure().PlayCrash();
                if (HapticSettings.Enabled)
                {
                    burstRoutine = StartCoroutine(
                        AbrasiveBurst(1, crashMs, crashAmp, crashBurstGap));
                }

                Debug.Log("[Feel] crash (abrasive)");
            }
        }

        /// <summary>
        /// Multi-hit vibration: rougher and longer than a single settle thump.
        /// </summary>
        private System.Collections.IEnumerator AbrasiveBurst(
            int count,
            int ms,
            float amp,
            float gapSeconds)
        {
            int n = Mathf.Max(1, count);
            for (int i = 0; i < n; i++)
            {
                // Each hit slightly stronger / longer for "rattle" of plastic + bumper.
                float hitAmp = amp * (1f + i * 0.08f);
                int hitMs = ms + i * 12;
                PulseInfo(hitMs, Mathf.Clamp01(hitAmp));
                if (i < n - 1)
                {
                    yield return new WaitForSecondsRealtime(gapSeconds);
                }
            }

            burstRoutine = null;
        }

        private static void PulseInfo(int ms, float amp)
        {
            float scaled = Mathf.Clamp01(amp * HapticSettings.Intensity);
            int duration = Mathf.Max(
                12,
                Mathf.RoundToInt(ms * Mathf.Lerp(0.75f, 1.2f, HapticSettings.Intensity)));
            HapticService.Current.Pulse(duration, scaled);
        }
    }
}
