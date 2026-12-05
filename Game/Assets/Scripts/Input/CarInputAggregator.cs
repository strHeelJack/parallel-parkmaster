using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Merges keyboard, touch, and luxury devices into one car command each frame.
    /// Gas is always accelerator; <see cref="TransmissionController"/> maps Drive/Reverse.
    /// Uses Max so inactive sources that write 0 cannot clobber an active source.
    /// </summary>
    public class CarInputAggregator : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private TransmissionController transmission;

        private float gas;
        private float reversePedal; // legacy / wheel only — preferred path is gear + gas
        private float brake;
        private float steer;
        private bool steerWritten;

        public CarController Car => car;
        public float LastThrottle { get; private set; }
        public float LastBrake { get; private set; }
        public float LastSteer { get; private set; }
        public float LastGas { get; private set; }

        public void Bind(CarController target)
        {
            car = target;
        }

        public void BindTransmission(TransmissionController gearBox)
        {
            transmission = gearBox;
        }

        /// <summary>Accelerator 0–1 (direction comes from gear).</summary>
        public void SetGas(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > gas)
            {
                gas = clamped;
            }
        }

        /// <summary>Legacy forward pedal — same as gas.</summary>
        public void SetForward(float value) => SetGas(value);

        /// <summary>
        /// Legacy reverse pedal. Prefer gear=R + gas. Still accepted so old UI does not break mid-migrate.
        /// </summary>
        public void SetReverse(float value)
        {
            float clamped = Mathf.Clamp01(value);
            if (clamped > reversePedal)
            {
                reversePedal = clamped;
            }
        }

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
        /// Discrete / ramped steering must always win (including 0 and mid-lock).
        /// </summary>
        public void SetSteerForced(float value)
        {
            steer = Mathf.Clamp(value, -1f, 1f);
            steerWritten = true;
        }

        private void LateUpdate()
        {
            if (transmission == null)
            {
                transmission = TransmissionController.Current ?? TransmissionController.Ensure();
            }

            TransmissionGear gear = transmission != null
                ? transmission.Gear
                : TransmissionGear.Drive;

            float throttle = 0f;
            float appliedBrake = brake;

            switch (gear)
            {
                case TransmissionGear.Drive:
                    throttle = gas;
                    // Legacy reverse pedal can still pull reverse if someone uses old REV UI.
                    if (reversePedal > gas)
                    {
                        throttle = -reversePedal;
                    }

                    break;

                case TransmissionGear.Reverse:
                    throttle = -gas;
                    break;

                case TransmissionGear.Neutral:
                    // Natural coast — no power from gas; brake still works.
                    throttle = 0f;
                    break;

                case TransmissionGear.Park:
                    throttle = 0f;
                    // Hold the car still while in Park.
                    appliedBrake = Mathf.Max(appliedBrake, 1f);
                    break;
            }

            // S / Down / legacy REV pedal: backward on this car, in D, N, or R.
            // Park stays planted. A bigger reverse request wins over gas.
            if (gear != TransmissionGear.Park && reversePedal > gas)
            {
                throttle = -reversePedal;
            }

            LastGas = gas;
            LastThrottle = throttle;
            LastBrake = appliedBrake;
            LastSteer = steer;

            if (car != null)
            {
                car.SetInputs(throttle, appliedBrake, steer);
            }

            gas = 0f;
            reversePedal = 0f;
            brake = 0f;
            steer = 0f;
            steerWritten = false;
        }
    }
}
