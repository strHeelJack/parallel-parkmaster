using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Desktop: W/scroll-up = forward, S/scroll-down = reverse, Space = brake.
    /// </summary>
    public class DesktopLuxuryInput : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private Training.TrainingModeManager trainingMode;
        [SerializeField] private float scrollSensitivity = 1f;
        [SerializeField] private KeyCode gasKey = KeyCode.W;
        [SerializeField] private KeyCode reverseKey = KeyCode.S;
        [SerializeField] private KeyCode brakeKey = KeyCode.Space;
        [SerializeField] private KeyCode steerLeftKey = KeyCode.A;
        [SerializeField] private KeyCode steerRightKey = KeyCode.D;
        [SerializeField] private KeyCode trackballGasButton = KeyCode.Mouse0;
        [SerializeField] private KeyCode trackballBrakeButton = KeyCode.Mouse1;

        public void Configure(CarInputAggregator aggregator, Training.TrainingModeManager modeManager)
        {
            inputAggregator = aggregator;
            trainingMode = modeManager;
        }

        private void Update()
        {
            if (inputAggregator == null)
            {
                return;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            ApplyMouseWheel();
            ApplyKeyboardFallback();
#if ENABLE_INPUT_SYSTEM
            ApplyRacingWheel();
#endif
#endif
        }

        private void ApplyMouseWheel()
        {
            float scroll = UnityEngine.Input.mouseScrollDelta.y;
            if (scroll > 0.01f)
            {
                inputAggregator.SetForward(Mathf.Clamp01(scroll * scrollSensitivity));
            }
            else if (scroll < -0.01f)
            {
                inputAggregator.SetReverse(Mathf.Clamp01(-scroll * scrollSensitivity));
            }
        }

        private void ApplyKeyboardFallback()
        {
            bool gas = IsHeld(gasKey) || IsHeld(KeyCode.UpArrow) || IsHeld(trackballGasButton);
            bool reverse = IsHeld(reverseKey) || IsHeld(KeyCode.DownArrow);
            bool brake = IsHeld(brakeKey) || IsHeld(trackballBrakeButton);

            if (gas)
            {
                inputAggregator.SetForward(1f);
            }

            if (reverse)
            {
                inputAggregator.SetReverse(1f);
            }

            if (brake)
            {
                inputAggregator.SetBrake(1f);
            }

            bool steeringAllowed = trainingMode == null || trainingMode.SteeringAllowed;
            if (!steeringAllowed)
            {
                return;
            }

            float steer = 0f;
            if (IsHeld(steerLeftKey) || IsHeld(KeyCode.LeftArrow))
            {
                steer = -1f;
            }
            else if (IsHeld(steerRightKey) || IsHeld(KeyCode.RightArrow))
            {
                steer = 1f;
            }
            else
            {
                steer = UnityEngine.Input.GetAxisRaw("Horizontal");
            }

            if (Mathf.Abs(steer) > 0.01f)
            {
                inputAggregator.SetSteer(steer);
            }
        }

        private static bool IsHeld(KeyCode key)
        {
            if (key == KeyCode.None)
            {
                return false;
            }

            return UnityEngine.Input.GetKey(key);
        }

#if ENABLE_INPUT_SYSTEM
        private void ApplyRacingWheel()
        {
            foreach (var device in InputSystem.devices)
            {
                if (!device.displayName.Contains("wheel", System.StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Debug.Log($"[Luxury] Racing wheel detected: {device.displayName} — bind in Input Actions (Phase 2).");
                break;
            }
        }
#endif
    }
}