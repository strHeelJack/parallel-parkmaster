using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Authoritative car-sprite class: body proportions + wheel layout for a pixel archetype.
    /// Every playable/parked car resolves to one of these; wheels are not free-floating art.
    /// </summary>
    public readonly struct CarSpriteProfile
    {
        public readonly CarPixelArchetype SpriteType;
        public readonly float BodyWidthM;
        public readonly float BodyLengthM;
        public readonly CarWheelLayout Wheels;

        public CarSpriteProfile(
            CarPixelArchetype spriteType,
            float bodyWidthM,
            float bodyLengthM,
            CarWheelLayout wheels)
        {
            SpriteType = spriteType;
            BodyWidthM = bodyWidthM;
            BodyLengthM = bodyLengthM;
            Wheels = wheels;
        }

        public static CarSpriteProfile FromDefinition(CarDefinition definition)
        {
            definition ??= CarDefinitionCatalog.PlayerSedan;
            float width = Mathf.Max(0.4f, definition.WorldWidth);
            float length = Mathf.Max(0.8f, definition.WorldLength);
            CarWheelLayout wheels = CarWheelLayout.ForSpriteType(
                definition.PixelArchetype,
                width,
                length,
                definition.Layout,
                definition.WheelCount);
            return new CarSpriteProfile(definition.PixelArchetype, width, length, wheels);
        }
    }
}
