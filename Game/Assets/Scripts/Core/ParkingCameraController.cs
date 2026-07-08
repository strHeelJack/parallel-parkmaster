using UnityEngine;

namespace ExpertParkmaster.Core
{
    public enum ParkingCameraMode
    {
        /// <summary>Lot stays put; only the car moves. Best for learning the full scene.</summary>
        FixedLot = 0,

        /// <summary>Camera eases toward the player. Use when zoomed in later.</summary>
        FollowPlayer = 1,
    }

    /// <summary>
    /// Keeps the game camera on the lot or smoothly following the player car — never the whole hierarchy.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ParkingCameraController : MonoBehaviour
    {
        [SerializeField] private ParkingCameraMode mode = ParkingCameraMode.FixedLot;
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 fixedPosition = new Vector3(0f, 2f, -10f);
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 2f, -10f);
        [SerializeField] private float smoothTime = 0.22f;

        private Vector3 followVelocity;

        public ParkingCameraMode Mode => mode;

        public void Configure(Transform target, ParkingCameraMode cameraMode, Vector3? lotAnchor = null)
        {
            followTarget = target;
            mode = cameraMode;
            if (lotAnchor.HasValue)
            {
                fixedPosition = lotAnchor.Value;
            }

            if (mode == ParkingCameraMode.FixedLot)
            {
                transform.position = fixedPosition;
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (mode == ParkingCameraMode.FixedLot)
            {
                transform.position = fixedPosition;
                return;
            }

            if (followTarget == null)
            {
                return;
            }

            Vector3 goal = followTarget.position + followOffset;
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref followVelocity, smoothTime);
        }
    }
}