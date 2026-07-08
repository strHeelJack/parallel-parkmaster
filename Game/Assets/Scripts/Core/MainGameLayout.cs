using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Scene 2: player starts left of a lead car; parallel park into the bay behind it.
    /// </summary>
    public static class MainGameLayout
    {
        public const float Phi = CompassSquareSprites.GoldenRatio;
        public const float ReadyAngleDegrees = 0f;
        public const float LaneGap = 0.2f;

        public static CarDefinition ParkingBayDefinition => CarDefinitionCatalog.PurpleCorollaSedan;

        /// <summary>Lead car is the reference — park behind this one.</summary>
        public static readonly Vector3 LeadReady = Vector3.zero;

        public static Vector3 PlayerReady(CarDefinition player, CarDefinition lead)
        {
            float leadHalf = lead.WorldWidth * 0.5f;
            float playerHalf = player.WorldWidth * 0.5f;
            return new Vector3(-(leadHalf + LaneGap + playerHalf), 0f, 0f);
        }

        public static Vector3 ParkingBay(CarDefinition lead) => new Vector3(
            0f,
            lead.WorldLength * Phi,
            0f);
    }
}