using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Lead / parked vehicle kind — used as the random obstacle to park behind.
    /// </summary>
    public abstract class ParkedVehicleKindData : VehicleKindData
    {
        public override bool IsPlayable => false;
    }
}