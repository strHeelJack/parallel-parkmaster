using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Merges keyboard, touch, and trackball into one car command each frame.
    /// Uses Max so inactive sources that write 0 cannot clobber an active source.
    /// </summary>
    public class CarInputAggregator : MonoBehaviour
    {
        [SerializeField] private CarController car;

        private float forward;
        private float reverse;
        private float brake;
        private float steer;
        private bool steerWritten;

        public CarController Car => car;
        public float LastThrottle { get; private set; }
        public float LastBrake { get; private set; }
        public float LastSteer { get; private set; }

        public void Bind(CarController target)
        {
            car = target;
        }

        /// <summary>Only raises forward (never zeros another device mid-frame).</summary>
        public void SetForward(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > forward)
            {
                forward = clamped;
            }
        }

        public void SetReverse(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > reverse)
            {
                reverse = clamped;
            }
        }

        public void SetGas(float value) => SetForward(value);

        public void SetBrake(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > brake)
            {
                brake = clamped;
            }
        }

        /// <summary>Last non-zero magnitude wins; zeros are ignored so touch idle does not kill A/D.</summary>
        public void SetSteer(float value)
        {
            float clamped = Mathf.Clamp(value, -1f, 1f);
            if (!steerWritten || Mathf.Abs(clamped) >= Mathf.Abs(steer))
            {
                steer = clamped;
                steerWritten = true;
            }
        }

        /// <summary>
        /// Discrete / ramped steering must always win (including 0 and mid-lock),
        /// otherwise LateUpdate would snap the road wheels back to center.
        /// </summary>
        public void SetSteerForced(float value)
        {
            steer = Mathf.Clamp(value, -1f, 1f);
            steerWritten = true;
        }

        private void LateUpdate()
        {
            float throttle = forward;
            if (reverse > forward)
            {
                throttle = -reverse;
            }

            LastThrottle = throttle;
            LastBrake = brake;
            LastSteer = steer;

            if (car != null)
            {
                car.SetInputs(throttle, brake, steer);
            }

            forward = 0f;
            reverse = 0f;
            brake = 0f;
            steer = 0f;
            steerWritten = false;
        }
    }
}