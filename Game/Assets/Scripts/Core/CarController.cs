using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Top-down 2D car with rear-axle pivot (bicycle / Ackermann kinematics).
    ///
    /// Model (matches project SOURCES.md experts):
    /// - iforce2d: kill body-lateral velocity so tires don't skate sideways
    /// - Bicycle: rear axle pure-rolls along body forward; yaw ω = v·tan(δ)/L
    /// - Instant center of rotation sits on the rear-axle line (front wheels steer to it)
    ///
    /// Drive (W/S) is along the BODY hood (+Y), not a diagonal slide along front tires.
    /// Front lock angles still drive ART + the turning radius.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveForce = 14f;
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 3.5f;
        [SerializeField] private float brakeForce = 18f;

        [Header("Grip (iforce2d-style)")]
        [Tooltip("0–1 how hard we kill body-lateral slip each physics step (1 = on rails).")]
        [SerializeField] [Range(0f, 1f)] private float bodyLateralGrip = 0.92f;
        [Tooltip("Optional cap on sideways impulse feel; higher = less skid.")]
        [SerializeField] private float maxLateralSpeedKill = 12f;

        [Header("Steering / pivot")]
        [Tooltip("Min |forward speed| before bicycle yaw engages (creep still works with throttle).")]
        [SerializeField] private float steerSpeedThreshold = 0.04f;
        [Tooltip("Scales ω = v·tan(δ)/wheelbase. 1 = textbook bicycle.")]
        [SerializeField] private float yawFeelMultiplier = 1.15f;
        [SerializeField] private float maxYawRate = 4.5f;
        [Tooltip("When gassing almost stopped with lock, seed a tiny forward speed so pivot starts.")]
        [SerializeField] private float parkingCrawlSpeed = 0.55f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 1.2f;
        [SerializeField] private float angularDrag = 2.8f;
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
        public bool IsReversing => body != null && Vector2.Dot(body.linearVelocity, BodyForward) < -0.15f;
        public CarWheelState WheelState => wheelState;
        public float FrontSteerAngleDegrees => wheelState.EquivalentSteerDegrees;
        public float SteerInput => steerInput;

        /// <summary>Car hood direction in world (+Y local).</summary>
        public Vector2 BodyForward => transform.up;

        /// <summary>Car right direction in world (+X local).</summary>
        public Vector2 BodyRight => transform.right;

        /// <summary>Where front tires point (art / lock). Not used as thrust axis — rear axle is.</summary>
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

        /// <summary>World position of the rear axle center (pivot of the bicycle model).</summary>
        public Vector2 RearAxleWorld
        {
            get
            {
                Vector2 local = axleLayout.UsesThreeSectionCar
                    ? axleLayout.RearAxleLocal
                    : new Vector2(0f, -0.35f);
                return transform.TransformPoint(local);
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
            if (TryGetComponent(out CarVehicle vehicle) && vehicle.Definition != null)
            {
                axleLayout = vehicle.AxleLayout;
                steeringSpec = vehicle.Definition.SteeringSpec;
                return;
            }

            axleLayout = CarWheelAxleLayout.FromDefinition(CarDefinitionCatalog.PlayerSedan);
            steeringSpec = CarSteeringSpec.Get(CarPixelArchetype.Interceptor);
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

        public void SetInputs(float throttle, float brake, float steer)
        {
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            brakeInput = Mathf.Clamp01(brake);
            steerInput = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>Discrete lock from DiscreteSteeringInput — updates tire ART + bicycle δ.</summary>
        public void SetDiscreteWheelSteer(float steer, float fullOuterDegrees, float fullInnerDegrees)
        {
            steerInput = Mathf.Clamp(steer, -1f, 1f);
            float abs = Mathf.Abs(steerInput);
            if (abs < 0.001f)
            {
                wheelState = CarWheelState.Straight;
                targetWheelState = wheelState;
                return;
            }

            float sign = Mathf.Sign(steerInput);
            float outer = sign * abs * fullOuterDegrees;
            float inner = sign * abs * fullInnerDegrees;

            float frontLeft;
            float frontRight;
            if (sign > 0f)
            {
                frontLeft = inner;
                frontRight = outer;
            }
            else
            {
                frontLeft = outer;
                frontRight = inner;
            }

            float equivalent = (frontLeft + frontRight) * 0.5f;
            wheelState = new CarWheelState(frontLeft, frontRight, 0f, 0f, equivalent);
            targetWheelState = wheelState;
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            RefreshAxleLayout();
            ApplyBrake();

            if (brakeInput <= 0.05f)
            {
                ApplyDriveAlongBody();
            }

            // 1) Rear tires don't skate sideways (iforce2d lateral kill on BODY axes).
            ApplyBodyLateralGrip();

            // 2) Enforce rear-axle pure-roll + bicycle yaw (true pivot, not diagonal slide).
            ApplyRearAxleBicyclePivot();

            ClampLongitudinalSpeed();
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
        }

        /// <summary>W/S = engine along car hood. Steering changes path via pivot, not thrust direction.</summary>
        private void ApplyDriveAlongBody()
        {
            if (Mathf.Abs(throttleInput) <= 0.05f)
            {
                return;
            }

            body.WakeUp();
            body.AddForce(BodyForward * (driveForce * throttleInput * weightScale), ForceMode2D.Force);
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

        /// <summary>
        /// iforce2d: cancel velocity along car right so the chassis does not drift sideways.
        /// That makes rear tires "hold" and lets yaw read as a pivot.
        /// </summary>
        private void ApplyBodyLateralGrip()
        {
            Vector2 vel = body.linearVelocity;
            float lateral = Vector2.Dot(vel, BodyRight);
            if (Mathf.Abs(lateral) < 0.0001f)
            {
                return;
            }

            float kill = Mathf.Clamp(lateral, -maxLateralSpeedKill, maxLateralSpeedKill);
            float forward = Vector2.Dot(vel, BodyForward);
            Vector2 target = BodyForward * forward + BodyRight * (lateral - kill * bodyLateralGrip);
            // Blend so grip is stable at various fixedDeltaTime values.
            body.linearVelocity = Vector2.Lerp(vel, BodyForward * forward, bodyLateralGrip);
            // Keep a tiny bit of lateral only if grip < 1 (skid allowance).
            if (bodyLateralGrip < 0.999f)
            {
                float remain = 1f - bodyLateralGrip;
                body.linearVelocity = BodyForward * forward + BodyRight * (lateral * remain);
            }
            else
            {
                body.linearVelocity = BodyForward * forward;
            }
        }

        /// <summary>
        /// Bicycle kinematics about the REAR axle:
        /// - Rear contact has velocity only along body forward (no side slip)
        /// - ω = v_rear · tan(δ) / wheelbase
        /// - CoM velocity = v_rear + ω × r_(com−rear)
        ///
        /// Result: with lock held, gas makes the car arc around a point offline from the rear axle
        /// (instant center), instead of translating along the front-tire diagonal.
        /// </summary>
        private void ApplyRearAxleBicyclePivot()
        {
            if (!steeringEnabled)
            {
                body.angularVelocity = Mathf.MoveTowards(body.angularVelocity, 0f, maxYawRate * Time.fixedDeltaTime);
                return;
            }

            float steerDeg = wheelState.EquivalentSteerDegrees;
            Vector2 forward = BodyForward;
            float vBody = Vector2.Dot(body.linearVelocity, forward);

            // Parking crawl: with lock + throttle and nearly stopped, seed longitudinal speed.
            if (Mathf.Abs(vBody) < steerSpeedThreshold && Mathf.Abs(throttleInput) > 0.05f && brakeInput < 0.05f)
            {
                vBody = Mathf.Sign(throttleInput) * parkingCrawlSpeed * Mathf.Abs(throttleInput);
            }

            float wheelbase = Mathf.Max(0.35f, axleLayout.Wheelbase);
            float omega = 0f;
            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(vBody) >= 0.001f)
            {
                float delta = steerDeg * Mathf.Deg2Rad;
                // Textbook bicycle (same sign as our lock art / WheelDriveDirection).
                omega = vBody * Mathf.Tan(delta) / wheelbase * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            // Rear axle pure-roll velocity (along body only).
            Vector2 vRear = forward * vBody;

            // Place CoM velocity so the rear point has vRear under angular velocity omega.
            // v_com = v_rear + ω × r,  ω×r in 2D = ω * (-ry, rx) for CCW-positive.
            Vector2 rear = RearAxleWorld;
            Vector2 com = body.worldCenterOfMass;
            Vector2 r = com - rear;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;

            body.linearVelocity = vRear + omegaCrossR;
            body.angularVelocity = omega;
        }

        private void ClampLongitudinalSpeed()
        {
            float along = Vector2.Dot(body.linearVelocity, BodyForward);
            float cap = along >= 0f ? maxForwardSpeed : maxReverseSpeed;
            if (Mathf.Abs(along) <= cap)
            {
                return;
            }

            float lateral = Vector2.Dot(body.linearVelocity, BodyRight);
            body.linearVelocity = BodyForward * (Mathf.Sign(along) * cap) + BodyRight * lateral;
        }
    }
}
