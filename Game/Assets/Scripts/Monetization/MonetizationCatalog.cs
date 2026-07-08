using ExpertParkmaster.Training;

namespace ExpertParkmaster.Monetization
{
    /// <summary>
    /// Product IDs and lesson mapping. Tune in one place for store setup.
    /// </summary>
    public static class MonetizationCatalog
    {
        public const string LessonAccel = "com.expertparkmaster.lesson.accel";
        public const string LessonCoast = "com.expertparkmaster.lesson.coast";
        public const string LessonStop = "com.expertparkmaster.lesson.stop";
        public const string LessonInch = "com.expertparkmaster.lesson.inch";

        public static string GetProductId(LessonType lesson)
        {
            return lesson switch
            {
                LessonType.Accel => LessonAccel,
                LessonType.Coast => LessonCoast,
                LessonType.Stop => LessonStop,
                LessonType.Inch => LessonInch,
                _ => string.Empty
            };
        }

        public static LessonType? GetLessonForProduct(string productId)
        {
            return productId switch
            {
                LessonAccel => LessonType.Accel,
                LessonCoast => LessonType.Coast,
                LessonStop => LessonType.Stop,
                LessonInch => LessonType.Inch,
                _ => null
            };
        }
    }
}