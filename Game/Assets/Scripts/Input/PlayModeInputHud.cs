using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Compact yellow debug strip — bottom-left, small type, short lines.
    /// </summary>
    public class PlayModeInputHud : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator aggregator;
        [SerializeField] private bool showVerbose = false;
        private DiscreteSteeringInput discrete;

        private string line1 = string.Empty;
        private string line2 = string.Empty;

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

            if (aggregator?.Car == null)
            {
                line1 = "…";
                line2 = string.Empty;
                return;
            }

            CarController car = aggregator.Car;
            float r = car.DebugTurnRadius;
            string rTxt = Mathf.Abs(r) > 0.3f && Mathf.Abs(r) < 40f
                ? $"{r:+0.0;-0.0}m"
                : "∞";

            // Compact: gear + notch + speed + radius (meters)
            string notch = discrete != null ? discrete.NotchLabel : "—";
            string gear = TransmissionController.Current != null
                ? TransmissionController.Label(TransmissionController.Current.Gear)
                : "D";
            line1 = $"[{gear}] {notch}  v:{car.DebugLongSpeed:+0.00;-0.00}m/s  R:{rTxt}";

            if (showVerbose && discrete != null)
            {
                line2 =
                    $"[{discrete.TargetNotch}] δ:{car.FrontSteerAngleDegrees:+0.0;-0.0}°  " +
                    $"ω:{car.DebugOmega:+0.00;-0.00}  A/D one notch";
            }
            else if (discrete != null)
            {
                line2 = discrete.BuildMeterLine();
            }
            else
            {
                line2 = string.Empty;
            }
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            const float pad = 8f;
            const float lineH = 16f;
            float boxW = Mathf.Min(340f, Screen.width * 0.42f);
            float boxH = string.IsNullOrEmpty(line2) ? lineH + pad * 2f : lineH * 2f + pad * 2.2f;
            // Bottom-left so it leaves the parking lot free.
            float x = pad;
            float y = Screen.height - boxH - pad;

            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(x, y, boxW, boxH), Texture2D.whiteTexture);
            GUI.color = prev;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Normal,
                normal = { textColor = new Color(1f, 0.92f, 0.35f, 0.92f) },
                padding = new RectOffset(6, 4, 2, 2),
            };

            GUI.Label(new Rect(x, y + 2f, boxW, lineH + 4f), line1, style);
            if (!string.IsNullOrEmpty(line2))
            {
                GUI.Label(new Rect(x, y + lineH + 2f, boxW, lineH + 4f), line2, style);
            }
        }
    }
}
