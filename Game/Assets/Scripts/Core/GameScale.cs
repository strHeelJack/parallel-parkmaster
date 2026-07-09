using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Canonical world scale for ParkMaster physics + layout.
    /// <b>1 world unit = 1 meter.</b>
    ///
    /// Slice 1 reference: compact / small sedan only (Interceptor-class).
    /// Large vehicles (limo, semi) stay visual for now — retune later.
    /// </summary>
    public static class GameScale
    {
        /// <summary>Meters represented by one Unity world unit.</summary>
        public const float MetersPerUnit = 1f;

        // --- Compact sedan reference (Corolla-class) ---
        public const float CompactLengthM = 4.55f;
        public const float CompactWidthM = 1.78f;
        /// <summary>Typical compact wheelbase ~2.6–2.7 m.</summary>
        public const float CompactWheelbaseM = 2.65f;
        /// <summary>Average full-lock outer / inner road-wheel degrees.</summary>
        public const float FullLockOuterDeg = 34f;
        public const float FullLockInnerDeg = 40f;

        // --- Parallel bay / lot (meters) ---
        /// <summary>Extra length beyond car length for the painted bay.</summary>
        public const float ParallelBayExtraLengthM = 1.0f;
        /// <summary>Gap between player start and lead car (side-to-side).</summary>
        public const float LaneGapM = 0.35f;
        /// <summary>Longitudinal gap from lead rear bumper to bay front.</summary>
        public const float BayGapBehindLeadM = 0.9f;
        /// <summary>Curb face offset outside the parked-car envelope.</summary>
        public const float CurbClearanceM = 0.25f;
        /// <summary>Curb strip thickness (visual + scale reference).</summary>
        public const float CurbThicknessM = 0.18f;
        public const float CurbLengthM = 22f;

        // --- Camera (portrait Game view) ---
        /// <summary>Orthographic half-height in meters — ~25 m tall view at 12.5.</summary>
        public const float MainGameOrthoSize = 12.5f;

        // --- Pixel art (keep art pipeline; sizes chosen so world ≈ meters at PPU) ---
        public const float PixelsPerUnit = CompassSquareSprites.PixelsPerUnit;

        public static float ToWorld(float meters) => meters / MetersPerUnit;

        public static float ToMeters(float worldUnits) => worldUnits * MetersPerUnit;

        public static Vector2 ToWorld(Vector2 meters) => meters / MetersPerUnit;

        public static Vector3 ToWorld(Vector3 meters) => meters / MetersPerUnit;

        /// <summary>Body length in pixels for compact reference at current PPU.</summary>
        public static int CompactLengthPx => Mathf.RoundToInt(CompactLengthM * PixelsPerUnit);

        public static int CompactWidthPx => Mathf.RoundToInt(CompactWidthM * PixelsPerUnit);

        /// <summary>
        /// Axle-to-bumper fraction so wheelbase ≈ <see cref="CompactWheelbaseM"/> on a compact body.
        /// (length − wheelbase) / (2 · length)
        /// </summary>
        public static float CompactAxleToEndSpan
        {
            get
            {
                float length = CompactLengthM;
                float wb = CompactWheelbaseM;
                return Mathf.Clamp((length - wb) / (2f * length), 0.12f, 0.28f);
            }
        }

        public static float ParallelBayLengthM(float carLengthM) =>
            carLengthM + ParallelBayExtraLengthM;

        /// <summary>Expected turn radius (m) at full lock for compact reference: R = L / tan(δ).</summary>
        public static float ExpectedFullLockRadiusM
        {
            get
            {
                float delta = FullLockOuterDeg * Mathf.Deg2Rad;
                return CompactWheelbaseM / Mathf.Tan(delta);
            }
        }
    }
}
