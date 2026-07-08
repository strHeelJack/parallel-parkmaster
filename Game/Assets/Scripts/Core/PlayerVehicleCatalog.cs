using System.Collections.Generic;
using ExpertParkmaster.Core.Vehicles;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four playable Spy Hunter bodies. Trucks/limo are obstacles only (see ObstacleVehicleIds).
    /// </summary>
    public static class PlayerVehicleCatalog
    {
        public const string DefaultId = "interceptor_purple";

        public static readonly string[] PlayableIds =
        {
            "interceptor_purple",
            "enforcer_yellow",
            "pursuit_red",
            "roadster_cyan",
        };

        public static readonly string[] ObstacleOnlyIds =
        {
            "limousine_purple",
            "semi_badass",
            "semi_grey_orange",
        };

        private static readonly Dictionary<string, CarDefinition> ById = Build();

        public static bool IsPlayable(string vehicleId) =>
            !string.IsNullOrEmpty(vehicleId) && System.Array.IndexOf(PlayableIds, vehicleId) >= 0;

        public static bool IsObstacleOnly(string vehicleId) =>
            !string.IsNullOrEmpty(vehicleId) && System.Array.IndexOf(ObstacleOnlyIds, vehicleId) >= 0;

        public static CarDefinition Get(string vehicleId)
        {
            if (string.IsNullOrEmpty(vehicleId))
            {
                vehicleId = DefaultId;
            }

            CarDefinition fromCatalog = VehicleCatalog.GetDefinition(vehicleId);
            if (fromCatalog != null)
            {
                return fromCatalog;
            }

            if (ById.TryGetValue(vehicleId, out CarDefinition definition))
            {
                return definition.Clone();
            }

            Debug.LogWarning($"[PlayerVehicle] Unknown id '{vehicleId}' — using default.");
            return ById[DefaultId].Clone();
        }

        public static string DisplayName(string vehicleId) => VehicleCatalog.DisplayName(vehicleId);

        private static Dictionary<string, CarDefinition> Build()
        {
            return new Dictionary<string, CarDefinition>
            {
                [DefaultId] = CarDefinitionCatalog.PurpleCorollaSedan,
                ["enforcer_yellow"] = CarDefinitionCatalog.LeadSedan,
                ["pursuit_red"] = CarDefinitionCatalog.GetSpyHunter(
                    CarPixelArchetype.Pursuit,
                    CarPaletteId.SpyHunterRed,
                    "Red Pursuit"),
                ["roadster_cyan"] = CarDefinitionCatalog.GetSpyHunter(
                    CarPixelArchetype.Roadster,
                    CarPaletteId.SpyHunterCyan,
                    "Cyan Roadster"),
                ["limousine_purple"] = CarDefinitionCatalog.PurpleLimousine,
                ["semi_badass"] = CarDefinitionCatalog.SpyHunterSemi,
                ["semi_grey_orange"] = CarDefinitionCatalog.RegularSuperTruck,
            };
        }
    }
}