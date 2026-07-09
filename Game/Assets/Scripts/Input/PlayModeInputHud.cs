using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Yellow debug HUD — wheel notch meter + live tire degrees.
    /// </summary>
    public class PlayModeInputHud : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator aggregator;
        private DiscreteSteeringInput discrete;

        private string line1 = "Click Game view";
        private string line2 = string.Empty;
        private string line3 = string.Empty;
        private string line4 = string.Empty;

        public void Configure(CarInputAggregator target)
        {
            aggregator = target;
            discrete = FindAnyObjectByType<DiscreteSteeringInput>();
        }

        private void Update()
        {
            if (aggregator == null)
            {
                aggregator = FindAnyObjectByType<CarInputAggregator>();
            }

            if (discrete == null)
            {
                discrete = FindAnyObjectByType<DiscreteSteeringInput>();
            }

            if (aggregator == null)
            {
                line1 = "NO AGGREGATOR — ParkMaster → Play Main Game";
                line2 = line3 = line4 = string.Empty;
                return;
            }

            CarController car = aggregator.Car;
            if (car == null)
            {
                line1 = "NO CAR BOUND — wait for spawn";
                line2 = line3 = line4 = string.Empty;
                return;
            }

            bool w = UnityEngine.Input.GetKey(KeyCode.W);
            bool s = UnityEngine.Input.GetKey(KeyCode.S);
            bool space = UnityEngine.Input.GetKey(KeyCode.Space);
            bool engineBrake = Mathf.Abs(aggregator.LastThrottle) > 0.05f
                && Mathf.Abs(car.DebugLongSpeed) > 0.05f
                && Mathf.Sign(aggregator.LastThrottle) != Mathf.Sign(car.DebugLongSpeed);
            float r = car.DebugTurnRadius;
            string rTxt = Mathf.Abs(r) > 0.2f && Mathf.Abs(r) < 80f ? $"R:{r:+0.0;-0.0;0}" : "R:∞";
            line1 =
                $"W:{w} S:{s} Spc:{space} thr:{aggregator.LastThrottle:+0.0;-0.0;0} " +
                $"v:{car.DebugLongSpeed:+0.00;-0.00;0} ω:{car.DebugOmega:+0.00;-0.00;0} {rTxt}" +
                (engineBrake ? "  [ENGINE BRAKE]" : "");

            if (discrete != null)
            {
                string moving = discrete.IsMoving ? "MOVING…" : "AT NOTCH";
                line2 = $"WHEEL {discrete.BuildMeterLine()}  {discrete.NotchLabel}  ({moving})";
                line3 =
                    $"target steer:{discrete.TargetSteer:+0.0;-0.0;0}  now:{discrete.CurrentSteer:+0.00;-0.00;0}  " +
                    $"notch:{discrete.TargetNotch}/4  |  dbl-tap A=left  D=right  (1s/notch)";

                CarWheelState ws = car.WheelState;
                CarWheelVisualizer vis = car.GetComponent<CarWheelVisualizer>();
                string visStatus = vis == null
                    ? "NO VISUALIZER"
                    : vis.IsBuilt
                        ? $"overlay OK zL={vis.DebugFrontLeftZ:+0.0;-0.0;0} zR={vis.DebugFrontRightZ:+0.0;-0.0;0}"
                        : "overlay NOT BUILT";

                // Hierarchy check: front-left child actual local Z
                Transform fl = car.transform.Find("Wheel_FL");
                float childZ = fl != null ? NormalizeSignedAngle(fl.localEulerAngles.z) : 999f;
                string child = fl == null ? "NO Wheel_FL child" : $"Wheel_FL.localZ={childZ:+0.0;-0.0;0}°";

                string plant = "plant:?";
                if (car != null)
                {
                    float side = car.DebugPlantSide;
                    string sideName = Mathf.Abs(side) < 0.15f
                        ? "CENTER"
                        : side < 0f
                            ? "LEFT-REAR"
                            : "RIGHT-REAR";
                    plant = $"plant:{sideName} ({side:+0.00;-0.00;0})";
                }

                line4 =
                    $"FL:{ws.FrontLeftDegrees:+0.0;-0.0;0}° FR:{ws.FrontRightDegrees:+0.0;-0.0;0}° | {plant} | {child}";
            }
            else
            {
                line2 = "No DiscreteSteeringInput";
                line3 = $"steer:{aggregator.LastSteer:F2}";
                line4 = string.Empty;
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.yellow }
            };

            float x = 10f;
            float y = 8f;
            float w = Screen.width - 20f;
            GUI.Label(new Rect(x, y, w, 22f), line1, style);
            GUI.Label(new Rect(x, y + 22f, w, 22f), line2, style);
            GUI.Label(new Rect(x, y + 44f, w, 22f), line3, style);
            GUI.Label(new Rect(x, y + 66f, w, 22f), line4, style);
        }

        private static float NormalizeSignedAngle(float zDegrees)
        {
            float a = zDegrees;
            while (a > 180f)
            {
                a -= 360f;
            }

            while (a < -180f)
            {
                a += 360f;
            }

            return a;
        }
    }
}
