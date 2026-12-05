namespace ExpertParkmaster.Haptics
{
    /// <summary>Editor / unsupported platforms — no vibration, safe no-ops.</summary>
    public sealed class NullHapticService : IHapticService
    {
        public string BackendName => "null";

        public void Pulse(int durationMs, float amplitude01)
        {
        }

        public void SetEngineRumble(float intensity01)
        {
        }

        public void StopEngine()
        {
        }
    }
}
