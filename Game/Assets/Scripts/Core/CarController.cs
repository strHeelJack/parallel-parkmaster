using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Parking trainer chassis: one longitudinal speed + rear-plant bicycle pivot.
    ///
    /// Why earlier builds "didn't pivot":
    /// AddForce and velocity overwrites fought each other across FixedUpdate, so the car
    /// mostly translated. This version integrates speed in one place, then sets
    /// v_com / ω from the planted rear tire every physics step (no force fight).
    ///
    /// Brake: Space, OR throttle against motion (W while rolling reverse, S while rolling forward).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveAccel = 9f;
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 3.5f;
        [SerializeField] private float brakeDecel = 14f;
        [SerializeField] private float coastDecel = 1.8f;

        [Header("Bicycle pivot")]
        [SerializeField] private float yawFeelMultiplier = 1.35f;
        [SerializeField] private float maxYawRate = 5f;
        [SerializeField] private float parkingCrawlSpeed = 0.7f;
        [SerializeField] [Range(0f, 1f)] private float reverseInsidePlant = 0.95f;
        [SerializeField] [Range(0f, 1f)] private float forwardOutsidePlant = 0.3f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.4f;
        [SerializeField] private float angularDrag = 0.5f;
        [SerializeField] private float weightScale = 1f;

        private Rigidbody2D body;
        private CarWheelAxleLayout axleLayout;
        private float throttleInput;
        private float brakeInput;
        private float steerInput;
        private CarWheelState wheelState = CarWheelState.Straight;
        private bool steeringEnabled = true;
        private Vector2 debugPlantWorld;
        private float debugPlantSide;
        private float debugLongSpeed;
        private float debugOmega;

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
        public bool IsReversing => debugLongSpeed < -0.12f;
        public CarWheelState WheelState => wheelState;
        public float FrontSteerAngleDegrees => wheelState.EquivalentSteerDegrees;
        public float SteerInput => steerInput;
        public Vector2 BodyForward => transform.up;
        public Vector2 BodyRight => transform.right;
        public Vector2 DebugPlantWorld => debugPlantWorld;
        public float DebugPlantSide => debugPlantSide;
        public float DebugLongSpeed => debugLongSpeed;
        public float DebugOmega => debugOmega;

        public Vector2 WheelDriveDirection
        {
            get
            {
                float steerDeg = wheelState.EquivalentSteerDegrees;
                if (Mathf.Abs(steerDeg) < 0.01f)
                {
                    return BodyForward;
                }

                return (Quaternion.Euler(0f, 0f, steerDeg) * BodyForward).normalized;
            }
        }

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
            debugLongSpeed = 0f;
            debugOmega = 0f;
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

        private void OnEnable() => RefreshAxleLayout();

        private void OnValidate()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            RefreshAxleLayout();
            ApplyWeightFeel();
        }

        private void RefreshAxleLayout()
        {
            if (TryGetComponent(out CarVehicle vehicle) && vehicle.Definition != null)
            {
                axleLayout = vehicle.AxleLayout;
                return;
            }

            axleLayout = CarWheelAxleLayout.FromDefinition(CarDefinitionCatalog.PlayerSedan);
        }

        public void SetInputs(float throttle, float brake, float steer)
        {
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            brakeInput = Mathf.Clamp01(brake);
            steerInput = Mathf.Clamp(steer, -1f, 1f);
        }

        public void SetDiscreteWheelSteer(float steer, float fullOuterDegrees, float fullInnerDegrees)
        {
            steerInput = Mathf.Clamp(steer, -1f, 1f);
            float abs = Mathf.Abs(steerInput);
            if (abs < 0.001f)
            {
                wheelState = CarWheelState.Straight;
                return;
            }

            float sign = Mathf.Sign(steerInput);
            float outer = sign * abs * fullOuterDegrees;
            float inner = sign * abs * fullInnerDegrees;
            float frontLeft = sign > 0f ? inner : outer;
            float frontRight = sign > 0f ? outer : inner;
            float equivalent = (frontLeft + frontRight) * 0.5f;
            wheelState = new CarWheelState(frontLeft, frontRight, 0f, 0f, equivalent);
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            RefreshAxleLayout();
            float dt = Time.fixedDeltaTime;
            Vector2 forward = BodyForward;

            // --- 1) Longitudinal speed along body (single source of truth) ---
            float v = Vector2.Dot(body.linearVelocity, forward);
            v = IntegrateLongitudinalSpeed(v, dt);
            debugLongSpeed = v;

            // --- 2) Planted rear contact (load transfer) ---
            Vector2 plant = ComputeGroundedRearPlant(v, out float plantSide);
            debugPlantWorld = plant;
            debugPlantSide = plantSide;

            // --- 3) Bicycle yaw about plant ---
            float omega = 0f;
            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;
            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(v) >= 0.001f)
            {
                float wheelbase = Mathf.Max(0.4f, axleLayout.Wheelbase);
                // Tighter hinge when reverse-planted on inside rear.
                if (v < 0f && Mathf.Abs(plantSide) > 0.35f)
                {
                    wheelbase *= Mathf.Lerp(1f, 0.72f, Mathf.Abs(plantSide));
                }

                float delta = steerDeg * Mathf.Deg2Rad;
                // Clamp tan so full lock (~48°) stays stable.
                float tanDelta = Mathf.Clamp(Mathf.Tan(delta), -2.5f, 2.5f);
                omega = v * tanDelta / wheelbase * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            debugOmega = omega;

            // --- 4) Pure-roll plant: v_plant along body; v_com = v_plant + ω×r ---
            Vector2 vPlant = forward * v;
            Vector2 r = (Vector2)body.worldCenterOfMass - plant;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;

            body.linearVelocity = vPlant + omegaCrossR;
            body.angularVelocity = omega;
        }

        /// <summary>
        /// Drive, coast, Space brake, and counter-throttle brake (W while reverse / S while forward).
        /// </summary>
        private float IntegrateLongitudinalSpeed(float v, float dt)
        {
            float massScale = Mathf.Max(0.5f, weightScale);
            float accel = driveAccel / massScale;
            float brake = brakeDecel / massScale;

            bool moving = Mathf.Abs(v) > 0.04f;
            bool counterThrottle = moving
                && Mathf.Abs(throttleInput) > 0.05f
                && Mathf.Sign(throttleInput) != Mathf.Sign(v);

            // Explicit brake OR throttle against motion (your reverse + W case).
            float brakeAmount = brakeInput;
            if (counterThrottle)
            {
                brakeAmount = Mathf.Max(brakeAmount, Mathf.Abs(throttleInput));
            }

            if (brakeAmount > 0.05f)
            {
                return Mathf.MoveTowards(v, 0f, brake * brakeAmount * dt);
            }

            if (Mathf.Abs(throttleInput) > 0.05f)
            {
                // From a stop with lock: seed crawl so pivot engages immediately.
                if (Mathf.Abs(v) < 0.05f)
                {
                    v = Mathf.Sign(throttleInput) * parkingCrawlSpeed * 0.35f * Mathf.Abs(throttleInput);
                }

                v += throttleInput * accel * dt;
                float cap = throttleInput >= 0f ? maxForwardSpeed : maxReverseSpeed;
                return Mathf.Clamp(v, -maxReverseSpeed, maxForwardSpeed);
            }

            // Coast
            return Mathf.MoveTowards(v, 0f, coastDecel * dt);
        }

        private Vector2 ComputeGroundedRearPlant(float vBody, out float plantSideAlongRight)
        {
            plantSideAlongRight = 0f;
            Vector2 rearCenter = transform.TransformPoint(
                axleLayout.UsesThreeSectionCar ? axleLayout.RearAxleLocal : new Vector2(0f, -0.35f));

            float steerDeg = wheelState.EquivalentSteerDegrees;
            if (Mathf.Abs(steerDeg) < 0.5f)
            {
                return rearCenter;
            }

            float lock01 = Mathf.Clamp01(Mathf.Abs(steerDeg) / 48f);
            // Positive steerDeg → left toe → inside of left turn is −right.
            float inside = -Mathf.Sign(steerDeg);

            bool reversing = vBody < -0.04f || throttleInput < -0.05f;
            bool goingForward = vBody > 0.04f || throttleInput > 0.05f;

            float side;
            if (reversing)
            {
                side = inside * reverseInsidePlant * lock01;
            }
            else if (goingForward)
            {
                float speed01 = Mathf.Clamp01(Mathf.Abs(vBody) / Mathf.Max(0.5f, maxForwardSpeed));
                side = -inside * forwardOutsidePlant * lock01 * speed01
                    + inside * 0.2f * lock01 * (1f - speed01);
            }
            else
            {
                side = inside * reverseInsidePlant * 0.5f * lock01;
            }

            side = Mathf.Clamp(side, -1f, 1f);
            plantSideAlongRight = side;

            if (axleLayout.UsesThreeSectionCar)
            {
                Vector2 left = transform.TransformPoint(axleLayout.RearLeftWheelLocal);
                Vector2 right = transform.TransformPoint(axleLayout.RearRightWheelLocal);
                return Vector2.Lerp(left, right, (side + 1f) * 0.5f);
            }

            float halfTrack = 0.35f;
            return rearCenter + BodyRight * (side * halfTrack);
        }

        private void ApplyWeightFeel()
        {
            if (body == null)
            {
                return;
            }

            body.bodyType = RigidbodyType2D.Dynamic;
            body.simulated = true;
            body.gravityScale = 0f;
            // Drag mostly handled in integrator; keep tiny RB drag for collisions.
            body.linearDamping = linearDrag;
            body.angularDamping = angularDrag;
            body.mass = Mathf.Max(0.8f, weightScale);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.constraints = RigidbodyConstraints2D.None;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || body == null)
            {
                return;
            }

            Vector3 plant = debugPlantWorld;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(plant, 0.14f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(plant, plant + (Vector3)BodyForward * 0.5f);
            Gizmos.color = new Color(1f, 0.3f, 1f, 0.9f);
            Gizmos.DrawLine(transform.position, plant);
        }
#endif
    }
}
