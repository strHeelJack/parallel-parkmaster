using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Optional backup only. Prefer <see cref="CarVehicle"/> solid contact events.
    /// Kept so older scenes that still AddComponent this type do not break compile.
    /// Does not reconfigure physics (cars/curb own their boxes).
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PlayerHazardSensor : MonoBehaviour
    {
        [SerializeField] private ParkingSessionController session;
        [SerializeField] private CarController playerCar;

        public void Bind(ParkingSessionController parkingSession, CarController car)
        {
            session = parkingSession;
            playerCar = car;

            // Wire into the car object that owns the solid box.
            CarVehicle vehicle = car != null ? car.GetComponent<CarVehicle>() : null;
            if (vehicle != null)
            {
                vehicle.SolidHazardHit -= OnCarSolidHit;
                vehicle.SolidHazardHit += OnCarSolidHit;
            }
        }

        private void OnDestroy()
        {
            if (playerCar != null)
            {
                CarVehicle vehicle = playerCar.GetComponent<CarVehicle>();
                if (vehicle != null)
                {
                    vehicle.SolidHazardHit -= OnCarSolidHit;
                }
            }
        }

        private void OnCarSolidHit(CarVehicle car, string label)
        {
            // CarVehicle already calls RegisterFail; this is for listeners only.
            // No second RegisterFail — avoids double life loss.
            session ??= FindFirstObjectByType<ParkingSessionController>();
        }
    }
}
