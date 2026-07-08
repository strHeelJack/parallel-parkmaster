using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four playable cars in a row — click to pick, then tap the dock car below to start.
    /// </summary>
    public static class VehicleSelectLayout
    {
        public const float ReadyAngleDegrees = 0f;

        public static int PlayableCount => PlayerVehicleCatalog.PlayableIds.Length;

        public static float SlotSpacing =>
            PlayerVehicleCatalog.Get(PlayerVehicleCatalog.DefaultId).WorldWidth * (CompassSquareSprites.GoldenRatio + 0.2f);

        public static Vector3 PlayableSlot(int index)
        {
            float centerOffset = (PlayableCount - 1) * 0.5f * SlotSpacing;
            return new Vector3(index * SlotSpacing - centerOffset, 0f, 0f);
        }

        /// <summary>Bottom dock — selected car appears here before launching the level.</summary>
        public static Vector3 SelectedDockPosition
        {
            get
            {
                float carWidth = PlayerVehicleCatalog.Get(PlayerVehicleCatalog.DefaultId).WorldWidth;
                return new Vector3(0f, -carWidth * CompassSquareSprites.GoldenRatio * 1.35f, 0f);
            }
        }
    }
}