using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Scene 2 layout in meters (GameScale: 1 u = 1 m). Compact cars only for Slice 1.
    /// </summary>
    public static class MainGameLayout
    {
        /// <summary>Golden ratio — kept for playground / legacy layout helpers.</summary>
        public const float Phi = CompassSquareSprites.GoldenRatio;

        public const float ReadyAngleDegrees = 0f;

        /// <summary>Side gap between player start and lead car.</summary>
        public static float LaneGap => GameScale.ToWorld(GameScale.LaneGapM);

        public static CarDefinition ParkingBayDefinition => CarDefinitionCatalog.PurpleCorollaSedan;

        /// <summary>Lead car is the reference — park behind this one.</summary>
        public static readonly Vector3 LeadReady = Vector3.zero;

        public static Vector3 PlayerReady(CarDefinition player, CarDefinition lead)
        {
            float leadHalf = lead.WorldWidth * 0.5f;
            float playerHalf = player.WorldWidth * 0.5f;
            return new Vector3(-(leadHalf + LaneGap + playerHalf), 0f, 0f);
        }

        /// <summary>
        /// Parallel bay center behind the lead car (same lane X = 0).
        /// Lead faces +Y; behind = −Y (rear bumper side).
        /// </summary>
        public static Vector3 ParkingBay(CarDefinition lead)
        {
            float leadHalfLen = lead.WorldLength * 0.5f;
            float bayLen = GameScale.ToWorld(
                GameScale.ParallelBayLengthM(GameScale.CompactLengthM));
            float gap = GameScale.ToWorld(GameScale.BayGapBehindLeadM);
            float bayCenterY = -(leadHalfLen + gap + bayLen * 0.5f);
            return new Vector3(0f, bayCenterY, 0f);
        }

        public static Vector2 ParkingBaySize(CarDefinition carInBay)
        {
            float length = GameScale.ToWorld(
                GameScale.ParallelBayLengthM(carInBay != null ? carInBay.WorldLength : GameScale.CompactLengthM));
            float width = GameScale.ToWorld(GameScale.CompactWidthM + 0.45f);
            return new Vector2(width, length);
        }
    }
}
