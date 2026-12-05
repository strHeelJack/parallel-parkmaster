using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Wheel count, size, and local positions for a <see cref="CarSpriteProfile"/> type.
    /// Top-down Spy Hunter style: treads are rounded rects (not side-view circles).
    /// </summary>
    public readonly struct CarWheelLayout
    {
        public readonly int Count;
        public readonly float DiameterM;
        /// <summary>Across-track tread width (meters).</summary>
        public readonly float TreadWidthM;
        /// <summary>Along-body tread length (meters).</summary>
        public readonly float TreadLengthM;
        /// <summary>Local centers (forward = +Y). Length == Count.</summary>
        public readonly Vector2[] LocalCenters;
        public readonly bool DualRear;

        public CarWheelLayout(
            int count,
            float diameterM,
            float treadWidthM,
            float treadLengthM,
            Vector2[] localCenters,
            bool dualRear = false)
        {
            Count = Mathf.Max(2, count);
            DiameterM = diameterM;
            TreadWidthM = treadWidthM;
            TreadLengthM = treadLengthM;
            LocalCenters = localCenters ?? System.Array.Empty<Vector2>();
            DualRear = dualRear;
        }

        /// <summary>
        /// Build layout for a sprite type. Size scales with body width so all cars match proportionally.
        /// </summary>
        public static CarWheelLayout ForSpriteType(
            CarPixelArchetype spriteType,
            float bodyWidthM,
            float bodyLengthM,
            CarFrameLayout frame,
            int wheelCountHint = 4)
        {
            // Base factor from GameScale (currently ~2× earlier trial).
            float sizeFactor = GameScale.TireDiameterVsBodyWidth;
            int count = Mathf.Max(2, wheelCountHint);
            bool dualRear = false;

            switch (spriteType)
            {
                case CarPixelArchetype.SemiRig:
                    count = Mathf.Max(6, count);
                    dualRear = true;
                    sizeFactor = GameScale.TireDiameterVsBodyWidth * 1.1f;
                    break;
                case CarPixelArchetype.Limousine:
                    count = 4;
                    sizeFactor = GameScale.TireDiameterVsBodyWidth * 0.95f;
                    break;
                case CarPixelArchetype.MonsterTruck:
                    count = 4;
                    sizeFactor = GameScale.TireDiameterVsBodyWidth * 1.25f;
                    break;
                default:
                    // Interceptor / Enforcer / Pursuit / Roadster
                    count = 4;
                    sizeFactor = GameScale.TireDiameterVsBodyWidth;
                    break;
            }

            float diameter = Mathf.Clamp(bodyWidthM * sizeFactor, 0.22f, 0.75f);
            float treadW = diameter * GameScale.TireTreadWidthFactor;
            float treadL = diameter * GameScale.TireTreadLengthFactor;

            float center = 0.5f;
            float rearAxleY = (frame.RearAxleFraction - center) * bodyLengthM;
            float frontAxleY = (frame.FrontAxleFraction - center) * bodyLengthM;
            // Track inset so treads sit in the fenders.
            float track = bodyWidthM * 0.72f;
            float halfTrack = track * 0.5f;

            Vector2[] centers;
            if (count <= 2)
            {
                centers = new[]
                {
                    new Vector2(0f, frontAxleY),
                    new Vector2(0f, rearAxleY),
                };
            }
            else if (count == 4)
            {
                centers = new[]
                {
                    new Vector2(-halfTrack, frontAxleY),
                    new Vector2(halfTrack, frontAxleY),
                    new Vector2(-halfTrack, rearAxleY),
                    new Vector2(halfTrack, rearAxleY),
                };
            }
            else
            {
                // 6+: dual rear axle pair + front pair (bus/semi simplified top-down).
                float midRearY = rearAxleY + (frontAxleY - rearAxleY) * 0.12f;
                centers = new[]
                {
                    new Vector2(-halfTrack, frontAxleY),
                    new Vector2(halfTrack, frontAxleY),
                    new Vector2(-halfTrack, midRearY),
                    new Vector2(halfTrack, midRearY),
                    new Vector2(-halfTrack, rearAxleY),
                    new Vector2(halfTrack, rearAxleY),
                };
                count = 6;
            }

            return new CarWheelLayout(count, diameter, treadW, treadL, centers, dualRear);
        }

        public bool IsSteerIndex(int index)
        {
            // Front axle pair is always the first two for our layouts.
            return index >= 0 && index < 2 && Count >= 2;
        }
    }
}
