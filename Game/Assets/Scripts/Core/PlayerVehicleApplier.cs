using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Applies the saved player vehicle to the scene car on load and when gallery selection changes.
    /// </summary>
    public class PlayerVehicleApplier : MonoBehaviour
    {
        [SerializeField] private CarVehicle vehicle;
        [SerializeField] private CarController controller;
        [SerializeField] private Vector3 spawnPosition;
        [SerializeField] private float spawnAngleDegrees;

        public void Configure(CarVehicle targetVehicle, CarController targetController, Vector3 spawn, float angle)
        {
            vehicle = targetVehicle;
            controller = targetController;
            spawnPosition = spawn;
            spawnAngleDegrees = angle;
        }

        private void OnEnable()
        {
            CarSelectionState.SelectionChanged += OnSelectionChanged;
            ApplyCurrent();
        }

        private void OnDisable()
        {
            CarSelectionState.SelectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged(string vehicleId) => ApplyDefinition(vehicleId);

        private void ApplyCurrent() => ApplyDefinition(CarSelectionState.SelectedId);

        private void ApplyDefinition(string vehicleId)
        {
            if (vehicle == null)
            {
                return;
            }

            CarDefinition definition = PlayerVehicleCatalog.Get(vehicleId);
            vehicle.ApplyDefinition(definition);
            controller?.ResetTo(spawnPosition, spawnAngleDegrees);
        }
    }
}