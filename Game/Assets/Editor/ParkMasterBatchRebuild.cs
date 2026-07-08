using UnityEditor;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Batch-mode entry: Unity.exe -batchmode -quit -executeMethod ExpertParkmaster.EditorTools.ParkMasterBatchRebuild.RebuildAll
    /// </summary>
    public static class ParkMasterBatchRebuild
    {
        public static void RebuildAll()
        {
            TitleSceneBuilder.BuildScene();
            MainGameSceneBuilder.BuildScene();
            VehicleSelectSceneBuilder.BuildScene();
            EditorPrefs.SetInt("ParkMaster_MainGame_SceneVersion", 34);
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log("[ParkMaster] Batch rebuild complete — Title, VehicleSelect, MainGame.");
        }
    }
}