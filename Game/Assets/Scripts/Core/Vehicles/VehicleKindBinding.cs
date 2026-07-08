using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Inspector-visible link between a scene car and its VehicleKindData asset.
    /// </summary>
    public class VehicleKindBinding : MonoBehaviour
    {
        [SerializeField] private VehicleKindData kind;

        public VehicleKindData Kind => kind;
        public string VehicleId => kind != null ? kind.VehicleId : string.Empty;

        public void Bind(VehicleKindData vehicleKind)
        {
            kind = vehicleKind;
        }
    }
}