using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// At parking scene start, swaps the lead car to a random body (not the player's pick).
    /// </summary>
    public class ParkingLeadCarApplier : MonoBehaviour
    {
        [SerializeField] private CarVehicle vehicle;
        [SerializeField] private CarController playerController;

        public void Configure(CarVehicle lead, CarController player)
        {
            vehicle = lead;
            playerController = player;
        }

        private void Awake()
        {
            vehicle ??= GetComponent<CarVehicle>();
        }

        private void Start()
        {
            if (vehicle == null)
            {
                return;
            }

            CarSelectionState.Load();
            string leadId = ParkingChallengeRng.PickLeadCar(CarSelectionState.SelectedId);
            vehicle.ApplyDefinition(PlayerVehicleCatalog.Get(leadId));
            Debug.Log($"[Parking] Lead car: {PlayerVehicleCatalog.DisplayName(leadId)}");

            if (playerController != null)
            {
                CarVehicle playerVehicle = playerController.GetComponent<CarVehicle>();
                if (playerVehicle != null)
                {
                    Vector3 spawn = MainGameLayout.PlayerReady(playerVehicle.Definition, vehicle.Definition);
                    playerController.ResetTo(spawn, MainGameLayout.ReadyAngleDegrees);
                }
            }
        }
    }
}