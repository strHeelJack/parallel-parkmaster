using System;
using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Points object — session score, grade, last award. No UI drawing.
    /// Only award path for MainGame parks.
    /// </summary>
    public class Points : MonoBehaviour
    {
        [SerializeField] private int total;
        [SerializeField] private int lastAward;
        [SerializeField] private int parksCompleted;
        [SerializeField] private float lastAccuracy;
        [SerializeField] private ParkGrade lastGrade;

        public int Total => total;
        public int LastAward => lastAward;
        public int ParksCompleted => parksCompleted;
        public float LastAccuracy => lastAccuracy;
        public ParkGrade LastGrade => lastGrade;

        /// <summary>Args: total, lastAward, parksCompleted.</summary>
        public event Action<int, int, int> Changed;

        public void ResetRun()
        {
            total = 0;
            lastAward = 0;
            parksCompleted = 0;
            lastAccuracy = 0f;
            lastGrade = ParkGrade.None;
            Debug.Log("[Points] ResetRun");
            Changed?.Invoke(total, lastAward, parksCompleted);
        }

        /// <summary>
        /// Record a successful park. Accuracy 0–1; speed used for stop bonus.
        /// </summary>
        public ParkResult AwardPark(float accuracy01, float finalSpeed)
        {
            parksCompleted++;
            lastAccuracy = Mathf.Clamp01(accuracy01);
            float stopBonus = Mathf.Clamp01(1f - finalSpeed / 0.55f);
            lastAward = Mathf.RoundToInt((lastAccuracy * 850f) + (stopBonus * 150f));
            total += lastAward;
            lastGrade = GradeFromAccuracy(lastAccuracy);

            Debug.Log(
                $"[Points] AwardPark #{parksCompleted} +{lastAward} grade={lastGrade} " +
                $"(acc={lastAccuracy:P0}) total={total}");
            Changed?.Invoke(total, lastAward, parksCompleted);

            return new ParkResult
            {
                Score = lastAward,
                ParksCompleted = parksCompleted,
                Accuracy = lastAccuracy,
                Grade = lastGrade,
            };
        }

        /// <summary>Perfect ≥90%, Good ≥70%, else Ok (still a valid park).</summary>
        public static ParkGrade GradeFromAccuracy(float accuracy01)
        {
            float a = Mathf.Clamp01(accuracy01);
            if (a >= 0.90f)
            {
                return ParkGrade.Perfect;
            }

            if (a >= 0.70f)
            {
                return ParkGrade.Good;
            }

            return ParkGrade.Ok;
        }
    }
}
