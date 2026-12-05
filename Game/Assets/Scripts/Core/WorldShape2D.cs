using System;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// One reusable body for 2D park objects: <b>authoritative size (meters)</b>,
    /// visual edges, collision bounds, optional kinematic/dynamic body, and contact events.
    ///
    /// Use for curb, lead props, bays, cones, walls — anything that should keep
    /// "what you see" and "what you hit" in sync from one class.
    ///
    /// Cars still use <see cref="CarVehicle"/> for archetype art; they can adopt this later
    /// or call <see cref="ApplyWorldSize"/> / <see cref="SyncColliderToWorldSize"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Transform))]
    public class WorldShape2D : MonoBehaviour
    {
        public enum BodyMode
        {
            /// <summary>Collider only (static environment).</summary>
            ColliderOnly = 0,
            /// <summary>Kinematic Rigidbody2D — best for MovePosition player contacts.</summary>
            Kinematic = 1,
            /// <summary>Dynamic Rigidbody2D — rare for props.</summary>
            Dynamic = 2,
        }

        public enum ContactMode
        {
            Solid = 0,
            Trigger = 1,
        }

        [Header("Authoritative size (1 unit = 1 meter)")]
        [SerializeField] private Vector2 worldSize = new Vector2(1f, 1f);
        [SerializeField] private Vector2 worldOffset = Vector2.zero;

        [Header("Collision")]
        [SerializeField] private ContactMode contactMode = ContactMode.Solid;
        [SerializeField] private BodyMode bodyMode = BodyMode.Kinematic;
        [SerializeField] private bool continuousCollision = true;

        [Header("Visual (optional)")]
        [SerializeField] private bool syncVisualToSize = true;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private bool useChildVisual;
        [SerializeField] private string visualChildName = "Visual";
        [SerializeField] private int sortingOrder;

        [Header("Optional gameplay tag")]
        [Tooltip("If set, ensures a ParkingHazard with this label (curb / crash / wall).")]
        [SerializeField] private string hazardLabel = string.Empty;

        private BoxCollider2D box;
        private Rigidbody2D body;

        /// <summary>World-space AABB (meters), matches collider.</summary>
        public Bounds WorldBounds
        {
            get
            {
                EnsureCollider();
                return box != null ? box.bounds : new Bounds(transform.position, worldSize);
            }
        }

        public Vector2 WorldSize
        {
            get => worldSize;
            set
            {
                worldSize = new Vector2(Mathf.Max(0.01f, value.x), Mathf.Max(0.01f, value.y));
                ApplyAll();
            }
        }

        public Vector2 WorldOffset
        {
            get => worldOffset;
            set
            {
                worldOffset = value;
                ApplyAll();
            }
        }

        public BoxCollider2D Box => box;
        public Rigidbody2D Body => body;
        public SpriteRenderer Visual => visual;
        public string HazardLabel => hazardLabel;

        /// <summary>Fired when another collider contacts this shape (collision or trigger).</summary>
        public event Action<Collider2D, WorldShape2D> ContactEntered;

        /// <summary>Fired when contact ends.</summary>
        public event Action<Collider2D, WorldShape2D> ContactExited;

        /// <summary>Factory: empty GO with WorldShape2D under parent.</summary>
        public static WorldShape2D Create(
            string name,
            Transform parent,
            Vector3 worldPosition,
            Vector2 sizeMeters,
            ContactMode contact = ContactMode.Solid,
            BodyMode bodyKind = BodyMode.Kinematic)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.position = worldPosition;
            go.transform.localScale = Vector3.one;

            var shape = go.AddComponent<WorldShape2D>();
            shape.contactMode = contact;
            shape.bodyMode = bodyKind;
            shape.WorldSize = sizeMeters;
            return shape;
        }

        private void Awake()
        {
            ApplyAll();
        }

        private void OnValidate()
        {
            worldSize.x = Mathf.Max(0.01f, worldSize.x);
            worldSize.y = Mathf.Max(0.01f, worldSize.y);
            if (Application.isPlaying)
            {
                ApplyAll();
            }
        }

        /// <summary>Set size + offset and push to collider / visual / body / hazard.</summary>
        public void Configure(
            Vector2 sizeMeters,
            Vector2 offsetMeters = default,
            ContactMode contact = ContactMode.Solid,
            BodyMode bodyKind = BodyMode.Kinematic,
            string hazard = null)
        {
            worldSize = new Vector2(Mathf.Max(0.01f, sizeMeters.x), Mathf.Max(0.01f, sizeMeters.y));
            worldOffset = offsetMeters;
            contactMode = contact;
            bodyMode = bodyKind;
            if (hazard != null)
            {
                hazardLabel = hazard;
            }

            ApplyAll();
        }

        public void SetSprite(Sprite sprite, Color? tint = null, int? order = null)
        {
            EnsureVisual();
            if (visual == null)
            {
                return;
            }

            visual.sprite = sprite;
            if (tint.HasValue)
            {
                visual.color = tint.Value;
            }

            if (order.HasValue)
            {
                sortingOrder = order.Value;
                visual.sortingOrder = sortingOrder;
            }

            if (syncVisualToSize)
            {
                SyncVisualScaleToWorldSize();
            }
        }

        public void SetSolidColor(Color color, int? order = null)
        {
            Sprite solid = CompassSquareSprites.CreateSolid(color, 8);
            SetSprite(solid, color, order);
            if (visual != null)
            {
                visual.drawMode = SpriteDrawMode.Sliced;
                visual.size = worldSize;
                visual.transform.localScale = Vector3.one;
            }
        }

        /// <summary>Push worldSize/offset into BoxCollider2D (scale stays 1 on this transform).</summary>
        public void SyncColliderToWorldSize()
        {
            EnsureCollider();
            transform.localScale = Vector3.one;
            box.size = worldSize;
            box.offset = worldOffset;
            box.isTrigger = contactMode == ContactMode.Trigger;
        }

        public void ApplyAll()
        {
            EnsureCollider();
            SyncColliderToWorldSize();
            EnsureBody();
            if (syncVisualToSize && visual != null)
            {
                SyncVisualScaleToWorldSize();
            }

            EnsureHazard();
        }

        /// <summary>True if another world AABB overlaps this shape (optional pad in meters).</summary>
        public bool Overlaps(Bounds other, float padMeters = 0f)
        {
            Bounds self = WorldBounds;
            if (padMeters > 0f)
            {
                self.Expand(padMeters * 2f);
            }

            return self.Intersects(other);
        }

        public bool Overlaps(WorldShape2D other, float padMeters = 0f)
        {
            return other != null && Overlaps(other.WorldBounds, padMeters);
        }

        private void EnsureCollider()
        {
            box = GetComponent<BoxCollider2D>();
            if (box == null)
            {
                box = gameObject.AddComponent<BoxCollider2D>();
            }
        }

        private void EnsureBody()
        {
            body = GetComponent<Rigidbody2D>();
            if (bodyMode == BodyMode.ColliderOnly)
            {
                // Never Destroy() a Rigidbody2D mid-setup — deferred destroy races with callers
                // that re-add/configure a body the same frame (curb solid hitbox went missing).
                // Disable simulation instead so static colliders stay valid.
                if (body != null)
                {
                    body.simulated = false;
                    body = null;
                }

                return;
            }

            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
            }

            body.bodyType = bodyMode == BodyMode.Dynamic
                ? RigidbodyType2D.Dynamic
                : RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;
            if (bodyMode == BodyMode.Kinematic)
            {
                // Do not FreezePosition by default — Freezing position prevents transform
                // writes from moving the simulation pose (curb looked correct via world-space
                // face line while the hitbox stayed at the spawn pose / lot center).
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
                body.position = transform.position;
                body.rotation = transform.eulerAngles.z;
            }

            body.collisionDetectionMode = continuousCollision
                ? CollisionDetectionMode2D.Continuous
                : CollisionDetectionMode2D.Discrete;
        }

        private void EnsureVisual()
        {
            if (visual != null)
            {
                return;
            }

            if (useChildVisual)
            {
                Transform child = transform.Find(visualChildName);
                if (child == null)
                {
                    var go = new GameObject(visualChildName);
                    go.transform.SetParent(transform, false);
                    child = go.transform;
                }

                visual = child.GetComponent<SpriteRenderer>();
                if (visual == null)
                {
                    visual = child.gameObject.AddComponent<SpriteRenderer>();
                }
            }
            else
            {
                visual = GetComponent<SpriteRenderer>();
                if (visual == null)
                {
                    visual = gameObject.AddComponent<SpriteRenderer>();
                }
            }

            visual.sortingOrder = sortingOrder;
        }

        private void SyncVisualScaleToWorldSize()
        {
            EnsureVisual();
            if (visual == null)
            {
                return;
            }

            // Prefer sliced size when we have a solid/simple sprite (keeps transform scale = 1).
            if (visual.drawMode == SpriteDrawMode.Sliced || visual.drawMode == SpriteDrawMode.Tiled)
            {
                visual.size = worldSize;
                visual.transform.localScale = Vector3.one;
                visual.transform.localPosition = new Vector3(worldOffset.x, worldOffset.y, 0f);
                return;
            }

            if (visual.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = visual.sprite.bounds.size;
            if (spriteSize.x < 0.001f || spriteSize.y < 0.001f)
            {
                return;
            }

            // Scale visual only (child preferred) so root collider size stays in meters.
            Transform visT = visual.transform;
            if (visT == transform)
            {
                // Root visual + root collider: use sliced when possible to avoid non-1 scale.
                visual.drawMode = SpriteDrawMode.Simple;
                // Collider is still worldSize; sprite may not match pixel-perfect — prefer child visual.
            }

            visT.localPosition = new Vector3(worldOffset.x, worldOffset.y, 0f);
            visT.localScale = new Vector3(
                worldSize.x / spriteSize.x,
                worldSize.y / spriteSize.y,
                1f);
        }

        private void EnsureHazard()
        {
            if (string.IsNullOrEmpty(hazardLabel))
            {
                return;
            }

            var hazard = GetComponent<Training.ParkingHazard>();
            if (hazard == null)
            {
                hazard = gameObject.AddComponent<Training.ParkingHazard>();
            }

            hazard.Configure(hazardLabel);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider != null)
            {
                ContactEntered?.Invoke(collision.collider, this);
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider != null)
            {
                ContactExited?.Invoke(collision.collider, this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null)
            {
                ContactEntered?.Invoke(other, this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null)
            {
                ContactExited?.Invoke(other, this);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = contactMode == ContactMode.Trigger
                ? new Color(0.2f, 1f, 0.4f, 0.35f)
                : new Color(1f, 0.5f, 0.1f, 0.35f);
            Vector3 center = transform.position + (Vector3)worldOffset;
            Gizmos.DrawWireCube(center, new Vector3(worldSize.x, worldSize.y, 0.05f));
        }
#endif
    }
}
