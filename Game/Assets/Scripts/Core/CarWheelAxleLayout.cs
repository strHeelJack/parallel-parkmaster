using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four wheel centers in local space (forward = +Y, center = sprite pivot).
    /// Rear pair fixed; front pair steers with Ackermann offsets.
    /// </summary>
    public readonly struct CarWheelAxleLayout
    {
        public readonly bool UsesThreeSectionCar;
        public readonly Vector2 RearAxleLocal;
        public readonly Vector2 FrontAxleLocal;
        public readonly Vector2 FrontLeftWheelLocal;
        public readonly Vector2 FrontRightWheelLocal;
        public readonly Vector2 RearLeftWheelLocal;
        public readonly Vector2 RearRightWheelLocal;
        public readonly float TrackWidth;
        public readonly float Wheelbase;
        public readonly float TireDiameterWorld;
        public readonly float RearSectionLength;
        public readonly float MiddleSectionLength;
        public readonly float FrontSectionLength;

        public CarWheelAxleLayout(
            bool usesThreeSectionCar,
            Vector2 rearAxleLocal,
            Vector2 frontAxleLocal,
            Vector2 frontLeftWheelLocal,
            Vector2 frontRightWheelLocal,
            Vector2 rearLeftWheelLocal,
            Vector2 rearRightWheelLocal,
            float trackWidth,
            float tireDiameterWorld,
            float rearSectionLength,
            float middleSectionLength,
            float frontSectionLength)
        {
            UsesThreeSectionCar = usesThreeSectionCar;
            RearAxleLocal = rearAxleLocal;
            FrontAxleLocal = frontAxleLocal;
            FrontLeftWheelLocal = frontLeftWheelLocal;
            FrontRightWheelLocal = frontRightWheelLocal;
            RearLeftWheelLocal = rearLeftWheelLocal;
            RearRightWheelLocal = rearRightWheelLocal;
            TrackWidth = trackWidth;
            TireDiameterWorld = tireDiameterWorld;
            Wheelbase = frontAxleLocal.y - rearAxleLocal.y;
            RearSectionLength = rearSectionLength;
            MiddleSectionLength = middleSectionLength;
            FrontSectionLength = frontSectionLength;
        }

        public static CarWheelAxleLayout FromDefinition(CarDefinition definition)
        {
            definition ??= CarDefinitionCatalog.PlayerSedan;
            CarPixelArchetype archetype = definition.PixelArchetype;
            bool threeSection = archetype != CarPixelArchetype.SemiRig
                && archetype != CarPixelArchetype.MonsterTruck;

            if (!threeSection)
            {
                return new CarWheelAxleLayout(
                    false,
                    Vector2.zero,
                    Vector2.up,
                    Vector2.zero,
                    Vector2.zero,
                    Vector2.zero,
                    Vector2.zero,
                    0f,
                    0f,
                    0f,
                    0f,
                    0f);
            }

            CarFrameLayout layout = definition.Layout;
            float bodyLengthWorld = definition.BodyHeightPx / definition.PixelsPerUnit;
            float bodyWidthWorld = definition.WorldWidth;
            float centerFraction = 0.5f;

            float rearAxleY = (layout.RearAxleFraction - centerFraction) * bodyLengthWorld;
            float frontAxleY = (layout.FrontAxleFraction - centerFraction) * bodyLengthWorld;
            // Track inset so treads sit in the fenders, not under the cabin.
            float trackWidth = bodyWidthWorld * (1f - 1f / (GoldenRatio * GoldenRatio));
            float halfTrack = trackWidth * 0.5f;
            // Top-down tread size from body width (consistent across cars).
            float tireDiameterWorld = Mathf.Clamp(
                bodyWidthWorld * GameScale.TireDiameterVsBodyWidth,
                0.14f,
                0.36f);

            var rearAxle = new Vector2(0f, rearAxleY);
            var frontAxle = new Vector2(0f, frontAxleY);
            var frontLeft = new Vector2(-halfTrack, frontAxleY);
            var frontRight = new Vector2(halfTrack, frontAxleY);
            var rearLeft = new Vector2(-halfTrack, rearAxleY);
            var rearRight = new Vector2(halfTrack, rearAxleY);

            return new CarWheelAxleLayout(
                true,
                rearAxle,
                frontAxle,
                frontLeft,
                frontRight,
                rearLeft,
                rearRight,
                trackWidth,
                tireDiameterWorld,
                layout.RearSectionEndFraction * bodyLengthWorld,
                layout.MiddleEndFraction * bodyLengthWorld - layout.MiddleStartFraction * bodyLengthWorld,
                (1f - layout.FrontSectionStartFraction) * bodyLengthWorld);
        }

        public Vector2 PivotLocal => RearAxleLocal;

        private const float GoldenRatio = 1.6180339887f;
    }
}