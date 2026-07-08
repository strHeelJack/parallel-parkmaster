using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Ackermann steering: inside front tire pivots sharper than outside; rear tires fixed.
    /// </summary>
    public static class CarSteeringGeometry
    {
        public static CarWheelState ComputeWheelState(
            float steerInput,
            CarSteeringSpec spec,
            float trackWidth,
            float wheelbase)
        {
            if (Mathf.Abs(steerInput) <= 0.001f)
            {
                return CarWheelState.Straight;
            }

            float sign = Mathf.Sign(steerInput);
            float lockFraction = Mathf.Abs(steerInput);

            float outerDegrees = sign * lockFraction * spec.OuterMaxLockDegrees;
            float innerDegrees = sign * lockFraction * spec.InnerMaxLockDegrees;

            if (spec.UsesAckermannGeometry)
            {
                innerDegrees = RefineInnerAckermann(outerDegrees, innerDegrees, trackWidth, wheelbase, spec.InnerMaxLockDegrees * lockFraction);
            }

            float frontLeft;
            float frontRight;
            if (sign > 0f)
            {
                frontLeft = innerDegrees;
                frontRight = outerDegrees;
            }
            else
            {
                frontLeft = outerDegrees;
                frontRight = innerDegrees;
            }

            float equivalent = EquivalentSteerDegrees(frontLeft, frontRight);
            return new CarWheelState(frontLeft, frontRight, 0f, 0f, equivalent);
        }

        /// <summary>cot(δ_inner) − cot(δ_outer) = track / wheelbase</summary>
        private static float RefineInnerAckermann(
            float outerDegrees,
            float innerCapDegrees,
            float trackWidth,
            float wheelbase,
            float innerMaxAbs)
        {
            float outerRad = Mathf.Abs(outerDegrees) * Mathf.Deg2Rad;
            if (outerRad < 0.001f || wheelbase < 0.01f || trackWidth < 0.01f)
            {
                return innerCapDegrees;
            }

            float cotOuter = 1f / Mathf.Tan(outerRad);
            float cotInner = cotOuter + trackWidth / wheelbase;
            float innerRad = Mathf.Atan(1f / cotInner);
            float innerDegrees = Mathf.Sign(outerDegrees) * innerRad * Mathf.Rad2Deg;
            float clamped = Mathf.Sign(innerDegrees) * Mathf.Min(Mathf.Abs(innerDegrees), innerMaxAbs);
            return Mathf.Abs(clamped) >= Mathf.Abs(innerCapDegrees) * 0.5f ? clamped : innerCapDegrees;
        }

        /// <summary>Single equivalent angle for bicycle / yaw-rate model.</summary>
        public static float EquivalentSteerDegrees(float leftDegrees, float rightDegrees)
        {
            float leftRad = leftDegrees * Mathf.Deg2Rad;
            float rightRad = rightDegrees * Mathf.Deg2Rad;
            float tanL = Mathf.Tan(leftRad);
            float tanR = Mathf.Tan(rightRad);
            float denom = tanL + tanR;
            if (Mathf.Abs(denom) < 0.0001f)
            {
                return 0f;
            }

            float equiv = Mathf.Atan(2f * tanL * tanR / denom);
            return equiv * Mathf.Rad2Deg;
        }
    }
}