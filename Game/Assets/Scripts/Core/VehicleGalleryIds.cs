namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Maps Spy Hunter gallery entries to saved vehicle ids.
    /// </summary>
    public static class VehicleGalleryIds
    {
        public static string FromGalleryIndex(int index)
        {
            if (index < 0 || index >= CarDefinitionCatalog.SpyHunterGallery.Length)
            {
                return PlayerVehicleCatalog.DefaultId;
            }

            (CarPixelArchetype archetype, CarPaletteId palette, _) = CarDefinitionCatalog.SpyHunterGallery[index];
            return FromArchetypePalette(archetype, palette);
        }

        public static string FromArchetypePalette(CarPixelArchetype archetype, CarPaletteId palette)
        {
            if (archetype == CarPixelArchetype.Interceptor && palette == CarPaletteId.SpyHunterPurple)
            {
                return "interceptor_purple";
            }

            if (archetype == CarPixelArchetype.Enforcer && palette == CarPaletteId.SpyHunterYellow)
            {
                return "enforcer_yellow";
            }

            if (archetype == CarPixelArchetype.Pursuit && palette == CarPaletteId.SpyHunterRed)
            {
                return "pursuit_red";
            }

            if (archetype == CarPixelArchetype.Roadster && palette == CarPaletteId.SpyHunterCyan)
            {
                return "roadster_cyan";
            }

            if (archetype == CarPixelArchetype.Limousine && palette == CarPaletteId.SpyHunterPurple)
            {
                return "limousine_purple";
            }

            if (archetype == CarPixelArchetype.SemiRig && palette == CarPaletteId.SpyHunterSemi)
            {
                return "semi_badass";
            }

            if (archetype == CarPixelArchetype.SemiRig && palette == CarPaletteId.SpyHunterGreyOrange)
            {
                return "semi_grey_orange";
            }

            return PlayerVehicleCatalog.DefaultId;
        }

        public static bool IsPlayableGalleryIndex(int index) =>
            PlayerVehicleCatalog.IsPlayable(FromGalleryIndex(index));
    }
}