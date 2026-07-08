using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Touch right side of screen to steer. Desktop uses A/D via DesktopLuxuryInput.
    /// </summary>
    public class SteeringGestureInput : MonoBehaviour
    {
        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private Training.TrainingModeManager trainingMode;
        [SerializeField] private float steerSensitivity = 1.5f;
        private bool discreteOwnsSteering;

        public void Configure(CarInputAggregator aggregator, Training.TrainingModeManager modeManager)
        {
            inputAggregator = aggregator;
            trainingMode = modeManager;
            discreteOwnsSteering = FindAnyObjectByType<DiscreteSteeringInput>() != null;
        }

        private void Start()
        {
            discreteOwnsSteering = FindAnyObjectByType<DiscreteSteeringInput>() != null;
        }

        private void Update()
        {
            // Continuous drag-steer paused while DiscreteSteeringInput owns notches.
            if (discreteOwnsSteering)
            {
                return;
            }

            if (inputAggregator == null || trainingMode == null || !trainingMode.SteeringAllowed)
            {
                return;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (UnityEngine.Input.touchCount == 0)
            {
                return;
            }
#endif

            float steer = 0f;
            if (UnityEngine.Input.touchCount > 0)
            {
                Touch touch = UnityEngine.Input.GetTouch(0);
                if (touch.position.x > Screen.width * 0.45f)
                {
                    float normalized = (touch.deltaPosition.x / Screen.width) * steerSensitivity;
                    steer = Mathf.Clamp(normalized * 12f, -1f, 1f);
                }
            }

            inputAggregator.SetSteer(steer);
        }
    }
}