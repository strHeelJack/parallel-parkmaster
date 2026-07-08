using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Discrete road-wheel lock:
    /// Full Left ← Half Left ← Straight → Half Right → Full Right
    ///
    /// Timing: 1s per notch (straight→half→full = 2s).
    /// Input: single press A/← or D/→ steps one notch (reliable in Game view).
    /// Optional double-tap still steps once (same action — no double-step).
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

        [Header("Keys")]
        [SerializeField] private KeyCode leftKey = KeyCode.A;
        [SerializeField] private KeyCode rightKey = KeyCode.D;
        [SerializeField] private KeyCode leftAltKey = KeyCode.LeftArrow;
        [SerializeField] private KeyCode rightAltKey = KeyCode.RightArrow;

        private int targetNotch = CenterNotch;
        private float currentSteer;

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

        public void StepLeft()
        {
            int prev = targetNotch;
            targetNotch = Mathf.Max(0, targetNotch - 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] {NotchName(prev)} → {NotchName(targetNotch)} ({NotchToSteer(targetNotch):F1})");
            }
        }

        public void StepRight()
        {
            int prev = targetNotch;
            targetNotch = Mathf.Min(NotchCount - 1, targetNotch + 1);
            if (targetNotch != prev)
            {
                Debug.Log($"[Steer] {NotchName(prev)} → {NotchName(targetNotch)} ({NotchToSteer(targetNotch):F1})");
            }
        }

        private void Awake()
        {
            ResolveRefs();
        }

        private void Start()
        {
            ResolveRefs();
        }

        private void Update()
        {
            ResolveRefs();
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
                PollSteps();
            }

            float target = NotchToSteer(targetNotch);
            float speed = 0.5f / Mathf.Max(0.05f, secondsPerNotch);
            currentSteer = Mathf.MoveTowards(currentSteer, target, speed * Time.deltaTime);

            // Always push (including 0) so aggregator does not clear wheels to center.
            inputAggregator.SetSteerForced(currentSteer);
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
        }

        private void PollSteps()
        {
            // Single press = one notch. Reliable in Unity Game view (double-tap often loses focus).
            if (WasPressed(leftKey) || WasPressed(leftAltKey))
            {
                StepLeft();
            }

            if (WasPressed(rightKey) || WasPressed(rightAltKey))
            {
                StepRight();
            }
        }

        private static bool WasPressed(KeyCode key)
        {
            return key != KeyCode.None && UnityEngine.Input.GetKeyDown(key);
        }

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
