using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.Game;
using ExpertParkmaster.Stage;
using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Thin MainGame scene entry.
    /// Stage content → <see cref="ParallelParkStage"/>.
    /// Events / lives / points / win-fail → <see cref="RunDirector"/>.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class MainGameLevelSetup : MonoBehaviour
    {
        [SerializeField] private VehicleCatalogData catalog;
        [SerializeField] private Transform carsRoot;
        [SerializeField] private Transform parkingTargetSlot;
        [SerializeField] private ParallelParkStage stage;
        [SerializeField] private RunDirector runDirector;

        // --- Facade for existing callers ---
        public CarController PlayerController => stage != null ? stage.PlayerDrive : null;
        public CarVehicle LeadVehicle => stage != null ? stage.LeadCar : null;
        public int StageIndex => stage != null ? stage.StageIndex : 1;
        public string CurrentLeadDisplayName => stage != null ? stage.LeadDisplayName : "Lead";

        private void Awake()
        {
            GameplayPhysics2D.BootstrapProject();
            catalog ??= VehicleCatalog.Data;

            // Stage owns cars / curb / bay.
            stage ??= GetComponent<ParallelParkStage>();
            if (stage == null)
            {
                stage = gameObject.AddComponent<ParallelParkStage>();
            }

            EnsureCarsRoot();
            stage.Initialize(catalog, carsRoot, parkingTargetSlot);

            // RunDirector owns bus + lives + points + win/fail flows.
            runDirector = FindFirstObjectByType<RunDirector>();
            if (runDirector == null)
            {
                GameObject systems = GameObject.Find(SceneFlow.SystemsRoot);
                if (systems == null)
                {
                    systems = gameObject;
                }

                runDirector = systems.GetComponent<RunDirector>() ?? systems.AddComponent<RunDirector>();
            }
        }

        private void Start()
        {
            ResultOverlayService.ForceHideAll();
            CarSelectionState.Load();

            stage.BuildFresh(1);
            stage.WireInput();
            runDirector?.OnStageReady();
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

        public void ResetCarsToSpawn()
        {
            stage?.RetrySpawnOnly();
        }

        /// <summary>Next stage: new lead / bay / curb via ParallelParkStage.</summary>
        public void AdvanceToNextStage()
        {
            if (stage == null)
            {
                return;
            }

            Debug.Log($"[MainGame] Advancing to stage {stage.StageIndex + 1}.");
            stage.Advance();
            stage.WireInput();
            runDirector?.OnStageReady();
        }

        public void RestartRunFromStageOne()
        {
            Debug.Log("[MainGame] Restart run at stage 1.");
            stage?.BuildFresh(1);
            stage?.WireInput();
            runDirector?.OnStageReady();
        }

        /// <summary>Same stage after curb/crash with lives remaining.</summary>
        public void RetryCurrentStage()
        {
            stage?.RetrySpawnOnly();
            stage?.WireInput();
            runDirector?.OnStageReady();
        }
    }
}
