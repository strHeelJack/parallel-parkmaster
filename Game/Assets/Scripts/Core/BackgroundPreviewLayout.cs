using UnityEngine;

namespace ExpertParkmaster.Core
{
    public static class BackgroundPreviewLayout
    {
        public const float PanelSpacing = 16f;
        public static readonly Vector2 PreviewLotScale = new Vector2(8f, 12f);

        public static int PanelCount => ParkingBackgroundCatalog.PreviewGallery.Count;

        public static Vector3 PreviewSlot(int index)
        {
            float centerOffset = (PanelCount - 1) * 0.5f * PanelSpacing;
            return new Vector3(index * PanelSpacing - centerOffset, 0f, 0f);
        }
    }
}