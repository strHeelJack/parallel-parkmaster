using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Runtime access to the VehicleCatalog asset in Resources (Inspector-editable).
    /// </summary>
    public static class VehicleCatalog
    {
        private const string ResourcePath = "VehicleCatalog";
        private static VehicleCatalogData cached;

        public static VehicleCatalogData Data
        {
            get
            {
                if (cached == null)
                {
                    cached = Resources.Load<VehicleCatalogData>(ResourcePath);
                }

                return cached;
            }
        }

        public static void Reload()
        {
            cached = Resources.Load<VehicleCatalogData>(ResourcePath);
        }

        public static PlayableVehicleKindData GetPlayable(string vehicleId)
        {
            VehicleCatalogData data = Data;
            return data != null ? data.GetPlayable(vehicleId) : null;
        }

        public static VehicleKindData GetAny(string vehicleId)
        {
            VehicleCatalogData data = Data;
            return data != null ? data.GetAny(vehicleId) : null;
        }

        public static string DisplayName(string vehicleId)
        {
            VehicleKindData kind = GetAny(vehicleId);
            if (kind != null)
            {
                return kind.DisplayName;
            }

            return PlayerVehicleCatalog.DisplayName(vehicleId);
        }

        public static CarDefinition GetDefinition(string vehicleId)
        {
            VehicleKindData kind = GetAny(vehicleId);
            return kind != null ? kind.CreateDefinition() : null;
        }

        public static VehicleKindData PickRandomParked(string playerVehicleId, string excludeLeadId = null)
        {
            VehicleCatalogData data = Data;
            if (data != null)
            {
                VehicleKindData picked = data.PickRandomParked(playerVehicleId, excludeLeadId);
                if (picked != null)
                {
                    return picked;
                }
            }

            string legacyId = ParkingChallengeRng.PickLeadCar(playerVehicleId);
            return GetAny(legacyId);
        }
    }
}