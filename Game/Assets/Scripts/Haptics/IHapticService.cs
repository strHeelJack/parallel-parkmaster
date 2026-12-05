namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// Platform backend for vibration. Game code never calls Android/iOS APIs directly.
    /// </summary>
    public interface IHapticService
    {
        /// <summary>Short one-shot (ms, amplitude 0–1 after settings scale).</summary>
        void Pulse(int durationMs, float amplitude01);

        /// <summary>
        /// Continuous engine / rolling feel. intensity01 is already scaled by settings.
        /// Call every frame while Full mode wants rumble; call 0 to stop.
        /// </summary>
        void SetEngineRumble(float intensity01);

        /// <summary>Stop any ongoing rumble immediately.</summary>
        void StopEngine();

        /// <summary>Backend name for debug HUD.</summary>
        string BackendName { get; }
    }
}
