namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Full-lock limits per archetype. Inside tire pivots sharper than outside (Ackermann).
    /// Angles are road-wheel degrees from straight ahead (0°).
    /// </summary>
    public readonly struct CarSteeringSpec
    {
        public readonly float OuterMaxLockDegrees;
        public readonly float InnerMaxLockDegrees;
        public readonly bool UsesAckermannGeometry;

        public CarSteeringSpec(float outerMaxLockDegrees, float innerMaxLockDegrees, bool usesAckermannGeometry = true)
        {
            OuterMaxLockDegrees = outerMaxLockDegrees;
            InnerMaxLockDegrees = innerMaxLockDegrees;
            UsesAckermannGeometry = usesAckermannGeometry;
        }

        public static CarSteeringSpec Get(CarPixelArchetype archetype)
        {
            return archetype switch
            {
                // Passenger lock ~35–45° real-world; outer softer, inner sharper (Ackermann).
                CarPixelArchetype.Interceptor => new CarSteeringSpec(36f, 45f),
                CarPixelArchetype.Enforcer => new CarSteeringSpec(35f, 43f),
                CarPixelArchetype.Pursuit => new CarSteeringSpec(34f, 42f),
                CarPixelArchetype.Limousine => new CarSteeringSpec(32f, 40f),
                // RWD roadster — sharpest parking lock
                CarPixelArchetype.Roadster => new CarSteeringSpec(38f, 48f),
                CarPixelArchetype.SemiRig => new CarSteeringSpec(28f, 28f, false),
                CarPixelArchetype.MonsterTruck => new CarSteeringSpec(34f, 34f, false),
                _ => new CarSteeringSpec(36f, 45f),
            };
        }
    }
}