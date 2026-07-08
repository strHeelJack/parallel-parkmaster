using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Monster-truck rally bonus missions — dirt lot, parallel park past rival truck.
    /// </summary>
    public static class RallyBonusLayout
    {
        public const float Phi = CompassSquareSprites.GoldenRatio;
        public const float ReadyAngleDegrees = 0f;

        public static readonly Vector3 PlayerReady = Vector3.zero;

        public static Vector3 LeadReady(CarDefinition player, CarDefinition lead) => new Vector3(
            -player.WorldWidth * Phi,
            0f,
            0f);

        public static Vector3 ParkingBay(CarDefinition player) => new Vector3(
            0f,
            player.WorldLength * Phi,
            0f);
    }
}