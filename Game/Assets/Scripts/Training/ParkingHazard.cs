using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Curb or obstacle collision — triggers a parking fail and car reset.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ParkingHazard : MonoBehaviour
    {
        [SerializeField] private string hazardLabel = "curb";

        private void Awake()
        {
            Collider2D collider = GetComponent<Collider2D>();
            collider.isTrigger = false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.GetComponent<CarController>() == null)
            {
                return;
            }

            ParkingSessionController session = FindFirstObjectByType<ParkingSessionController>();
            session?.RegisterFail(hazardLabel);
        }
    }
}