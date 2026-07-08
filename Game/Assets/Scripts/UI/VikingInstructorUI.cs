using ExpertParkmaster.Core;
using ExpertParkmaster.Training;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Simple instructor banner for lesson context and monetization hints.
    /// </summary>
    public class VikingInstructorUI : MonoBehaviour
    {
        [SerializeField] private Text bannerText;
        [SerializeField] private TrainingModeManager trainingMode;

        public void Configure(Text text, TrainingModeManager modeManager)
        {
            bannerText = text;
            trainingMode = modeManager;
            Refresh();
        }

        private void Update()
        {
            if (trainingMode == null || bannerText == null)
            {
                return;
            }

            Refresh();
        }

        private void Refresh()
        {
            string lesson = trainingMode.ActiveLesson.ToString();
            string steering = trainingMode.SteeringAllowed ? "Steering ON" : "Steering OFF — gas/brake only";
            bannerText.text = $"{GameIdentity.InstructorName}: {lesson}\n{steering}";
        }
    }
}