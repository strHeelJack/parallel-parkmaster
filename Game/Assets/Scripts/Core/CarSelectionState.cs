using ExpertParkmaster.Core.Vehicles;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Persists the chosen player vehicle between sessions and gallery clicks.
    /// </summary>
    public static class CarSelectionState
    {
        private const string PrefsKey = "ParkMaster_SelectedVehicle";

        public static string SelectedId { get; private set; } = ResolveDefaultId();

        public static event System.Action<string> SelectionChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            Load();
        }

        public static void Load()
        {
            SelectedId = PlayerPrefs.GetString(PrefsKey, ResolveDefaultId());
            if (!PlayerVehicleCatalog.IsPlayable(SelectedId))
            {
                SelectedId = ResolveDefaultId();
            }
        }

        private static string ResolveDefaultId()
        {
            VehicleCatalogData catalog = VehicleCatalog.Data;
            return catalog != null ? catalog.DefaultPlayableId : PlayerVehicleCatalog.DefaultId;
        }

        public static bool TrySelect(string vehicleId)
        {
            if (!PlayerVehicleCatalog.IsPlayable(vehicleId))
            {
                Debug.Log($"[CarSelection] '{vehicleId}' is not a player vehicle (trucks are obstacles for now).");
                return false;
            }

            SelectedId = vehicleId;
            PlayerPrefs.SetString(PrefsKey, vehicleId);
            PlayerPrefs.Save();
            SelectionChanged?.Invoke(vehicleId);
            Debug.Log($"[CarSelection] Player vehicle: {PlayerVehicleCatalog.DisplayName(vehicleId)}");
            return true;
        }
    }
}