using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Discrete road-wheel lock for parking trainer:
    /// Full Left ← Half Left ← Straight → Half Right → Full Right
    ///
    /// Timing (from Jack):
    ///   straight → 50%  = 1s
    ///   50% → full lock = 1s
    ///   straight → full = 2s total
    ///   full → straight = 2s
    ///
    /// Input: double-tap A / Left = one notch left; double-tap D / Right = one notch right.
    /// Continuous hold steering is intentionally off (discuss later).
    /// </summary>
    public class DiscreteSteeringInput : MonoBehaviour
    {
        public const int NotchCount = 5;
        public const int CenterNotch = 2;

        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private Training.TrainingModeManager trainingMode;

        [Header("Timing")]
        [Tooltip("Seconds to move one notch (half lock). Full lock from center = 2 × this.")]
        [SerializeField] private float secondsPerNotch = 1f;

        [Header("Double-tap")]
        [SerializeField] private float doubleTapWindow = 0.35f;
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [SerializeField] private KeyCode rightKey = KeyCode.D;
        [SerializeField] private KeyCode leftAltKey = KeyCode.LeftArrow;
        [SerializeField] private KeyCode rightAltKey = KeyCode.RightArrow;

        /// <summary>Target notch index: 0=full left … 2=straight … 4=full right.</summary>
        private int targetNotch = CenterNotch;

        /// <summary>Smoothed steer -1..+1 currently applied to the car/wheels.</summary>
        private float currentSteer;

        private float leftTapTime = -999f;
        private float rightTapTime = -999f;
        private bool leftPrimed;
        private bool rightPrimed;

        public int TargetNotch => targetNotch;
        public float CurrentSteer => currentSteer;
        public float TargetSteer => NotchToSteer(targetNotch);
        public string NotchLabel => NotchName(targetNotch);

        public void Configure(CarInputAggregator aggregator, Training.TrainingModeManager modeManager)
        {
            inputAggregator = aggregator;
            trainingMode = modeManager;
        }

        public void ResetToStraight()
        {
            targetNotch = CenterNotch;
            currentSteer = 0f;
        }

        /// <summary>Step one notch toward full left (-).</summary>
        public void StepLeft()
        {
            targetNotch = Mathf.Max(0, targetNotch - 1);
            Debug.Log($"[Steer] Notch → {NotchName(targetNotch)} ({NotchToSteer(targetNotch):F1})");
        }

        /// <summary>Step one notch toward full right (+).</summary>
        public void StepRight()
        {
            targetNotch = Mathf.Min(NotchCount - 1, targetNotch + 1);
            Debug.Log($"[Steer] Notch → {NotchName(targetNotch)} ({NotchToSteer(targetNotch):F1})");
        }

        private void Update()
        {
            if (inputAggregator == null)
            {
                return;
            }

            bool steeringAllowed = trainingMode == null || trainingMode.SteeringAllowed;
            if (!steeringAllowed)
            {
                targetNotch = CenterNotch;
            }
            else
            {
                PollDoubleTaps();
            }

            float target = NotchToSteer(targetNotch);
            // 0.5 steer-units per notch; cover that distance in secondsPerNotch.
            float speed = (0.5f / Mathf.Max(0.05f, secondsPerNotch));
            currentSteer = Mathf.MoveTowards(currentSteer, target, speed * Time.deltaTime);

            // Always write — including 0 and mid-ramp — so LateUpdate does not snap wheels center.
            inputAggregator.SetSteerForced(currentSteer);
        }

        private void PollDoubleTaps()
        {
            if (WasPressed(leftKey) || WasPressed(leftAltKey))
            {
                HandleTap(ref leftPrimed, ref leftTapTime, StepLeft);
            }

            if (WasPressed(rightKey) || WasPressed(rightAltKey))
            {
                HandleTap(ref rightPrimed, ref rightTapTime, StepRight);
            }

            ExpirePrime(ref leftPrimed, leftTapTime);
            ExpirePrime(ref rightPrimed, rightTapTime);
        }

        private void HandleTap(ref bool primed, ref float tapTime, System.Action onDouble)
        {
            float now = Time.unscaledTime;
            if (primed && now - tapTime <= doubleTapWindow)
            {
                onDouble();
                primed = false;
                tapTime = -999f;
                return;
            }

            primed = true;
            tapTime = now;
        }

        private void ExpirePrime(ref bool primed, float tapTime)
        {
            if (primed && Time.unscaledTime - tapTime > doubleTapWindow)
            {
                primed = false;
            }
        }

        private static bool WasPressed(KeyCode key)
        {
            return key != KeyCode.None && UnityEngine.Input.GetKeyDown(key);
        }

        /// <summary>Notch 0..4 → steer -1, -0.5, 0, +0.5, +1.</summary>
        public static float NotchToSteer(int notch)
        {
            int clamped = Mathf.Clamp(notch, 0, NotchCount - 1);
            return (clamped - CenterNotch) * 0.5f;
        }

        public static string NotchName(int notch)
        {
            return notch switch
            {
                0 => "FULL LEFT",
                1 => "HALF LEFT",
                2 => "STRAIGHT",
                3 => "HALF RIGHT",
                4 => "FULL RIGHT",
                _ => "?",
            };
        }
    }
}
