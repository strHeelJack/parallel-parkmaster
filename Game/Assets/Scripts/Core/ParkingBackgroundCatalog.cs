using System.Collections.Generic;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    public static class ParkingBackgroundCatalog
    {
        private static readonly Dictionary<ParkingBackgroundKind, ParkingBackgroundDefinition> Registry = Build();

        public static ParkingBackgroundDefinition AsphaltLot => Get(ParkingBackgroundKind.AsphaltLot);
        public static ParkingBackgroundDefinition RallyDirt => Get(ParkingBackgroundKind.RallyDirt);
        public static ParkingBackgroundDefinition NascarInfield => Get(ParkingBackgroundKind.NascarInfield);

        public static IReadOnlyList<ParkingBackgroundDefinition> PreviewGallery { get; } = new[]
        {
            AsphaltLot,
            RallyDirt,
            NascarInfield,
        };

        public static ParkingBackgroundDefinition Get(ParkingBackgroundKind kind)
        {
            if (Registry.TryGetValue(kind, out ParkingBackgroundDefinition definition))
            {
                return definition.Clone();
            }

            return AsphaltLot.Clone();
        }

        private static Dictionary<ParkingBackgroundKind, ParkingBackgroundDefinition> Build()
        {
            return new Dictionary<ParkingBackgroundKind, ParkingBackgroundDefinition>
            {
                [ParkingBackgroundKind.AsphaltLot] = new ParkingBackgroundDefinition
                {
                    Kind = ParkingBackgroundKind.AsphaltLot,
                    DisplayName = "Asphalt Parking Lot",
                    CameraClearColor = new Color(0.12f, 0.14f, 0.18f),
                    AmbientLight = new Color(0.9f, 0.9f, 0.92f),
                    LotWorldScale = new Vector2(12f, 20f),
                    LotFill = new Color(0.28f, 0.3f, 0.33f),
                    LotStripe = new Color(0.24f, 0.26f, 0.29f),
                    CurbColor = new Color(0.5f, 0.52f, 0.55f),
                    LeftHazardLabel = "curb",
                },
                [ParkingBackgroundKind.RallyDirt] = new ParkingBackgroundDefinition
                {
                    Kind = ParkingBackgroundKind.RallyDirt,
                    DisplayName = "Rally Dirt Mud",
                    CameraClearColor = new Color(0.45f, 0.38f, 0.30f),
                    AmbientLight = new Color(0.82f, 0.76f, 0.68f),
                    LotWorldScale = new Vector2(14f, 22f),
                    UseRallyDirtTile = true,
                    SpawnMudOverlay = true,
                    CurbColor = new Color(0.55f, 0.42f, 0.28f),
                    LeftHazardLabel = "barrier",
                },
                [ParkingBackgroundKind.NascarInfield] = new ParkingBackgroundDefinition
                {
                    Kind = ParkingBackgroundKind.NascarInfield,
                    DisplayName = "NASCAR Infield (preview)",
                    CameraClearColor = new Color(0.55f, 0.72f, 0.88f),
                    AmbientLight = new Color(0.95f, 0.98f, 1f),
                    LotWorldScale = new Vector2(14f, 22f),
                    UseGrassInfieldTile = true,
                    LotFill = new Color(0.22f, 0.24f, 0.26f),
                    LotStripe = new Color(0.78f, 0.78f, 0.82f),
                    CurbColor = new Color(0.72f, 0.72f, 0.75f),
                    LeftHazardLabel = "wall",
                },
            };
        }
    }
}