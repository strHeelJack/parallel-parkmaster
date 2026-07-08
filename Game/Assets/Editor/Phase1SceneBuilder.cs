namespace ExpertParkmaster.EditorTools
{
    /// <summary>Legacy alias — vehicle select replaced the old Phase 1 gallery scene.</summary>
    public static class Phase1SceneBuilder
    {
        public const string ScenePath = VehicleSelectSceneBuilder.ScenePath;

        [UnityEditor.MenuItem("ParkMaster/Dev/Vehicle Gallery (legacy alias)")]
        public static void BuildScene() => VehicleSelectSceneBuilder.BuildScene();
    }
}