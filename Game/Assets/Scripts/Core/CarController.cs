using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Rear-axle hinge bicycle: the <b>front axle sweeps a circle about the rear axle line</b>.
    ///
    /// Geometry (standard kinematic bicycle / Ackermann ICR):
    /// <code>
    ///   L  = |frontAxle − rearAxle|          wheelbase
    ///   δ  = front road-wheel steer (rad)
    ///   R  = L / tan(δ)                      signed radius rear→ICR along body-right
    ///   ICR = rearAxle + bodyRight · R       instant center (on rear-axle line)
    ///   R_front = L / sin(δ)                 = |front − ICR|
    ///   ω  = −v / R                          = −v · tan(δ) / L
    /// </code>
    /// Motion is pure rotation about ICR when steered (front rolls on its circle;
    /// rear pure-rolls with no side slip). Straight = pure translation along body.
    ///
    /// W/S set longitudinal speed v (coast / brake when released or opposed).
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

        [Header("Axle geometry (GameScale: 1 u = 1 m)")]
        [Tooltip("Fallback if measured axle distance is broken — compact wheelbase.")]
        [SerializeField] private float minWheelbase = GameScale.CompactWheelbaseM * 0.92f;
        [SerializeField] private float maxYawRate = 2.4f;
        [Tooltip("Clamp |tan δ| for numerical safety (full lock ~40° → tan≈0.84).")]
        [SerializeField] private float maxTanSteer = 0.84f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.35f;
        [SerializeField] private float angularDrag = 1.5f;
        [SerializeField] private float weightScale = 1f;

        private Rigidbody2D body;
        private CarWheelAxleLayout axleLayout;

        private float throttleInput;
        private float brakeInput;
        private float steerInput;
        private CarWheelState wheelState = CarWheelState.Straight;
        private bool steeringEnabled = true;

        /// <summary>Signed speed at the rear axle along body forward (+ hood, − reverse).</summary>
        private float longSpeed;

        private Vector2 debugRear;
        private Vector2 debugFront;
        private Vector2 debugIcr;
        private float debugOmega;
        private float debugRRear;
        private float debugRFront;
        private bool debugHasIcr;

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
        public float DebugTurnRadius => debugRRear;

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
            debugRRear = 0f;
            debugRFront = 0f;
            debugHasIcr = false;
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
            IntegrateLongSpeed(dt);

            Vector2 rear = GetAxleWorld(rear: true);
            Vector2 front = GetAxleWorld(rear: false);
            debugRear = rear;
            debugFront = front;

            // Measured wheelbase from the actual axle markers on this car.
            float L = Vector2.Distance(front, rear);
            if (L < minWheelbase)
            {
                L = minWheelbase;
            }

            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;
            bool turning = Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(longSpeed) >= 0.015f;

            if (!turning)
            {
                // Straight: translate along body; rear and front share the same velocity.
                debugHasIcr = false;
                debugOmega = 0f;
                debugRRear = 0f;
                debugRFront = 0f;
                body.linearVelocity = BodyForward * longSpeed;
                body.angularVelocity = 0f;
                return;
            }

            // --- Instant center on the REAR axle line ---
            // R_rear = L / tan(δ)  (signed: +ICR is to the body-right of rear)
            float delta = steerDeg * Mathf.Deg2Rad;
            float tanDelta = Mathf.Clamp(Mathf.Tan(delta), -maxTanSteer, maxTanSteer);
            if (Mathf.Abs(tanDelta) < 0.001f)
            {
                body.linearVelocity = BodyForward * longSpeed;
                body.angularVelocity = 0f;
                return;
            }

            float rRear = L / tanDelta; // signed
            Vector2 icr = rear + BodyRight * rRear;
            debugIcr = icr;
            debugHasIcr = true;
            debugRRear = rRear;
            // Front axle radius about ICR: L / sin(δ)  (always positive length)
            float sinDelta = Mathf.Sin(delta);
            debugRFront = Mathf.Abs(sinDelta) > 0.001f
                ? L / Mathf.Abs(sinDelta)
                : Mathf.Abs(rRear);

            // ω from rear arc speed: v_rear = ω × (rear − ICR), |v| = |ω|·|R|
            // Unity 2D: +ω = CCW. Forward + right-lock (R>0) → CW → ω = −v/R.
            float omega = -longSpeed / rRear;
            omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            debugOmega = omega;

            // --- Kinematic step: pure rotation about ICR by θ = ω·dt ---
            // This makes the front axle ride its circle and the rear pure-roll on its circle.
            float theta = omega * dt;
            float cos = Mathf.Cos(theta);
            float sin = Mathf.Sin(theta);

            // Rotate body center about ICR (use transform.position as body origin).
            Vector2 pos = transform.position;
            Vector2 rel = pos - icr;
            Vector2 relRot = new Vector2(
                rel.x * cos - rel.y * sin,
                rel.x * sin + rel.y * cos);
            Vector2 newPos = icr + relRot;

            float newAngle = body.rotation + omega * Mathf.Rad2Deg * dt;

            body.MovePosition(newPos);
            body.MoveRotation(newAngle);

            // Keep RB velocity consistent for collisions / HUD (tangent at CoM).
            Vector2 com = body.worldCenterOfMass;
            // After move, recompute from current pose is cleaner next frame; for this step:
            Vector2 vCom = OmegaCross(omega, com - icr);
            float maxSpd = Mathf.Max(maxForwardSpeed, maxReverseSpeed) * 1.2f;
            if (vCom.sqrMagnitude > maxSpd * maxSpd)
            {
                vCom = vCom.normalized * maxSpd;
            }

            body.linearVelocity = vCom;
            body.angularVelocity = omega;
        }

        /// <summary>2D cross: ωẑ × r = (−ω r_y, ω r_x).</summary>
        private static Vector2 OmegaCross(float omega, Vector2 r)
        {
            return new Vector2(-r.y, r.x) * omega;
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
                longSpeed = Mathf.MoveTowards(longSpeed, 0f, brake * brakeAmt * dt);
                return;
            }

            if (Mathf.Abs(throttleInput) > 0.05f)
            {
                longSpeed += throttleInput * accel * dt;
                longSpeed = Mathf.Clamp(longSpeed, -maxReverseSpeed, maxForwardSpeed);
                return;
            }

            // Coast — no free acceleration.
            longSpeed = Mathf.MoveTowards(longSpeed, 0f, coastDecel * dt);
        }

        private Vector2 GetAxleWorld(bool rear)
        {
            if (axleLayout.UsesThreeSectionCar)
            {
                Vector2 local = rear ? axleLayout.RearAxleLocal : axleLayout.FrontAxleLocal;
                return transform.TransformPoint(local);
            }

            return transform.TransformPoint(rear ? new Vector2(0f, -0.4f) : new Vector2(0f, 0.4f));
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

            // Rear axle (hinge line center)
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(debugRear, 0.11f);

            // Front axle (sweeps the outer radius)
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(debugFront, 0.1f);
            Gizmos.DrawLine(debugRear, debugFront);

            if (!debugHasIcr)
            {
                return;
            }

            // Instant center + both radii
            Gizmos.color = new Color(1f, 0.25f, 1f, 0.95f);
            Gizmos.DrawSphere(debugIcr, 0.1f);
            Gizmos.DrawLine(debugRear, debugIcr);
            Gizmos.DrawLine(debugFront, debugIcr);

            // Circles: rear radius (inner) and front radius (outer arc the nose follows)
            DrawCircle(debugIcr, Mathf.Abs(debugRRear), new Color(0.2f, 0.9f, 1f, 0.35f));
            DrawCircle(debugIcr, debugRFront, new Color(0.2f, 1f, 0.3f, 0.35f));
        }

        private static void DrawCircle(Vector3 center, float radius, Color color)
        {
            if (radius < 0.05f || radius > 80f)
            {
                return;
            }

            Gizmos.color = color;
            const int seg = 48;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 p = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
#endif
    }
}
