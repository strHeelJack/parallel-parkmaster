using System;
using System.Collections.Generic;
using ExpertParkmaster.Game;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// One car object: body graphics + solid collision box + role (player or lead).
    /// Wheels are child systems; drive is <see cref="CarController"/> on the same GameObject (player only).
    ///
    /// Collision ownership:
    /// - This class creates/sizes the solid <see cref="BoxCollider2D"/>.
    /// - Player: Dynamic RB; OnCollision + drive Cast report hazards.
    /// - Lead: Kinematic solid RB + "crash" label.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CarWheelSet))]
    [RequireComponent(typeof(CarWheelVisualizer))]
    public class CarVehicle : MonoBehaviour
    {
        [SerializeField] private CarDefinition definition = new CarDefinition();

        private SpriteRenderer spriteRenderer;
        private BoxCollider2D boxCollider;
        private Rigidbody2D body;
        private CarWheelSet wheelSet;
        private bool isPlayer;
        private readonly Dictionary<EntityId, float> hazardLatch = new Dictionary<EntityId, float>();
        private readonly List<EntityId> hazardLatchKeys = new List<EntityId>(4);
        private const float HazardRearmSeconds = 0.4f;

        /// <summary>True when this is the student car (Dynamic). False = parked lead.</summary>
        public bool IsPlayer => isPlayer;

        public CarDefinition Definition => definition;
        public CarArchetype Archetype => definition != null ? definition.Archetype : CarArchetype.Sedan;
        public CarSpriteProfile SpriteProfile => CarSpriteProfile.FromDefinition(definition);
        public CarWheelAxleLayout AxleLayout => definition != null
            ? definition.AxleLayout
            : CarWheelAxleLayout.FromDefinition(CarDefinitionCatalog.PlayerSedan);

        /// <summary>The solid body hitbox this car owns (never a trigger).</summary>
        public BoxCollider2D BodyCollider => boxCollider;

        /// <summary>Fired when the player car's solid box hits curb / lead crash solids. Arg = hazard label.</summary>
        public event Action<CarVehicle, string> SolidHazardHit;

        /// <summary>Apply body art + collider size from definition (graphics + hitbox stay matched).</summary>
        public void ApplyDefinition(CarDefinition def, bool refreshCollider = true)
        {
            definition = def != null ? def.Clone() : CarDefinitionCatalog.Get(CarArchetype.Sedan);
            EnsureComponents();
            spriteRenderer.sprite = CompassSquareSprites.CreateCarBody(definition);

            if (refreshCollider)
            {
                // Collider size comes from opaque sprite bounds (same meters as paint).
                SyncColliderToDefinition();
            }

            wheelSet ??= GetComponent<CarWheelSet>() ?? gameObject.AddComponent<CarWheelSet>();
            wheelSet.Rebuild();
            if (TryGetComponent(out CarWheelVisualizer visualizer))
            {
                visualizer.Rebuild();
            }
        }

        /// <summary>
        /// Player role: Dynamic solid box. Call after spawn + definition applied.
        /// </summary>
        public void ConfigureAsPlayer()
        {
            isPlayer = true;
            EnsureComponents();
            SyncColliderToDefinition();

            Vector2 size = boxCollider != null ? boxCollider.size : new Vector2(1.6f, 4f);
            body = GameplayPhysics2D.EnsureDynamicPlayer(gameObject, size);
            boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null)
            {
                boxCollider.isTrigger = false;
                boxCollider.enabled = true;
            }

            Debug.Log(
                $"[Car] Player solid box size={boxCollider?.size} body={body?.bodyType} " +
                $"sim={body?.simulated} pos={transform.position}");
        }

        /// <summary>
        /// Lead / obstacle role: Kinematic solid box + crash hazard label.
        /// </summary>
        public void ConfigureAsLead()
        {
            isPlayer = false;
            EnsureComponents();
            SyncColliderToDefinition();

            Vector2 size = boxCollider != null
                ? boxCollider.size
                : new Vector2(
                    definition != null ? definition.WorldWidth : 1.8f,
                    definition != null ? definition.WorldLength : 4.5f);

            body = GameplayPhysics2D.EnsureKinematicSolid(gameObject, size, transform.position);
            boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null)
            {
                boxCollider.isTrigger = false;
                boxCollider.enabled = true;
            }

            // Label only — this car owns the solid box; sensor/session use the label.
            ParkingHazard hazard = GetComponent<ParkingHazard>();
            if (hazard == null)
            {
                hazard = gameObject.AddComponent<ParkingHazard>();
            }

            hazard.Configure("crash");

            Debug.Log(
                $"[Car] Lead solid box size={boxCollider?.size} body={body?.bodyType} " +
                $"sim={body?.simulated} pos={transform.position}");
        }

        /// <summary>Teleport without fighting the owned rigidbody pose.</summary>
        public void ResetPose(Vector3 worldPosition, float angleDegrees)
        {
            transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f, 0f, angleDegrees));
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (body != null)
            {
                body.position = worldPosition;
                body.rotation = angleDegrees;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.WakeUp();
            }
        }

        /// <summary>
        /// Drive Cast stopped against a solid — treat as contact so we still fail
        /// even when the bicycle model never deep-penetrates (no OnCollision).
        /// </summary>
        public void NotifyBlockedBySolid(Collider2D other)
        {
            if (!isPlayer || other == null)
            {
                return;
            }

            TryReportHazardFromCollider(other);
        }

        private void Awake()
        {
            EnsureComponents();
            if (spriteRenderer.sprite == null && definition != null)
            {
                ApplyDefinition(definition, false);
            }
        }

        private void FixedUpdate()
        {
            if (!isPlayer || hazardLatch.Count == 0)
            {
                return;
            }

            float step = Time.fixedDeltaTime;
            hazardLatchKeys.Clear();
            foreach (KeyValuePair<EntityId, float> pair in hazardLatch)
            {
                hazardLatchKeys.Add(pair.Key);
            }

            for (int i = 0; i < hazardLatchKeys.Count; i++)
            {
                EntityId key = hazardLatchKeys[i];
                float remaining = hazardLatch[key] - step;
                if (remaining <= 0f)
                {
                    hazardLatch.Remove(key);
                }
                else
                {
                    hazardLatch[key] = remaining;
                }
            }
        }

        // --- Unity solid contact (Dynamic player vs Kinematic lead/curb) ---

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!isPlayer || collision == null || collision.contactCount <= 0)
            {
                return;
            }

            TryReportHazardFromCollider(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            // Stay covers scraping along a solid after enter was consumed by cooldown on another object.
            if (!isPlayer || collision == null || collision.contactCount <= 0)
            {
                return;
            }

            TryReportHazardFromCollider(collision.collider);
        }

        /// <summary>Map a solid collider to curb / crash and raise event + session fail.</summary>
        private void TryReportHazardFromCollider(Collider2D other)
        {
            if (other == null || other.isTrigger)
            {
                return;
            }

            EntityId key = HazardBodyKey(other);
            if (hazardLatch.ContainsKey(key))
            {
                // Still against the same car or curb. One bang per hit.
                hazardLatch[key] = HazardRearmSeconds;
                return;
            }

            string label = ResolveHazardLabel(other);
            if (string.IsNullOrEmpty(label))
            {
                return;
            }

            hazardLatch[key] = HazardRearmSeconds;
            Debug.Log($"[Car] Solid contact → '{label}' vs {other.name}");
            SolidHazardHit?.Invoke(this, label);

            // Event object path: bus → FailFlow → Lives → fail screen.
            GameplayBus.Ensure().RaiseHazard(label);
        }

        /// <summary>One lead car or one curb, even when several boxes touch.</summary>
        private static EntityId HazardBodyKey(Collider2D other)
        {
            CarVehicle car = other.GetComponentInParent<CarVehicle>();
            if (car != null)
            {
                return car.GetEntityId();
            }

            Curb curb = other.GetComponentInParent<Curb>();
            if (curb != null)
            {
                return curb.GetEntityId();
            }

            if (other.attachedRigidbody != null)
            {
                return other.attachedRigidbody.GetEntityId();
            }

            return other.transform.root.GetEntityId();
        }

        /// <summary>
        /// Hazard labels only for real gameplay solids:
        /// Curb component → "curb"; lead ParkingHazard crash → "crash".
        /// Never Floor paint props.
        /// </summary>
        private static string ResolveHazardLabel(Collider2D other)
        {
            if (other == null)
            {
                return null;
            }

            Curb curb = other.GetComponent<Curb>() ?? other.GetComponentInParent<Curb>();
            if (curb != null)
            {
                return Curb.FailLabel;
            }

            ParkingHazard hazard = other.GetComponent<ParkingHazard>()
                ?? other.GetComponentInParent<ParkingHazard>();
            if (hazard == null)
            {
                return null;
            }

            // Paint floor props used to be labeled curb — ignore anything without a real car/curb owner.
            if (hazard.GetComponent<Curb>() != null)
            {
                return Curb.FailLabel;
            }

            if (hazard.GetComponent<CarVehicle>() != null)
            {
                string h = hazard.HazardLabel ?? "crash";
                return string.IsNullOrEmpty(h) ? "crash" : h;
            }

            return null;
        }

        private void SyncColliderToDefinition()
        {
            EnsureComponents();
            if (boxCollider == null)
            {
                boxCollider = gameObject.AddComponent<BoxCollider2D>();
            }

            if (definition == null)
            {
                return;
            }

            CarSpriteMetrics metrics = CompassSquareSprites.GetMetrics(definition);
            // Prefer sprite metrics; fall back to definition world size.
            Vector2 size = metrics.Size.sqrMagnitude >= GameplayPhysics2D.MinColliderArea
                ? metrics.Size
                : new Vector2(definition.WorldWidth, definition.WorldLength);

            boxCollider.size = size;
            boxCollider.offset = metrics.Offset;
            boxCollider.isTrigger = false;
            boxCollider.enabled = true;
        }

        private void EnsureComponents()
        {
            spriteRenderer ??= GetComponent<SpriteRenderer>();
            boxCollider ??= GetComponent<BoxCollider2D>();
            body ??= GetComponent<Rigidbody2D>();
            wheelSet ??= GetComponent<CarWheelSet>();
            if (wheelSet == null)
            {
                wheelSet = gameObject.AddComponent<CarWheelSet>();
            }

            if (GetComponent<CarWheelVisualizer>() == null)
            {
                gameObject.AddComponent<CarWheelVisualizer>();
            }
        }
    }
}
