using System;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Data object for a vehicle frame: archetype, proportions, colors, collider, art source.
    /// Extend properties as new archetypes and tuning land.
    /// </summary>
    [Serializable]
    public class CarDefinition
    {
        public CarArchetype Archetype = CarArchetype.Sedan;
        public string DisplayName = "Sedan";
        public int BodyWidthPx = CarDefinitionCatalog.SpyHunterBodyWidthPx;
        public int BodyHeightPx = CarDefinitionCatalog.SpyHunterBodyHeightPx;
        public float PixelsPerUnit = CompassSquareSprites.PixelsPerUnit;
        public CarFrameLayout Layout = CarFrameLayout.SedanDefault;
        public CarVisualStyle VisualStyle = CarVisualStyle.Standard;
        public CarPixelArchetype PixelArchetype = CarPixelArchetype.Interceptor;
        public CarPaletteId PaletteId = CarPaletteId.Default;
        public SemiTruckStyle TruckStyle = SemiTruckStyle.Badass;
        public CarSkinTier SkinTier = CarSkinTier.Classic;
        public string UnlockId;
        public CarArtSource ArtSource = CarArtSource.ProceduralCompassSquare;
        public string ExternalSpriteResourcePath;

        public Color BodyColor = new Color(0.85f, 0.2f, 0.18f);
        public Color HoodMarkerColor = new Color(0.95f, 0.75f, 0.2f);
        public Color WindowColor = new Color(0.38f, 0.48f, 0.58f);
        public Color HeadlightColor = new Color(0.95f, 0.92f, 0.75f);
        public Color TaillightColor = new Color(0.75f, 0.15f, 0.12f);

        public bool IsDrivable = true;
        public int WheelCount = 4;
        public float WeightScale = 1f;
        public bool ProceduralTuned;

        public float WorldWidth => BodyWidthPx / PixelsPerUnit;
        public float WorldLength => BodyHeightPx / PixelsPerUnit;
        public Vector2 ColliderSize => CompassSquareSprites.GetMetrics(this).Size;
        public Vector2 ColliderOffset => CompassSquareSprites.GetMetrics(this).Offset;
        public CarWheelAxleLayout AxleLayout => CarWheelAxleLayout.FromDefinition(this);
        public CarSteeringSpec SteeringSpec => CarSteeringSpec.Get(PixelArchetype);
        public bool UsesThreeSectionBody =>
            PixelArchetype != CarPixelArchetype.SemiRig && PixelArchetype != CarPixelArchetype.MonsterTruck;

        public CarDefinition Clone()
        {
            return (CarDefinition)MemberwiseClone();
        }

        public CarDefinition WithColors(Color body, Color hoodMarker)
        {
            CarDefinition copy = Clone();
            copy.BodyColor = body;
            copy.HoodMarkerColor = hoodMarker;
            return copy;
        }

        public CarDefinition WithDisplayName(string name)
        {
            CarDefinition copy = Clone();
            copy.DisplayName = name;
            return copy;
        }

        public CarDefinition WithSpyHunter(CarPixelArchetype pixelArchetype, CarPaletteId paletteId)
        {
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(pixelArchetype);
            CarPalette palette = CarPalette.Get(paletteId);

            CarDefinition copy = Clone();
            copy.VisualStyle = CarVisualStyle.SpyHunter;
            copy.PixelArchetype = pixelArchetype;
            copy.PaletteId = paletteId;
            copy.Layout = profile.Layout;
            copy.BodyColor = palette.Body;
            copy.HoodMarkerColor = palette.HoodMarker;
            copy.WindowColor = palette.Window;
            copy.HeadlightColor = palette.Headlight;
            copy.TaillightColor = palette.Taillight;
            copy.WheelCount = profile.WheelCount;
            copy.BodyWidthPx = profile.DefaultWidthPx;
            copy.BodyHeightPx = profile.DefaultHeightPx;
            if (pixelArchetype == CarPixelArchetype.SemiRig)
            {
                copy.TruckStyle = paletteId == CarPaletteId.SpyHunterGreyOrange
                    ? SemiTruckStyle.Regular
                    : SemiTruckStyle.Badass;
            }

            return copy;
        }

        public CarDefinition WithSkinTier(CarSkinTier tier)
        {
            CarDefinition copy = Clone();
            copy.SkinTier = tier;
            return copy;
        }

        public CarDefinition WithUnlockId(string unlockId)
        {
            CarDefinition copy = Clone();
            copy.UnlockId = unlockId;
            return copy;
        }
    }
}