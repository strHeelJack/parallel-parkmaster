using System.Collections.Generic;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Picks a random lead car to park behind — limos/trucks + other sedans, never the player's pick.
    /// </summary>
    public static class ParkingChallengeRng
    {
        public static string PickLeadCar(string playerVehicleId)
        {
            var pool = new List<string>();

            foreach (string id in PlayerVehicleCatalog.ObstacleOnlyIds)
            {
                pool.Add(id);
            }

            foreach (string id in PlayerVehicleCatalog.PlayableIds)
            {
                if (id != playerVehicleId)
                {
                    pool.Add(id);
                }
            }

            if (pool.Count == 0)
            {
                return PlayerVehicleCatalog.DefaultId;
            }

            return pool[Random.Range(0, pool.Count)];
        }
    }
}