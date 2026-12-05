using ExpertParkmaster.Core;
using UnityEngine;

namespace ExpertParkmaster.Stage
{
    /// <summary>
    /// Meter positions for one parallel-park challenge (1u = 1m).
    /// Layout only — no spawning, no score, no UI.
    /// </summary>
    public static class ParallelParkLayout
    {
        // Face heading for ready pose (hood toward +Y).
        public const float ReadyAngleDegrees = MainGameLayout.ReadyAngleDegrees;

        // Lead sits at the origin; player and bay are relative to lead.
        public static Vector3 LeadReady => MainGameLayout.LeadReady;

        // Side gap between player start lane and lead lane.
        public static float LaneGap => MainGameLayout.LaneGap;

        // Stock bay proportions (compact sedan stall).
        public static CarDefinition ParkingBayDefinition => MainGameLayout.ParkingBayDefinition;

        /// <summary>Player start: left of lead by half-widths + lane gap.</summary>
        public static Vector3 PlayerReady(CarDefinition player, CarDefinition lead)
        {
            return MainGameLayout.PlayerReady(player, lead);
        }

        /// <summary>Green bay center: same X as lead, behind rear bumper (−Y).</summary>
        public static Vector3 ParkingBayCenter(CarDefinition lead)
        {
            return MainGameLayout.ParkingBay(lead);
        }

        /// <summary>Bay world size in meters (width × length).</summary>
        public static Vector2 ParkingBaySize(CarDefinition carInBay)
        {
            return MainGameLayout.ParkingBaySize(carInBay);
        }
    }
}
