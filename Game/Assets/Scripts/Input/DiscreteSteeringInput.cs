using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Five road-wheel lock positions. One press advances one notch.
    /// Holding the key does not keep stepping.
    ///
    ///   FULL LEFT  HALF LEFT  STRAIGHT  HALF RIGHT  FULL RIGHT
    ///       0          1          2          3           4
    ///
    /// A or Left Arrow steps toward full left. D or Right Arrow steps toward full right.
    /// The wheel takes about 1 second to finish each notch.
    /// </summary>
    public class DiscreteSteeringInput : MonoBehaviour
    {
        public const int NotchCount = 5;
        public const int CenterNotch = 2;

        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private Training.TrainingModeManager trainingMode;
        [SerializeField] private CarController playerCar;

        [Header("Timing")]
        [SerializeField] private float secondsPerNotch = 0.35f;
        [SerializeField] private float stepCooldown = 0.15f;

        [Header("Keys")]
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [SerializeField] private KeyCode rightKey = KeyCode.D;
        [SerializeField] private KeyCode leftAltKey = KeyCode.LeftArrow;
        [SerializeField] private KeyCode rightAltKey = KeyCode.RightArrow;

        [Header("Lock angles (degrees) — GameScale compact sedan")]
        [SerializeField] private float fullOuterLockDegrees = GameScale.FullLockOuterDeg;
        [SerializeField] private float fullInnerLockDegrees = GameScale.FullLockInnerDeg;

        private int targetNotch = CenterNotch;
        private float currentSteer;
        private float cooldownUntil;

        public int TargetNotch => targetNotch;
        /// <summary>−1 full left … 0 straight … +1 full right (matches A/D and yellow HUD).</summary>
        public float CurrentSteer => currentSteer;
        public float TargetSteer => NotchToSteer(targetNotch);
        public string NotchLabel => NotchName(targetNotch);
        public float FullOuterLockDegrees => fullOuterLockDegrees;
        public float FullInnerLockDegrees => fullInnerLockDegrees;
        public bool IsMoving => Mathf.Abs(currentSteer - NotchToSteer(targetNotch)) > 0.01f;
        public float MoveProgress01
        {
            get
            {
                float from = currentSteer;
                float to = NotchToSteer(targetNotch);
                if (Mathf.Abs(to - from) < 0.001f)
                {
                    return 1f;
                }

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
            ApplySteerToCar(0f);
        }

        public void StepLeft()
        {
            // A / ← → toward FULL LEFT (notch 0). Was inverted vs screen — fixed.
            int prev = targetNotch;
            targetNotch = Mathf.Max(0, targetNotch - 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] LEFT: {NotchName(prev)} → {NotchName(targetNotch)} steer={NotchToSteer(targetNotch):+0.0;-0.0}");
            }
        }

        public void StepRight()
        {
            // D / → → toward FULL RIGHT (notch 4).
            int prev = targetNotch;
            targetNotch = Mathf.Min(NotchCount - 1, targetNotch + 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] RIGHT: {NotchName(prev)} → {NotchName(targetNotch)} steer={NotchToSteer(targetNotch):+0.0;-0.0}");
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
                PollSteerKeys();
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
            // A → negative steer (left), D → positive (right). No extra flip —
            // an older screenSteer = -steer made keys and HUD opposite the tires.
            inputAggregator?.SetSteerForced(steer);

            if (playerCar == null && inputAggregator != null)
            {
                playerCar = inputAggregator.Car;
            }

            if (playerCar == null)
            {
                return;
            }

            playerCar.SetDiscreteWheelSteer(steer, fullOuterLockDegrees, fullInnerLockDegrees);

            CarWheelState ws = playerCar.WheelState;
            CarWheelSet wheelSet = playerCar.GetComponent<CarWheelSet>();
            if (wheelSet != null)
            {
                wheelSet.ForceApplyFrontAngles(ws.FrontLeftDegrees, ws.FrontRightDegrees);
            }
            else
            {
                CarWheelVisualizer visualizer = playerCar.GetComponent<CarWheelVisualizer>();
                if (visualizer == null)
                {
                    visualizer = playerCar.gameObject.AddComponent<CarWheelVisualizer>();
                }

                visualizer.ForceApplyFrontAngles(ws.FrontLeftDegrees, ws.FrontRightDegrees);
            }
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

            // Always the car the gas pedal moves. A cached controller from
            // before the stage spawn stays straight while this one drives.
            if (inputAggregator != null && inputAggregator.Car != null)
            {
                playerCar = inputAggregator.Car;
            }
            else if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<CarController>();
            }
        }

        private void PollSteerKeys()
        {
            bool left = WasPressed(leftKey) || WasPressed(leftAltKey);
            bool right = WasPressed(rightKey) || WasPressed(rightAltKey);
            if (!left && !right)
            {
                return;
            }

            if (left && !right)
            {
                StepLeft();
            }
            else if (right && !left)
            {
                StepRight();
            }

            cooldownUntil = Time.unscaledTime + stepCooldown;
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
