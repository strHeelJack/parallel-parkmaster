using ExpertParkmaster.Core;
using ExpertParkmaster.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Awards monster truck unlock when player completes parallel park with the rival truck as lead.
    /// </summary>
    public class MonsterTruckMissionController : MonoBehaviour
    {
        [SerializeField] private string playerUnlockId = VehicleUnlockIds.BigGreenMachine;
        [SerializeField] private string obstacleUnlockId = VehicleUnlockIds.BigBlueBomber;
        [SerializeField] private string missionId = VehicleUnlockIds.MissionGreenVsBlue;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private VehicleUnlockService vehicleUnlocks;

        public void Configure(
            string playerId,
            string obstacleId,
            string mission,
            ScoreManager scoring,
            VehicleUnlockService unlocks)
        {
            playerUnlockId = playerId;
            obstacleUnlockId = obstacleId;
            missionId = mission;
            scoreManager = scoring;
            vehicleUnlocks = unlocks;
        }

        private void Awake()
        {
            scoreManager ??= FindFirstObjectByType<ScoreManager>();
            vehicleUnlocks ??= FindFirstObjectByType<VehicleUnlockService>();
        }

        private void OnEnable()
        {
            if (scoreManager != null)
            {
                scoreManager.ParkingScored += OnParkingScored;
            }
        }

        private void OnDisable()
        {
            if (scoreManager != null)
            {
                scoreManager.ParkingScored -= OnParkingScored;
            }
        }

        private void OnParkingScored(int score, int parksCompleted)
        {
            if (vehicleUnlocks == null)
            {
                return;
            }

            if (!vehicleUnlocks.IsMissionComplete(missionId))
            {
                vehicleUnlocks.CompleteMonsterParkingMission(playerUnlockId, obstacleUnlockId, missionId);
            }

            var label = GameObject.Find("ScoreLabel")?.GetComponent<Text>();
            if (label != null && vehicleUnlocks.IsVehicleUnlocked(playerUnlockId))
            {
                label.text = $"UNLOCKED! Score {score}. Both trucks ready when missions are done.";
            }
        }
    }
}