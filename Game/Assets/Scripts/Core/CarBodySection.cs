namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Standard car body is three mechanical sections (0 = rear bumper, 1 = front bumper).
    /// Semi / monster layouts use a different scheme.
    /// </summary>
    public enum CarBodySection
    {
        Rear,
        Middle,
        Front,
    }
}