using ExpertParkmaster.Audio;
using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.Haptics;
using ExpertParkmaster.Input;
using ExpertParkmaster.Stage;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Sole MainGame run brain: bus, lives, points, gate, HUD, win/fail flows, stage hooks.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class RunDirector : MonoBehaviour
    {
        [SerializeField] private VehicleCatalogData catalog;
        [SerializeField] private ParallelParkStage stage;
        [SerializeField] private MainGameLevelSetup levelSetup;
        [SerializeField] private string vehicleSelectScene = SceneFlow.VehicleSelectScene;

        private GameplayBus bus;
        private Lives lives;
        private Points points;
        private DrivingGate gate;
        private HudView hud;
        private FailFlow failFlow;
        private WinFlow winFlow;
        private ParkingHapticsDriver haptics;

        public Lives Lives => lives;
        public Points Points => points;
        public GameplayBus Bus => bus;
        public DrivingGate Gate => gate;
        public ParallelParkStage Stage => stage;

        private void Awake()
        {
            GameplayPhysics2D.BootstrapProject();
            catalog ??= VehicleCatalog.Data;
            levelSetup ??= FindFirstObjectByType<MainGameLevelSetup>();
            stage ??= FindFirstObjectByType<ParallelParkStage>();

            bus = GameplayBus.Ensure();
            lives = GetComponent<Lives>() ?? gameObject.AddComponent<Lives>();
            points = GetComponent<Points>() ?? gameObject.AddComponent<Points>();
            gate = GetComponent<DrivingGate>() ?? gameObject.AddComponent<DrivingGate>();
            hud = GetComponent<HudView>() ?? gameObject.AddComponent<HudView>();
            failFlow = GetComponent<FailFlow>() ?? gameObject.AddComponent<FailFlow>();
            winFlow = GetComponent<WinFlow>() ?? gameObject.AddComponent<WinFlow>();
            haptics = GetComponent<ParkingHapticsDriver>() ?? gameObject.AddComponent<ParkingHapticsDriver>();
            if (GetComponent<PlayControlsBootstrap>() == null)
            {
                gameObject.AddComponent<PlayControlsBootstrap>();
            }

            if (GetComponent<TransmissionController>() == null
                && FindFirstObjectByType<TransmissionController>() == null)
            {
                gameObject.AddComponent<TransmissionController>();
            }

            GameSfx.Ensure();

            failFlow.Bind(bus, lives, gate);
            winFlow.Bind(bus, lives, gate);
            hud.Bind(lives, points, failFlow, winFlow);
            haptics.BindBus(bus);
            // Haptics prefs live in title Options; in-play keyboard H still works via OptionsMenu not required.
            // Optional dev strip: HapticDebugHud.Ensure() if you need on-device mode without reopening title.

            bus.NextStageRequested += OnNextStage;
            bus.RetryStageRequested += OnRetryStage;
            bus.GameOverExitRequested += OnGameOverExit;

            // Legacy session must not fight this brain.
            DisableLegacySession();
        }

        private void OnDestroy()
        {
            if (bus != null)
            {
                bus.NextStageRequested -= OnNextStage;
                bus.RetryStageRequested -= OnRetryStage;
                bus.GameOverExitRequested -= OnGameOverExit;
            }
        }

        private void Start()
        {
            ResultOverlayService.ForceHideAll();
            int startLives = catalog != null ? catalog.StartingLives : SceneFlow.StartingLives;
            lives.ResetRun(startLives);
            points.ResetRun();
            OnStageReady();
        }

        /// <summary>After stage spawn / rebuild — bind player, unlock drive, refresh HUD.</summary>
        public void OnStageReady()
        {
            stage = FindFirstObjectByType<ParallelParkStage>();
            levelSetup = FindFirstObjectByType<MainGameLevelSetup>();
            ResultOverlayService.ForceHideAll();

            if (stage != null && stage.PlayerDrive != null)
            {
                gate.BindPlayer(stage.PlayerDrive);
                haptics?.BindCar(stage.PlayerDrive);
            }

            hud.SetStage(stage);
            gate.Resume();
            hud.Refresh();
            Debug.Log($"[RunDirector] OnStageReady stage={stage?.StageIndex}");
        }

        private void OnNextStage()
        {
            Debug.Log("[RunDirector] Next stage");
            if (levelSetup != null)
            {
                levelSetup.AdvanceToNextStage();
            }
            else
            {
                stage?.Advance();
                stage?.WireInput();
            }

            OnStageReady();
        }

        private void OnRetryStage()
        {
            Debug.Log("[RunDirector] Retry same stage");
            if (levelSetup != null)
            {
                levelSetup.RetryCurrentStage();
            }
            else
            {
                stage?.RetrySpawnOnly();
                stage?.WireInput();
            }

            OnStageReady();
        }

        private void OnGameOverExit()
        {
            Debug.Log("[RunDirector] Game over → vehicle select");
            SceneManager.LoadScene(vehicleSelectScene);
        }

        private static void DisableLegacySession()
        {
            ParkingSessionController[] sessions =
                FindObjectsByType<ParkingSessionController>(FindObjectsInactive.Include);
            for (int i = 0; i < sessions.Length; i++)
            {
                if (sessions[i] != null)
                {
                    sessions[i].enabled = false;
                    Debug.Log("[RunDirector] Disabled legacy ParkingSessionController (bus owns run).");
                }
            }
        }
    }
}
