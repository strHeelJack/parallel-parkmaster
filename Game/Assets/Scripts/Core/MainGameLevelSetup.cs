using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.Input;
using ExpertParkmaster.Monetization;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Main game level bootstrap — spawns exactly one player car and one random lead car.
    /// Wire slots and catalog in the Inspector.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class MainGameLevelSetup : MonoBehaviour
    {
        [SerializeField] private VehicleCatalogData catalog;
        [SerializeField] private Transform carsRoot;
        [SerializeField] private Transform playerSlot;
        [SerializeField] private Transform leadSlot;
        [SerializeField] private Transform parkingTargetSlot;
        [SerializeField] private ParkingSessionController session;

        private CarController playerController;
        private CarVehicle leadVehicle;
        private VehicleKindData leadKind;
        private Vector3 playerSpawn;
        private Vector3 leadSpawn;

        public CarController PlayerController => playerController;
        public CarVehicle LeadVehicle => leadVehicle;

        private void Awake()
        {
            catalog ??= VehicleCatalog.Data;
            session ??= FindFirstObjectByType<ParkingSessionController>();
            EnsureRoots();
        }

        private void Start()
        {
            CarSelectionState.Load();
            SpawnLevelCars();
            CreateParkingTarget();
            WireInputSystems();
            WireSession();
        }

        private void EnsureRoots()
        {
            if (carsRoot == null)
            {
                GameObject root = GameObject.Find(SceneFlow.GameplayRoot);
                if (root == null)
                {
                    root = new GameObject(SceneFlow.GameplayRoot);
                }

                Transform cars = root.transform.Find(SceneFlow.MainGameCarsRoot);
                carsRoot = cars != null ? cars : new GameObject(SceneFlow.MainGameCarsRoot).transform;
                carsRoot.SetParent(root.transform, false);
            }

            if (playerSlot == null)
            {
                playerSlot = carsRoot.Find(SceneFlow.PlayerCarName);
            }

            if (leadSlot == null)
            {
                leadSlot = carsRoot.Find(SceneFlow.LeadCarName);
            }
        }

        private void SpawnLevelCars()
        {
            ClearChildren(carsRoot);

            string playerId = CarSelectionState.SelectedId;
            PlayableVehicleKindData playerKind = catalog != null
                ? catalog.GetPlayable(playerId)
                : VehicleCatalog.GetPlayable(playerId);

            if (playerKind == null)
            {
                Debug.LogWarning("[MainGame] Missing playable kind — using catalog fallback.");
                playerId = PlayerVehicleCatalog.DefaultId;
                playerKind = VehicleCatalog.GetPlayable(playerId);
            }

            leadKind = catalog != null
                ? catalog.PickRandomParked(playerId)
                : VehicleCatalog.PickRandomParked(playerId);

            if (leadKind == null)
            {
                leadKind = VehicleCatalog.GetAny(ParkingChallengeRng.PickLeadCar(playerId));
            }

            CarDefinition playerDef = playerKind.CreateDefinition();
            CarDefinition leadDef = leadKind.CreateDefinition();

            leadSpawn = MainGameLayout.LeadReady;
            playerSpawn = MainGameLayout.PlayerReady(playerDef, leadDef);

            GameObject leadObject = VehicleSpawnUtility.Spawn(
                leadKind,
                carsRoot,
                leadSpawn,
                MainGameLayout.ReadyAngleDegrees,
                drivable: false);
            leadObject.name = SceneFlow.LeadCarName;
            leadVehicle = leadObject.GetComponent<CarVehicle>();
            EnsureLeadHazard(leadObject);

            GameObject playerObject = VehicleSpawnUtility.Spawn(
                playerKind,
                carsRoot,
                playerSpawn,
                MainGameLayout.ReadyAngleDegrees,
                drivable: true);
            playerObject.name = SceneFlow.PlayerCarName;
            playerController = playerObject.GetComponent<CarController>();
            if (playerController == null)
            {
                // Prefab edge case: ensure a drivable controller exists.
                playerController = playerObject.AddComponent<CarController>();
            }

            Rigidbody2D playerBody = playerObject.GetComponent<Rigidbody2D>();
            if (playerBody != null)
            {
                playerBody.bodyType = RigidbodyType2D.Dynamic;
                playerBody.simulated = true;
                playerBody.WakeUp();
            }

            Debug.Log(
                $"[MainGame] Player: {playerKind.DisplayName} | Lead: {leadKind.DisplayName} | " +
                $"scale=1u:1m L≈{GameScale.CompactWheelbaseM:F2}m ortho={GameScale.MainGameOrthoSize}");

            // Geometry guides: bumpers, centerline, steer arc (player only).
            ParkingGeometryGuides guides = playerObject.GetComponent<ParkingGeometryGuides>();
            if (guides == null)
            {
                guides = playerObject.AddComponent<ParkingGeometryGuides>();
            }

            guides.Configure(playerController);

            // Curb scale reference (right of lead lane).
            float laneHalf = leadDef.WorldWidth * 0.5f;
            Transform env = GameObject.Find(SceneFlow.EnvironmentRoot)?.transform ?? carsRoot;
            ParkingCurb.Spawn(env, leadSpawn, laneHalf);

            ParkingCameraController cameraController = FindFirstObjectByType<ParkingCameraController>();
            cameraController?.Configure(
                playerController.transform,
                ParkingCameraMode.FixedLot,
                new Vector3(0f, GameScale.MainGameOrthoSize * 0.15f, -10f));
        }

        private void CreateParkingTarget()
        {
            if (leadVehicle == null)
            {
                return;
            }

            Transform parent = parkingTargetSlot != null ? parkingTargetSlot : carsRoot;
            var zone = new GameObject(SceneFlow.ParkingTargetName);
            zone.transform.SetParent(parent, false);
            zone.transform.position = MainGameLayout.ParkingBay(leadVehicle.Definition);
            zone.transform.rotation = Quaternion.Euler(0f, 0f, MainGameLayout.ReadyAngleDegrees);

            CarDefinition bayCar = MainGameLayout.ParkingBayDefinition;
            Vector2 baySize = MainGameLayout.ParkingBaySize(bayCar);

            var renderer = zone.AddComponent<SpriteRenderer>();
            renderer.sprite = CompassSquareSprites.CreateBayOutline(
                bayCar,
                new Color(0.2f, 0.85f, 0.4f, 0.9f));
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = baySize;

            var collider = zone.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = baySize;
            ParkingZone zoneBehaviour = zone.AddComponent<ParkingZone>();
            ScoreManager scoring = FindFirstObjectByType<ScoreManager>();
            zoneBehaviour.Configure(scoring);
        }

        private void WireInputSystems()
        {
            if (playerController == null)
            {
                return;
            }

            CarInputAggregator aggregator = FindFirstObjectByType<CarInputAggregator>();
            aggregator?.Bind(playerController);

            TrainingModeManager training = FindFirstObjectByType<TrainingModeManager>();
            LessonUnlockService unlocks = FindFirstObjectByType<LessonUnlockService>();
            training?.Configure(playerController, unlocks);
            training?.TrySetLesson(LessonType.ParallelParking);

            FindFirstObjectByType<SteeringGestureInput>()?.Configure(aggregator, training);
            FindFirstObjectByType<DesktopLuxuryInput>()?.Configure(aggregator, training);
            DiscreteSteeringInput discrete = FindFirstObjectByType<DiscreteSteeringInput>();
            if (discrete == null)
            {
                // Older scenes: attach discrete wheel notches at runtime.
                GameObject systems = GameObject.Find(SceneFlow.SystemsRoot);
                if (systems != null)
                {
                    discrete = systems.AddComponent<DiscreteSteeringInput>();
                }
            }

            discrete?.Configure(aggregator, training);
            discrete?.BindPlayer(playerController);
            discrete?.ResetToStraight();
            FindFirstObjectByType<PlayModeInputHud>()?.Configure(aggregator);
        }

        private void WireSession()
        {
            if (session == null || playerController == null || leadVehicle == null)
            {
                return;
            }

            session.Configure(
                playerController,
                FindFirstObjectByType<ScoreManager>(),
                playerSpawn,
                MainGameLayout.ReadyAngleDegrees,
                FindFirstObjectByType<CarInputAggregator>(),
                FindFirstObjectByType<CrashLifeOverlay>(),
                leadVehicle,
                leadSpawn,
                catalog != null ? catalog.StartingLives : SceneFlow.StartingLives);
        }

        public void ResetCarsToSpawn()
        {
            if (playerController != null)
            {
                playerController.ResetTo(playerSpawn, MainGameLayout.ReadyAngleDegrees);
            }

            if (leadVehicle != null)
            {
                leadVehicle.transform.SetPositionAndRotation(
                    leadSpawn,
                    Quaternion.Euler(0f, 0f, MainGameLayout.ReadyAngleDegrees));
            }
        }

        private static void EnsureLeadHazard(GameObject leadObject)
        {
            if (leadObject.GetComponent<ParkingHazard>() == null)
            {
                var hazard = leadObject.AddComponent<ParkingHazard>();
            }
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null)
            {
                return;
            }

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}