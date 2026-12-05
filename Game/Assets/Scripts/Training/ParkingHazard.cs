using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Label only on a solid object (lead "crash", curb "curb").
    /// Does not own colliders and does not register fails — the car / curb classes own contact.
    /// </summary>
    [DisallowMultipleComponent]
    public class ParkingHazard : MonoBehaviour
    {
        [SerializeField] private string hazardLabel = "curb";

        public string HazardLabel => hazardLabel;

        public void Configure(string label)
        {
            hazardLabel = string.IsNullOrEmpty(label) ? "curb" : label;
        }
    }
}
