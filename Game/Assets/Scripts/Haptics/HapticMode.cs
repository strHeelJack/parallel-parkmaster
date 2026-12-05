namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// How much the phone buzzes. Saved via <see cref="HapticSettings"/>.
    /// </summary>
    public enum HapticMode
    {
        /// <summary>Master off — no vibration.</summary>
        Off = 0,

        /// <summary>Only discrete cues: settle stop, curb, crash.</summary>
        InfoOnly = 1,

        /// <summary>Info cues + continuous engine / rolling feel.</summary>
        Full = 2,
    }
}
