using ExpertParkmaster.Core;
using ExpertParkmaster.Game;
using ExpertParkmaster.Input;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    /// <summary>
    /// LEGACY shell — MainGame run is owned by <see cref="RunDirector"/> + bus.
    /// Kept so old scene components do not missing-script; disabled at runtime by RunDirector.
    /// All fail/win calls only forward to <see cref="GameplayBus"/>.
    /// </summary>
    public class ParkingSessionController : MonoBehaviour
    {
        [SerializeField] private CarController car;

        public CarController PlayerCar => car;
        public int LivesRemaining => FindFirstObjectByType<Lives>()?.Current ?? 0;
        public int SessionScoreTotal => FindFirstObjectByType<Points>()?.Total ?? 0;
        public int FailCount => 0;
        public bool IsWinHoldActive => FindFirstObjectByType<WinFlow>()?.IsBusy ?? false;

        public void Configure(
            CarController target,
            ScoreManager scoring,
            Vector3 spawn,
            float angle,
            CarInputAggregator aggregator = null,
            UI.CrashLifeOverlay overlay = null,
            CarVehicle leadVehicle = null,
            Vector3 leadSpawn = default,
            int lives = SceneFlow.StartingLives)
        {
            car = target;
            // No local lives/UI — RunDirector owns the run.
        }

        public void BindPlayerCar(CarController target, Vector3 spawn)
        {
            car = target;
        }

        public void RegisterFail(string hazardLabel)
        {
            GameplayBus.Ensure().RaiseHazard(hazardLabel);
        }

        public void NotifyParkFinished(int score, int parksCompleted, float accuracy01)
        {
            var lives = FindFirstObjectByType<Lives>();
            var result = new ParkResult
            {
                Score = score,
                ParksCompleted = parksCompleted,
                Accuracy = accuracy01,
                LivesRemaining = lives != null ? lives.Current : 0,
                Grade = Points.GradeFromAccuracy(accuracy01),
            };
            GameplayBus.Ensure().RaiseParkConfirmed(result);
        }

        public void ContinueAfterCrash() { }

        public void AdvanceToNextRound() { }
    }
}
