using ExpertParkmaster.Core;
using UnityEditor;
using UnityEngine;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// ParkMaster menu — switch saved player vehicle without opening the gallery.
    /// </summary>
    public static class PlayerVehicleMenu
    {
        [MenuItem("ParkMaster/Player Vehicle/Purple Corolla (Interceptor)", false, 20)]
        private static void SelectPurple() => Select("interceptor_purple");

        [MenuItem("ParkMaster/Player Vehicle/Yellow Enforcer", false, 21)]
        private static void SelectYellow() => Select("enforcer_yellow");

        [MenuItem("ParkMaster/Player Vehicle/Red Pursuit", false, 22)]
        private static void SelectRed() => Select("pursuit_red");

        [MenuItem("ParkMaster/Player Vehicle/Cyan Roadster", false, 23)]
        private static void SelectCyan() => Select("roadster_cyan");

        private static void Select(string vehicleId)
        {
            CarSelectionState.TrySelect(vehicleId);
            Debug.Log($"[ParkMaster] Selected {PlayerVehicleCatalog.DisplayName(vehicleId)}. Rebuild scene or press Play.");
        }
    }
}