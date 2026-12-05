using ExpertParkmaster.Training;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Touch/click PARK — same as pressing P when the car is ready in the bay.
    /// </summary>
    public class ParkConfirmButton : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            ParkingZone zone = Object.FindFirstObjectByType<ParkingZone>();
            if (zone == null)
            {
                Debug.LogWarning("[Park] PARK button: no ParkingZone in scene.");
                return;
            }

            if (!zone.TryConfirmPark())
            {
                Debug.Log("[Park] PARK pressed — get mostly into the green bay and stop first.");
            }
        }
    }
}
