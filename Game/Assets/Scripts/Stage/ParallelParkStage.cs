using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.Input;
using ExpertParkmaster.Monetization;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Stage
{
    /// <summary>
    /// One parallel-park challenge: owns spawning of player car, lead car, curb, green bay, and camera frame.
    /// Does not own lives, score math, or result screens — those stay on the session/run.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ParallelParkStage : MonoBehaviour
    {
        [SerializeField] private VehicleCatalogData catalog;
        [SerializeField] private Transform carsRoot;
        [SerializeField] private Transform parkingTargetSlot;

        // --- Runtime stage state (filled by Build) ---
        private int stageIndex = 1;
        private string lastLeadId;
        private Vector3 playerSpawn;
        private Vector3 leadSpawn;
        private VehicleKindData leadKind;

        private CarController playerDrive;
        private CarVehicle playerCar;
        private CarVehicle leadCar;
        private Curb curb;
        private ParkingZone bay;

        // --- Public read API for session / HUD ---
        public int StageIndex => stageIndex;
        public CarController PlayerDrive => playerDrive;
        public CarVehicle PlayerCar => playerCar;
        public CarVehicle LeadCar => leadCar;
        public Curb Curb => curb;
        public ParkingZone Bay => bay;
        public Vector3 PlayerSpawn => playerSpawn;
        public Vector3 LeadSpawn => leadSpawn;
        public string LeadDisplayName => leadKind != null ? leadKind.DisplayName : "Lead";

        /// <summary>Cache catalog + hierarchy roots. No world spawn here.</summary>
        public void Initialize(VehicleCatalogData catalogData, Transform cars, Transform bayParent)
        {
            catalog = catalogData != null ? catalogData : VehicleCatalog.Data;
            carsRoot = cars;
            parkingTargetSlot = bayParent;
            EnsureCarsRoot();
        }

        /// <summary>Build stage 1 (or current index) from scratch.</summary>
        public void BuildFresh(int index)
        {
            stageIndex = Mathf.Max(1, index);
            if (index <= 1)
            {
                lastLeadId = null;
            }

            TeardownStageObjects();
            SpawnCars();
            SpawnCurb();
            SpawnBay();
            FrameCamera();
            DisablePaintOnlyFloorHazards();
            Debug.Log($"[Stage] Built stage {stageIndex} lead='{LeadDisplayName}'");
        }

        /// <summary>Next challenge: new lead when possible, same player pick.</summary>
        public void Advance()
        {
            stageIndex++;
            BuildFresh(stageIndex);
        }

        /// <summary>Same geometry — cars back to spawn only (after curb/crash with lives left).</summary>
        public void RetrySpawnOnly()
        {
            if (playerDrive != null)
            {
                playerDrive.ResetTo(playerSpawn, ParallelParkLayout.ReadyAngleDegrees);
            }

            if (leadCar != null)
            {
                // Lead owns its kinematic body pose.
                leadCar.ResetPose(leadSpawn, ParallelParkLayout.ReadyAngleDegrees);
            }

            FrameCamera();
        }

        /// <summary>Destroy cars/curb/bay under the stage roots before rebuild.</summary>
        public void TeardownStageObjects()
        {
            Curb.DestroyAllGameplayCurbs();

            if (carsRoot != null)
            {
                for (int i = carsRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(carsRoot.GetChild(i).gameObject);
                }
            }

            Transform bayParent = parkingTargetSlot != null ? parkingTargetSlot : carsRoot;
            if (bayParent != null)
            {
                for (int i = bayParent.childCount - 1; i >= 0; i--)
                {
                    Transform child = bayParent.GetChild(i);
                    if (child != null && child.name == SceneFlow.ParkingTargetName)
                    {
                        Destroy(child.gameObject);
                    }
                }
            }

            playerDrive = null;
            playerCar = null;
            leadCar = null;
            curb = null;
            bay = null;
        }

        // --- Spawn: each object configures its own colliders ---

        private void SpawnCars()
        {
            EnsureCarsRoot();
            catalog ??= VehicleCatalog.Data;

            // Resolve player kind from selection (fallback to default playable).
            string playerId = CarSelectionState.SelectedId;
            PlayableVehicleKindData playerKind = catalog != null
                ? catalog.GetPlayable(playerId)
                : VehicleCatalog.GetPlayable(playerId);
            if (playerKind == null)
            {
                playerId = PlayerVehicleCatalog.DefaultId;
                playerKind = VehicleCatalog.GetPlayable(playerId);
            }

            // Random lead ≠ player (and ≠ last lead when possible).
            leadKind = catalog != null
                ? catalog.PickRandomParked(playerId, lastLeadId)
                : VehicleCatalog.PickRandomParked(playerId, lastLeadId);
            if (leadKind == null)
            {
                leadKind = VehicleCatalog.GetAny(ParkingChallengeRng.PickLeadCar(playerId));
            }

            lastLeadId = leadKind != null ? leadKind.VehicleId : null;

            CarDefinition playerDef = playerKind.CreateDefinition();
            CarDefinition leadDef = leadKind.CreateDefinition();
            leadSpawn = ParallelParkLayout.LeadReady;
            playerSpawn = ParallelParkLayout.PlayerReady(playerDef, leadDef);

            // Lead first so curb can read live bounds.
            GameObject leadGo = VehicleSpawnUtility.Spawn(
                leadKind,
                carsRoot,
                leadSpawn,
                ParallelParkLayout.ReadyAngleDegrees,
                drivable: false);
            leadGo.name = SceneFlow.LeadCarName;
            leadCar = leadGo.GetComponent<CarVehicle>();
            // Lead owns kinematic solid box + "crash" label.
            leadCar.ConfigureAsLead();

            GameObject playerGo = VehicleSpawnUtility.Spawn(
                playerKind,
                carsRoot,
                playerSpawn,
                ParallelParkLayout.ReadyAngleDegrees,
                drivable: true);
            playerGo.name = SceneFlow.PlayerCarName;
            playerCar = playerGo.GetComponent<CarVehicle>();
            playerDrive = playerGo.GetComponent<CarController>();
            if (playerDrive == null)
            {
                playerDrive = playerGo.AddComponent<CarController>();
            }

            // Player owns dynamic solid box + contact events.
            playerCar.ConfigureAsPlayer();

            // Teaching geometry lines (player only).
            ParkingGeometryGuides guides = playerGo.GetComponent<ParkingGeometryGuides>();
            if (guides == null)
            {
                guides = playerGo.AddComponent<ParkingGeometryGuides>();
            }

            guides.Configure(playerDrive);

            Debug.Log(
                $"[Stage] Cars ready player={playerKind.DisplayName} lead={leadKind.DisplayName} " +
                $"playerBox={playerCar.BodyCollider?.size} leadBox={leadCar.BodyCollider?.size}");
        }

        private void SpawnCurb()
        {
            // Curb class owns paint + solid strip + curb fail.
            curb = Curb.SpawnBesideLead(carsRoot, leadCar);
        }

        private void SpawnBay()
        {
            if (leadCar == null)
            {
                return;
            }

            Transform parent = parkingTargetSlot != null ? parkingTargetSlot : carsRoot;
            var zone = new GameObject(SceneFlow.ParkingTargetName);
            zone.transform.SetParent(parent, false);
            zone.transform.localScale = Vector3.one;
            zone.transform.position = ParallelParkLayout.ParkingBayCenter(leadCar.Definition);
            zone.transform.rotation = Quaternion.Euler(0f, 0f, ParallelParkLayout.ReadyAngleDegrees);

            CarDefinition bayCar = ParallelParkLayout.ParkingBayDefinition;
            Vector2 baySize = ParallelParkLayout.ParkingBaySize(bayCar);

            // Visual child: scale art without scaling trigger meters.
            var visual = new GameObject("BayVisual");
            visual.transform.SetParent(zone.transform, false);
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = CompassSquareSprites.CreateBayOutline(bayCar, new Color(0.15f, 1f, 0.35f, 1f));
            renderer.sortingOrder = 8;
            if (renderer.sprite != null)
            {
                Vector2 spriteSize = renderer.sprite.bounds.size;
                if (spriteSize.x > 0.01f && spriteSize.y > 0.01f)
                {
                    visual.transform.localScale = new Vector3(
                        baySize.x / spriteSize.x,
                        baySize.y / spriteSize.y,
                        1f);
                }
            }

            // Bay owns trigger collider (not solid — car can enter).
            var col = zone.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = baySize;

            var rb = zone.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;

            bay = zone.AddComponent<ParkingZone>();
            // Score is owned by Points via bus — no ScoreManager configure needed.
            bay.SetBayWorldSize(baySize);
        }

        private void FrameCamera()
        {
            ParkingCameraController cam = FindFirstObjectByType<ParkingCameraController>();
            if (cam == null || playerDrive == null || leadCar == null)
            {
                return;
            }

            CarDefinition playerDef = playerCar != null ? playerCar.Definition : null;
            CarDefinition leadDef = leadCar.Definition;
            if (playerDef == null || leadDef == null)
            {
                cam.Configure(playerDrive.transform, ParkingCameraMode.FixedLot);
                return;
            }

            // Fit camera to cars + bay first (curb X only — do not force camera from short curb).
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            ParkingCameraController.EncapsulateCarAabb(ref min, ref max, playerSpawn, playerDef.WorldWidth, playerDef.WorldLength);
            ParkingCameraController.EncapsulateCarAabb(ref min, ref max, leadSpawn, leadDef.WorldWidth, leadDef.WorldLength);
            ParkingCameraController.EncapsulateRectCenter(
                ref min,
                ref max,
                ParallelParkLayout.ParkingBayCenter(leadDef),
                ParallelParkLayout.ParkingBaySize(ParallelParkLayout.ParkingBayDefinition));

            // Include curb X so the strip stays on-screen horizontally.
            if (curb != null)
            {
                Bounds cb = curb.WorldBounds;
                min.x = Mathf.Min(min.x, cb.min.x);
                max.x = Mathf.Max(max.x, cb.max.x);
            }

            if (float.IsInfinity(min.x))
            {
                return;
            }

            cam.Configure(playerDrive.transform, ParkingCameraMode.FixedLot);
            cam.FramePlayable(min, max);

            // After framing: stretch curb to the full camera view (top edge → bottom edge).
            // Content-only fit left a gap under the bay where UI pad / min ortho still shows lot.
            if (curb != null)
            {
                curb.FitToCameraView(cam, bleed: 0.5f);
            }
        }

        /// <summary>Floor paint props are art only — never solid hazards.</summary>
        private static void DisablePaintOnlyFloorHazards()
        {
            string[] killNames =
            {
                "LeftCurb", "BoundaryRight", "BoundaryTop", "BoundaryBottom", "BoundaryLeft",
            };

            int n = 0;
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < killNames.Length; i++)
            {
                for (int t = 0; t < all.Length; t++)
                {
                    Transform tr = all[t];
                    if (tr == null || tr.name != killNames[i])
                    {
                        continue;
                    }

                    if (tr.GetComponent<Curb>() != null || tr.GetComponentInParent<CarVehicle>() != null)
                    {
                        continue;
                    }

                    tr.gameObject.SetActive(false);
                    n++;
                }
            }

            if (n > 0)
            {
                Debug.Log($"[Stage] Deactivated {n} paint-only Floor prop(s).");
            }
        }

        private void EnsureCarsRoot()
        {
            if (carsRoot != null)
            {
                return;
            }

            GameObject root = GameObject.Find(SceneFlow.GameplayRoot);
            if (root == null)
            {
                root = new GameObject(SceneFlow.GameplayRoot);
            }

            Transform cars = root.transform.Find(SceneFlow.MainGameCarsRoot);
            carsRoot = cars != null ? cars : new GameObject(SceneFlow.MainGameCarsRoot).transform;
            carsRoot.SetParent(root.transform, false);
        }

        /// <summary>Bind pedals / discrete steer to the player drive on this stage.</summary>
        public void WireInput()
        {
            if (playerDrive == null)
            {
                return;
            }

            CarInputAggregator aggregator = FindFirstObjectByType<CarInputAggregator>();
            aggregator?.Bind(playerDrive);

            TrainingModeManager training = FindFirstObjectByType<TrainingModeManager>();
            LessonUnlockService unlocks = FindFirstObjectByType<LessonUnlockService>();
            training?.Configure(playerDrive, unlocks);
            training?.TrySetLesson(LessonType.ParallelParking);

            TransmissionController gear = TransmissionController.Ensure();
            aggregator?.BindTransmission(gear);

            FindFirstObjectByType<SteeringGestureInput>()?.Configure(aggregator, training);
            FindFirstObjectByType<DesktopLuxuryInput>()?.Configure(aggregator, training);

            DiscreteSteeringInput discrete = FindFirstObjectByType<DiscreteSteeringInput>();
            if (discrete == null)
            {
                GameObject systems = GameObject.Find(SceneFlow.SystemsRoot);
                if (systems != null)
                {
                    discrete = systems.AddComponent<DiscreteSteeringInput>();
                }
            }

            discrete?.Configure(aggregator, training);
            discrete?.BindPlayer(playerDrive);
            discrete?.ResetToStraight();
            FindFirstObjectByType<PlayModeInputHud>()?.Configure(aggregator);
        }
    }
}
