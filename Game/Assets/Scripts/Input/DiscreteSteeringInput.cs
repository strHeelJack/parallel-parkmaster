using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Five road-wheel lock positions. Double-tap only advances one notch.
    ///
    ///   FULL LEFT  HALF LEFT  STRAIGHT  HALF RIGHT  FULL RIGHT
    ///       0          1          2          3           4
    ///
    /// From straight (2):  A,A → half left (1) → A,A → full left (0)
    ///                     D,D → half right (3) → D,D → full right (4)
    /// Timing: 1 second per notch (straight→full = 2s).
    /// </summary>
    public class DiscreteSteeringInput : MonoBehaviour
    {
        public const int NotchCount = 5;
        public const int CenterNotch = 2;

        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private Training.TrainingModeManager trainingMode;
        [SerializeField] private CarController playerCar;

        [Header("Timing")]
        [SerializeField] private float secondsPerNotch = 1f;
        [SerializeField] private float doubleTapWindow = 0.4f;
        [SerializeField] private float stepCooldown = 0.15f;

        [Header("Keys")]
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [SerializeField] private KeyCode rightKey = KeyCode.D;
        [SerializeField] private KeyCode leftAltKey = KeyCode.LeftArrow;
        [SerializeField] private KeyCode rightAltKey = KeyCode.RightArrow;

        [Header("Lock angles (degrees) — average passenger car full lock")]
        [Tooltip("Outer front tire at full lock (~32–35° typical sedan).")]
        [SerializeField] private float fullOuterLockDegrees = 34f;
        [Tooltip("Inner front tire at full lock (~37–40° typical sedan / Ackermann).")]
        [SerializeField] private float fullInnerLockDegrees = 40f;

        private int targetNotch = CenterNotch;
        private float currentSteer;
        private float leftTapTime = -999f;
        private float rightTapTime = -999f;
        private bool leftPrimed;
        private bool rightPrimed;
        private float cooldownUntil;

        public int TargetNotch => targetNotch;
        /// <summary>Screen-correct steer (−1 left … +1 right) for HUD / car.</summary>
        public float CurrentSteer => -currentSteer;
        public float TargetSteer => -NotchToSteer(targetNotch);
        public string NotchLabel => NotchName(targetNotch);
        public float FullOuterLockDegrees => fullOuterLockDegrees;
        public float FullInnerLockDegrees => fullInnerLockDegrees;
        public bool IsMoving => Mathf.Abs(currentSteer - TargetSteer) > 0.01f;
        public float MoveProgress01
        {
            get
            {
                float from = currentSteer;
                float to = TargetSteer;
                if (Mathf.Abs(to - from) < 0.001f)
                {
                    return 1f;
                }

                // Progress along the active ramp toward target (approximate using last notch step).
                return 1f - Mathf.Clamp01(Mathf.Abs(to - from) / 0.5f);
            }
        }

        public void Configure(CarInputAggregator aggregator, Training.TrainingModeManager modeManager)
        {
            inputAggregator = aggregator;
            trainingMode = modeManager;
            if (aggregator != null && aggregator.Car != null)
            {
                playerCar = aggregator.Car;
            }
        }

        public void BindPlayer(CarController car)
        {
            playerCar = car;
        }

        public void ResetToStraight()
        {
            targetNotch = CenterNotch;
            currentSteer = 0f;
            leftPrimed = false;
            rightPrimed = false;
            ApplySteerToCar(0f);
        }

        public void StepLeft()
        {
            // A / ← → toward FULL LEFT (notch 0). Was inverted vs screen — fixed.
            int prev = targetNotch;
            targetNotch = Mathf.Max(0, targetNotch - 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] dbl-tap LEFT (A): {NotchName(prev)} → {NotchName(targetNotch)} steer={NotchToSteer(targetNotch):+0.0;-0.0}");
            }
        }

        public void StepRight()
        {
            // D / → → toward FULL RIGHT (notch 4).
            int prev = targetNotch;
            targetNotch = Mathf.Min(NotchCount - 1, targetNotch + 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] dbl-tap RIGHT (D): {NotchName(prev)} → {NotchName(targetNotch)} steer={NotchToSteer(targetNotch):+0.0;-0.0}");
            }
        }

        private void Awake() => ResolveRefs();
        private void Start() => ResolveRefs();

        private void Update()
        {
            ResolveRefs();

            bool allowed = trainingMode == null || trainingMode.SteeringAllowed;
            if (!allowed)
            {
                targetNotch = CenterNotch;
            }
            else if (Time.unscaledTime >= cooldownUntil)
            {
                PollDoubleTaps();
            }

            float target = NotchToSteer(targetNotch);
            float unitsPerSecond = 0.5f / Mathf.Max(0.05f, secondsPerNotch);
            currentSteer = Mathf.MoveTowards(currentSteer, target, unitsPerSecond * Time.deltaTime);

            // Visual / HUD path (Update can run after FixedUpdate; FixedUpdate also applies).
            ApplySteerToCar(currentSteer);
        }

        private void FixedUpdate()
        {
            // Physics reads wheel lock in FixedUpdate — keep state fresh every physics tick.
            ResolveRefs();
            ApplySteerToCar(currentSteer);
        }

        private void ApplySteerToCar(float steer)
        {
            inputAggregator?.SetSteerForced(-steer);

            if (playerCar == null && inputAggregator != null)
            {
                playerCar = inputAggregator.Car;
            }

            if (playerCar == null)
            {
                return;
            }

            // Screen flip: internal notch −1 was showing as screen-right; negate so
            // A / FULL LEFT toes left and D / FULL RIGHT toes right from the player view.
            float screenSteer = -steer;
            playerCar.SetDiscreteWheelSteer(screenSteer, fullOuterLockDegrees, fullInnerLockDegrees);

            // 2) Force the overlay tire transforms THIS frame (do not wait on LateUpdate).
            CarWheelState ws = playerCar.WheelState;
            CarWheelVisualizer visualizer = playerCar.GetComponent<CarWheelVisualizer>();
            if (visualizer == null)
            {
                visualizer = playerCar.gameObject.AddComponent<CarWheelVisualizer>();
            }

            visualizer.ForceApplyFrontAngles(ws.FrontLeftDegrees, ws.FrontRightDegrees);
        }

        private void ResolveRefs()
        {
            if (inputAggregator == null)
            {
                inputAggregator = FindAnyObjectByType<CarInputAggregator>();
            }

            if (trainingMode == null)
            {
                trainingMode = FindAnyObjectByType<Training.TrainingModeManager>();
            }

            if (playerCar == null)
            {
                if (inputAggregator != null && inputAggregator.Car != null)
                {
                    playerCar = inputAggregator.Car;
                }
                else
                {
                    playerCar = FindAnyObjectByType<CarController>();
                }
            }
        }

        private void PollDoubleTaps()
        {
            if (WasPressed(leftKey) || WasPressed(leftAltKey))
            {
                HandleDoubleTap(ref leftPrimed, ref leftTapTime, StepLeft);
            }

            if (WasPressed(rightKey) || WasPressed(rightAltKey))
            {
                HandleDoubleTap(ref rightPrimed, ref rightTapTime, StepRight);
            }

            ExpirePrime(ref leftPrimed, leftTapTime);
            ExpirePrime(ref rightPrimed, rightTapTime);
        }

        private void HandleDoubleTap(ref bool primed, ref float tapTime, System.Action onDouble)
        {
            float now = Time.unscaledTime;
            if (primed && now - tapTime <= doubleTapWindow)
            {
                onDouble();
                primed = false;
                tapTime = -999f;
                cooldownUntil = now + stepCooldown;
                // Cancel opposite prime so A,A isn't broken by a stray D.
                leftPrimed = false;
                rightPrimed = false;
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

        public static float NotchToSteer(int notch)
        {
            return (Mathf.Clamp(notch, 0, NotchCount - 1) - CenterNotch) * 0.5f;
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

        /// <summary>ASCII meter for HUD: positions 0..4 with cursor on target.</summary>
        public string BuildMeterLine()
        {
            // Visual:  LL   L   0   R   RR
            string[] labels = { "LL", "L", "0", "R", "RR" };
            var parts = new System.Text.StringBuilder();
            parts.Append('[');
            for (int i = 0; i < NotchCount; i++)
            {
                if (i > 0)
                {
                    parts.Append(' ');
                }

                if (i == targetNotch)
                {
                    parts.Append('<').Append(labels[i]).Append('>');
                }
                else
                {
                    parts.Append(' ').Append(labels[i]).Append(' ');
                }
            }

            parts.Append(']');
            return parts.ToString();
        }
    }
}
