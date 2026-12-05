using ExpertParkmaster.UI;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Win event object: park → PARKED! + grade + coach line → next stage.
    /// Listens only to <see cref="GameplayBus.ParkConfirmed"/>.
    /// </summary>
    public class WinFlow : MonoBehaviour
    {
        [SerializeField] private float holdSeconds = 5f;
        [SerializeField] private float minHoldSeconds = 0.45f;

        private GameplayBus bus;
        private Lives lives;
        private DrivingGate gate;
        private ParkSuccessOverlay winScreen;
        private bool busy;
        private float holdLeft;
        private float minHoldLeft;

        public bool IsBusy => busy;

        public void Bind(GameplayBus gameplayBus, Lives livesObject, DrivingGate drivingGate)
        {
            Unhook();
            bus = gameplayBus;
            lives = livesObject;
            gate = drivingGate;
            if (bus != null)
            {
                bus.ParkConfirmed += OnParked;
            }
        }

        private void OnDestroy() => Unhook();

        private void Unhook()
        {
            if (bus != null)
            {
                bus.ParkConfirmed -= OnParked;
            }
        }

        private void Update()
        {
            if (!busy)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                dt = 0.02f;
            }

            if (minHoldLeft > 0f)
            {
                minHoldLeft -= dt;
            }

            holdLeft -= dt;
            bool confirm = minHoldLeft <= 0f && WasConfirm();
            if (holdLeft <= 0f || confirm)
            {
                FinishWinHold();
            }
        }

        private void OnParked(ParkResult result)
        {
            if (busy)
            {
                return;
            }

            FailFlow fail = FindFirstObjectByType<FailFlow>();
            if (fail != null && fail.IsBusy)
            {
                return;
            }

            busy = true;
            holdLeft = holdSeconds;
            minHoldLeft = minHoldSeconds;
            gate?.Halt();
            EnsureWinScreen();

            int livesLeft = lives != null ? lives.Current : result.LivesRemaining;
            ParkGrade grade = result.Grade != ParkGrade.None
                ? result.Grade
                : Points.GradeFromAccuracy(result.Accuracy);
            string coach = CoachLines.ForGrade(grade);

            Debug.Log($"[WinFlow] PARKED! grade={grade} +{result.Score} coach={coach}");

            try
            {
                winScreen.Show(
                    result.Score,
                    result.ParksCompleted,
                    livesLeft,
                    result.Accuracy,
                    grade,
                    coach,
                    null);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[WinFlow] screen failed: {e.Message}");
                ResultOverlayService.ForceHideAll();
            }
        }

        private void FinishWinHold()
        {
            if (!busy)
            {
                return;
            }

            busy = false;
            holdLeft = 0f;
            minHoldLeft = 0f;
            ResultOverlayService.ForceHideAll();
            winScreen?.ForceHide();
            bus?.RaiseNextStage();
        }

        private void EnsureWinScreen()
        {
            if (winScreen != null && winScreen.GetComponent<RectTransform>() == null)
            {
                Destroy(winScreen.gameObject);
                winScreen = null;
            }

            winScreen = FindFirstObjectByType<ParkSuccessOverlay>(FindObjectsInactive.Include);
            if (winScreen == null || winScreen.GetComponent<RectTransform>() == null)
            {
                if (winScreen != null)
                {
                    Destroy(winScreen.gameObject);
                }

                winScreen = ParkSuccessOverlay.CreateUnderCanvas(null);
            }
            else
            {
                winScreen.BuildUi(null);
            }
        }

        private static bool WasConfirm()
        {
            try
            {
                return UnityEngine.Input.GetKeyDown(KeyCode.Return)
                    || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)
                    || UnityEngine.Input.GetKeyDown(KeyCode.Space)
                    || UnityEngine.Input.GetMouseButtonDown(0);
            }
            catch
            {
                return false;
            }
        }
    }
}
