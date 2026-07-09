using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Simple parking bicycle: rear axle is the hinge, front swings on a radius.
    ///
    ///   R = L / tan(δ)
    ///   ω = v · tan(δ) / L
    ///   v_com = v · bodyForward + ω × (com − rear)
    ///
    /// W/S change longitudinal speed <b>v</b> only (along the body).
    /// No throttle → coast. Space / opposite pedal → brake.
    /// Steered wheels set δ (discrete notches); they do not slingshot the car.
    ///
    /// Speed is owned as a scalar (not re-read from velocity each frame) so reverse
    /// cannot runaway when the body yaws.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveAccel = 5f;
        [SerializeField] private float maxForwardSpeed = 3.8f;
        [SerializeField] private float maxReverseSpeed = 2.2f;
        [SerializeField] private float brakeDecel = 10f;
        [SerializeField] private float coastDecel = 2.5f;

        [Header("Turn — bicycle about rear axle")]
        [Tooltip("World-unit wheelbase floor (sedan-ish for our lot scale).")]
        [SerializeField] private float minWheelbase = 1.1f;
        [SerializeField] private float yawFeelMultiplier = 1f;
        [SerializeField] private float maxYawRate = 2.2f;
        [Tooltip("Clamp |tan δ| — full lock ~40° → tan≈0.84.")]
        [SerializeField] private float maxTanSteer = 0.85f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.4f;
        [SerializeField] private float angularDrag = 2f;
        [SerializeField] private float weightScale = 1f;

        private Rigidbody2D body;
        private CarWheelAxleLayout axleLayout;

        private float throttleInput;
        private float brakeInput;
        private float steerInput;
        private CarWheelState wheelState = CarWheelState.Straight;
        private bool steeringEnabled = true;

        /// <summary>Signed speed along body hood (+ forward, − reverse). Owned by us.</summary>
        private float longSpeed;

        private Vector2 debugRear;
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

        public float Speed => Mathf.Abs(longSpeed);
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public bool IsReversing => longSpeed < -0.08f;
        public CarWheelState WheelState => wheelState;
        public float FrontSteerAngleDegrees => wheelState.EquivalentSteerDegrees;
        public float SteerInput => steerInput;
        public Vector2 BodyForward => transform.up;
        public Vector2 BodyRight => transform.right;
        public Vector2 DebugPlantWorld => debugRear;
        public float DebugPlantSide => 0f;
        public float DebugLongSpeed => longSpeed;
        public float DebugOmega => debugOmega;
        public float DebugTurnRadius => debugTurnRadius;

        public Vector2 WheelDriveDirection
        {
            get
            {
                float d = wheelState.EquivalentSteerDegrees;
                if (Mathf.Abs(d) < 0.01f)
                {
                    return BodyForward;
                }

                return ((Vector2)(Quaternion.Euler(0f, 0f, d) * BodyForward)).normalized;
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
            longSpeed = 0f;
            wheelState = CarWheelState.Straight;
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

            // --- 1) Longitudinal speed only (coast / brake / drive). Never re-project from RB. ---
            IntegrateLongSpeed(dt);

            Vector2 forward = BodyForward;
            Vector2 rear = GetRearAxleWorld();
            debugRear = rear;

            // --- 2) Yaw from wheel lock: front orbits rear on radius R = L/tan(δ) ---
            float omega = 0f;
            debugTurnRadius = 0f;
            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;

            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(longSpeed) >= 0.02f)
            {
                float L = Mathf.Max(minWheelbase, axleLayout.Wheelbase);
                float tanDelta = Mathf.Tan(steerDeg * Mathf.Deg2Rad);
                tanDelta = Mathf.Clamp(tanDelta, -maxTanSteer, maxTanSteer);

                // Instant center offline of rear axle.
                if (Mathf.Abs(tanDelta) > 0.001f)
                {
                    debugTurnRadius = L / tanDelta;
                }

                // Unity 2D +ω = CCW. +steerDeg (toe right) + forward → nose CW → −ω.
                omega = -longSpeed * tanDelta / L * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            debugOmega = omega;

            // --- 3) Rear pure-roll + rotate about rear (front sweeps a circle) ---
            // v_rear = longSpeed · forward  (no sideways at rear)
            // v_com  = v_rear + ω × (com − rear)
            Vector2 vRear = forward * longSpeed;
            Vector2 r = (Vector2)body.worldCenterOfMass - rear;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;
            Vector2 vCom = vRear + omegaCrossR;

            // Hard speed ceiling — reverse + lock must never launch off screen.
            float maxSpd = Mathf.Max(maxForwardSpeed, maxReverseSpeed) * 1.15f;
            if (vCom.sqrMagnitude > maxSpd * maxSpd)
            {
                vCom = vCom.normalized * maxSpd;
            }

            body.linearVelocity = vCom;
            body.angularVelocity = omega;
        }

        private void IntegrateLongSpeed(float dt)
        {
            float massScale = Mathf.Max(0.5f, weightScale);
            float accel = driveAccel / massScale;
            float brake = brakeDecel / massScale;

            bool moving = Mathf.Abs(longSpeed) > 0.03f;
            bool counterThrottle = moving
                && Mathf.Abs(throttleInput) > 0.05f
                && Mathf.Sign(throttleInput) != Mathf.Sign(longSpeed);

            float brakeAmt = brakeInput;
            if (counterThrottle)
            {
                brakeAmt = Mathf.Max(brakeAmt, Mathf.Abs(throttleInput));
            }

            if (brakeAmt > 0.05f)
            {
                // Space, or W while reverse / S while forward
                longSpeed = Mathf.MoveTowards(longSpeed, 0f, brake * brakeAmt * dt);
                return;
            }

            if (Mathf.Abs(throttleInput) > 0.05f)
            {
                longSpeed += throttleInput * accel * dt;
                longSpeed = Mathf.Clamp(longSpeed, -maxReverseSpeed, maxForwardSpeed);
                return;
            }

            // No pedal — coast to a stop (does not accelerate).
            longSpeed = Mathf.MoveTowards(longSpeed, 0f, coastDecel * dt);
        }

        private Vector2 GetRearAxleWorld()
        {
            Vector2 local = axleLayout.UsesThreeSectionCar
                ? axleLayout.RearAxleLocal
                : new Vector2(0f, -0.4f);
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
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || body == null)
            {
                return;
            }

            Vector3 rear = debugRear;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rear, 0.12f);

            // Arc radius to instant center (left/right of rear axle).
            if (Mathf.Abs(debugTurnRadius) > 0.3f && Mathf.Abs(debugTurnRadius) < 50f)
            {
                Vector3 icr = rear + (Vector3)(BodyRight * debugTurnRadius);
                Gizmos.color = new Color(1f, 0.3f, 1f, 0.7f);
                Gizmos.DrawWireSphere(icr, 0.12f);
                Gizmos.DrawLine(rear, icr);

                // Front axle should lie on the circle around ICR.
                Vector3 front = transform.TransformPoint(
                    axleLayout.UsesThreeSectionCar ? axleLayout.FrontAxleLocal : new Vector2(0f, 0.4f));
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(front, 0.08f);
                Gizmos.DrawLine(front, icr);
            }
        }
#endif
    }
}
