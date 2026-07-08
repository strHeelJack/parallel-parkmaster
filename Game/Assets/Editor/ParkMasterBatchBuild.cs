using UnityEditor;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Headless scene rebuild for CI / command-line Unity runs.
    /// </summary>
    public static class ParkMasterBatchBuild
    {
        public static void RebuildAllScenes()
        {
            MainGameSceneBuilder.BuildScene();
            ParkMasterSceneRegistry.RegisterMainGame();
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }
    }
}