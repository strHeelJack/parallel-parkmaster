using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Top-down 2D car. Forward = sprite hood (+Y). Front wheels steer with Ackermann limits; rear fixed.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveForce = 14f;
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 3.5f;
        [SerializeField] private float brakeForce = 18f;

        [Header("Steering")]
        [SerializeField] private float steerTorque = 16f;
        [SerializeField] private float steerSpeedThreshold = 0.06f;
        [SerializeField] private float parkingSteerTorque = 12f;
        [Tooltip("How fast road-wheel graphics catch the steer input. Discrete notches ramp over 1s/half; keep this snappy so art tracks the ramp.")]
        [SerializeField] private float steerResponse = 28f;
        [Tooltip("Multiplies bicycle yaw so parking-speed turns read like a real car, not a boat.")]
        [SerializeField] private float yawFeelMultiplier = 2.5f;
        [SerializeField] private float maxYawRate = 5.5f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 1.2f;
        [SerializeField] private float angularDrag = 2.4f;
        [SerializeField] private float weightScale = 1f;

        private Rigidbody2D body;
        private CarWheelAxleLayout axleLayout;
        private CarSteeringSpec steeringSpec;
        private float throttleInput;
        private float brakeInput;
        private float steerInput;
        private CarWheelState wheelState = CarWheelState.Straight;
        private CarWheelState targetWheelState = CarWheelState.Straight;
        private bool steeringEnabled = true;

        public bool SteeringEnabled
        {
            get => steeringEnabled;
            set
            {
                steeringEnabled = value;
                if (!steeringEnabled)
                {
                    steerInput = 0f;
                }
            }
        }

        public float Speed => body != null ? body.linearVelocity.magnitude : 0f;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public bool IsReversing => body != null && Vector2.Dot(body.linearVelocity, transform.up) < -0.15f;
        public CarWheelState WheelState => wheelState;
        public float FrontSteerAngleDegrees => wheelState.EquivalentSteerDegrees;

        public void ResetTo(Vector3 worldPosition, float angleDegrees)
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            throttleInput = 0f;
            brakeInput = 0f;
            steerInput = 0f;
            wheelState = CarWheelState.Straight;
            targetWheelState = CarWheelState.Straight;
            transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f, 0f, angleDegrees));
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            RefreshAxleLayout();
            ApplyWeightFeel();
        }

        private void RefreshAxleLayout()
        {
            if (TryGetComponent(out CarVehicle vehicle))
            {
                axleLayout = vehicle.AxleLayout;
                steeringSpec = vehicle.Definition.SteeringSpec;
                return;
            }

            axleLayout = CarWheelAxleLayout.FromDefinition(CarDefinitionCatalog.PlayerSedan);
            steeringSpec = CarSteeringSpec.Get(CarPixelArchetype.Interceptor);
        }

        private void OnEnable()
        {
            RefreshAxleLayout();
        }

        private void OnValidate()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            RefreshAxleLayout();
            ApplyWeightFeel();
        }

        /// <summary>Throttle -1..+1 (negative = reverse). Brake 0..1. Steer -1..+1.</summary>
        public void SetInputs(float throttle, float brake, float steer)
        {
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            brakeInput = Mathf.Clamp01(brake);
            steerInput = steeringEnabled ? Mathf.Clamp(steer, -1f, 1f) : 0f;
        }

        private void FixedUpdate()
        {
            ApplyBrake();
            if (brakeInput <= 0.05f)
            {
                ApplyDrive();
            }

            ApplySteering();
            ClampSpeed();
        }

        private void ApplyWeightFeel()
        {
            if (body == null)
            {
                return;
            }

            if (body.bodyType != RigidbodyType2D.Dynamic)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
            }

            body.simulated = true;
            body.gravityScale = 0f;
            body.linearDamping = linearDrag;
            body.angularDamping = angularDrag;
            body.mass = Mathf.Max(0.8f, weightScale);
        }

        private void ApplyDrive()
        {
            if (Mathf.Abs(throttleInput) <= 0.05f)
            {
                return;
            }

            if (!body.simulated || body.bodyType != RigidbodyType2D.Dynamic)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
                body.simulated = true;
            }

            body.WakeUp();
            Vector2 forward = transform.up;
            body.AddForce(forward * (driveForce * throttleInput * weightScale), ForceMode2D.Force);
        }

        private void ApplyBrake()
        {
            if (brakeInput <= 0.05f)
            {
                return;
            }

            body.linearVelocity = Vector2.Lerp(
                body.linearVelocity,
                Vector2.zero,
                brakeForce * brakeInput * Time.fixedDeltaTime);
            body.angularVelocity = Mathf.Lerp(
                body.angularVelocity,
                0f,
                brakeForce * brakeInput * Time.fixedDeltaTime);
        }

        private void ApplySteering()
        {
            if (!steeringEnabled)
            {
                return;
            }

            if (Mathf.Abs(steerInput) <= 0.05f)
            {
                targetWheelState = CarWheelState.Straight;
                wheelState = LerpWheelState(wheelState, targetWheelState, steerResponse * Time.fixedDeltaTime);
                return;
            }

            // Parking inch-steer: Ackermann needs forward speed, so creep-rotate at low speed.
            if (Speed < steerSpeedThreshold)
            {
                ApplyParkingSteer();
                return;
            }

            if (axleLayout.UsesThreeSectionCar)
            {
                ApplyAckermannSteering();
                return;
            }

            float steerScale = Mathf.Clamp01(Speed / maxForwardSpeed);
            body.AddTorque(-steerTorque * steerInput * steerScale * weightScale, ForceMode2D.Force);
        }

        private void ApplyParkingSteer()
        {
            targetWheelState = CarSteeringGeometry.ComputeWheelState(
                steerInput,
                steeringSpec,
                axleLayout.TrackWidth,
                axleLayout.Wheelbase);
            wheelState = LerpWheelState(wheelState, targetWheelState, steerResponse * Time.fixedDeltaTime);

            // Creep-rotate about rear axle feel: stronger than pure bicycle at near-zero speed.
            float torque = parkingSteerTorque * steerInput * weightScale;
            body.AddTorque(-torque, ForceMode2D.Force);
            float maxParkYaw = maxYawRate * 0.65f;
            body.angularVelocity = Mathf.Clamp(body.angularVelocity, -maxParkYaw, maxParkYaw);
        }

        private void ApplyAckermannSteering()
        {
            targetWheelState = CarSteeringGeometry.ComputeWheelState(
                steerInput,
                steeringSpec,
                axleLayout.TrackWidth,
                axleLayout.Wheelbase);

            wheelState = LerpWheelState(wheelState, targetWheelState, steerResponse * Time.fixedDeltaTime);

            float signedSpeed = Vector2.Dot(body.linearVelocity, transform.up);
            float wheelbase = Mathf.Max(0.35f, axleLayout.Wheelbase);
            float steerRad = wheelState.EquivalentSteerDegrees * Mathf.Deg2Rad;
            // Bicycle model × feel multiplier so crawl/roll turns match passenger-car lock response.
            float yawRate = signedSpeed * Mathf.Tan(steerRad) / wheelbase * yawFeelMultiplier;

            // Low-speed blend: pure bicycle is too soft while inching into a bay.
            float crawlBlend = 1f - Mathf.Clamp01(Mathf.Abs(signedSpeed) / 1.4f);
            float crawlYaw = -steerInput * parkingSteerTorque * 0.22f * crawlBlend * weightScale;
            yawRate += crawlYaw;

            body.angularVelocity = Mathf.Clamp(yawRate, -maxYawRate, maxYawRate);
        }

        private static CarWheelState LerpWheelState(CarWheelState from, CarWheelState to, float t)
        {
            float frontLeft = Mathf.Lerp(from.FrontLeftDegrees, to.FrontLeftDegrees, t);
            float frontRight = Mathf.Lerp(from.FrontRightDegrees, to.FrontRightDegrees, t);
            float rearLeft = Mathf.Lerp(from.RearLeftDegrees, to.RearLeftDegrees, t);
            float rearRight = Mathf.Lerp(from.RearRightDegrees, to.RearRightDegrees, t);
            float equivalent = CarSteeringGeometry.EquivalentSteerDegrees(frontLeft, frontRight);
            return new CarWheelState(frontLeft, frontRight, rearLeft, rearRight, equivalent);
        }

        private void ClampSpeed()
        {
            float forwardSpeed = Vector2.Dot(body.linearVelocity, transform.up);
            float cap = forwardSpeed >= 0f ? maxForwardSpeed : maxReverseSpeed;
            if (body.linearVelocity.magnitude <= cap)
            {
                return;
            }

            body.linearVelocity = body.linearVelocity.normalized * cap;
        }
    }
}