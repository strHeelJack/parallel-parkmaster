using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Parking chassis: body-forward drive + rear-axle bicycle pivot (stable).
    ///
    /// Steer sign is screen-correct: positive lock = wheels toe toward screen-right,
    /// so double-tap D / FULL RIGHT matches what the player sees.
    ///
    /// Physics is intentionally soft for a trainer (no fly-off at full lock + reverse):
    /// - pivot about rear-axle CENTER (not extreme tire corner — that exploded ω×r)
    /// - capped tan(δ), capped yaw rate, capped tangential CoM speed from rotation
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveAccel = 7f;
        [SerializeField] private float maxForwardSpeed = 4.5f;
        [SerializeField] private float maxReverseSpeed = 2.8f;
        [SerializeField] private float brakeDecel = 12f;
        [SerializeField] private float coastDecel = 2.2f;

        [Header("Bicycle pivot (soft trainer feel)")]
        [SerializeField] private float yawFeelMultiplier = 0.85f;
        [SerializeField] private float maxYawRate = 2.4f;
        [SerializeField] private float parkingCrawlSpeed = 0.45f;
        [Tooltip("Max extra speed at CoM from rotation (prevents reverse+lock launch).")]
        [SerializeField] private float maxRotationalSpeed = 2.2f;
        [Tooltip("Clamp |tan(δ)| so 48° lock does not explode ω.")]
        [SerializeField] private float maxTanSteer = 0.9f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.8f;
        [SerializeField] private float angularDrag = 2.5f;
        [SerializeField] private float weightScale = 1f;
        [SerializeField] [Range(0f, 1f)] private float bodyLateralGrip = 0.9f;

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

                // Same sign as wheel art (positive Z = toe right on screen for +Y hood).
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

        /// <summary>
        /// Discrete lock. <paramref name="steer"/> is already screen-correct
        /// (negative = left / A, positive = right / D from DiscreteSteeringInput).
        /// </summary>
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

            // Right turn (sign +): left tire is outer, right is inner (sharper).
            // Left turn (sign -): mirror.
            float frontLeft = sign > 0f ? outer : inner;
            float frontRight = sign > 0f ? inner : outer;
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

            // 1) Longitudinal speed
            float v = Vector2.Dot(body.linearVelocity, forward);
            v = IntegrateLongitudinalSpeed(v, dt);
            debugLongSpeed = v;

            // 2) Soft lateral kill (iforce2d) — plant is rear-axle CENTER for stability
            Vector2 plant = GetRearAxleCenterWorld();
            debugPlantWorld = plant;
            debugPlantSide = 0f; // mid-axle pivot (stable); side bias was launching the car

            // 3) Bicycle yaw — screen-correct: +steer → +omega when going forward (CCW when hood is +Y? )
            // Unity 2D: +angularVelocity = CCW. Hood +Y, turn right (wheels +Z) → nose goes +X = CW = −omega.
            // So omega sign is opposite of steerDeg for forward motion:
            float omega = 0f;
            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;
            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(v) >= 0.001f)
            {
                float wheelbase = Mathf.Max(0.55f, axleLayout.Wheelbase);
                float delta = steerDeg * Mathf.Deg2Rad;
                float tanDelta = Mathf.Clamp(Mathf.Tan(delta), -maxTanSteer, maxTanSteer);
                // Invert so right lock + reverse / forward arcs the way wheels point on screen.
                omega = -v * tanDelta / wheelbase * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            debugOmega = omega;

            // 4) v_com = v_rear + ω×r  with hard cap so reverse+lock cannot launch
            Vector2 vPlant = forward * v;
            Vector2 r = (Vector2)body.worldCenterOfMass - plant;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;
            float rotSpeed = omegaCrossR.magnitude;
            if (rotSpeed > maxRotationalSpeed && rotSpeed > 0.001f)
            {
                omegaCrossR *= maxRotationalSpeed / rotSpeed;
                // Keep ω consistent with capped tangential speed: |ω| ≈ v_tang / |r|
                float rMag = Mathf.Max(0.15f, r.magnitude);
                float cappedOmega = maxRotationalSpeed / rMag;
                omega = Mathf.Clamp(omega, -cappedOmega, cappedOmega);
                omegaCrossR = new Vector2(-r.y, r.x) * omega;
                debugOmega = omega;
            }

            Vector2 desiredVel = vPlant + omegaCrossR;

            // Extra body-lateral kill on result (rails-like rear)
            float along = Vector2.Dot(desiredVel, forward);
            float lat = Vector2.Dot(desiredVel, BodyRight);
            desiredVel = forward * along + BodyRight * (lat * (1f - bodyLateralGrip));

            body.linearVelocity = desiredVel;
            body.angularVelocity = omega;
        }

        private float IntegrateLongitudinalSpeed(float v, float dt)
        {
            float massScale = Mathf.Max(0.5f, weightScale);
            float accel = driveAccel / massScale;
            float brake = brakeDecel / massScale;

            bool moving = Mathf.Abs(v) > 0.04f;
            bool counterThrottle = moving
                && Mathf.Abs(throttleInput) > 0.05f
                && Mathf.Sign(throttleInput) != Mathf.Sign(v);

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
                if (Mathf.Abs(v) < 0.04f)
                {
                    v = Mathf.Sign(throttleInput) * parkingCrawlSpeed * 0.3f * Mathf.Abs(throttleInput);
                }

                v += throttleInput * accel * dt;

                // Full lock slows reverse a bit (safety + realism).
                float lock01 = Mathf.Clamp01(Mathf.Abs(wheelState.EquivalentSteerDegrees) / 48f);
                float revCap = Mathf.Lerp(maxReverseSpeed, maxReverseSpeed * 0.65f, lock01);
                return Mathf.Clamp(v, -revCap, maxForwardSpeed);
            }

            return Mathf.MoveTowards(v, 0f, coastDecel * dt);
        }

        private Vector2 GetRearAxleCenterWorld()
        {
            Vector2 local = axleLayout.UsesThreeSectionCar
                ? axleLayout.RearAxleLocal
                : new Vector2(0f, -0.35f);
            return transform.TransformPoint(local);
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
            Gizmos.DrawSphere(plant, 0.12f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(plant, plant + (Vector3)BodyForward * 0.45f);
        }
#endif
    }
}
