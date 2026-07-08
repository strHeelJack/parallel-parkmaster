using UnityEngine;

namespace ExpertParkmaster.Core
{
    public static class Phase1Layout
    {
        public const float Phi = CompassSquareSprites.GoldenRatio;
        public const float ReadyAngleDegrees = 0f;

        public static int SpyHunterGalleryCount => CarDefinitionCatalog.SpyHunterGallery.Length;

        public static CarDefinition PlayerCarDefinition => CarDefinitionCatalog.PurpleCorollaSedan;
        public static CarDefinition LeadCarDefinition => CarDefinitionCatalog.LeadSedan;
        public static CarDefinition ParkingBayDefinition => CarDefinitionCatalog.PurpleCorollaSedan;

        public static float CarWorldWidth => PlayerCarDefinition.WorldWidth;
        public static float GallerySpacing => CarWorldWidth * (Phi + 0.15f);

        public static Vector3 SpyHunterGallerySlot(int index)
        {
            float centerOffset = (SpyHunterGalleryCount - 1) * 0.5f * GallerySpacing;
            return new Vector3(index * GallerySpacing - centerOffset, 0f, 0f);
        }

        /// <summary>Where the drivable car spawns (below the gallery row — not on a showcase slot).</summary>
        public static Vector3 DriverStart => new Vector3(0f, -CarWorldWidth * Phi * 1.35f, 0f);

        public static Vector3 PlayerReady => DriverStart;
        public static Vector3 LeadReady => SpyHunterGallerySlot(1);

        public static Vector3 ParkingBay => new Vector3(
            0f,
            PlayerCarDefinition.WorldLength * Phi,
            0f);

        public static Vector2 CarColliderSize => PlayerCarDefinition.ColliderSize;
    }
}