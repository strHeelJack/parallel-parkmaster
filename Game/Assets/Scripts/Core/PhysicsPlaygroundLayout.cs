using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Legacy alias — use <see cref="MainGameLayout"/>.
    /// </summary>
    public static class PhysicsPlaygroundLayout
    {
        public const float Phi = MainGameLayout.Phi;
        public const float ReadyAngleDegrees = MainGameLayout.ReadyAngleDegrees;
        public static CarDefinition PlayerCarDefinition => CarDefinitionCatalog.PurpleCorollaSedan;
        public static CarDefinition LeadCarDefinition => CarDefinitionCatalog.LeadSedan;
        public static CarDefinition ParkingBayDefinition => MainGameLayout.ParkingBayDefinition;
        public static Vector3 PlayerReady =>
            MainGameLayout.PlayerReady(PlayerCarDefinition, LeadCarDefinition);
        public static Vector3 LeadReady => MainGameLayout.LeadReady;
        public static Vector3 ParkingBay => MainGameLayout.ParkingBay(LeadCarDefinition);
    }
}