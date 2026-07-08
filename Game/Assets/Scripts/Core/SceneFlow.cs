namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Scene names and hierarchy roots — match these in the Hierarchy so Unity tools stay predictable.
    /// </summary>
    public static class SceneFlow
    {
        public const string TitleScene = "TitleScreen";
        public const string VehicleSelectScene = "VehicleSelect";
        public const string MainGameScene = "MainGame";

        public const int StartingLives = 3;

        // Shared roots
        public const string EnvironmentRoot = "Environment";
        public const string GameplayRoot = "Gameplay";
        public const string SystemsRoot = "Systems";
        public const string UxRoot = "UX";

        // Title
        public const string TitleUxRoot = "UX_TitleScreen";

        // Character select
        public const string CharacterSelectUxRoot = "UX_CharacterSelect";
        public const string CharacterSelectSlots = "CarSlots";
        public const string CharacterSelectDock = "SelectedCarDock";

        // Main game
        public const string MainGameCarsRoot = "Cars";
        public const string PlayerCarName = "PlayerCar";
        public const string LeadCarName = "LeadCar";
        public const string ParkingTargetName = "ParkingTarget";
        public const string MainGameHudRoot = "UX_MainGameHud";
    }
}