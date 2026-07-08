using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.UI;
using UnityEditor;
using UnityEngine;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Saves each vehicle definition as its own prefab under Assets/Prefabs/Vehicles/.
    /// </summary>
    public static class CarPrefabBaker
    {
        private const string PrefabFolder = "Assets/Prefabs/Vehicles";

        [MenuItem("ParkMaster/Dev/Bake Vehicle Prefabs", false, 40)]
        public static void BakeAll()
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Vehicles");

            Bake(PlayerVehicleCatalog.DefaultId, true);
            foreach (string id in PlayerVehicleCatalog.PlayableIds)
            {
                Bake(id, true);
            }

            foreach (string id in PlayerVehicleCatalog.ObstacleOnlyIds)
            {
                Bake(id, false);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ParkMaster] Vehicle prefabs saved under {PrefabFolder}/");
        }

        private static void Bake(string vehicleId, bool drivable)
        {
            CarDefinition definition = PlayerVehicleCatalog.Get(vehicleId);
            definition.IsDrivable = drivable;

            var root = new GameObject(definition.DisplayName.Replace(" ", "_"));
            var vehicle = root.AddComponent<CarVehicle>();
            vehicle.ApplyDefinition(definition);

            if (drivable)
            {
                var body = root.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.simulated = true;
                body.gravityScale = 0f;
                body.angularDamping = 3f;
                body.linearDamping = 1.2f;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                root.AddComponent<CarController>();
            }
            else
            {
                root.AddComponent<BoxCollider2D>();
            }

            if (drivable)
            {
                root.AddComponent<VehicleGalleryPicker>().Configure(vehicleId, true);
            }

            VehicleKindData kind = VehicleCatalog.GetAny(vehicleId);
            if (kind != null)
            {
                root.AddComponent<VehicleKindBinding>().Bind(kind);
            }

            string path = $"{PrefabFolder}/{vehicleId}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}