using ExpertParkmaster.Core;
using ExpertParkmaster.Input;
using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// Three lives per level. Crash costs one life, resets both cars, game over returns to character select.
    /// </summary>
    public class ParkingSessionController : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private CrashLifeOverlay crashOverlay;
        [SerializeField] private MainGameLevelSetup levelSetup;
        [SerializeField] private Vector3 spawnPosition = Vector3.zero;
        [SerializeField] private float spawnAngle;
        [SerializeField] private int startingLives = SceneFlow.StartingLives;
        [SerializeField] private float winResetDelaySeconds = 2f;
        [SerializeField] private string vehicleSelectSceneName = SceneFlow.VehicleSelectScene;

        private Text scoreLabel;
        private int livesRemaining;
        private int failCount;
        private float failCooldown;
        private float winResetTimer;
        private bool crashShowing;

        public int FailCount => failCount;
        public int LivesRemaining => livesRemaining;

        public void Configure(
            CarController target,
            ScoreManager scoring,
            Vector3 spawn,
            float angle,
            CarInputAggregator aggregator = null,
            CrashLifeOverlay overlay = null,
            CarVehicle leadVehicle = null,
            Vector3 leadSpawn = default,
            int lives = SceneFlow.StartingLives)
        {
            car = target;
            scoreManager = scoring;
            spawnPosition = spawn;
            spawnAngle = angle;
            inputAggregator = aggregator;
            crashOverlay = overlay;
            startingLives = lives;
            levelSetup ??= FindFirstObjectByType<MainGameLevelSetup>();
        }

        private void Awake()
        {
            scoreLabel = GameObject.Find("ScoreLabel")?.GetComponent<Text>()
                ?? GameObject.Find("HudLabel")?.GetComponent<Text>();
            scoreManager ??= FindFirstObjectByType<ScoreManager>();
            car ??= FindFirstObjectByType<CarController>();
            inputAggregator ??= FindFirstObjectByType<CarInputAggregator>();
            crashOverlay ??= FindFirstObjectByType<CrashLifeOverlay>();
            levelSetup ??= FindFirstObjectByType<MainGameLevelSetup>();
        }

        private void OnEnable()
        {
            if (scoreManager != null)
            {
                scoreManager.ParkingScored += OnParkingScored;
            }
        }

        private void OnDisable()
        {
            if (scoreManager != null)
            {
                scoreManager.ParkingScored -= OnParkingScored;
            }
        }

        private void Start()
        {
            livesRemaining = startingLives;
            ResetLevelCars();
            RefreshLabel($"Lives: {livesRemaining} — park behind the lead car!");
        }

        private void Update()
        {
            if (crashShowing)
            {
                return;
            }

            if (failCooldown > 0f)
            {
                failCooldown -= Time.deltaTime;
            }

            if (winResetTimer > 0f)
            {
                winResetTimer -= Time.deltaTime;
                if (winResetTimer <= 0f)
                {
                    ResetLevelCars();
                    RefreshLabel($"Lives: {livesRemaining} — parked! Try again.");
                }
            }
        }

        public void RegisterFail(string hazardLabel)
        {
            if (crashShowing || failCooldown > 0f || car == null || crashOverlay == null)
            {
                return;
            }

            failCooldown = 0.6f;
            failCount++;
            livesRemaining = Mathf.Max(0, livesRemaining - 1);
            crashShowing = true;
            SetDrivingEnabled(false);

            Debug.Log($"[Parking] Crash #{failCount}: {hazardLabel}. Lives left: {livesRemaining}");

            if (livesRemaining <= 0)
            {
                crashOverlay.ShowGameOver(OnCrashOverlayDismissed);
            }
            else
            {
                crashOverlay.Show(livesRemaining, OnCrashOverlayDismissed);
            }
        }

        private void OnCrashOverlayDismissed()
        {
            crashShowing = false;

            if (livesRemaining <= 0)
            {
                SceneManager.LoadScene(vehicleSelectSceneName);
                return;
            }

            ResetLevelCars();
            SetDrivingEnabled(true);
            RefreshLabel($"Lives: {livesRemaining} — park behind the lead car!");
        }

        private void OnParkingScored(int score, int parksCompleted)
        {
            winResetTimer = winResetDelaySeconds;
            RefreshLabel($"Parked! Score {score} — #{parksCompleted}. Lives: {livesRemaining}");
        }

        private void ResetLevelCars()
        {
            if (levelSetup != null)
            {
                levelSetup.ResetCarsToSpawn();
                return;
            }

            car?.ResetTo(spawnPosition, spawnAngle);
        }

        private void SetDrivingEnabled(bool enabled)
        {
            if (inputAggregator != null)
            {
                inputAggregator.enabled = enabled;
            }
        }

        private void RefreshLabel(string message)
        {
            if (scoreLabel != null)
            {
                scoreLabel.text = message;
            }
        }
    }
}