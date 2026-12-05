using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Compatibility facade — all cars use <see cref="CarWheelSet"/> + <see cref="CarWheel"/>.
    /// Kept so older scenes/prefabs that require this type still compile and rebuild.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarVehicle))]
    [RequireComponent(typeof(CarWheelSet))]
    public class CarWheelVisualizer : MonoBehaviour
    {
        private CarWheelSet wheelSet;

        public bool IsBuilt => wheelSet != null && wheelSet.IsBuilt;

        private void Awake()
        {
            wheelSet = GetComponent<CarWheelSet>() ?? gameObject.AddComponent<CarWheelSet>();
        }

        public void Rebuild()
        {
            wheelSet ??= GetComponent<CarWheelSet>() ?? gameObject.AddComponent<CarWheelSet>();
            wheelSet.Rebuild();
        }

        public void ForceApplyFrontAngles(float frontLeftDegrees, float frontRightDegrees)
        {
            wheelSet ??= GetComponent<CarWheelSet>() ?? gameObject.AddComponent<CarWheelSet>();
            wheelSet.ForceApplyFrontAngles(frontLeftDegrees, frontRightDegrees);
        }
    }
}
