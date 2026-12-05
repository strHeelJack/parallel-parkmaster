using ExpertParkmaster.Core;
using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Fail event object: hazard → lose life → CURB/CRASH/GAME OVER + coach line → retry/exit.
    /// Listens only to <see cref="GameplayBus.HazardHit"/>.
    /// </summary>
    public class FailFlow : MonoBehaviour
    {
        [SerializeField] private float holdSeconds = 3.5f;
        [SerializeField] private float cooldownSeconds = 0.55f;

        private GameplayBus bus;
        private Lives lives;
        private DrivingGate gate;
        private CrashLifeOverlay failScreen;
        private float cooldown;
        private bool busy;

        public bool IsBusy => busy;

        public void Bind(GameplayBus gameplayBus, Lives livesObject, DrivingGate drivingGate)
        {
            Unhook();
            bus = gameplayBus;
            lives = livesObject;
            gate = drivingGate;
            if (bus != null)
            {
                bus.HazardHit += OnHazard;
            }
        }

        private void OnDestroy() => Unhook();

        private void Unhook()
        {
            if (bus != null)
            {
                bus.HazardHit -= OnHazard;
            }
        }

        private void Update()
        {
            if (cooldown > 0f)
            {
                cooldown -= Time.unscaledDeltaTime;
            }
        }

        private void OnHazard(string label)
        {
            if (busy || cooldown > 0f)
            {
                return;
            }

            WinFlow win = FindFirstObjectByType<WinFlow>();
            if (win != null && win.IsBusy)
            {
                return;
            }

            if (lives == null || !lives.LoseOne())
            {
                return;
            }

            busy = true;
            cooldown = cooldownSeconds;
            gate?.Halt();
            EnsureFailScreen();

            string hazard = string.IsNullOrEmpty(label) ? "crash" : label;
            string coach = CoachLines.ForHazard(hazard);
            Debug.Log($"[FailFlow] '{hazard}' lives={lives.Current} coach={coach}");

            try
            {
                if (lives.IsDepleted)
                {
                    failScreen.ShowGameOver(hazard, coach, null);
                }
                else
                {
                    failScreen.Show(hazard, lives.Current, coach, null);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[FailFlow] screen failed: {e.Message}");
                ResultOverlayService.ForceHideAll();
            }

            Invoke(nameof(FinishFailHold), holdSeconds);
        }

        private void FinishFailHold()
        {
            ResultOverlayService.ForceHideAll();
            failScreen?.ForceHide();
            busy = false;

            if (lives != null && lives.IsDepleted)
            {
                bus?.RaiseGameOverExit();
            }
            else
            {
                bus?.RaiseRetryStage();
            }
        }

        private void EnsureFailScreen()
        {
            failScreen = FindFirstObjectByType<CrashLifeOverlay>(FindObjectsInactive.Include);
            if (failScreen == null)
            {
                GameObject go = ResultOverlayService.CreateOverlayRoot("CrashLifeOverlay");
                failScreen = go.AddComponent<CrashLifeOverlay>();
            }

            failScreen.BuildUi(null);
        }
    }
}
