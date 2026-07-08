using UnityEditor;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Rebuilds the main game scene when engine code changes.
    /// </summary>
    [InitializeOnLoad]
    public static class MainGameSceneAutoRefresh
    {
        private const string VersionKey = "ParkMaster_MainGame_SceneVersion";
        private const int CurrentVersion = 35;

        [MenuItem("ParkMaster/Force Rebuild All Scenes", false, 50)]
        public static void ForceRebuildAllScenes()
        {
            EditorPrefs.SetInt(VersionKey, CurrentVersion - 1);
            TryRefresh();
        }

        [MenuItem("ParkMaster/Dev/Save All Cars As Prefabs", false, 51)]
        public static void BakeVehiclePrefabsMenu()
        {
            CarPrefabBaker.BakeAll();
        }

        static MainGameSceneAutoRefresh()
        {
            EditorApplication.delayCall += TryRefresh;
        }

        private static void TryRefresh()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += TryRefresh;
                return;
            }

            if (EditorPrefs.GetInt(VersionKey, 0) >= CurrentVersion)
            {
                return;
            }

            EditorPrefs.SetInt(VersionKey, CurrentVersion);
            TitleSceneBuilder.BuildScene();
            MainGameSceneBuilder.BuildScene();
            VehicleSelectSceneBuilder.BuildScene();
            CarPrefabBaker.BakeAll();
            UnityEngine.Debug.Log("[ParkMaster] Title, vehicle select, parking scenes refreshed (v" + CurrentVersion + ").");
        }
    }
}