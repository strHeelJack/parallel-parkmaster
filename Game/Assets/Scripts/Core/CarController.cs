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
        [Header("Drive (parking trainer — m/s)")]
        [Tooltip("Launch bite. Lower = easier feathering into the bay.")]
        [SerializeField] private float driveAccel = 4.2f;
        [Tooltip("~11.5 km/h — slow enough to think, fast enough to not crawl forever.")]
        [SerializeField] private float maxForwardSpeed = 3.2f;
        [SerializeField] private float maxReverseSpeed = 2.0f;
        [Tooltip("Hard stop for Space / opposing throttle.")]
        [SerializeField] private float brakeDecel = 12f;
        [Tooltip("Extra brake bite when nearly stopped — clearer settle for feel + haptics.")]
        [SerializeField] private float settleSnubBelow = 0.35f;
        [SerializeField] private float settleSnubMul = 1.35f;
        [Header("Coast (gravity / rolling resistance — no gas, no brake)")]
        [Tooltip("Constant roll resistance (m/s²) — flat-lot 'gravity drag' / tire scrub.")]
        [SerializeField] private float coastRollingDecel = 0.55f;
        [Tooltip("Quadratic drag strength — higher speeds bleed off faster (air + driveline).")]
        [SerializeField] private float coastDragK = 0.28f;
        [Tooltip("Soft floor so the car does not crawl forever at 0.01 m/s.")]
        [SerializeField] private float coastStopSnap = 0.06f;

        [Header("Axle geometry (GameScale: 1 u = 1 m)")]
        [Tooltip("Fallback if measured axle distance is broken — compact wheelbase.")]
        [SerializeField] private float minWheelbase = GameScale.CompactWheelbaseM * 0.92f;
        [SerializeField] private float maxYawRate = 2.4f;
        [Tooltip("Clamp |tan δ| for numerical safety (full lock ~40° → tan≈0.84).")]
        [SerializeField] private float maxTanSteer = 0.84f;

        [Header("Feel")]
        [SerializeField] private float linearDrag = 0.4f;
        [SerializeField] private float angularDrag = 1.5f;
        [SerializeField] private float weightScale = 1f;
        [Tooltip("1 = pure ICR. Slightly above 1 = snappier trainer yaw at parking speeds.")]
        [SerializeField] private float yawFeel = 1.05f;
        [Tooltip(">1 softens the first throttle bite (power curve).")]
        [SerializeField] private float throttleEase = 1.2f;
        [Tooltip("Below this speed while holding gas, add crawl boost so reverse+steer engages immediately.")]
        [SerializeField] private float crawlAssistBelow = 0.28f;
        [SerializeField] private float crawlAssistAccel = 1.6f;
        [Tooltip("Minimum |v| to apply steered ICR (below = straight translate).")]
        [SerializeField] private float steerEngageSpeed = 0.02f;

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
        /// <summary>Signed rear-axle speed (m/s). +hood / −reverse. Used by haptics settle + rumble.</summary>
        public float SignedLongSpeed => longSpeed;
        /// <summary>Raw throttle −1..1 after input clamp.</summary>
        public float ThrottleInput => throttleInput;
        /// <summary>Brake 0..1 after input clamp.</summary>
        public float BrakeInput => brakeInput;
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
            if (body != null)
            {
                body.position = worldPosition;
                body.rotation = angleDegrees;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.WakeUp();
            }
        }

        /// <summary>Stop pedals + velocity without disabling this component (keeps collision callbacks).</summary>
        public void HaltMotion()
        {
            throttleInput = 0f;
            brakeInput = 0f;
            longSpeed = 0f;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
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
            if (!steeringEnabled)
            {
                steerInput = 0f;
            }

            // The moving car must take its wheel angle from this steer value.
            // A second controller can log notches while this body stays straight.
            SetDiscreteWheelSteer(steerInput, GameScale.FullLockOuterDeg, GameScale.FullLockInnerDeg);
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

            // longSpeed is owned (pedals/coast) — never re-project from body, or collision
            // skids get baked into "forward" and left/right lock feel broken.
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
            // yawFeel scales effective lock for trainer bite without breaking ICR arc consistency.
            float feelSteerDeg = steerDeg * Mathf.Max(0.5f, yawFeel);
            bool turning = Mathf.Abs(feelSteerDeg) >= 0.5f && Mathf.Abs(longSpeed) >= steerEngageSpeed;

            if (!turning)
            {
                // Straight: translate along body; rear and front share the same velocity.
                debugHasIcr = false;
                debugOmega = 0f;
                debugRRear = 0f;
                debugRFront = 0f;
                Vector2 desiredDelta = BodyForward * (longSpeed * dt);
                Vector2 allowed = CastMoveDelta(desiredDelta, out Collider2D blockedBy);
                if (blockedBy != null)
                {
                    // Solid owns the hitbox — car body reports the gameplay fail label.
                    longSpeed = 0f;
                    GetComponent<CarVehicle>()?.NotifyBlockedBySolid(blockedBy);
                }

                body.MovePosition(body.position + allowed);
                body.linearVelocity = allowed.sqrMagnitude > 1e-8f
                    ? allowed / dt
                    : Vector2.zero;
                body.angularVelocity = 0f;
                return;
            }

            // --- Instant center on the REAR axle line ---
            // R_rear = L / tan(δ)  (signed: +ICR is to the body-right of rear)
            float delta = feelSteerDeg * Mathf.Deg2Rad;
            float tanDelta = Mathf.Clamp(Mathf.Tan(delta), -maxTanSteer, maxTanSteer);
            if (Mathf.Abs(tanDelta) < 0.001f)
            {
                Vector2 d = BodyForward * (longSpeed * dt);
                Vector2 a = CastMoveDelta(d, out Collider2D blockedStraight);
                if (blockedStraight != null)
                {
                    longSpeed = 0f;
                    GetComponent<CarVehicle>()?.NotifyBlockedBySolid(blockedStraight);
                }

                body.MovePosition(body.position + a);
                body.linearVelocity = a.sqrMagnitude > 1e-8f ? a / dt : Vector2.zero;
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
            float theta = omega * dt;
            float cos = Mathf.Cos(theta);
            float sin = Mathf.Sin(theta);

            Vector2 pos = body.position;
            Vector2 rel = pos - icr;
            Vector2 relRot = new Vector2(
                rel.x * cos - rel.y * sin,
                rel.x * sin + rel.y * cos);
            Vector2 newPos = icr + relRot;
            Vector2 desiredDeltaTurn = newPos - pos;
            Vector2 allowedTurn = CastMoveDelta(desiredDeltaTurn, out Collider2D blockedTurn);
            if (blockedTurn != null)
            {
                longSpeed = 0f;
                omega = 0f;
                debugOmega = 0f;
                GetComponent<CarVehicle>()?.NotifyBlockedBySolid(blockedTurn);
            }

            float newAngle = body.rotation + omega * Mathf.Rad2Deg * dt;
            body.MovePosition(pos + allowedTurn);
            body.MoveRotation(newAngle);

            // Velocity for interpolation / contact solvers — never force through solids.
            body.linearVelocity = allowedTurn.sqrMagnitude > 1e-8f
                ? allowedTurn / dt
                : Vector2.zero;
            body.angularVelocity = omega * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Shrink a desired MovePosition delta so the player box does not enter solid colliders.
        /// Returns the first blocking solid (for CarVehicle hazard events).
        /// </summary>
        private Vector2 CastMoveDelta(Vector2 desiredDelta, out Collider2D blockedBy)
        {
            blockedBy = null;
            float dist = desiredDelta.magnitude;
            if (dist < 1e-5f || body == null)
            {
                return Vector2.zero;
            }

            Vector2 dir = desiredDelta / dist;
            ContactFilter2D filter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true,
                layerMask = Physics2D.GetLayerCollisionMask(gameObject.layer),
                useDepth = false,
            };

            RaycastHit2D[] hits = new RaycastHit2D[8];
            int count = body.Cast(dir, filter, hits, dist + 0.04f);
            float allowed = dist;
            float bestHitDist = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D h = hits[i];
                if (h.collider == null || h.collider.isTrigger)
                {
                    continue;
                }

                // Ignore own colliders / children.
                if (h.collider.transform == transform || h.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                // Skin gap so we stop just before deep overlap.
                float skin = 0.03f;
                float stopAt = Mathf.Max(0f, h.distance - skin);
                if (stopAt < allowed)
                {
                    allowed = stopAt;
                }

                if (h.distance < bestHitDist)
                {
                    bestHitDist = h.distance;
                    blockedBy = h.collider;
                }
            }

            // Only treat as a block when we actually had to shorten the step.
            if (blockedBy != null && allowed + 1e-5f >= dist)
            {
                blockedBy = null;
            }

            return dir * allowed;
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
                // Near-stop snub: car "weights down" into a halt (reads better with settle haptics).
                float snub = Mathf.Abs(longSpeed) < settleSnubBelow ? settleSnubMul : 1f;
                longSpeed = Mathf.MoveTowards(longSpeed, 0f, brake * brakeAmt * snub * dt);
                return;
            }

            if (Mathf.Abs(throttleInput) > 0.05f)
            {
                float ease = Mathf.Max(1f, throttleEase);
                float soft = Mathf.Pow(Mathf.Abs(throttleInput), ease) * Mathf.Sign(throttleInput);
                float appliedAccel = accel;
                if (Mathf.Abs(longSpeed) < crawlAssistBelow)
                {
                    appliedAccel += crawlAssistAccel / massScale;
                }

                longSpeed += soft * appliedAccel * dt;
                longSpeed = Mathf.Clamp(longSpeed, -maxReverseSpeed, maxForwardSpeed);
                return;
            }

            // Coast: natural slowdown without brake (rolling resistance + speed² drag).
            // Feels like gravity/friction on a flat lot — longer glide at crawl, quicker bleed from speed.
            ApplyCoastDeceleration(dt, massScale);
        }

        /// <summary>
        /// Release gas → roll to a stop. Not a hard brake; collision/haptics stay separate.
        /// a ≈ rolling + k·v²  (both oppose velocity).
        /// </summary>
        private void ApplyCoastDeceleration(float dt, float massScale)
        {
            float speed = Mathf.Abs(longSpeed);
            if (speed < coastStopSnap)
            {
                longSpeed = 0f;
                return;
            }

            float rolling = coastRollingDecel / massScale;
            float aero = coastDragK * speed * speed;
            float decel = rolling + aero;
            longSpeed = Mathf.MoveTowards(longSpeed, 0f, decel * dt);

            if (Mathf.Abs(longSpeed) < coastStopSnap * 0.5f)
            {
                longSpeed = 0f;
            }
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

            GameplayPhysics2D.EnsureDynamicPlayer(gameObject);
            body.linearDamping = linearDrag;
            body.angularDamping = angularDrag;
            body.mass = Mathf.Max(0.8f, weightScale);
        }

        private void OnCollisionEnter2D(Collision2D collision) => StopAgainstContact(collision);

        private void OnCollisionStay2D(Collision2D collision) => StopAgainstContact(collision);

        private void StopAgainstContact(Collision2D collision)
        {
            if (body == null || collision == null || collision.contactCount <= 0)
            {
                return;
            }

            Collider2D other = collision.collider;
            if (other != null && other.isTrigger)
            {
                return;
            }

            ContactPoint2D contact = collision.GetContact(0);
            Vector2 normal = contact.normal;
            Vector2 driveDir = BodyForward * Mathf.Sign(Mathf.Abs(longSpeed) < 1e-4f ? 1f : longSpeed);
            if (Mathf.Abs(longSpeed) > 0.01f && Vector2.Dot(driveDir, -normal) > 0.1f)
            {
                longSpeed = 0f;
            }

            Vector2 v = body.linearVelocity;
            float into = Vector2.Dot(v, -normal);
            if (into > 0f)
            {
                body.linearVelocity = v + normal * into;
            }

            body.angularVelocity = 0f;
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
