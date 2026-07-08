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

        private string status = "Click Game view, then W/S";

        public void Configure(CarInputAggregator target) => aggregator = target;

        private void Update()
        {
            if (aggregator == null)
            {
                aggregator = FindAnyObjectByType<CarInputAggregator>();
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
            bool a = UnityEngine.Input.GetKey(KeyCode.A);
            bool d = UnityEngine.Input.GetKey(KeyCode.D);
            float speed = aggregator.Car.Speed;
            float thr = aggregator.LastThrottle;
            status = $"W:{w} S:{s} A:{a} D:{d}  thr:{thr:F1}  speed:{speed:F2}";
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
            GUI.Label(new Rect(12f, 12f, 640f, 36f), status, style);
        }
    }
}