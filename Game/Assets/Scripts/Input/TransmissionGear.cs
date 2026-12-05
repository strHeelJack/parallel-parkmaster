namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Automatic-style gear. Gas pedal power is always "accelerator";
    /// gear chooses whether that means forward, reverse, or nothing.
    /// </summary>
    public enum TransmissionGear
    {
        Reverse = 0,
        Neutral = 1,
        Drive = 2,
        Park = 3,
    }
}
