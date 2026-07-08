using ExpertParkmaster.Core;
using UnityEditor;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Build settings — main game only until bonus/truck content ships.
    /// </summary>
    public static class ParkMasterSceneRegistry
    {
        public const string TitleScreen = TitleSceneBuilder.ScenePath;
        public const string VehicleSelect = VehicleSelectSceneBuilder.ScenePath;
        public const string MainGame = MainGameSceneBuilder.ScenePath;

        public const string TitleSceneName = SceneFlow.TitleScene;
        public const string VehicleSelectSceneName = SceneFlow.VehicleSelectScene;
        public const string MainGameSceneName = SceneFlow.MainGameScene;

        // Dev-only scenes (not in player build)
        public const string BackgroundGallery = "Assets/Scenes/BackgroundGallery.unity";

        public static void RegisterPlayerFlow()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TitleScreen, true),
                new EditorBuildSettingsScene(VehicleSelect, true),
                new EditorBuildSettingsScene(MainGame, true),
            };

            PlayModeStartScene.Apply();
        }

        public static void RegisterMainGame()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainGame, true),
            };
        }

        /// <summary>Dev builders call this — player build stays main game only.</summary>
        public static void RegisterAll() => RegisterPlayerFlow();
    }
}