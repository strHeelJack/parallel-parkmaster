using UnityEngine;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Teaching lines for Forge Flugelmeister-style feedback.
    /// FailFlow / WinFlow read lines — no UI ownership here.
    /// </summary>
    public static class CoachLines
    {
        public static string ForHazard(string hazardLabel)
        {
            string key = string.IsNullOrEmpty(hazardLabel)
                ? "crash"
                : hazardLabel.ToLowerInvariant();

            if (key.Contains("curb"))
            {
                return Pick(
                    "Curb kiss — open the wheel earlier and feather reverse.",
                    "Too tight to the curb. Give yourself a hand of clearance.",
                    "Curb contact. Square up before you commit reverse.");
            }

            if (key.Contains("crash") || key.Contains("lead"))
            {
                return Pick(
                    "Lead car bump — check your rear corner before the swing.",
                    "Hit the parked car. Slow down the reverse and peek the gap.",
                    "Crash on the lead. Aim the bay, not the bumper.");
            }

            return "Reset and try again — slow is smooth.";
        }

        public static string ForGrade(ParkGrade grade)
        {
            switch (grade)
            {
                case ParkGrade.Perfect:
                    return "Perfect slot. Forge would nod once and walk away.";
                case ParkGrade.Good:
                    return "Good park — a little more square and it's Perfect.";
                case ParkGrade.Ok:
                    return "You're in. Next time: slower stop, cleaner angle.";
                default:
                    return "Parked.";
            }
        }

        private static string Pick(params string[] lines)
        {
            if (lines == null || lines.Length == 0)
            {
                return string.Empty;
            }

            return lines[Random.Range(0, lines.Length)];
        }
    }

    /// <summary>Park quality band from accuracy (and score thresholds).</summary>
    public enum ParkGrade
    {
        None = 0,
        Ok = 1,
        Good = 2,
        Perfect = 3,
    }
}
