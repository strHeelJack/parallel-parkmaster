namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Per-wheel steer angle in degrees from straight (0°). Each wheel pivots around its own center.
    /// Rear wheels stay 0° on standard passenger cars.
    /// </summary>
    public readonly struct CarWheelState
    {
        public readonly float FrontLeftDegrees;
        public readonly float FrontRightDegrees;
        public readonly float RearLeftDegrees;
        public readonly float RearRightDegrees;
        public readonly float EquivalentSteerDegrees;

        public CarWheelState(
            float frontLeftDegrees,
            float frontRightDegrees,
            float rearLeftDegrees,
            float rearRightDegrees,
            float equivalentSteerDegrees)
        {
            FrontLeftDegrees = frontLeftDegrees;
            FrontRightDegrees = frontRightDegrees;
            RearLeftDegrees = rearLeftDegrees;
            RearRightDegrees = rearRightDegrees;
            EquivalentSteerDegrees = equivalentSteerDegrees;
        }

        public static CarWheelState Straight => new CarWheelState(0f, 0f, 0f, 0f, 0f);
    }
}