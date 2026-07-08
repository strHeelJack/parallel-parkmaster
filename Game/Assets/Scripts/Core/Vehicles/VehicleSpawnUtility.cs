using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Spawns vehicles from kind assets or linked prefabs — visible wiring in the Hierarchy.
    /// </summary>
    public static class VehicleSpawnUtility
    {
        public static GameObject Spawn(
            VehicleKindData kind,
            Transform parent,
            Vector3 worldPosition,
            float angleDegrees,
            bool drivable)
        {
            if (kind == null)
            {
                return null;
            }

            GameObject instance;
            if (kind.VehiclePrefab != null)
            {
                instance = Object.Instantiate(kind.VehiclePrefab, worldPosition, Quaternion.Euler(0f, 0f, angleDegrees), parent);
            }
            else
            {
                instance = BuildFromDefinition(kind, worldPosition, angleDegrees, drivable);
                if (parent != null)
                {
                    instance.transform.SetParent(parent, true);
                }
            }

            ApplyKind(instance, kind, drivable);

            if (!drivable)
            {
                StripDrivingComponents(instance);
            }

            return instance;
        }

        /// <summary>
        /// Removes drive/gallery components left on baked prefabs used as static showcases.
        /// </summary>
        public static void StripDrivingComponents(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            DestroyComponent(instance.GetComponent<CarController>());
            DestroyComponent(instance.GetComponent<Rigidbody2D>());
            DestroyComponent(instance.GetComponent<VehicleGalleryPicker>());

            if (instance.GetComponent<BoxCollider2D>() == null)
            {
                instance.AddComponent<BoxCollider2D>();
            }
        }

        private static void DestroyComponent(Component component)
        {
            if (component == null)
            {
                return;
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Object.DestroyImmediate(component);
                return;
            }
#endif
            Object.Destroy(component);
        }

        public static void ApplyKind(GameObject instance, VehicleKindData kind, bool drivable)
        {
            if (instance == null || kind == null)
            {
                return;
            }

            VehicleKindBinding binding = instance.GetComponent<VehicleKindBinding>();
            if (binding == null)
            {
                binding = instance.AddComponent<VehicleKindBinding>();
            }

            binding.Bind(kind);

            CarVehicle vehicle = instance.GetComponent<CarVehicle>();
            if (vehicle != null)
            {
                vehicle.ApplyDefinition(kind.CreateDefinition());
            }

            CarController controller = instance.GetComponent<CarController>();
            if (drivable)
            {
                if (controller == null)
                {
                    EnsureDrivablePhysics(instance);
                    controller = instance.AddComponent<CarController>();
                }

                controller.enabled = true;
            }
            else if (controller != null)
            {
                controller.enabled = false;
            }

            // Controller may have been added after visualizer Awake — force rebind + tire build.
            instance.GetComponent<CarWheelVisualizer>()?.Rebuild();
        }

        private static GameObject BuildFromDefinition(
            VehicleKindData kind,
            Vector3 worldPosition,
            float angleDegrees,
            bool drivable)
        {
            var root = new GameObject(kind.DisplayName.Replace(" ", "_"));
            root.transform.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f, 0f, angleDegrees));

            root.AddComponent<SpriteRenderer>().sortingOrder = 1;
            root.AddComponent<BoxCollider2D>();

            // Order matters: controller must exist before visualizer Awake caches it.
            if (drivable)
            {
                EnsureDrivablePhysics(root);
                root.AddComponent<CarController>();
            }

            var vehicle = root.AddComponent<CarVehicle>();
            // RequireComponent may auto-add CarWheelVisualizer; ensure one is present after controller.
            if (root.GetComponent<CarWheelVisualizer>() == null)
            {
                root.AddComponent<CarWheelVisualizer>();
            }

            vehicle.ApplyDefinition(kind.CreateDefinition());
            root.GetComponent<CarWheelVisualizer>()?.Rebuild();

            return root;
        }

        private static void EnsureDrivablePhysics(GameObject root)
        {
            Rigidbody2D body = root.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = root.AddComponent<Rigidbody2D>();
            }

            // Prefabs / gallery copies must never stay Static or Kinematic.
            body.bodyType = RigidbodyType2D.Dynamic;
            body.simulated = true;
            body.gravityScale = 0f;
            body.angularDamping = 3f;
            body.linearDamping = 1.2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.constraints = RigidbodyConstraints2D.None;
            body.WakeUp();
        }
    }
}