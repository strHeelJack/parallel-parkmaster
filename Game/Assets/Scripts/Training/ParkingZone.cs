using ExpertParkmaster.Core;
using ExpertParkmaster.Game;
using ExpertParkmaster.Input;
using ExpertParkmaster.Stage;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Finish bay: press <b>P</b> (Park gear), PARK button, or gear stick P when mostly in the green box and slow.
    /// Uses world bounds (not flaky triggers) + session win path as backup to the score event.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ParkingZone : MonoBehaviour
    {
        [SerializeField] private float maxSpeedToPark = 1.15f;
        [SerializeField] private float minOverlapToConfirm = 0.12f;
        [SerializeField] private float centerInBayPadding = 0.65f;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private KeyCode parkKey = KeyCode.P;

        private BoxCollider2D zoneCollider;
        private Vector2 bayWorldSize = new Vector2(2.2f, 5.5f);
        private CarController carInZone;
        private float currentOverlap;
        private bool scoreLocked;
        private bool parkPromptVisible;

        public bool CanConfirmPark
        {
            get
            {
                if (scoreLocked)
                {
                    return false;
                }

                CarController player = carInZone ?? FindPlayerCar();
                if (player == null)
                {
                    return false;
                }

                return IsParkReady(player, out _, out _);
            }
        }

        public float CurrentOverlap => currentOverlap;
        public bool ParkPromptVisible => parkPromptVisible;
        public bool ScoreLocked => scoreLocked;

        public void Configure(ScoreManager scoring)
        {
            scoreManager = scoring;
        }

        /// <summary>Call after bay is sized so overlap uses real world meters.</summary>
        public void SetBayWorldSize(Vector2 worldSize)
        {
            bayWorldSize = worldSize;
            zoneCollider ??= GetComponent<BoxCollider2D>();
            if (zoneCollider != null)
            {
                // Collider stays unscaled — size is true world meters.
                transform.localScale = Vector3.one;
                zoneCollider.size = worldSize;
                zoneCollider.offset = Vector2.zero;
                zoneCollider.isTrigger = true;
            }
        }

        public void UnlockScoring()
        {
            scoreLocked = false;
            carInZone = null;
            currentOverlap = 0f;
            parkPromptVisible = false;
        }

        private void Awake()
        {
            zoneCollider = GetComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
            }

            body.bodyType = RigidbodyType2D.Kinematic;
            body.simulated = true;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeAll;

            scoreManager ??= FindFirstObjectByType<ScoreManager>();
        }

        private void Update()
        {
            if (scoreLocked)
            {
                parkPromptVisible = false;
                return;
            }

            CarController player = FindPlayerCar();
            carInZone = player;
            if (player != null)
            {
                currentOverlap = ComputeOverlapPercent(player);
            }
            else
            {
                currentOverlap = 0f;
            }

            parkPromptVisible = CanConfirmPark;

            if (WasParkKeyPressed())
            {
                TryConfirmPark();
            }
        }

        /// <summary>
        /// UI Park button / keyboard P.
        /// Bay owns readiness; Points + GameplayBus own score and win event.
        /// </summary>
        public bool TryConfirmPark()
        {
            if (scoreLocked)
            {
                Debug.Log("[Park] Already scored this attempt — wait for reset.");
                return false;
            }

            CarController player = FindPlayerCar();
            if (player == null)
            {
                Debug.Log("[Park] P pressed — no player car found.");
                return false;
            }

            if (!IsParkReady(player, out float overlap, out string denyReason))
            {
                Debug.Log($"[Park] P pressed — not ready: {denyReason}");
                return false;
            }

            currentOverlap = overlap;
            float accuracy = EvaluateAccuracy(player, overlap);
            scoreLocked = true;
            parkPromptVisible = false;

            Debug.Log(
                $"[Park] CONFIRMED accuracy={accuracy:P0} overlap={overlap:P0} " +
                $"speed={player.Speed:F2} bay={GetWorldBayBounds()}");

            // Points is the only score owner (RunDirector always creates it).
            Points points = FindFirstObjectByType<Points>();
            if (points == null)
            {
                Debug.LogError("[Park] No Points object — RunDirector missing?");
                scoreLocked = false;
                return false;
            }

            ParkResult result = points.AwardPark(accuracy, player.Speed);
            Lives lives = FindFirstObjectByType<Lives>();
            result.LivesRemaining = lives != null ? lives.Current : 3;

            GameplayBus.Ensure().RaiseParkConfirmed(result);
            return true;
        }

        private bool IsParkReady(CarController player, out float overlap, out string denyReason)
        {
            overlap = ComputeOverlapPercent(player);
            currentOverlap = overlap;

            if (player.Speed > maxSpeedToPark)
            {
                denyReason = $"still rolling (speed {player.Speed:F2} > {maxSpeedToPark:F2})";
                return false;
            }

            Bounds bay = GetWorldBayBounds();
            Bounds loose = bay;
            loose.Expand(centerInBayPadding * 2f);

            Vector3 pos = player.transform.position;
            bool centerInLoose = loose.Contains(new Vector3(pos.x, pos.y, bay.center.z));
            bool enoughOverlap = overlap >= minOverlapToConfirm;

            // Center-in-bay is the primary "I'm in the stall" test; overlap is backup.
            if (!centerInLoose && !enoughOverlap)
            {
                denyReason =
                    $"not in green bay (overlap {overlap:P0}, " +
                    $"car {pos}, bay {bay.center} size {bay.size})";
                return false;
            }

            denyReason = null;
            return true;
        }

        private Bounds GetWorldBayBounds()
        {
            Vector3 center = transform.position;
            Vector2 size = bayWorldSize;

            if (zoneCollider != null)
            {
                // Prefer live collider bounds once sized correctly.
                Bounds b = zoneCollider.bounds;
                if (b.size.x > 0.2f && b.size.y > 0.2f)
                {
                    return b;
                }

                size = zoneCollider.size;
            }

            return new Bounds(center, new Vector3(size.x, size.y, 1f));
        }

        private static CarController FindPlayerCar()
        {
            // Prefer stage-owned player (always the current spawn).
            ParallelParkStage stage = FindFirstObjectByType<ParallelParkStage>();
            if (stage != null && stage.PlayerDrive != null)
            {
                return stage.PlayerDrive;
            }

            MainGameLevelSetup level = FindFirstObjectByType<MainGameLevelSetup>();
            if (level != null && level.PlayerController != null)
            {
                return level.PlayerController;
            }

            GameObject named = GameObject.Find(SceneFlow.PlayerCarName);
            if (named != null)
            {
                CarController c = named.GetComponent<CarController>();
                if (c != null)
                {
                    return c;
                }
            }

            return FindFirstObjectByType<CarController>();
        }

        private static bool WasParkKeyPressed()
        {
            try
            {
                // P only — Enter is reserved for result banners (retry / game over).
                return UnityEngine.Input.GetKeyDown(KeyCode.P);
            }
            catch
            {
                return false;
            }
        }

        private float EvaluateAccuracy(CarController car, float overlap)
        {
            float overlapScore = Mathf.Clamp01(Mathf.Max(overlap, 0.35f));

            float angleErr = Mathf.Abs(Mathf.DeltaAngle(
                car.transform.eulerAngles.z,
                transform.eulerAngles.z));
            float angleScore = 1f - Mathf.Clamp01(angleErr / 35f);

            Bounds bay = GetWorldBayBounds();
            Vector2 center = bay.center;
            Vector2 half = bay.extents;
            Vector2 carPos = car.transform.position;
            float latScore = 1f - Mathf.Clamp01(Mathf.Abs(carPos.x - center.x) / Mathf.Max(0.05f, half.x));
            float longScore = 1f - Mathf.Clamp01(Mathf.Abs(carPos.y - center.y) / Mathf.Max(0.05f, half.y));

            return Mathf.Clamp01(
                overlapScore * 0.45f
                + angleScore * 0.25f
                + latScore * 0.15f
                + longScore * 0.15f);
        }

        private float ComputeOverlapPercent(CarController car)
        {
            if (car == null)
            {
                return 0f;
            }

            Bounds zoneBounds = GetWorldBayBounds();
            Collider2D carCollider = car.GetComponent<Collider2D>()
                ?? car.GetComponentInChildren<Collider2D>();

            Bounds carBounds;
            if (carCollider != null)
            {
                carBounds = carCollider.bounds;
            }
            else
            {
                CarDefinition def = car.GetComponent<CarVehicle>()?.Definition;
                float w = def != null ? def.WorldWidth : 1.8f;
                float h = def != null ? def.WorldLength : 4.5f;
                carBounds = new Bounds(car.transform.position, new Vector3(w, h, 0.1f));
            }

            float overlapWidth = Mathf.Max(
                0f,
                Mathf.Min(carBounds.max.x, zoneBounds.max.x) - Mathf.Max(carBounds.min.x, zoneBounds.min.x));
            float overlapHeight = Mathf.Max(
                0f,
                Mathf.Min(carBounds.max.y, zoneBounds.max.y) - Mathf.Max(carBounds.min.y, zoneBounds.min.y));
            float overlapArea = overlapWidth * overlapHeight;
            float carArea = Mathf.Max(0.01f, carBounds.size.x * carBounds.size.y);
            return overlapArea / carArea;
        }
    }
}
