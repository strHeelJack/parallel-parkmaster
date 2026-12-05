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
        /// <summary>
        /// Top-down tire tread size vs body width (Spy Hunter style rounded rects).
        /// Notes: ~1/5–1/4 of car width; we use 0.22 (≈1/4.5).
        /// </summary>
        /// <summary>Trial: ~2× prior tread bulk for top-down readability.</summary>
        public const float TireDiameterVsBodyWidth = 0.56f;
        /// <summary>Along-body length of top-down tread as multiple of tire diameter.</summary>
        public const float TireTreadLengthFactor = 1.35f;
        /// <summary>Across-track width of top-down tread as multiple of tire diameter.</summary>
        public const float TireTreadWidthFactor = 0.55f;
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
        public const float CurbThicknessM = 0.32f;
        /// <summary>Catalog max length; gameplay curb uses a shorter strip beside the lead.</summary>
        public const float CurbLengthM = 12f;

        // --- Camera (portrait Game view) ---
        /// <summary>Orthographic half-height in meters — baseline for compact leads (~25 m tall).</summary>
        public const float MainGameOrthoSize = 12.5f;
        /// <summary>Never zoom in tighter than this when auto-framing (keeps compact stages readable).</summary>
        public const float MinOrthoSize = 10f;
        /// <summary>Cap zoom-out for limo/semi so the stage doesn't become a postage stamp.</summary>
        public const float MaxOrthoSize = 26f;
        /// <summary>Padding around lead + player + bay so playable stays on-screen.</summary>
        public const float PlayableFrameMarginM = 1.6f;
        /// <summary>
        /// Extra world meters reserved at the bottom of the view for GAS/REV/BRAKE + PARK chrome.
        /// Keeps the green bay above the UI strip.
        /// </summary>
        public const float BottomUiPadM = 2.8f;
        /// <summary>Portrait design aspect (width/height) — 9:16 phone.</summary>
        public const float PortraitAspect = 9f / 16f;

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
