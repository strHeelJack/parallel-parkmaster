using System;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Length proportions along the body (0 = rear, 1 = front). Archetype-specific.
    /// </summary>
    [Serializable]
    public struct CarFrameLayout
    {
        public float AxleToEndSpan;
        public float HoodTrunkLengthMultiplier;
        public float DriverLineFraction;

        public float HoodTrunkLengthFraction => AxleToEndSpan * HoodTrunkLengthMultiplier;
        public float CabinFraction => 1f - (2f * HoodTrunkLengthFraction);
        public float RearAxleFraction => AxleToEndSpan;
        public float FrontAxleFraction => 1f - AxleToEndSpan;

        /// <summary>Rear section: bumper → rear axle (fixed wheels).</summary>
        public float RearSectionEndFraction => RearAxleFraction;

        /// <summary>Middle section: rear axle → front axle (cabin).</summary>
        public float MiddleStartFraction => RearAxleFraction;
        public float MiddleEndFraction => FrontAxleFraction;

        /// <summary>Front section: front axle → bumper (steer wheels).</summary>
        public float FrontSectionStartFraction => FrontAxleFraction;

        public CarBodySection SectionAt(float lengthFraction)
        {
            if (lengthFraction <= RearSectionEndFraction)
            {
                return CarBodySection.Rear;
            }

            if (lengthFraction >= FrontSectionStartFraction)
            {
                return CarBodySection.Front;
            }

            return CarBodySection.Middle;
        }

        public static CarFrameLayout SedanDefault => new CarFrameLayout
        {
            // ~2.65 m wheelbase on compact length (GameScale 1 u = 1 m).
            AxleToEndSpan = GameScale.CompactAxleToEndSpan,
            HoodTrunkLengthMultiplier = 0.75f,
            DriverLineFraction = 0.50f,
        };

        public static CarFrameLayout CompactDefault => new CarFrameLayout
        {
            AxleToEndSpan = GameScale.CompactAxleToEndSpan,
            HoodTrunkLengthMultiplier = 0.70f,
            DriverLineFraction = 0.50f,
        };

        public static CarFrameLayout LimousineDefault => new CarFrameLayout
        {
            AxleToEndSpan = 0.25f,
            HoodTrunkLengthMultiplier = 0.55f,
            DriverLineFraction = 0.45f,
        };

        public static CarFrameLayout MotorcycleDefault => new CarFrameLayout
        {
            AxleToEndSpan = 0.35f,
            HoodTrunkLengthMultiplier = 0.50f,
            DriverLineFraction = 0.55f,
        };

        /// <summary>Spy Hunter arcade sedan — compact wheelbase aligned to GameScale meters.</summary>
        public static CarFrameLayout SpyHunterDefault => new CarFrameLayout
        {
            AxleToEndSpan = GameScale.CompactAxleToEndSpan,
            HoodTrunkLengthMultiplier = 0.65f,
            DriverLineFraction = 0.48f,
        };
    }
}