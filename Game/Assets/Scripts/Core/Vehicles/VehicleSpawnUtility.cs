using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEngine;

// GameplayPhysics2D lives in parent namespace ExpertParkmaster.Core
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
                // Strip drive only — CarVehicle.ConfigureAsLead owns kinematic solid setup.
                StripDrivingComponents(instance);
            }

            return instance;
        }

        /// <summary>
        /// Removes drive/gallery components left on baked prefabs used as static showcases.
        /// Physics solid box is applied later by <see cref="CarVehicle.ConfigureAsLead"/>.
        /// </summary>
        public static void StripDrivingComponents(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            DestroyComponent(instance.GetComponent<CarController>());
            DestroyComponent(instance.GetComponent<PlayerHazardSensor>());
            DestroyComponent(instance.GetComponent<VehicleGalleryPicker>());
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

            // Controller may have been added after wheels Awake — force rebind + tire build.
            instance.GetComponent<CarWheelSet>()?.Rebuild();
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
            // RequireComponent auto-adds CarWheelSet + CarWheelVisualizer facade.
            if (root.GetComponent<CarWheelSet>() == null)
            {
                root.AddComponent<CarWheelSet>();
            }

            vehicle.ApplyDefinition(kind.CreateDefinition());
            root.GetComponent<CarWheelSet>()?.Rebuild();

            return root;
        }

        private static void EnsureDrivablePhysics(GameObject root)
        {
            // Minimal RB so CarController RequireComponent is satisfied at spawn.
            // Final solid box + Continuous Dynamic is owned by CarVehicle.ConfigureAsPlayer.
            Rigidbody2D body = root.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = root.AddComponent<Rigidbody2D>();
            }

            body.bodyType = RigidbodyType2D.Dynamic;
            body.simulated = true;
            body.gravityScale = 0f;
        }
    }
}