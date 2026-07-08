using System;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Multi-tone pixel palette for procedural car sprites.
    /// </summary>
    [Serializable]
    public struct CarPalette
    {
        public Color Body;
        public Color BodyShadow;
        public Color BodyHighlight;
        public Color RoofStripe;
        public Color HoodMarker;
        public Color Window;
        public Color Headlight;
        public Color Taillight;
        public Color Outline;
        public Color Wheel;

        public static CarPalette SpyHunterPurple => new CarPalette
        {
            Body = new Color(0.36f, 0.12f, 0.52f),
            BodyShadow = new Color(0.22f, 0.06f, 0.34f),
            BodyHighlight = new Color(0.58f, 0.22f, 0.78f),
            RoofStripe = new Color(0.92f, 0.28f, 0.72f),
            HoodMarker = new Color(0.35f, 0.82f, 0.95f),
            Window = new Color(0.18f, 0.38f, 0.48f),
            Headlight = new Color(0.95f, 0.92f, 0.75f),
            Taillight = new Color(0.85f, 0.18f, 0.22f),
            Outline = new Color(0.05f, 0.04f, 0.10f),
            Wheel = new Color(0.10f, 0.10f, 0.12f),
        };

        public static CarPalette SpyHunterYellow => new CarPalette
        {
            Body = new Color(0.88f, 0.72f, 0.14f),
            BodyShadow = new Color(0.62f, 0.48f, 0.08f),
            BodyHighlight = new Color(0.98f, 0.88f, 0.35f),
            RoofStripe = new Color(0.22f, 0.20f, 0.18f),
            HoodMarker = new Color(0.78f, 0.62f, 0.10f),
            Window = new Color(0.20f, 0.24f, 0.30f),
            Headlight = new Color(0.98f, 0.95f, 0.78f),
            Taillight = new Color(0.82f, 0.16f, 0.10f),
            Outline = new Color(0.08f, 0.06f, 0.04f),
            Wheel = new Color(0.10f, 0.10f, 0.12f),
        };

        public static CarPalette SpyHunterSteel => new CarPalette
        {
            Body = new Color(0.42f, 0.44f, 0.48f),
            BodyShadow = new Color(0.26f, 0.28f, 0.32f),
            BodyHighlight = new Color(0.58f, 0.60f, 0.64f),
            RoofStripe = new Color(0.32f, 0.34f, 0.38f),
            HoodMarker = new Color(0.50f, 0.52f, 0.56f),
            Window = new Color(0.22f, 0.26f, 0.30f),
            Headlight = new Color(0.95f, 0.92f, 0.75f),
            Taillight = new Color(0.75f, 0.15f, 0.12f),
            Outline = new Color(0.05f, 0.05f, 0.08f),
            Wheel = new Color(0.10f, 0.10f, 0.12f),
        };

        public static CarPalette SpyHunterRed => new CarPalette
        {
            Body = new Color(0.78f, 0.14f, 0.12f),
            BodyShadow = new Color(0.48f, 0.08f, 0.08f),
            BodyHighlight = new Color(0.95f, 0.32f, 0.28f),
            RoofStripe = new Color(0.18f, 0.18f, 0.20f),
            HoodMarker = new Color(0.62f, 0.12f, 0.10f),
            Window = new Color(0.20f, 0.26f, 0.32f),
            Headlight = new Color(0.95f, 0.92f, 0.75f),
            Taillight = new Color(0.95f, 0.55f, 0.12f),
            Outline = new Color(0.06f, 0.04f, 0.04f),
            Wheel = new Color(0.10f, 0.10f, 0.12f),
        };

        public static CarPalette SpyHunterCyan => new CarPalette
        {
            Body = new Color(0.18f, 0.62f, 0.72f),
            BodyShadow = new Color(0.10f, 0.40f, 0.48f),
            BodyHighlight = new Color(0.42f, 0.82f, 0.90f),
            RoofStripe = new Color(0.95f, 0.95f, 0.90f),
            HoodMarker = new Color(0.14f, 0.48f, 0.56f),
            Window = new Color(0.12f, 0.30f, 0.38f),
            Headlight = new Color(0.95f, 0.92f, 0.75f),
            Taillight = new Color(0.85f, 0.18f, 0.22f),
            Outline = new Color(0.04f, 0.06f, 0.08f),
            Wheel = new Color(0.10f, 0.10f, 0.12f),
        };

        /// <summary>Steel cab + red trailer (Spy Hunter semi).</summary>
        public static CarPalette SpyHunterSemi => new CarPalette
        {
            Body = new Color(0.58f, 0.60f, 0.64f),
            BodyShadow = new Color(0.38f, 0.40f, 0.44f),
            BodyHighlight = new Color(0.74f, 0.76f, 0.80f),
            RoofStripe = new Color(0.72f, 0.16f, 0.14f),
            HoodMarker = new Color(0.48f, 0.50f, 0.54f),
            Window = new Color(0.16f, 0.22f, 0.30f),
            Headlight = new Color(0.98f, 0.95f, 0.78f),
            Taillight = new Color(0.90f, 0.20f, 0.14f),
            Outline = new Color(0.06f, 0.06f, 0.08f),
            Wheel = new Color(0.08f, 0.08f, 0.10f),
        };

        /// <summary>Grey cab + orange trailer — regular fleet super truck.</summary>
        public static CarPalette SpyHunterGreyOrange => new CarPalette
        {
            Body = new Color(0.50f, 0.52f, 0.55f),
            BodyShadow = new Color(0.34f, 0.36f, 0.38f),
            BodyHighlight = new Color(0.66f, 0.68f, 0.70f),
            RoofStripe = new Color(0.92f, 0.48f, 0.12f),
            HoodMarker = new Color(0.42f, 0.44f, 0.46f),
            Window = new Color(0.18f, 0.22f, 0.28f),
            Headlight = new Color(0.98f, 0.95f, 0.78f),
            Taillight = new Color(0.88f, 0.22f, 0.10f),
            Outline = new Color(0.06f, 0.06f, 0.07f),
            Wheel = new Color(0.08f, 0.08f, 0.10f),
        };

        public static CarPalette MonsterGreen => new CarPalette
        {
            Body = new Color(0.22f, 0.62f, 0.18f),
            BodyShadow = new Color(0.12f, 0.40f, 0.10f),
            BodyHighlight = new Color(0.38f, 0.78f, 0.28f),
            RoofStripe = new Color(0.92f, 0.82f, 0.18f),
            HoodMarker = new Color(0.38f, 0.28f, 0.16f),
            Window = new Color(0.14f, 0.20f, 0.14f),
            Headlight = new Color(0.98f, 0.95f, 0.70f),
            Taillight = new Color(0.90f, 0.18f, 0.12f),
            Outline = new Color(0.06f, 0.08f, 0.05f),
            Wheel = new Color(0.10f, 0.10f, 0.11f),
        };

        public static CarPalette MonsterBlue => new CarPalette
        {
            Body = new Color(0.16f, 0.38f, 0.78f),
            BodyShadow = new Color(0.08f, 0.22f, 0.52f),
            BodyHighlight = new Color(0.32f, 0.55f, 0.92f),
            RoofStripe = new Color(0.92f, 0.94f, 0.98f),
            HoodMarker = new Color(0.36f, 0.26f, 0.14f),
            Window = new Color(0.10f, 0.16f, 0.26f),
            Headlight = new Color(0.98f, 0.95f, 0.70f),
            Taillight = new Color(0.90f, 0.18f, 0.12f),
            Outline = new Color(0.04f, 0.06f, 0.10f),
            Wheel = new Color(0.10f, 0.10f, 0.11f),
        };

        public static CarPalette Get(CarPaletteId id)
        {
            return id switch
            {
                CarPaletteId.SpyHunterPurple => SpyHunterPurple,
                CarPaletteId.SpyHunterYellow => SpyHunterYellow,
                CarPaletteId.SpyHunterSteel => SpyHunterSteel,
                CarPaletteId.SpyHunterRed => SpyHunterRed,
                CarPaletteId.SpyHunterCyan => SpyHunterCyan,
                CarPaletteId.SpyHunterSemi => SpyHunterSemi,
                CarPaletteId.SpyHunterGreyOrange => SpyHunterGreyOrange,
                CarPaletteId.MonsterGreen => MonsterGreen,
                CarPaletteId.MonsterBlue => MonsterBlue,
                _ => SpyHunterPurple,
            };
        }

        public static CarPalette FromLegacy(CarDefinition definition)
        {
            return new CarPalette
            {
                Body = definition.BodyColor,
                BodyShadow = definition.BodyColor * 0.72f,
                BodyHighlight = Color.Lerp(definition.BodyColor, Color.white, 0.22f),
                RoofStripe = definition.HoodMarkerColor,
                HoodMarker = definition.HoodMarkerColor,
                Window = definition.WindowColor,
                Headlight = definition.HeadlightColor,
                Taillight = definition.TaillightColor,
                Outline = new Color(0.05f, 0.05f, 0.08f),
                Wheel = new Color(0.12f, 0.12f, 0.14f),
            };
        }
    }
}