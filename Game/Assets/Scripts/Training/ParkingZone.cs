using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Detects when the car is parked well enough inside the target box.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ParkingZone : MonoBehaviour
    {
        [SerializeField] private float maxSpeedToPark = 0.35f;
        [SerializeField] private float minOverlapPercent = 0.72f;
        [SerializeField] private ScoreManager scoreManager;

        private BoxCollider2D zoneCollider;
        private CarController parkedCar;
        private float parkedTimer;

        public void Configure(ScoreManager scoring)
        {
            scoreManager = scoring;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            CarController car = other.GetComponent<CarController>();
            if (car == null)
            {
                return;
            }

            float overlap = ComputeOverlapPercent(car);
            bool speedOk = car.Speed <= maxSpeedToPark;
            bool overlapOk = overlap >= minOverlapPercent;

            if (!speedOk || !overlapOk)
            {
                parkedCar = null;
                parkedTimer = 0f;
                return;
            }

            if (parkedCar != car)
            {
                parkedCar = car;
                parkedTimer = 0f;
            }

            parkedTimer += Time.deltaTime;
            if (parkedTimer >= 0.75f)
            {
                scoreManager?.CompleteParking(overlap, car.Speed);
                parkedTimer = 0f;
                parkedCar = null;
            }
        }

        private float ComputeOverlapPercent(CarController car)
        {
            Collider2D carCollider = car.GetComponent<Collider2D>();
            if (carCollider == null)
            {
                return 0f;
            }

            Bounds carBounds = carCollider.bounds;
            Bounds zoneBounds = zoneCollider.bounds;
            float overlapWidth = Mathf.Max(0f, Mathf.Min(carBounds.max.x, zoneBounds.max.x) - Mathf.Max(carBounds.min.x, zoneBounds.min.x));
            float overlapHeight = Mathf.Max(0f, Mathf.Min(carBounds.max.y, zoneBounds.max.y) - Mathf.Max(carBounds.min.y, zoneBounds.min.y));
            float overlapArea = overlapWidth * overlapHeight;
            float carArea = Mathf.Max(0.01f, carBounds.size.x * carBounds.size.y);
            return overlapArea / carArea;
        }
    }
}