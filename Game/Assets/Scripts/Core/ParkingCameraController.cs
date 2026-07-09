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
        [SerializeField] private float orthographicSize = GameScale.MainGameOrthoSize;

        private Vector3 followVelocity;
        private Camera cam;

        public ParkingCameraMode Mode => mode;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            ApplyOrtho();
        }

        public void Configure(Transform target, ParkingCameraMode cameraMode, Vector3? lotAnchor = null)
        {
            followTarget = target;
            mode = cameraMode;
            if (lotAnchor.HasValue)
            {
                fixedPosition = lotAnchor.Value;
            }

            ApplyOrtho();

            if (mode == ParkingCameraMode.FixedLot)
            {
                transform.position = fixedPosition;
            }
        }

        private void ApplyOrtho()
        {
            cam ??= GetComponent<Camera>();
            if (cam == null)
            {
                return;
            }

            cam.orthographic = true;
            cam.orthographicSize = orthographicSize > 0.1f
                ? orthographicSize
                : GameScale.MainGameOrthoSize;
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