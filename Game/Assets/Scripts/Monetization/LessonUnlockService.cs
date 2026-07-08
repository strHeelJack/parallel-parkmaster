using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Tracks which paid lessons are unlocked. PP is always free.
    /// </summary>
    public class LessonUnlockService : MonoBehaviour
    {
        private const string PrefPrefix = "ep_unlock_";

        public bool IsLessonUnlocked(LessonType lesson)
        {
            if (lesson == LessonType.ParallelParking)
            {
                return true;
            }

            return PlayerPrefs.GetInt(PrefPrefix + lesson, 0) == 1;
        }

        public void UnlockLesson(LessonType lesson, string source = "iap")
        {
            if (lesson == LessonType.ParallelParking)
            {
                return;
            }

            PlayerPrefs.SetInt(PrefPrefix + lesson, 1);
            PlayerPrefs.Save();
            Debug.Log($"[Unlock] {lesson} unlocked via {source}");
        }

        public void UnlockLessonByProduct(string productId, string source = "iap")
        {
            LessonType? lesson = MonetizationCatalog.GetLessonForProduct(productId);
            if (lesson.HasValue)
            {
                UnlockLesson(lesson.Value, source);
            }
        }
    }
}