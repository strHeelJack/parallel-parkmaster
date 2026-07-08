using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Editor-only overlay: confirms keyboard reached the car (Game tab + Play).
    /// </summary>
    public class PlayModeInputHud : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator aggregator;
        private DiscreteSteeringInput discrete;

        private string status = "Click Game view, then W/S";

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
                status = "NO AGGREGATOR — ParkMaster → Play Main Game";
                return;
            }

            if (aggregator.Car == null)
            {
                status = "NO CAR BOUND — wait for spawn / rebuild MainGame";
                return;
            }

            bool w = UnityEngine.Input.GetKey(KeyCode.W);
            bool s = UnityEngine.Input.GetKey(KeyCode.S);
            float speed = aggregator.Car.Speed;
            float thr = aggregator.LastThrottle;
            float steer = aggregator.LastSteer;

            if (discrete != null)
            {
                status =
                    $"W:{w} S:{s}  thr:{thr:F1}  speed:{speed:F2}\n" +
                    $"WHEEL: {discrete.NotchLabel}  target:{discrete.TargetSteer:F1}  now:{discrete.CurrentSteer:F2}  (dbl-tap A/D)";
            }
            else
            {
                status = $"W:{w} S:{s}  thr:{thr:F1}  steer:{steer:F2}  speed:{speed:F2}";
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
                fontSize = 18,
                normal = { textColor = Color.yellow }
            };
            GUI.Label(new Rect(12f, 12f, 720f, 56f), status, style);
        }
    }
}