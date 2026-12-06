using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four playable cars in two rows — click to pick, then tap the dock car below to start.
    /// A phone cannot show one long row.
    /// </summary>
    public static class VehicleSelectLayout
    {
        public const float ReadyAngleDegrees = 0f;
        public const int Columns = 2;

        public static int PlayableCount => PlayerVehicleCatalog.PlayableIds.Length;

        public static float SlotSpacing =>
            PlayerVehicleCatalog.Get(PlayerVehicleCatalog.DefaultId).WorldWidth * (CompassSquareSprites.GoldenRatio + 0.2f);

        public static float RowSpacing
        {
            get
            {
                CarDefinition car = PlayerVehicleCatalog.Get(PlayerVehicleCatalog.DefaultId);
                return Mathf.Max(car.WorldLength, car.WorldWidth) * 1.35f;
            }
        }

        public static Vector3 PlayableSlot(int index)
        {
            int column = index % Columns;
            int row = index / Columns;
            int rows = Mathf.Max(1, Mathf.CeilToInt(PlayableCount / (float)Columns));
            float x = (column - (Columns - 1) * 0.5f) * SlotSpacing;
            float y = ((rows - 1) * 0.5f - row) * RowSpacing;
            return new Vector3(x, y, 0f);
        }

        /// <summary>Bottom dock — selected car appears here before launching the level.</summary>
        public static Vector3 SelectedDockPosition
        {
            get
            {
                int rows = Mathf.Max(1, Mathf.CeilToInt(PlayableCount / (float)Columns));
                float y = -((rows - 1) * 0.5f) * RowSpacing - RowSpacing * 0.95f;
                return new Vector3(0f, y, 0f);
            }
        }
    }
}