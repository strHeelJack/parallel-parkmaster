using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Desktop keyboard + optional luxury devices.
    /// W / Up = gas, S / Down = reverse, Space = brake, A/D = steer notches.
    /// U/I/O/P = Reverse / Neutral / Drive / Park.
    /// </summary>
    public class DesktopLuxuryInput : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private TransmissionController transmission;
        [SerializeField] private Training.TrainingModeManager trainingMode;
        [SerializeField] private float scrollSensitivity = 1f;

        [Header("Pedals")]
        [SerializeField] private KeyCode gasKey = KeyCode.W;
        [SerializeField] private KeyCode reverseKey = KeyCode.S;
        [SerializeField] private KeyCode brakeKey = KeyCode.Space;
        [SerializeField] private KeyCode brakeAltKey = KeyCode.None;
        // Default None so mouse can click on-screen GAS/BRAKE/gear without also flooring it.
        [SerializeField] private KeyCode trackballGasButton = KeyCode.None;
        [SerializeField] private KeyCode trackballBrakeButton = KeyCode.None;

        [Header("Gear (UIOP)")]
        [SerializeField] private KeyCode reverseGearKey = KeyCode.U;
        [SerializeField] private KeyCode neutralGearKey = KeyCode.I;
        [SerializeField] private KeyCode driveGearKey = KeyCode.O;
        [SerializeField] private KeyCode parkGearKey = KeyCode.P;

        private void OnEnable()
        {
            // Old scene data stored mouse buttons here (323 / 324). A click on
            // LEFT, RIGHT, or REV then also floored the gas. Mouse is for the
            // on-screen pedals only.
            trackballGasButton = IgnoreMouse(trackballGasButton);
            trackballBrakeButton = IgnoreMouse(trackballBrakeButton);
        }

        public void Configure(CarInputAggregator aggregator, Training.TrainingModeManager modeManager)
        {
            inputAggregator = aggregator;
            trainingMode = modeManager;
            transmission = TransmissionController.Ensure();
            aggregator?.BindTransmission(transmission);
        }

        private void Update()
        {
            if (inputAggregator == null)
            {
                inputAggregator = FindFirstObjectByType<CarInputAggregator>();
            }

            if (transmission == null)
            {
                transmission = TransmissionController.Ensure();
            }

            if (inputAggregator == null)
            {
                return;
            }

#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_ANDROID || UNITY_WEBGL
            // Keyboard works in the Editor, the desktop player, Android, and the browser.
            ApplyGearKeys();
            ApplyKeyboardPedals();
#endif

#if UNITY_EDITOR || UNITY_STANDALONE
            ApplyMouseWheelAsGasBrake();
#if ENABLE_INPUT_SYSTEM
            ApplyRacingWheel();
#endif
#endif
        }

        private void ApplyGearKeys()
        {
            if (WasPressed(reverseGearKey))
            {
                transmission.SetGear(TransmissionGear.Reverse);
            }
            else if (WasPressed(neutralGearKey))
            {
                transmission.SetGear(TransmissionGear.Neutral);
            }
            else if (WasPressed(driveGearKey))
            {
                transmission.SetGear(TransmissionGear.Drive);
            }
            else if (WasPressed(parkGearKey))
            {
                transmission.SetGear(TransmissionGear.Park);
                // Same as on-screen PARK / gear P: try bay confirm when ready.
                Training.ParkingZone zone = FindFirstObjectByType<Training.ParkingZone>();
                zone?.TryConfirmPark();
            }
        }

        private void ApplyKeyboardPedals()
        {
            // Hold W / Up = gas. Hold S / Down = reverse. Space = brake.
            bool gas = IsHeld(gasKey) || IsHeld(KeyCode.UpArrow);
            bool reverse = IsHeld(reverseKey) || IsHeld(KeyCode.DownArrow);
            bool brake = IsHeld(brakeKey) || IsHeld(brakeAltKey);

            // Trackball / mouse buttons optional luxury path (desktop only feel).
#if UNITY_EDITOR || UNITY_STANDALONE
            gas = gas || IsHeld(trackballGasButton);
            brake = brake || IsHeld(trackballBrakeButton);
#endif

            if (gas)
            {
                inputAggregator.SetGas(1f);
            }

            if (reverse)
            {
                inputAggregator.SetReverse(1f);
            }

            if (brake && !reverse)
            {
                inputAggregator.SetBrake(1f);
            }
        }

        private static KeyCode IgnoreMouse(KeyCode key)
        {
            if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6)
            {
                return KeyCode.None;
            }

            return key;
        }

        private void ApplyMouseWheelAsGasBrake()
        {
            // Scroll no longer reverses the car — slight gas / brake taps for luxury desktop.
            float scroll = UnityEngine.Input.mouseScrollDelta.y;
            if (scroll > 0.01f)
            {
                inputAggregator.SetGas(Mathf.Clamp01(scroll * scrollSensitivity));
            }
            else if (scroll < -0.01f)
            {
                inputAggregator.SetBrake(Mathf.Clamp01(-scroll * scrollSensitivity));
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

        private static bool WasPressed(KeyCode key)
        {
            if (key == KeyCode.None)
            {
                return false;
            }

            return UnityEngine.Input.GetKeyDown(key);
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
