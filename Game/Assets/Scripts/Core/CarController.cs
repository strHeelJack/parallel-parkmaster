using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Top-down parking car using the <b>kinematic bicycle model</b> (industry standard):
    ///
    ///   R = L / tan(δ)     turning radius about rear axle
    ///   ω = v · tan(δ) / L   yaw rate (rad/s)
    ///
    /// Sources (see SOURCES.md):
    /// - Thomas Fermi / automated-driving bicycle notes
    /// - Yan Ding — Simple Understanding of Kinematic Bicycle Model
    /// - iforce2d — body-forward drive; do NOT kill the arc velocity after computing it
    /// - Real passenger cars: ~32–40° road-wheel lock, ~10–11 m curb turning circle, L≈2.6 m
    ///
    /// Discrete notches (half / full) scale δ so half lock turns about half as sharp as full.
    /// W/S stay body-forward; Space / counter-throttle brake. No launchy plant-corner slingshot.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive (body-forward)")]
        [SerializeField] private float driveAccel = 6.5f;
        [SerializeField] private float maxForwardSpeed = 4.2f;
        [SerializeField] private float maxReverseSpeed = 2.6f;
        [SerializeField] private float brakeDecel = 11f;
        [SerializeField] private float coastDecel = 2f;
        [SerializeField] private float parkingCrawlSpeed = 0.4f;

        [Header("Bicycle model — average passenger car")]
        [Tooltip("If axle layout wheelbase is tiny, use at least this (world units). Sedan L≈2.6m scaled to our lot.")]
        [SerializeField] private float minWheelbase = 0.85f;
        [Tooltip("1 = textbook ω = v·tan(δ)/L. Slightly above 1 helps small ortho lots read.")]
        [SerializeField] private float yawFeelMultiplier = 1.05f;
        [Tooltip("Safety cap only — normal parking stays under this.")]
        [SerializeField] private float maxYawRate = 3.2f;
        [Tooltip("Real tan(40°)≈0.84; clamp slightly above for full lock.")]
        [SerializeField] private float maxTanSteer = 1.0f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.6f;
        [SerializeField] private float angularDrag = 1.8f;
        [SerializeField] private float weightScale = 1f;

        private Rigidbody2D body;
        private CarWheelAxleLayout axleLayout;
        private float throttleInput;
        private float brakeInput;
        private float steerInput;
        private CarWheelState wheelState = CarWheelState.Straight;
        private bool steeringEnabled = true;
        private Vector2 debugPlantWorld;
        private float debugLongSpeed;
        private float debugOmega;
        private float debugTurnRadius;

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
        public float DebugPlantSide => 0f;
        public float DebugLongSpeed => debugLongSpeed;
        public float DebugOmega => debugOmega;
        public float DebugTurnRadius => debugTurnRadius;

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
            debugTurnRadius = 0f;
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
        /// Discrete notches: steer −1..+1 (screen: − = left, + = right).
        /// Outer/inner degrees ≈ average passenger full lock (~34° / ~40°).
        /// Half notch → half those angles → ~half the curvature (tan is nearly linear in this range).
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

            // + right: right tire is inner (sharper). − left: left tire is inner.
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
            Vector2 rear = GetRearAxleCenterWorld();
            debugPlantWorld = rear;

            // --- Longitudinal speed along body (W/S, brake, coast) ---
            float v = Vector2.Dot(body.linearVelocity, forward);
            v = IntegrateLongitudinalSpeed(v, dt);
            debugLongSpeed = v;

            // --- Bicycle yaw from road-wheel lock δ (equivalent Ackermann) ---
            float omega = 0f;
            debugTurnRadius = 0f;
            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;

            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(v) >= 0.02f)
            {
                float L = Mathf.Max(minWheelbase, axleLayout.Wheelbase);
                float delta = steerDeg * Mathf.Deg2Rad;
                float tanDelta = Mathf.Tan(delta);
                tanDelta = Mathf.Clamp(tanDelta, -maxTanSteer, maxTanSteer);

                // R = L / tan(δ)  (signed; useful for HUD)
                if (Mathf.Abs(tanDelta) > 0.001f)
                {
                    debugTurnRadius = L / tanDelta;
                }

                // ω = v · tan(δ) / L
                // Unity 2D: +ω = CCW. Hood +Y, positive wheel Z (toe right) → nose should go CW (−ω).
                omega = -v * tanDelta / L * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            debugOmega = omega;

            // --- Rear pure-roll kinematics (do NOT lateral-kill this result — that cancelled the turn) ---
            // v_rear = v · forward
            // v_com  = v_rear + ω × r_(com−rear)
            Vector2 vRear = forward * v;
            Vector2 r = (Vector2)body.worldCenterOfMass - rear;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;

            body.linearVelocity = vRear + omegaCrossR;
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
                    v = Mathf.Sign(throttleInput) * parkingCrawlSpeed * 0.35f * Mathf.Abs(throttleInput);
                }

                v += throttleInput * accel * dt;
                return Mathf.Clamp(v, -maxReverseSpeed, maxForwardSpeed);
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

            Vector3 rear = debugPlantWorld;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rear, 0.1f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(rear, rear + (Vector3)BodyForward * 0.4f);

            // Draw instantaneous path radius hint when turning.
            if (Mathf.Abs(debugTurnRadius) > 0.2f && Mathf.Abs(debugTurnRadius) < 40f)
            {
                Vector3 icr = rear + (Vector3)(BodyRight * debugTurnRadius);
                Gizmos.color = new Color(1f, 0.4f, 1f, 0.5f);
                Gizmos.DrawWireSphere(icr, 0.15f);
                Gizmos.DrawLine(rear, icr);
            }
        }
#endif
    }
}
