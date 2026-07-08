using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using UnityEditor;
using UnityEngine;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Bakes VehicleKindData ScriptableObject assets and the master catalog for Inspector editing.
    /// </summary>
    public static class VehicleCatalogEditor
    {
        private const string PlayableFolder = "Assets/Data/Vehicles/Playable";
        private const string ParkedFolder = "Assets/Data/Vehicles/Parked";
        private const string CatalogPath = "Assets/Resources/VehicleCatalog.asset";
        private const string PrefabFolder = "Assets/Prefabs/Vehicles";

        [MenuItem("ParkMaster/Dev/Bake Vehicle Catalog", false, 20)]
        public static void BakeCatalog()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Vehicles");
            EnsureFolder("Assets/Data/Vehicles", "Playable");
            EnsureFolder("Assets/Data/Vehicles", "Parked");
            EnsureFolder("Assets", "Resources");

            var interceptor = BakePlayable<InterceptorPurpleKind>(
                "InterceptorPurple.asset",
                PlayerVehicleCatalog.DefaultId,
                CarDefinitionCatalog.PurpleCorollaSedan);

            var enforcer = BakePlayable<EnforcerYellowKind>(
                "EnforcerYellow.asset",
                "enforcer_yellow",
                CarDefinitionCatalog.LeadSedan);

            var pursuit = BakePlayable<PursuitRedKind>(
                "PursuitRed.asset",
                "pursuit_red",
                CarDefinitionCatalog.GetSpyHunter(
                    CarPixelArchetype.Pursuit,
                    CarPaletteId.SpyHunterRed,
                    "Red Pursuit"));

            var roadster = BakePlayable<RoadsterCyanKind>(
                "RoadsterCyan.asset",
                "roadster_cyan",
                CarDefinitionCatalog.GetSpyHunter(
                    CarPixelArchetype.Roadster,
                    CarPaletteId.SpyHunterCyan,
                    "Cyan Roadster"));

            var limo = BakeParked<LimousinePurpleKind>(
                "LimousinePurple.asset",
                "limousine_purple",
                CarDefinitionCatalog.PurpleLimousine);

            var semiBadass = BakeParked<SemiBadassKind>(
                "SemiBadass.asset",
                "semi_badass",
                CarDefinitionCatalog.SpyHunterSemi);

            var semiGrey = BakeParked<SemiGreyOrangeKind>(
                "SemiGreyOrange.asset",
                "semi_grey_orange",
                CarDefinitionCatalog.RegularSuperTruck);

            var catalog = AssetDatabase.LoadAssetAtPath<VehicleCatalogData>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<VehicleCatalogData>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.EditorSetKinds(
                new PlayableVehicleKindData[] { interceptor, enforcer, pursuit, roadster },
                new ParkedVehicleKindData[] { limo, semiBadass, semiGrey });

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ParkMaster] Vehicle catalog baked at {CatalogPath}");
        }

        private static T BakePlayable<T>(string fileName, string id, CarDefinition definition)
            where T : PlayableVehicleKindData
        {
            string path = $"{PlayableFolder}/{fileName}";
            T asset = LoadOrCreate<T>(path);
            GameObject prefab = LoadPrefab(id);
            asset.EditorConfigure(id, definition.DisplayName, definition, prefab);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static T BakeParked<T>(string fileName, string id, CarDefinition definition)
            where T : ParkedVehicleKindData
        {
            string path = $"{ParkedFolder}/{fileName}";
            T asset = LoadOrCreate<T>(path);
            GameObject prefab = LoadPrefab(id);
            asset.EditorConfigure(id, definition.DisplayName, definition, prefab);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static GameObject LoadPrefab(string vehicleId)
        {
            string path = $"{PrefabFolder}/{vehicleId}.prefab";
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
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