using ExpertParkmaster.Input;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Main game loop entry — parallel parking with steering, scoring, and session reset.
    /// Attach to GameSystems alongside ParkingSessionController.
    /// </summary>
    public class MainGameEngine : MonoBehaviour
    {
        [SerializeField] private ParkingSessionController session;
        [SerializeField] private TrainingModeManager training;
        [SerializeField] private ScoreManager score;
        [SerializeField] private CarInputAggregator input;

        public ParkingSessionController Session => session;
        public ScoreManager Score => score;
        public TrainingModeManager Training => training;

        private void Awake()
        {
            session ??= GetComponent<ParkingSessionController>();
            training ??= GetComponent<TrainingModeManager>();
            score ??= GetComponent<ScoreManager>();
            input ??= GetComponent<CarInputAggregator>();

            training?.TrySetLesson(LessonType.ParallelParking);
        }
    }
}