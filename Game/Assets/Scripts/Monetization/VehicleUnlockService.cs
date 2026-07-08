using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Reward vehicle unlocks (monster trucks, rare skins). Persisted via PlayerPrefs.
    /// </summary>
    public class VehicleUnlockService : MonoBehaviour
    {
        private const string PrefPrefix = "ep_vehicle_unlock_";
        private const string PrefMissionPrefix = "ep_mission_complete_";

        public bool IsVehicleUnlocked(string unlockId)
        {
            if (string.IsNullOrEmpty(unlockId))
            {
                return true;
            }

            return PlayerPrefs.GetInt(PrefPrefix + unlockId, 0) == 1;
        }

        public void UnlockVehicle(string unlockId, string source = "mission")
        {
            if (string.IsNullOrEmpty(unlockId))
            {
                return;
            }

            PlayerPrefs.SetInt(PrefPrefix + unlockId, 1);
            PlayerPrefs.Save();
            Debug.Log($"[VehicleUnlock] {unlockId} unlocked via {source}");
        }

        public bool IsMissionComplete(string missionId)
        {
            return PlayerPrefs.GetInt(PrefMissionPrefix + missionId, 0) == 1;
        }

        public bool BothMonsterTrucksUnlocked =>
            IsVehicleUnlocked(VehicleUnlockIds.BigGreenMachine) &&
            IsVehicleUnlocked(VehicleUnlockIds.BigBlueBomber);

        public void CompleteMonsterParkingMission(string playerUnlockId, string obstacleUnlockId, string missionId)
        {
            PlayerPrefs.SetInt(PrefMissionPrefix + missionId, 1);
            UnlockVehicle(playerUnlockId, $"mission:{missionId}");
            Debug.Log($"[VehicleUnlock] Mission {missionId} — parked {playerUnlockId} past {obstacleUnlockId}");
        }
    }
}