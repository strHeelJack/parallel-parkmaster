using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Factory alias for <see cref="Curb"/> — level setup and older call sites.
    /// Prefer <see cref="Curb.SpawnForLeadLane"/> in new code.
    /// </summary>
    public static class ParkingCurb
    {
        /// <param name="laneOrigin">Lead car world position (lane center).</param>
        /// <param name="laneHalfWidth">Half of lead body width (meters).</param>
        public static GameObject Spawn(Transform parent, Vector3 laneOrigin, float laneHalfWidth)
        {
            return Curb.Spawn(parent, laneOrigin, laneHalfWidth);
        }
    }
}
