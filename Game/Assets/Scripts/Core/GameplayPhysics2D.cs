using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Single place for 2D parking physics conventions.
    ///
    /// Rules (Unity 2D + kinematic bicycle trainer):
    /// <list type="bullet">
    /// <item>Player: Dynamic, Continuous, never trigger collider, never FreezeAll.</item>
    /// <item>Lead / curb: Kinematic solid (or static collider), FreezeRotation only.</item>
    /// <item>Finish bay: trigger + kinematic body (no solid block).</item>
    /// <item>Do not Destroy Rigidbody2D mid-frame — toggle simulated instead.</item>
    /// </list>
    /// </summary>
    public static class GameplayPhysics2D
    {
        public const float MinColliderArea = 0.05f;

        public static void BootstrapProject()
        {
            // Pose writes (spawn / curb place) must match simulation immediately.
            Physics2D.autoSyncTransforms = true;
        }

        public static Rigidbody2D EnsureDynamicPlayer(GameObject go, Vector2? colliderSize = null)
        {
            if (go == null)
            {
                return null;
            }

            Rigidbody2D body = go.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = go.AddComponent<Rigidbody2D>();
            }

            body.bodyType = RigidbodyType2D.Dynamic;
            body.simulated = true;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.None;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;
            body.WakeUp();

            BoxCollider2D box = EnsureSolidBox(go, colliderSize);
            if (box != null)
            {
                box.isTrigger = false;
                box.enabled = true;
            }

            return body;
        }

        public static Rigidbody2D EnsureKinematicSolid(
            GameObject go,
            Vector2? colliderSize = null,
            Vector3? worldPose = null)
        {
            if (go == null)
            {
                return null;
            }

            if (worldPose.HasValue)
            {
                go.transform.position = worldPose.Value;
            }

            Rigidbody2D body = go.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = go.AddComponent<Rigidbody2D>();
            }

            body.bodyType = RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = go.transform.position;
            body.rotation = go.transform.eulerAngles.z;

            BoxCollider2D box = EnsureSolidBox(go, colliderSize);
            if (box != null)
            {
                box.isTrigger = false;
                box.enabled = true;
            }

            Physics2D.SyncTransforms();
            return body;
        }

        public static BoxCollider2D EnsureSolidBox(GameObject go, Vector2? size = null)
        {
            if (go == null)
            {
                return null;
            }

            // Prefer a single solid box — disable extras so Distance/GetComponent stay sane.
            BoxCollider2D[] boxes = go.GetComponents<BoxCollider2D>();
            BoxCollider2D primary = boxes.Length > 0 ? boxes[0] : go.AddComponent<BoxCollider2D>();
            for (int i = 1; i < boxes.Length; i++)
            {
                if (boxes[i] != null)
                {
                    boxes[i].enabled = false;
                }
            }

            primary.enabled = true;
            primary.isTrigger = false;
            if (size.HasValue && size.Value.sqrMagnitude >= MinColliderArea)
            {
                primary.size = size.Value;
                primary.offset = Vector2.zero;
            }
            else if (primary.size.sqrMagnitude < MinColliderArea)
            {
                primary.size = new Vector2(1.6f, 4f);
                primary.offset = Vector2.zero;
            }

            return primary;
        }

        public static Collider2D FirstEnabledSolid(GameObject go)
        {
            if (go == null)
            {
                return null;
            }

            Collider2D[] cols = go.GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled && !cols[i].isTrigger)
                {
                    return cols[i];
                }
            }

            return null;
        }
    }
}
