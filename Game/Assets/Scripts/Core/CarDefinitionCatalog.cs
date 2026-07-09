using System.Collections.Generic;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    public static class CarDefinitionCatalog
    {
        // Compact reference @ GameScale (1 u = 1 m).
        public static int SpyHunterBodyWidthPx => GameScale.CompactWidthPx;
        public static int SpyHunterBodyHeightPx => GameScale.CompactLengthPx;

        private static readonly Dictionary<CarArchetype, CarDefinition> Registry = BuildRegistry();

        public static CarDefinition PurpleCorollaSedan => GetSpyHunter(
            CarPixelArchetype.Interceptor,
            CarPaletteId.SpyHunterPurple,
            "Purple Corolla Sedan");

        public static CarDefinition PlayerSedan => PurpleCorollaSedan;

        public static CarDefinition PurpleLimousine => GetSpyHunter(
            CarPixelArchetype.Limousine,
            CarPaletteId.SpyHunterPurple,
            "Purple Limousine");

        public static CarDefinition SpyHunterSemi => GetSpyHunter(
            CarPixelArchetype.SemiRig,
            CarPaletteId.SpyHunterSemi,
            "Badass 18-Wheeler");

        public static CarDefinition RegularSuperTruck => GetSpyHunter(
            CarPixelArchetype.SemiRig,
            CarPaletteId.SpyHunterGreyOrange,
            "Regular Super Truck");

        public static CarDefinition LeadSedan => GetSpyHunter(
            CarPixelArchetype.Enforcer,
            CarPaletteId.SpyHunterYellow,
            "Yellow Enforcer");

        public static CarDefinition BigGreenMachine => GetRewardVehicle(
            CarPixelArchetype.MonsterTruck,
            CarPaletteId.MonsterGreen,
            "Big Green Machine",
            VehicleUnlockIds.BigGreenMachine);

        public static CarDefinition BigBlueBomber => GetRewardVehicle(
            CarPixelArchetype.MonsterTruck,
            CarPaletteId.MonsterBlue,
            "Big Blue Bomber",
            VehicleUnlockIds.BigBlueBomber);

        public static readonly (CarPixelArchetype Archetype, CarPaletteId Palette, string DisplayName)[] SpyHunterGallery =
        {
            (CarPixelArchetype.Interceptor, CarPaletteId.SpyHunterPurple, "Purple Corolla Sedan"),
            (CarPixelArchetype.Enforcer, CarPaletteId.SpyHunterYellow, "Yellow Enforcer"),
            (CarPixelArchetype.Pursuit, CarPaletteId.SpyHunterRed, "Red Pursuit"),
            (CarPixelArchetype.Roadster, CarPaletteId.SpyHunterCyan, "Cyan Roadster"),
            (CarPixelArchetype.Limousine, CarPaletteId.SpyHunterPurple, "Purple Limousine"),
            (CarPixelArchetype.SemiRig, CarPaletteId.SpyHunterSemi, "Badass 18-Wheeler"),
            (CarPixelArchetype.SemiRig, CarPaletteId.SpyHunterGreyOrange, "Regular Super Truck"),
        };

        public static CarDefinition Get(CarArchetype archetype)
        {
            if (Registry.TryGetValue(archetype, out CarDefinition definition))
            {
                return definition.Clone();
            }

            Debug.LogWarning($"[CarDefinition] Missing archetype {archetype} — falling back to Sedan.");
            return Registry[CarArchetype.Sedan].Clone();
        }

        public static CarDefinition GetSpyHunter(
            CarPixelArchetype pixelArchetype,
            CarPaletteId paletteId,
            string displayName = null)
        {
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(pixelArchetype);
            CarDefinition definition = Registry[CarArchetype.Sedan].Clone();
            definition = definition.WithSpyHunter(pixelArchetype, paletteId).WithSkinTier(CarSkinTier.Classic);
            if (!string.IsNullOrEmpty(displayName))
            {
                definition = definition.WithDisplayName(displayName);
            }

            return definition;
        }

        public static CarDefinition GetRewardVehicle(
            CarPixelArchetype pixelArchetype,
            CarPaletteId paletteId,
            string displayName,
            string unlockId)
        {
            CarDefinition definition = GetSpyHunter(pixelArchetype, paletteId, displayName)
                .WithSkinTier(CarSkinTier.Reward)
                .WithUnlockId(unlockId);
            return definition;
        }

        public static IReadOnlyList<CarPixelArchetype> SpyHunterArchetypes { get; } = new[]
        {
            CarPixelArchetype.Interceptor,
            CarPixelArchetype.Enforcer,
            CarPixelArchetype.Pursuit,
            CarPixelArchetype.Roadster,
            CarPixelArchetype.Limousine,
            CarPixelArchetype.SemiRig,
            CarPixelArchetype.MonsterTruck,
        };

        public static IReadOnlyList<CarPaletteId> SpyHunterPalettes { get; } = new[]
        {
            CarPaletteId.SpyHunterPurple,
            CarPaletteId.SpyHunterYellow,
            CarPaletteId.SpyHunterSteel,
            CarPaletteId.SpyHunterRed,
            CarPaletteId.SpyHunterCyan,
            CarPaletteId.SpyHunterSemi,
            CarPaletteId.SpyHunterGreyOrange,
            CarPaletteId.MonsterGreen,
            CarPaletteId.MonsterBlue,
        };

        public static IReadOnlyDictionary<CarArchetype, CarDefinition> All => Registry;

        private static Dictionary<CarArchetype, CarDefinition> BuildRegistry()
        {
            return new Dictionary<CarArchetype, CarDefinition>
            {
                [CarArchetype.Sedan] = new CarDefinition
                {
                    Archetype = CarArchetype.Sedan,
                    DisplayName = "Sedan",
                    BodyWidthPx = SpyHunterBodyWidthPx,
                    BodyHeightPx = SpyHunterBodyHeightPx,
                    Layout = CarFrameLayout.SpyHunterDefault,
                    ProceduralTuned = true,
                    IsDrivable = true,
                    WheelCount = 4,
                },
                [CarArchetype.Compact] = Stub(CarArchetype.Compact, "Compact", 48, 108, CarFrameLayout.CompactDefault),
                [CarArchetype.Limousine] = Stub(CarArchetype.Limousine, "Limousine", 58, 228, CarFrameLayout.LimousineDefault),
                [CarArchetype.Ambulance] = Stub(CarArchetype.Ambulance, "Ambulance", 62, 160, CarFrameLayout.SedanDefault),
                [CarArchetype.Bus] = Stub(CarArchetype.Bus, "Bus", 65, 280, CarFrameLayout.LimousineDefault, wheelCount: 6),
                [CarArchetype.Tractor] = Stub(CarArchetype.Tractor, "Tractor", 55, 120, CarFrameLayout.MotorcycleDefault, wheelCount: 4),
                [CarArchetype.Motorcycle] = Stub(CarArchetype.Motorcycle, "Motorcycle", 28, 72, CarFrameLayout.MotorcycleDefault, wheelCount: 2),
                [CarArchetype.SemiTractor] = Stub(CarArchetype.SemiTractor, "Semi Tractor", 62, 130, CarFrameLayout.SedanDefault, wheelCount: 6),
                [CarArchetype.SemiTrailer] = Stub(CarArchetype.SemiTrailer, "Semi Trailer", 62, 200, CarFrameLayout.LimousineDefault, isDrivable: false),
                [CarArchetype.SemiTractorTrailer] = Stub(
                    CarArchetype.SemiTractorTrailer,
                    "Semi Tractor-Trailer",
                    76,
                    304,
                    CarFrameLayout.LimousineDefault,
                    wheelCount: 10),
            };
        }

        private static CarDefinition Stub(
            CarArchetype archetype,
            string displayName,
            int widthPx,
            int heightPx,
            CarFrameLayout layout,
            int wheelCount = 4,
            bool isDrivable = true)
        {
            return new CarDefinition
            {
                Archetype = archetype,
                DisplayName = displayName,
                BodyWidthPx = widthPx,
                BodyHeightPx = heightPx,
                Layout = layout,
                ProceduralTuned = false,
                IsDrivable = isDrivable,
                WheelCount = wheelCount,
            };
        }
    }
}