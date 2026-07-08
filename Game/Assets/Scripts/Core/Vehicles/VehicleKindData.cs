using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Base ScriptableObject for a vehicle kind. Create assets via Assets → Create → ParkMaster.
    /// </summary>
    public abstract class VehicleKindData : ScriptableObject
    {
        [SerializeField] private string vehicleId;
        [SerializeField] private string displayName;
        [SerializeField] private CarDefinition definition = new CarDefinition();
        [SerializeField] private GameObject vehiclePrefab;

        public string VehicleId => vehicleId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? vehicleId : displayName;
        public GameObject VehiclePrefab => vehiclePrefab;

        public abstract bool IsPlayable { get; }

        public CarDefinition CreateDefinition()
        {
            CarDefinition copy = definition != null ? definition.Clone() : new CarDefinition();
            if (!string.IsNullOrEmpty(displayName))
            {
                copy.DisplayName = displayName;
            }

            return copy;
        }

#if UNITY_EDITOR
        public void EditorConfigure(string id, string label, CarDefinition sourceDefinition, GameObject prefab)
        {
            vehicleId = id;
            displayName = label;
            definition = sourceDefinition != null ? sourceDefinition.Clone() : new CarDefinition();
            definition.DisplayName = label;
            vehiclePrefab = prefab;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}