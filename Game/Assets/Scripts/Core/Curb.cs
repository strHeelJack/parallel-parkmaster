using System;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Full curb object: graphics, size, placement rules, collision, and fail events.
    ///
    /// Layout (top-down, lead faces +Y):
    /// <code>
    ///   player lane (−X) | lead lane center | clearance | FACE | curb strip | outside
    /// </code>
    /// The hitbox and paint share one <see cref="WorldShape2D"/> in meters (root scale = 1).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WorldShape2D))]
    public class Curb : MonoBehaviour
    {
        public const string ObjectName = "Curb";
        public const string FailLabel = "curb";

        [Header("Size (meters, 1u = 1m)")]
        [SerializeField] private float thicknessMeters = 0.22f;
        [SerializeField] private float lengthMeters = GameScale.CurbLengthM;
        [SerializeField] private float clearanceMeters = GameScale.CurbClearanceM;

        [Header("Look")]
        [SerializeField] private Color curbColor = new Color(0.82f, 0.78f, 0.72f, 1f);
        [SerializeField] private int sortingOrder;

        [Header("Rules")]
        [Tooltip("If true, player contact costs a life (CURB overlay).")]
        [SerializeField] private bool penalizePlayerContact = true;
        [SerializeField] private string hazardLabel = FailLabel;

        [Header("Runtime placement (read-only)")]
        [SerializeField] private Vector3 laneOrigin;
        [SerializeField] private float laneHalfWidth;
        [SerializeField] private float faceX;
        [SerializeField] private float centerX;

        private WorldShape2D shape;
        private ParkingHazard hazard;
        private bool subscribed;
        private bool placed;
        private LineRenderer faceLine;

        /// <summary>Inner edge of the curb strip (toward the lane) in world X.</summary>
        public float FaceX => faceX;

        /// <summary>Center of the curb strip in world X.</summary>
        public float CenterX => centerX;

        public float ThicknessMeters => thicknessMeters;
        public float LengthMeters => lengthMeters;
        public Bounds WorldBounds => shape != null ? shape.WorldBounds : default;
        public WorldShape2D Shape => shape;
        public string HazardLabel => hazardLabel;

        /// <summary>Raised when the player car contacts this curb (before session fail).</summary>
        public event Action<Curb, CarController> PlayerHit;

        /// <summary>
        /// Preferred spawn: place from the <b>live lead car</b> world bounds (right edge + clearance).
        /// Never uses world origin as a default face.
        /// </summary>
        public static Curb SpawnBesideLead(Transform parent, CarVehicle lead, float clearanceOverride = -1f)
        {
            DestroyAllGameplayCurbs();

            if (lead == null)
            {
                Debug.LogError("[Curb] SpawnBesideLead: lead is null.");
                return null;
            }

            Transform safeParent = SanitizeParent(parent);
            var go = new GameObject(ObjectName);
            if (safeParent != null)
            {
                go.transform.SetParent(safeParent, false);
            }

            go.transform.localScale = Vector3.one;
            go.transform.position = new Vector3(999f, 999f, 0f); // off-stage until placed

            if (go.GetComponent<WorldShape2D>() == null)
            {
                go.AddComponent<WorldShape2D>();
            }

            Curb curb = go.AddComponent<Curb>();
            if (clearanceOverride > 0f)
            {
                curb.clearanceMeters = clearanceOverride;
            }

            curb.PlaceBesideLead(lead);
            return curb;
        }

        /// <summary>
        /// Spawn or replace the single gameplay curb for a lead-lane layout (numeric).
        /// Prefer <see cref="SpawnBesideLead"/> when a lead vehicle exists.
        /// </summary>
        public static Curb SpawnForLeadLane(
            Transform parent,
            Vector3 leadLaneOrigin,
            float leadHalfWidthMeters)
        {
            DestroyAllGameplayCurbs();

            Transform safeParent = SanitizeParent(parent);
            var go = new GameObject(ObjectName);
            if (safeParent != null)
            {
                go.transform.SetParent(safeParent, false);
            }

            go.transform.localScale = Vector3.one;
            go.transform.position = new Vector3(999f, 999f, 0f);

            if (go.GetComponent<WorldShape2D>() == null)
            {
                go.AddComponent<WorldShape2D>();
            }

            Curb curb = go.AddComponent<Curb>();
            curb.PlaceAlongLane(leadLaneOrigin, leadHalfWidthMeters);
            return curb;
        }

        /// <summary>Back-compat name used by level setup.</summary>
        public static GameObject Spawn(Transform parent, Vector3 laneOrigin, float laneHalfWidth)
        {
            Curb curb = SpawnForLeadLane(parent, laneOrigin, laneHalfWidth);
            return curb != null ? curb.gameObject : null;
        }

        public static void DestroyAllGameplayCurbs()
        {
            Curb[] existing = FindObjectsByType<Curb>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null)
                {
                    continue;
                }

                // Disable immediately so sensors cannot hit a deferred Destroy target at old pose.
                existing[i].gameObject.SetActive(false);
                Collider2D[] cols = existing[i].GetComponentsInChildren<Collider2D>(true);
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c] != null)
                    {
                        cols[c].enabled = false;
                    }
                }

                Destroy(existing[i].gameObject);
            }

            GameObject legacy = GameObject.Find(ObjectName);
            if (legacy != null && legacy.GetComponent<Curb>() == null)
            {
                legacy.SetActive(false);
                Destroy(legacy);
            }
        }

        private void Awake()
        {
            EnsureParts();
            // Do NOT enable full-size collision at world origin here.
            // AddComponent → Awake runs before PlaceAlongLane; a 22 m strip at (0,0)
            // was reading as a "center of the lot" curb hit. PlaceAlongLane applies hitbox.
            if (placed)
            {
                ApplyGraphicsAndCollision();
                SubscribeShapeContacts();
            }
            else
            {
                // Keep a tiny disabled collider until placed so components exist.
                EnsureParts();
                if (shape != null)
                {
                    shape.Configure(
                        new Vector2(0.05f, 0.05f),
                        Vector2.zero,
                        WorldShape2D.ContactMode.Solid,
                        WorldShape2D.BodyMode.Kinematic,
                        hazard: string.Empty);
                    if (shape.Box != null)
                    {
                        shape.Box.enabled = false;
                    }
                }
            }
        }

        private void OnDestroy()
        {
            UnsubscribeShapeContacts();
        }

        /// <summary>
        /// Place from the lead car's real world bounds (collider / sprite).
        /// Face = max.x (right side of parked car) + clearance — never world origin.
        /// Length runs from ahead of the lead nose down past the green bay (full stage strip).
        /// </summary>
        public void PlaceBesideLead(CarVehicle lead)
        {
            if (lead == null)
            {
                Debug.LogError("[Curb] PlaceBesideLead: lead null.");
                return;
            }

            Bounds b = ResolveLeadBounds(lead);
            float rightEdge = b.max.x;
            float halfW = Mathf.Max(0.05f, b.extents.x);

            // Vertical span: nose of lead → bottom of parallel bay (same math as stage layout).
            float padTop = 1.5f;
            float padBottom = 2.0f;
            float leadTop = b.max.y;
            float leadBottom = b.min.y;
            float bayLen = GameScale.ToWorld(
                GameScale.ParallelBayLengthM(GameScale.CompactLengthM));
            float gap = GameScale.ToWorld(GameScale.BayGapBehindLeadM);
            // Bay sits behind the lead rear bumper (−Y).
            float bayBottom = leadBottom - gap - bayLen;

            float yMax = leadTop + padTop;
            float yMin = bayBottom - padBottom;
            float len = Mathf.Max(8f, yMax - yMin);
            float midY = (yMax + yMin) * 0.5f;

            thicknessMeters = Mathf.Max(0.12f, GameScale.ToWorld(GameScale.CurbThicknessM));
            // No short clamp — long trucks / deep bays need a full strip to the stage bottom.
            lengthMeters = len;
            clearanceMeters = Mathf.Max(0.05f, GameScale.ToWorld(GameScale.CurbClearanceM));

            laneOrigin = new Vector3(b.center.x, midY, 0f);
            laneHalfWidth = halfW;
            faceX = rightEdge + clearanceMeters;
            centerX = faceX + thicknessMeters * 0.5f;

            ApplyPlacedPose();

            Debug.Log(
                $"[Curb] PlaceBesideLead y=[{yMin:F2}..{yMax:F2}] length={lengthMeters:F2} " +
                $"faceX={faceX:F2} centerX={centerX:F2} leadBounds={b}");
        }

        /// <summary>
        /// Stretch the curb strip to a world Y span (content bounds or full camera view).
        /// </summary>
        public void FitVerticalSpan(float worldYMin, float worldYMax, float extraPad = 0.5f)
        {
            if (!placed)
            {
                return;
            }

            float yMin = Mathf.Min(worldYMin, worldYMax) - extraPad;
            float yMax = Mathf.Max(worldYMin, worldYMax) + extraPad;
            // Always take the larger span — never shrink an already-long curb.
            float len = Mathf.Max(lengthMeters, yMax - yMin);
            float midY = (yMax + yMin) * 0.5f;

            lengthMeters = len;
            laneOrigin = new Vector3(laneOrigin.x, midY, 0f);
            ApplyPlacedPose();

            Debug.Log($"[Curb] FitVerticalSpan y=[{yMin:F2}..{yMax:F2}] length={lengthMeters:F2}");
        }

        /// <summary>
        /// Stretch curb to the camera's full visible height (top of screen → bottom of screen).
        /// Call after the stage camera has been framed.
        /// </summary>
        public void FitToCameraView(ParkingCameraController cameraController, float bleed = 0.35f)
        {
            if (!placed || cameraController == null)
            {
                return;
            }

            cameraController.GetVisibleWorldY(out float yMin, out float yMax);
            // Small bleed past the view edges so the strip never shows a gap at top/bottom.
            FitVerticalSpan(yMin, yMax, extraPad: bleed);
            Debug.Log($"[Curb] FitToCameraView visibleY=[{yMin:F2}..{yMax:F2}] length={lengthMeters:F2}");
        }

        /// <summary>
        /// Place curb outside the lead lane: face = lane edge + clearance, then thickness outward (+X).
        /// Prefer <see cref="PlaceBesideLead"/> when a lead vehicle exists.
        /// </summary>
        public void PlaceAlongLane(Vector3 leadLaneOrigin, float leadHalfWidthMeters)
        {
            laneOrigin = leadLaneOrigin;
            laneHalfWidth = Mathf.Max(0.05f, leadHalfWidthMeters);
            thicknessMeters = Mathf.Max(0.12f, GameScale.ToWorld(GameScale.CurbThicknessM));
            // Shorter strip — long bars next to a lead at origin read as “middle of the screen.”
            lengthMeters = GameScale.ToWorld(GameScale.CurbLengthM);
            clearanceMeters = Mathf.Max(0.05f, GameScale.ToWorld(GameScale.CurbClearanceM));

            faceX = laneOrigin.x + laneHalfWidth + clearanceMeters;
            centerX = faceX + thicknessMeters * 0.5f;

            ApplyPlacedPose();

            Debug.Log(
                $"[Curb] PlaceAlongLane faceX={faceX:F2} centerX={centerX:F2} " +
                $"thickness={thicknessMeters:F2} length={lengthMeters:F2} " +
                $"laneOrigin={laneOrigin} halfW={laneHalfWidth:F2}");
        }

        private void ApplyPlacedPose()
        {
            EnsureParts();

            // Pose FIRST, then build collider/visual so nothing is authored at the origin.
            Vector3 pose = new Vector3(centerX, laneOrigin.y, 0f);
            transform.SetPositionAndRotation(pose, Quaternion.identity);
            transform.localScale = Vector3.one;

            placed = true;
            ApplyGraphicsAndCollision();

            // Critical: kinematic FreezeAll bodies can keep an old physics pose while
            // LineRenderers (world space) and transform diverge — brown strip/hits at
            // mid-lot while cyan face line is correct. Force physics = transform.
            SyncPhysicsPose(pose);

            if (shape != null && shape.Box != null)
            {
                shape.Box.enabled = true;
            }

            SubscribeShapeContacts();
            UpdateFaceLine();

            if (shape != null && shape.Box != null)
            {
                Bounds bb = shape.Box.bounds;
                Debug.Log(
                    $"[Curb] Sync check faceX={faceX:F2} transformX={transform.position.x:F2} " +
                    $"colliderCenterX={bb.center.x:F2} colliderMinX={bb.min.x:F2} " +
                    $"(minX should ≈ faceX)");
            }
        }

        private void SyncPhysicsPose(Vector3 pose)
        {
            if (shape == null)
            {
                return;
            }

            Rigidbody2D rb = shape.Body;
            if (rb == null)
            {
                rb = GetComponent<Rigidbody2D>();
            }

            if (rb == null)
            {
                return;
            }

            // FreezeAll can block transform writes from moving the simulation pose.
            var prev = rb.constraints;
            rb.constraints = RigidbodyConstraints2D.None;
            rb.position = new Vector2(pose.x, pose.y);
            rb.rotation = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.constraints = prev;
            Physics2D.SyncTransforms();
        }

        private static Bounds ResolveLeadBounds(CarVehicle lead)
        {
            Collider2D col = lead.GetComponent<Collider2D>();
            if (col != null)
            {
                return col.bounds;
            }

            var sr = lead.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                return sr.bounds;
            }

            Vector3 p = lead.transform.position;
            float halfW = GameScale.CompactWidthM * 0.5f;
            float halfL = GameScale.CompactLengthM * 0.5f;
            return new Bounds(p, new Vector3(halfW * 2f, halfL * 2f, 0.1f));
        }

        /// <summary>Re-apply size/paint/collider/hazard after inspector tweaks.</summary>
        public void Rebuild()
        {
            EnsureParts();
            if (laneHalfWidth > 0.01f)
            {
                PlaceAlongLane(laneOrigin, laneHalfWidth);
            }
            else
            {
                ApplyGraphicsAndCollision();
            }
        }

        private void ApplyGraphicsAndCollision()
        {
            EnsureParts();

            Vector2 size = new Vector2(thicknessMeters, lengthMeters);
            // Only full curb after PlaceAlongLane — never a giant strip at the default origin.
            if (!placed)
            {
                return;
            }

            Vector3 pose = new Vector3(centerX, laneOrigin.y, 0f);
            transform.SetPositionAndRotation(pose, Quaternion.identity);
            transform.localScale = Vector3.one;

            // Visual via WorldShape2D (paint only) — solid hitbox via GameplayPhysics2D.
            shape.Configure(
                size,
                Vector2.zero,
                WorldShape2D.ContactMode.Solid,
                WorldShape2D.BodyMode.Kinematic,
                hazard: string.Empty);
            shape.SetSolidColor(curbColor, sortingOrder);

            Rigidbody2D rb = GameplayPhysics2D.EnsureKinematicSolid(gameObject, size, pose);
            BoxCollider2D hit = GetComponent<BoxCollider2D>();

            UpdateFaceLine();

            if (penalizePlayerContact)
            {
                hazard = GetComponent<ParkingHazard>();
                if (hazard == null)
                {
                    hazard = gameObject.AddComponent<ParkingHazard>();
                }

                hazard.Configure(hazardLabel);
            }
            else if (hazard != null)
            {
                Destroy(hazard);
                hazard = null;
            }

            Debug.Log(
                $"[Curb] Hitbox ready pos={pose} size={size} " +
                $"bounds={(hit != null ? hit.bounds.ToString() : "null")} " +
                $"minX={(hit != null ? hit.bounds.min.x.ToString("F2") : "?")} (want face≈{faceX:F2}) " +
                $"rb={rb?.bodyType} sim={rb?.simulated} colOn={hit?.enabled} trigger={hit?.isTrigger}");
        }

        private void EnsureParts()
        {
            shape = GetComponent<WorldShape2D>();
            if (shape == null)
            {
                shape = gameObject.AddComponent<WorldShape2D>();
            }
        }

        private void SubscribeShapeContacts()
        {
            if (subscribed || shape == null)
            {
                return;
            }

            shape.ContactEntered += OnShapeContact;
            subscribed = true;
        }

        private void UnsubscribeShapeContacts()
        {
            if (!subscribed || shape == null)
            {
                return;
            }

            shape.ContactEntered -= OnShapeContact;
            subscribed = false;
        }

        // --- This curb owns its solid box: report when the player box meets it ---

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!penalizePlayerContact || !placed || collision == null || collision.contactCount <= 0)
            {
                return;
            }

            ReportPlayerContact(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!penalizePlayerContact || !placed || collision == null || collision.contactCount <= 0)
            {
                return;
            }

            ReportPlayerContact(collision.collider);
        }

        private void OnShapeContact(Collider2D other, WorldShape2D source)
        {
            // Legacy WorldShape2D event path — same ownership rule as OnCollision*.
            ReportPlayerContact(other);
        }

        private void ReportPlayerContact(Collider2D other)
        {
            if (!penalizePlayerContact || other == null)
            {
                return;
            }

            // Prefer CarVehicle.IsPlayer so lead never self-fails against curb.
            CarVehicle vehicle = other.GetComponentInParent<CarVehicle>()
                ?? other.GetComponent<CarVehicle>();
            if (vehicle != null && !vehicle.IsPlayer)
            {
                return;
            }

            CarController car = other.GetComponentInParent<CarController>()
                ?? other.GetComponent<CarController>();
            if (car == null && vehicle == null)
            {
                return;
            }

            if (car != null)
            {
                PlayerHit?.Invoke(this, car);
            }

            // Hazard bus raise: player CarVehicle only (avoids double life loss).
        }

        private static Transform SanitizeParent(Transform parent)
        {
            if (parent == null)
            {
                return null;
            }

            Vector3 ls = parent.lossyScale;
            if (Mathf.Abs(ls.x - 1f) > 0.01f || Mathf.Abs(ls.y - 1f) > 0.01f)
            {
                Debug.LogWarning(
                    $"[Curb] Parent '{parent.name}' scaled {ls}; using scene root (meters stay meters).");
                return null;
            }

            return parent;
        }

        /// <summary>
        /// Bright face line at the hit edge (inner edge of strip) so collision matches paint.
        /// </summary>
        private void UpdateFaceLine()
        {
            if (!placed)
            {
                return;
            }

            if (faceLine == null)
            {
                Transform existing = transform.Find("CurbFaceLine");
                GameObject go = existing != null ? existing.gameObject : new GameObject("CurbFaceLine");
                if (existing == null)
                {
                    go.transform.SetParent(transform, false);
                }

                faceLine = go.GetComponent<LineRenderer>();
                if (faceLine == null)
                {
                    faceLine = go.AddComponent<LineRenderer>();
                }

                faceLine.useWorldSpace = true;
                faceLine.loop = false;
                faceLine.positionCount = 2;
                faceLine.numCapVertices = 2;
                faceLine.sortingOrder = 25;
                faceLine.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                faceLine.startColor = new Color(0.2f, 1f, 1f, 0.95f);
                faceLine.endColor = new Color(0.2f, 1f, 1f, 0.95f);
                faceLine.startWidth = 0.06f;
                faceLine.endWidth = 0.06f;
            }

            float y0 = laneOrigin.y - lengthMeters * 0.5f;
            float y1 = laneOrigin.y + lengthMeters * 0.5f;
            faceLine.SetPosition(0, new Vector3(faceX, y0, 0f));
            faceLine.SetPosition(1, new Vector3(faceX, y1, 0f));
            faceLine.enabled = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Face line (cyan) + strip (orange).
            float y0 = transform.position.y - lengthMeters * 0.5f;
            float y1 = transform.position.y + lengthMeters * 0.5f;
            float fx = Application.isPlaying && placed
                ? faceX
                : transform.position.x - thicknessMeters * 0.5f;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(fx, y0, 0f), new Vector3(fx, y1, 0f));
            Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.8f);
            Gizmos.DrawWireCube(
                transform.position,
                new Vector3(thicknessMeters, lengthMeters, 0.05f));
        }
#endif
    }
}
