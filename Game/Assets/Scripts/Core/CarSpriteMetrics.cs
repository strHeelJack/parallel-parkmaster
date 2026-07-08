using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Tight visual bounds for a procedural car sprite — collider matches opaque pixels.
    /// </summary>
    public readonly struct CarSpriteMetrics
    {
        public readonly Vector2 Size;
        public readonly Vector2 Offset;
        public readonly RectInt PixelBounds;

        public CarSpriteMetrics(Vector2 size, Vector2 offset, RectInt pixelBounds)
        {
            Size = size;
            Offset = offset;
            PixelBounds = pixelBounds;
        }
    }
}