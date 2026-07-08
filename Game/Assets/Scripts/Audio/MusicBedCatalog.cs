namespace ExpertParkmaster.Audio
{
    /// <summary>
    /// BGM bed IDs and creative briefs. Drop matching .ogg loops in Assets/Audio/MusicBeds/.
    /// Keep files small — short loops, Dreamcast-era load budget.
    /// </summary>
    public enum MusicBedId
    {
        ChiptuneBase = 0,
        LouisianaSwampRock = 1,
        MunstersSciFiSurfer = 2,
        DetectiveShadyJazz = 3
    }

    public static class MusicBedCatalog
    {
        public static string GetFileName(MusicBedId bed)
        {
            return bed switch
            {
                MusicBedId.ChiptuneBase => "music_bed_chiptune_base.ogg",
                MusicBedId.LouisianaSwampRock => "music_bed_louisiana_swamp_rock.ogg",
                MusicBedId.MunstersSciFiSurfer => "music_bed_munsters_sci_fi_surfer.ogg",
                MusicBedId.DetectiveShadyJazz => "music_bed_detective_shady_jazz.ogg",
                _ => "music_bed_chiptune_base.ogg"
            };
        }

        public static string GetCreativeBrief(MusicBedId bed)
        {
            return bed switch
            {
                MusicBedId.ChiptuneBase =>
                    "Simple chiptune loop — bright, arcade, tiny file.",
                MusicBedId.LouisianaSwampRock =>
                    "Slow hoodoo-style Louisiana swamp rock — humid, bluesy, ritual groove.",
                MusicBedId.MunstersSciFiSurfer =>
                    "60s sci-fi theremin plus surfer rock — Munsters-meets-beach-party camp.",
                MusicBedId.DetectiveShadyJazz =>
                    "Shady detective jazz — xylophone, chill, sneaky sleuthing noir.",
                _ => string.Empty
            };
        }

        public static MusicBedId GetDefaultForLesson(Training.LessonType lesson)
        {
            return lesson switch
            {
                Training.LessonType.ParallelParking => MusicBedId.LouisianaSwampRock,
                Training.LessonType.Accel => MusicBedId.MunstersSciFiSurfer,
                Training.LessonType.Coast => MusicBedId.DetectiveShadyJazz,
                Training.LessonType.Stop => MusicBedId.DetectiveShadyJazz,
                Training.LessonType.Inch => MusicBedId.LouisianaSwampRock,
                _ => MusicBedId.ChiptuneBase
            };
        }
    }
}