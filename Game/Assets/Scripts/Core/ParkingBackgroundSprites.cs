using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Procedural pixels for parking backgrounds — shared tile + overlay builders.
    /// </summary>
    public static class ParkingBackgroundSprites
    {
        public static Sprite CreateFloorTile(ParkingBackgroundDefinition definition, int size = 64)
        {
            if (definition.UseRallyDirtTile)
            {
                return CreateRallyDirtTile(size);
            }

            if (definition.UseGrassInfieldTile)
            {
                return CreateGrassInfieldTile(size);
            }

            return CreateAsphaltStripedTile(definition.LotFill, definition.LotStripe, size);
        }

        public static Sprite CreateAsphaltStripedTile(Color fill, Color stripe, int size = 64)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, fill);
                }
            }

            for (int x = 8; x < size; x += 16)
            {
                FillRect(texture, x, 0, x + 1, size - 1, stripe);
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), CompassSquareSprites.PixelsPerUnit);
        }

        public static Sprite CreateRallyDirtTile(int size = 64)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color dirt = new Color(0.42f, 0.32f, 0.22f);
            Color rut = new Color(0.32f, 0.24f, 0.16f);
            Color clod = new Color(0.48f, 0.36f, 0.26f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color pixel = dirt;
                    if ((x + y) % 7 == 0)
                    {
                        pixel = clod;
                    }

                    if (y % 9 < 2)
                    {
                        pixel = rut;
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            for (int x = 4; x < size; x += 12)
            {
                FillRect(texture, x, 0, x + 2, size - 1, rut);
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), CompassSquareSprites.PixelsPerUnit);
        }

        public static Sprite CreateGrassInfieldTile(int size = 64)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color grass = new Color(0.28f, 0.52f, 0.22f);
            Color dark = new Color(0.18f, 0.38f, 0.14f);
            Color light = new Color(0.34f, 0.62f, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color pixel = ((x ^ y) & 3) == 0 ? light : grass;
                    if ((x + y * 2) % 13 == 0)
                    {
                        pixel = dark;
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), CompassSquareSprites.PixelsPerUnit);
        }

        public static Sprite CreateMudSplashOverlay(int width = 128, int height = 48)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color mud = new Color(0.34f, 0.24f, 0.14f, 0.85f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, clear);
                }
            }

            for (int i = 0; i < 40; i++)
            {
                int cx = (i * 29) % width;
                int cy = (i * 17) % height;
                int r = 3 + (i % 5);
                FillRect(texture, cx, cy, cx + r, cy + r, mud);
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), CompassSquareSprites.PixelsPerUnit);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (x < 0 || y < 0 || x >= tex.width || y >= tex.height)
                    {
                        continue;
                    }

                    tex.SetPixel(x, y, color);
                }
            }
        }
    }
}