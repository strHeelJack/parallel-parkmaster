using ExpertParkmaster.Audio;
using ExpertParkmaster.Input;
using ExpertParkmaster.Monetization;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Wires scene references at runtime for the main game scene.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private CarInputAggregator inputAggregator;
        [SerializeField] private TrainingModeManager trainingMode;
        [SerializeField] private LessonUnlockService lessonUnlocks;
        [SerializeField] private IAPManager iapManager;
        [SerializeField] private LeaderboardManager leaderboard;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private VikingInstructorUI instructorUi;
        [SerializeField] private MusicCrossfader musicCrossfader;

        private void Start()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;

            lessonUnlocks ??= FindAnyObjectByType<LessonUnlockService>();
            iapManager ??= FindAnyObjectByType<IAPManager>();
            leaderboard ??= FindAnyObjectByType<LeaderboardManager>();
            scoreManager ??= FindAnyObjectByType<ScoreManager>();
            trainingMode ??= FindAnyObjectByType<TrainingModeManager>();
            musicCrossfader ??= FindAnyObjectByType<MusicCrossfader>();
            inputAggregator ??= FindAnyObjectByType<CarInputAggregator>();

            // Prefer the runtime-spawned player from level setup over any stale serialized ref.
            MainGameLevelSetup levelSetup = FindAnyObjectByType<MainGameLevelSetup>();
            if (levelSetup != null && levelSetup.PlayerController != null)
            {
                car = levelSetup.PlayerController;
            }
            else
            {
                car ??= FindAnyObjectByType<CarController>();
            }

            inputAggregator?.Bind(car);
            trainingMode?.Configure(car, lessonUnlocks);
            iapManager?.Configure(lessonUnlocks);
            scoreManager?.Configure(leaderboard);
            musicCrossfader?.Configure(trainingMode);

            if (instructorUi != null)
            {
                Text banner = GameObject.Find("InstructorBanner")?.GetComponent<Text>();
                instructorUi.Configure(banner, trainingMode);
            }

        }
    }
}