using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Front-wheel roll + rear pure-roll (kinematic bicycle).
    ///
    /// Player intent: the car rolls <b>in the direction the front tires point</b>.
    /// W/S set how fast the front tires roll; that velocity is along the steered
    /// wheel heading. The rear axle pure-rolls along the body so the chassis
    /// yaws into the turn (no diagonal skate).
    ///
    /// Expert relations (same bicycle model as AV / vehicle-dynamics notes):
    ///   wheelDir = Rot(δ) · bodyForward
    ///   v_rear   = v_front · cos(δ)     along body
    ///   ω        = −v_front · sin(δ) / L
    ///            = −v_rear · tan(δ) / L
    ///   R        = L / tan(δ)
    ///
    /// Discrete notches scale δ (half lock ≈ half curvature in the 0–40° range).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive — front-tire roll speed")]
        [SerializeField] private float driveAccel = 6.5f;
        [SerializeField] private float maxForwardSpeed = 4.2f;
        [SerializeField] private float maxReverseSpeed = 2.6f;
        [SerializeField] private float brakeDecel = 11f;
        [SerializeField] private float coastDecel = 2f;
        [SerializeField] private float parkingCrawlSpeed = 0.4f;

        [Header("Bicycle (rear pure-roll)")]
        [SerializeField] private float minWheelbase = 0.85f;
        [SerializeField] private float yawFeelMultiplier = 1.05f;
        [SerializeField] private float maxYawRate = 3.0f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.5f;
        [SerializeField] private float angularDrag = 1.6f;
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
        private float frontRollSpeed;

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
        public bool IsReversing => frontRollSpeed < -0.12f;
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

        /// <summary>World direction the front tires point (where the car rolls).</summary>
        public Vector2 WheelDriveDirection
        {
            get
            {
                float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;
                if (Mathf.Abs(steerDeg) < 0.01f)
                {
                    return BodyForward;
                }

                return ((Vector2)(Quaternion.Euler(0f, 0f, steerDeg) * BodyForward)).normalized;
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
            frontRollSpeed = 0f;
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

            Vector2 bodyFwd = BodyForward;
            Vector2 wheelDir = WheelDriveDirection;
            Vector2 rear = GetAxleWorld(rear: true);
            Vector2 front = GetAxleWorld(rear: false);
            debugPlantWorld = front; // show front-roll intent on gizmo

            // --- 1) How fast the FRONT tires are rolling (W/S) ---
            // Project current motion onto wheel heading so coasting keeps the arc.
            float vFront = Vector2.Dot(body.linearVelocity, wheelDir);
            vFront = IntegrateFrontRollSpeed(vFront, dt);
            frontRollSpeed = vFront;
            debugLongSpeed = vFront;

            float steerDeg = steeringEnabled ? wheelState.EquivalentSteerDegrees : 0f;
            float delta = steerDeg * Mathf.Deg2Rad;
            float L = Mathf.Max(minWheelbase, axleLayout.Wheelbase);

            // --- 2) Bicycle: front rolls along wheelDir; rear pure-rolls along body ---
            // v_rear = v_front * cos(δ)
            // ω = −v_front * sin(δ) / L   (Unity 2D: +ω = CCW; +δ toe-right → CW nose when going forward)
            float cosD = Mathf.Cos(delta);
            float sinD = Mathf.Sin(delta);
            float vRear = vFront * cosD;
            float omega = 0f;
            debugTurnRadius = 0f;

            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(vFront) >= 0.02f)
            {
                omega = -vFront * sinD / L * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);

                float tanD = Mathf.Tan(delta);
                if (Mathf.Abs(tanD) > 0.001f)
                {
                    debugTurnRadius = L / tanD;
                }
            }

            debugOmega = omega;

            // --- 3) Build CoM velocity from rear pure-roll + rotation ---
            // Equivalent: velocity at front = wheelDir * vFront
            Vector2 vAtRear = bodyFwd * vRear;
            Vector2 rComFromRear = (Vector2)body.worldCenterOfMass - rear;
            Vector2 omegaCrossR = new Vector2(-rComFromRear.y, rComFromRear.x) * omega;
            Vector2 vCom = vAtRear + omegaCrossR;

            // Sanity: also match front axle velocity to wheel roll (blend if float error).
            Vector2 rFrontFromCom = front - (Vector2)body.worldCenterOfMass;
            Vector2 vFrontFromCom = vCom + new Vector2(-rFrontFromCom.y, rFrontFromCom.x) * omega;
            Vector2 vFrontDesired = wheelDir * vFront;
            Vector2 err = vFrontDesired - vFrontFromCom;
            if (err.sqrMagnitude > 0.0001f)
            {
                // Nudge CoM so front axle tracks the tire heading (keeps “roll from front wheels”).
                vCom += err * 0.85f;
            }

            body.linearVelocity = vCom;
            body.angularVelocity = omega;
        }

        private float IntegrateFrontRollSpeed(float v, float dt)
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

        private Vector2 GetAxleWorld(bool rear)
        {
            if (axleLayout.UsesThreeSectionCar)
            {
                Vector2 local = rear ? axleLayout.RearAxleLocal : axleLayout.FrontAxleLocal;
                return transform.TransformPoint(local);
            }

            return transform.TransformPoint(rear ? new Vector2(0f, -0.35f) : new Vector2(0f, 0.35f));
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

            Vector3 front = debugPlantWorld;
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(front, 0.1f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(front, front + (Vector3)WheelDriveDirection * 0.55f);

            Vector3 rear = GetAxleWorld(rear: true);
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rear, 0.08f);
            Gizmos.DrawLine(rear, rear + (Vector3)BodyForward * 0.35f);
        }
#endif
    }
}
