using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Top-down 2D car — rear-axle bicycle pivot with load-biased plant tire.
    ///
    /// Science / experts (see SOURCES.md):
    /// - iforce2d: kill body-lateral velocity so tires don't skate; drive along body forward.
    /// - Kinematic bicycle / Ackermann: rear pure-rolls; ω = v·tan(δ)/L; ICR on rear-axle line.
    /// - Lateral load transfer: cornering shifts normal load left↔right (m·a·h/track).
    ///   At parking speeds a is small, but reverse + lock "hangs" on the INSIDE rear tire —
    ///   that tire is the grounded hinge. Forward lock lightly plants OUTSIDE (classic).
    /// - MoonBench / multi-tire blogs: apply drive near the drive axle, not only CoM.
    ///
    /// Pivot is NOT always rear-axle center — it slides along the rear axle toward the
    /// planted tire so left reverse turns feel hinged on the left rear, etc.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Drive")]
        [SerializeField] private float driveForce = 14f;
        [SerializeField] private float maxForwardSpeed = 5.5f;
        [SerializeField] private float maxReverseSpeed = 3.5f;
        [SerializeField] private float brakeForce = 18f;

        [Header("Grip (iforce2d)")]
        [Tooltip("0–1 kill of body-lateral slip (1 = rails).")]
        [SerializeField] [Range(0f, 1f)] private float bodyLateralGrip = 0.95f;
        [SerializeField] private float maxLateralSpeedKill = 12f;

        [Header("Bicycle pivot")]
        [SerializeField] private float steerSpeedThreshold = 0.04f;
        [Tooltip("Scales ω = v·tan(δ)/wheelbase.")]
        [SerializeField] private float yawFeelMultiplier = 1.2f;
        [SerializeField] private float maxYawRate = 4.5f;
        [SerializeField] private float parkingCrawlSpeed = 0.6f;

        [Header("Load transfer / plant tire")]
        [Tooltip("In reverse + lock: how hard we plant the INSIDE rear (0=axle center, 1=full tire).")]
        [SerializeField] [Range(0f, 1f)] private float reverseInsidePlant = 0.92f;
        [Tooltip("Going forward + lock: mild OUTSIDE plant (real high-speed load transfer), small at crawl.")]
        [SerializeField] [Range(0f, 1f)] private float forwardOutsidePlant = 0.35f;
        [Tooltip("How much longitudinal accel (gas/brake) shifts plant toward rear (weight on drive axle).")]
        [SerializeField] [Range(0f, 1f)] private float accelRearBias = 0.25f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 1.15f;
        [SerializeField] private float angularDrag = 3.2f;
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
        private Vector2 debugPlantWorld;
        private float debugPlantSide; // -1 left … +1 right along rear axle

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
        public bool IsReversing => body != null && Vector2.Dot(body.linearVelocity, BodyForward) < -0.12f;
        public CarWheelState WheelState => wheelState;
        public float FrontSteerAngleDegrees => wheelState.EquivalentSteerDegrees;
        public float SteerInput => steerInput;
        public Vector2 BodyForward => transform.up;
        public Vector2 BodyRight => transform.right;
        public Vector2 DebugPlantWorld => debugPlantWorld;
        public float DebugPlantSide => debugPlantSide;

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

        public Vector2 RearAxleCenterWorld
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

            Vector2 plant = ComputeGroundedRearPlant(out float plantSide);
            debugPlantWorld = plant;
            debugPlantSide = plantSide;

            if (brakeInput <= 0.05f)
            {
                ApplyDriveAtPlant(plant);
            }

            ApplyBodyLateralGrip();
            ApplyPlantedRearBicyclePivot(plant);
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

        /// <summary>
        /// Load-biased rear contact:
        /// - Reverse + lock → plant INSIDE rear (user / parking hang on inner rear).
        /// - Forward + lock → mild OUTSIDE plant (classic lateral load transfer m·a·h/track).
        /// - Stronger with lock fraction and |longitudinal intent|.
        /// </summary>
        private Vector2 ComputeGroundedRearPlant(out float plantSideAlongRight)
        {
            plantSideAlongRight = 0f;
            Vector2 rearCenter = RearAxleCenterWorld;
            float halfTrack = axleLayout.UsesThreeSectionCar && axleLayout.TrackWidth > 0.05f
                ? axleLayout.TrackWidth * 0.5f
                : 0.35f;

            float steerDeg = wheelState.EquivalentSteerDegrees;
            if (Mathf.Abs(steerDeg) < 0.5f)
            {
                return rearCenter;
            }

            float lock01 = Mathf.Clamp01(Mathf.Abs(steerDeg) / 48f);
            // Positive steerDeg = wheels toe left (CCW from hood) → turn's INSIDE is left = −right.
            float insideAlongRight = -Mathf.Sign(steerDeg);

            float vBody = Vector2.Dot(body.linearVelocity, BodyForward);
            bool reversing = vBody < -0.05f || throttleInput < -0.05f;
            bool goingForward = vBody > 0.05f || throttleInput > 0.05f;

            // Longitudinal weight shift onto rear under drive/brake intent (parking is low-g).
            float longIntent = Mathf.Clamp01(Mathf.Abs(throttleInput) + brakeInput * 0.5f);
            float rearPlantBoost = 1f + accelRearBias * longIntent;

            float side = 0f;
            if (reversing)
            {
                // Reverse: hang on INSIDE rear of the turn.
                side = insideAlongRight * reverseInsidePlant * lock01 * rearPlantBoost;
            }
            else if (goingForward)
            {
                // Forward: classic transfer toward OUTSIDE; weak at crawl so reverse stays distinct.
                float speed01 = Mathf.Clamp01(Mathf.Abs(vBody) / Mathf.Max(0.5f, maxForwardSpeed));
                float crawlKeepInside = (1f - speed01) * 0.25f; // slow forward still slightly inside
                float outer = -insideAlongRight * forwardOutsidePlant * lock01 * speed01;
                float innerCreep = insideAlongRight * crawlKeepInside * lock01;
                side = (outer + innerCreep) * rearPlantBoost;
            }
            else
            {
                // Stationary with lock: pre-plant slightly inside so first inch of reverse/forward hooks.
                side = insideAlongRight * reverseInsidePlant * 0.45f * lock01;
            }

            side = Mathf.Clamp(side, -1f, 1f);
            plantSideAlongRight = side;

            // Prefer real rear wheel locals when available.
            if (axleLayout.UsesThreeSectionCar)
            {
                Vector2 left = transform.TransformPoint(axleLayout.RearLeftWheelLocal);
                Vector2 right = transform.TransformPoint(axleLayout.RearRightWheelLocal);
                // side -1 → left, +1 → right
                float t = (side + 1f) * 0.5f;
                return Vector2.Lerp(left, right, t);
            }

            return rearCenter + BodyRight * (side * halfTrack);
        }

        /// <summary>Engine force through the planted rear contact (multi-tire blog idea).</summary>
        private void ApplyDriveAtPlant(Vector2 plantWorld)
        {
            if (Mathf.Abs(throttleInput) <= 0.05f)
            {
                return;
            }

            body.WakeUp();
            Vector2 force = BodyForward * (driveForce * throttleInput * weightScale);
            body.AddForceAtPosition(force, plantWorld);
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

        /// <summary>iforce2d: cancel velocity along body right.</summary>
        private void ApplyBodyLateralGrip()
        {
            Vector2 vel = body.linearVelocity;
            float lateral = Vector2.Dot(vel, BodyRight);
            if (Mathf.Abs(lateral) < 0.0001f)
            {
                return;
            }

            float forward = Vector2.Dot(vel, BodyForward);
            float lateralClamped = Mathf.Clamp(lateral, -maxLateralSpeedKill, maxLateralSpeedKill);
            float remain = 1f - bodyLateralGrip;
            body.linearVelocity = BodyForward * forward + BodyRight * (lateralClamped * remain);
        }

        /// <summary>
        /// Bicycle about the PLANTED rear contact (not always axle mid-point):
        /// v_plant along body only; ω = v·tan(δ)/L; v_com = v_plant + ω×(com−plant).
        /// </summary>
        private void ApplyPlantedRearBicyclePivot(Vector2 plantWorld)
        {
            if (!steeringEnabled)
            {
                body.angularVelocity = Mathf.MoveTowards(
                    body.angularVelocity,
                    0f,
                    maxYawRate * Time.fixedDeltaTime);
                return;
            }

            float steerDeg = wheelState.EquivalentSteerDegrees;
            Vector2 forward = BodyForward;
            float vBody = Vector2.Dot(body.linearVelocity, forward);

            if (Mathf.Abs(vBody) < steerSpeedThreshold && Mathf.Abs(throttleInput) > 0.05f && brakeInput < 0.05f)
            {
                vBody = Mathf.Sign(throttleInput) * parkingCrawlSpeed * Mathf.Abs(throttleInput);
            }

            float wheelbase = Mathf.Max(0.35f, axleLayout.Wheelbase);
            // Effective shorter L when reverse-planted inside → tighter swing around that tire.
            if (vBody < 0f && Mathf.Abs(debugPlantSide) > 0.4f)
            {
                wheelbase *= Mathf.Lerp(1f, 0.82f, Mathf.Abs(debugPlantSide));
            }

            float omega = 0f;
            if (Mathf.Abs(steerDeg) >= 0.5f && Mathf.Abs(vBody) >= 0.001f)
            {
                float delta = steerDeg * Mathf.Deg2Rad;
                omega = vBody * Mathf.Tan(delta) / wheelbase * yawFeelMultiplier;
                omega = Mathf.Clamp(omega, -maxYawRate, maxYawRate);
            }

            Vector2 vPlant = forward * vBody;
            Vector2 com = body.worldCenterOfMass;
            Vector2 r = com - plantWorld;
            Vector2 omegaCrossR = new Vector2(-r.y, r.x) * omega;

            body.linearVelocity = vPlant + omegaCrossR;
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

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || body == null)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(debugPlantWorld, 0.12f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(debugPlantWorld, debugPlantWorld + BodyForward * 0.4f);
        }
#endif
    }
}
