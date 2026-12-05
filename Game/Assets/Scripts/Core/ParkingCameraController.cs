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
    /// Default policy: <b>always fit the whole challenge</b> (lead + player start + bay) in FixedLot.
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
        public float OrthographicSize => orthographicSize;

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

        /// <summary>
        /// Zoom + center so the entire playable rect stays on-screen (portrait-aware).
        /// Extra space is reserved at the bottom for on-screen pedals/PARK.
        /// </summary>
        /// <param name="worldMin">Bottom-left of lead + player + bay (world XY).</param>
        /// <param name="worldMax">Top-right of that set.</param>
        public void FramePlayable(Vector2 worldMin, Vector2 worldMax)
        {
            cam ??= GetComponent<Camera>();
            if (cam == null)
            {
                return;
            }

            mode = ParkingCameraMode.FixedLot;
            cam.orthographic = true;

            float margin = GameScale.ToWorld(GameScale.PlayableFrameMarginM);
            float bottomUi = GameScale.ToWorld(GameScale.BottomUiPadM);

            float minX = worldMin.x - margin;
            float maxX = worldMax.x + margin;
            float minY = worldMin.y - margin - bottomUi;
            float maxY = worldMax.y + margin;

            float contentW = Mathf.Max(0.5f, maxX - minX);
            float contentH = Mathf.Max(0.5f, maxY - minY);

            // Fit what the Game view actually shows. On a wide Free Aspect desktop this
            // still prevents vertical clipping; set Game view to 9:16 for true phone framing.
            float aspect = cam.aspect > 0.05f ? cam.aspect : GameScale.PortraitAspect;
            // When the Game view is wider than portrait, size as if portrait so we don't
            // under-zoom vertically for phone-shaped content (sides will just show more lot).
            float fitAspect = Mathf.Min(aspect, GameScale.PortraitAspect);

            float orthoForHeight = contentH * 0.5f;
            float orthoForWidth = contentW * 0.5f / Mathf.Max(0.05f, fitAspect);
            float ortho = Mathf.Max(orthoForHeight, orthoForWidth);
            ortho = Mathf.Clamp(ortho, GameScale.MinOrthoSize, GameScale.MaxOrthoSize);

            // If width still doesn't fit at max ortho (extreme), allow a bit more zoom-out.
            float halfW = ortho * aspect;
            if (contentW * 0.5f > halfW && ortho < GameScale.MaxOrthoSize * 1.25f)
            {
                ortho = Mathf.Min(contentW * 0.5f / Mathf.Max(0.05f, aspect), GameScale.MaxOrthoSize * 1.25f);
            }

            orthographicSize = ortho;
            ApplyOrtho();

            float centerX = (minX + maxX) * 0.5f;
            float centerY = (minY + maxY) * 0.5f;

            // Nudge camera so real playable (without bottom UI pad) sits slightly higher
            // on screen — bay above the pedal strip.
            float uiBias = bottomUi * 0.35f;
            fixedPosition = new Vector3(centerX, centerY - uiBias, fixedPosition.z != 0f ? fixedPosition.z : -10f);
            transform.position = fixedPosition;

            Debug.Log(
                $"[Camera] FramePlayable ortho={ortho:F2} aspect={aspect:F2} fitAspect={fitAspect:F2} " +
                $"content=({contentW:F1}×{contentH:F1}m) center=({centerX:F1},{centerY:F1}) " +
                $"yRange=[{worldMin.y:F1}..{worldMax.y:F1}]");
        }

        /// <summary>
        /// World-space Y span currently visible (orthographic).
        /// Use after <see cref="FramePlayable"/> so curb can match the full screen height.
        /// </summary>
        public void GetVisibleWorldY(out float worldYMin, out float worldYMax)
        {
            cam ??= GetComponent<Camera>();
            float halfH = cam != null && cam.orthographic
                ? cam.orthographicSize
                : orthographicSize;
            float cy = transform.position.y;
            worldYMin = cy - halfH;
            worldYMax = cy + halfH;
        }

        /// <summary>Encapsulate an axis-aligned car (faces +Y at ready angle 0).</summary>
        public static void EncapsulateCarAabb(
            ref Vector2 min,
            ref Vector2 max,
            Vector3 worldPos,
            float worldWidth,
            float worldLength)
        {
            float hx = worldWidth * 0.5f;
            float hy = worldLength * 0.5f;
            var a = new Vector2(worldPos.x - hx, worldPos.y - hy);
            var b = new Vector2(worldPos.x + hx, worldPos.y + hy);
            min = Vector2.Min(min, a);
            max = Vector2.Max(max, b);
        }

        public static void EncapsulateRectCenter(
            ref Vector2 min,
            ref Vector2 max,
            Vector3 center,
            Vector2 size)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            var a = new Vector2(center.x - hx, center.y - hy);
            var b = new Vector2(center.x + hx, center.y + hy);
            min = Vector2.Min(min, a);
            max = Vector2.Max(max, b);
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
