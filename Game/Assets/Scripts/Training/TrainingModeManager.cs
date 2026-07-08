using ExpertParkmaster.Core;
using ExpertParkmaster.Monetization;
using UnityEngine;

namespace ExpertParkmaster.Training
{
    public enum LessonType
    {
        ParallelParking,
        Accel,
        Coast,
        Stop,
        Inch
    }

    /// <summary>
    /// Switches lesson rules. Main game parallel parking uses full steer + pedals.
    /// </summary>
    public class TrainingModeManager : MonoBehaviour
    {
        [SerializeField] private LessonType activeLesson = LessonType.ParallelParking;
        [SerializeField] private CarController car;
        [SerializeField] private LessonUnlockService lessonUnlocks;

        public LessonType ActiveLesson => activeLesson;
        public bool SteeringAllowed => activeLesson != LessonType.Inch;

        public void Configure(CarController target, LessonUnlockService unlockService)
        {
            car = target;
            lessonUnlocks = unlockService;
            ApplyLessonRules();
        }

        public bool TrySetLesson(LessonType lesson)
        {
            if (lesson != LessonType.ParallelParking && lessonUnlocks != null && !lessonUnlocks.IsLessonUnlocked(lesson))
            {
                Debug.Log($"[Training] Lesson locked: {lesson}. IAP required.");
                return false;
            }

            activeLesson = lesson;
            ApplyLessonRules();
            return true;
        }

        private void ApplyLessonRules()
        {
            if (car == null)
            {
                return;
            }

            car.SteeringEnabled = SteeringAllowed;
            Debug.Log($"[Training] Active lesson: {activeLesson}. Steering={(SteeringAllowed ? "ON" : "OFF")}");
        }
    }
}