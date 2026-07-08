using UnityEngine;

namespace ExpertParkmaster.Core.Vehicles
{
    /// <summary>
    /// Selectable player vehicle kind — subclass per car body (Interceptor, Enforcer, etc.).
    /// </summary>
    public abstract class PlayableVehicleKindData : VehicleKindData
    {
        public override bool IsPlayable => true;
    }
}