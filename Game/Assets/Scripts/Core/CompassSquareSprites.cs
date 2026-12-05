using System.Collections.Generic;
using UnityEngine;

namespace ExpertParkmaster.Core
{
    public static class CompassSquareSprites
    {
        public const float PixelsPerUnit = 32f;
        public const float GoldenRatio = 1.6180339887f;
        private const float PhiSq = GoldenRatio * GoldenRatio;
        private const string SpriteBuildRevision = "scale-1m-v1";

        private static readonly Color WheelHub = new Color(0.55f, 0.56f, 0.58f);
        private static readonly Color WheelTread = new Color(0.14f, 0.14f, 0.16f);
        private static readonly Dictionary<string, CarSpriteBuildResult> BuildCache = new();

        public static Sprite CreateCarBody(CarDefinition definition) => BuildCar(definition).Sprite;

        public static CarSpriteMetrics GetMetrics(CarDefinition definition) => BuildCar(definition).Metrics;

        private static CarSpriteBuildResult BuildCar(CarDefinition definition)
        {
            definition ??= CarDefinitionCatalog.Get(CarArchetype.Sedan);
            string cacheKey = BuildCacheKey(definition);
            if (BuildCache.TryGetValue(cacheKey, out CarSpriteBuildResult cached))
            {
                return cached;
            }

            var texture = new Texture2D(definition.BodyWidthPx, definition.BodyHeightPx, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            CarPalette palette = definition.VisualStyle == CarVisualStyle.SpyHunter
                ? CarPalette.Get(definition.PaletteId)
                : CarPalette.FromLegacy(definition);
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(definition.PixelArchetype);

            for (int y = 0; y < definition.BodyHeightPx; y++)
            {
                for (int x = 0; x < definition.BodyWidthPx; x++)
                {
                    texture.SetPixel(x, y, clear);
                }
            }

            var frame = BodyFrame.FromDefinition(definition);
            CarPixelArchetype archetype = definition.PixelArchetype;

            if (definition.VisualStyle == CarVisualStyle.SpyHunter)
            {
                DrawArchetypeBody(texture, frame, palette, profile, archetype);
                DrawArchetypeDetails(texture, frame, palette, profile, archetype);
            }
            else
            {
                FillRect(texture, frame.Left, frame.RearEnd, frame.Right, frame.FrontEnd, palette.Body);
                DrawHoodCompass(texture, frame, palette.HoodMarker);
            }

            DrawArchetypeWindows(texture, frame, palette, profile, archetype);
            DrawArchetypeWheels(texture, frame, palette, profile, archetype, definition);
            DrawArchetypeLights(texture, frame, palette, profile, archetype);
            if (definition.UsesThreeSectionBody)
            {
                DrawSectionHinges(texture, frame, palette, profile, archetype);
            }

            texture.Apply();
            RectInt bounds = MeasureOpaqueBounds(texture);
            float ppu = definition.PixelsPerUnit;
            var sprite = Sprite.Create(
                texture,
                new Rect(bounds.x, bounds.y, bounds.width, bounds.height),
                new Vector2(0.5f, 0.5f),
                ppu);

            var metrics = new CarSpriteMetrics(
                new Vector2(bounds.width / ppu, bounds.height / ppu),
                Vector2.zero,
                bounds);
            var result = new CarSpriteBuildResult(sprite, metrics);
            BuildCache[cacheKey] = result;
            return result;
        }

        private static string BuildCacheKey(CarDefinition definition)
        {
            return string.Concat(
                definition.PixelArchetype, "|",
                definition.PaletteId, "|",
                definition.BodyWidthPx, "|",
                definition.BodyHeightPx, "|",
                definition.TruckStyle, "|",
                definition.VisualStyle, "|",
                definition.Layout.AxleToEndSpan, "|",
                definition.Layout.HoodTrunkLengthMultiplier, "|",
                SpriteBuildRevision);
        }

        private static RectInt MeasureOpaqueBounds(Texture2D texture, float alphaThreshold = 0.05f)
        {
            int minX = texture.width;
            int minY = texture.height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    if (texture.GetPixel(x, y).a <= alphaThreshold)
                    {
                        continue;
                    }

                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }
                }
            }

            if (maxX < 0)
            {
                return new RectInt(0, 0, texture.width, texture.height);
            }

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private readonly struct CarSpriteBuildResult
        {
            public readonly Sprite Sprite;
            public readonly CarSpriteMetrics Metrics;

            public CarSpriteBuildResult(Sprite sprite, CarSpriteMetrics metrics)
            {
                Sprite = sprite;
                Metrics = metrics;
            }
        }

        private static void DrawArchetypeBody(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            if (archetype == CarPixelArchetype.SemiRig)
            {
                DrawSemiRigBody(texture, frame, palette);
                return;
            }

            if (archetype == CarPixelArchetype.MonsterTruck)
            {
                DrawMonsterTruckBody(texture, frame, palette, profile);
                return;
            }

            for (int y = frame.RearEnd; y <= frame.FrontEnd; y++)
            {
                float lengthT = frame.LengthT(y);
                float axleProximity = AxleProximity(frame, y);
                float widthScale = profile.WidthAt(lengthT, axleProximity, archetype);
                PaintBodyRow(texture, frame, y, widthScale, palette, lengthT);
            }
        }

        private static void DrawSemiRigBody(Texture2D texture, BodyFrame frame, CarPalette palette)
        {
            int couplingLine = frame.LineAt(0.72f);
            Color trailerShadow = Darken(palette.RoofStripe, 0.75f);
            Color trailerHighlight = Color.Lerp(palette.RoofStripe, Color.white, 0.15f);

            for (int y = frame.RearEnd; y <= frame.FrontEnd; y++)
            {
                float lengthT = frame.LengthT(y);
                float widthScale = CarPixelArchetypeProfile.Get(CarPixelArchetype.SemiRig)
                    .WidthAt(lengthT, 0f, CarPixelArchetype.SemiRig);
                int halfBody = Mathf.RoundToInt(frame.Width * 0.5f * widthScale);
                int left = frame.CenterX - halfBody;
                int right = frame.CenterX + halfBody;
                bool isCab = y >= couplingLine;
                bool isCoupling = y >= couplingLine - frame.SizeL(1f / 50f) && y <= couplingLine + frame.SizeL(1f / 60f);

                for (int x = left; x <= right; x++)
                {
                    if (isCoupling)
                    {
                        texture.SetPixel(x, y, palette.Outline);
                        continue;
                    }

                    Color pixel;
                    if (isCab)
                    {
                        pixel = ShadedBodyPixel(palette.Body, palette.BodyShadow, palette.BodyHighlight, x, left, right);
                    }
                    else
                    {
                        Color body = palette.RoofStripe;
                        Color shadow = trailerShadow;
                        Color highlight = trailerHighlight;
                        pixel = ShadedBodyPixel(body, shadow, highlight, x, left, right);

                        if ((y - frame.RearEnd) % frame.SizeL(1f / 7f) == 0)
                        {
                            pixel = Darken(pixel, 0.88f);
                        }
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }
        }

        private static void PaintBodyRow(
            Texture2D texture,
            BodyFrame frame,
            int y,
            float widthScale,
            CarPalette palette,
            float lengthT)
        {
            int halfBody = Mathf.RoundToInt(frame.Width * 0.5f * widthScale);
            int left = frame.CenterX - halfBody;
            int right = frame.CenterX + halfBody;

            for (int x = left; x <= right; x++)
            {
                Color pixel = ShadedBodyPixel(palette.Body, palette.BodyShadow, palette.BodyHighlight, x, left, right);
                if (lengthT > 0.88f)
                {
                    pixel = Color.Lerp(pixel, palette.BodyHighlight, 0.35f);
                }

                texture.SetPixel(x, y, pixel);
            }
        }

        private static Color ShadedBodyPixel(Color body, Color shadow, Color highlight, int x, int left, int right)
        {
            int span = Mathf.Max(1, right - left);
            if (x <= left + span / 5)
            {
                return shadow;
            }

            if (x >= right - span / 5)
            {
                return highlight;
            }

            return body;
        }

        private static void DrawArchetypeDetails(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            switch (archetype)
            {
                case CarPixelArchetype.Interceptor:
                    DrawRoofStripe(texture, frame, palette, profile, archetype);
                    DrawHoodScoop(texture, frame, palette, profile);
                    DrawNoseWedge(texture, frame, palette.HoodMarker);
                    break;
                case CarPixelArchetype.Enforcer:
                    DrawRoofStripe(texture, frame, palette, profile, archetype);
                    DrawBumperBars(texture, frame, palette.Outline, profile, archetype);
                    break;
                case CarPixelArchetype.Pursuit:
                    DrawRoofStripe(texture, frame, palette, profile, archetype);
                    DrawSpoiler(texture, frame, palette.RoofStripe);
                    break;
                case CarPixelArchetype.Roadster:
                    DrawHoodScoop(texture, frame, palette, profile);
                    DrawRollBar(texture, frame, palette.Outline, profile, archetype);
                    break;
                case CarPixelArchetype.Limousine:
                    DrawLimousineChrome(texture, frame, palette);
                    break;
                case CarPixelArchetype.SemiRig:
                    DrawSemiGrille(texture, frame, palette);
                    break;
                case CarPixelArchetype.MonsterTruck:
                    DrawMonsterTruckDetails(texture, frame, palette);
                    break;
            }
        }

        private static void DrawMonsterTruckBody(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile)
        {
            for (int y = frame.RearEnd; y <= frame.FrontEnd; y++)
            {
                float lengthT = frame.LengthT(y);
                float axleProximity = AxleProximity(frame, y);
                float widthScale = profile.WidthAt(lengthT, axleProximity, CarPixelArchetype.MonsterTruck);
                PaintBodyRow(texture, frame, y, widthScale, palette, lengthT);
            }

            SplatterMud(texture, frame, palette.HoodMarker, frame.RearEnd, frame.LineAt(0.55f));
        }

        private static void DrawMonsterTruckDetails(Texture2D texture, BodyFrame frame, CarPalette palette)
        {
            int stripeH = Mathf.Max(2, frame.SizeL(1f / 24f));
            int stripeW = frame.SizeW(0.5f);
            int stripeLeft = frame.CenterX - stripeW / 2;
            int stripeY = frame.DriverLine - frame.SizeL(1f / 20f);
            FillRect(texture, stripeLeft, stripeY, stripeLeft + stripeW, stripeY + stripeH, palette.RoofStripe);

            int grilleH = frame.SizeL(1f / 8f);
            int grilleW = frame.SizeW(0.55f);
            int grilleLeft = frame.CenterX - grilleW / 2;
            FillRect(texture, grilleLeft, frame.FrontEnd - grilleH, grilleLeft + grilleW, frame.FrontEnd - 1, palette.Outline);
            FillRect(texture, grilleLeft + 2, frame.FrontEnd - grilleH + 2, grilleLeft + grilleW - 2, frame.FrontEnd - 3, palette.BodyHighlight);

            CarPixelArchetypeProfile monsterProfile = CarPixelArchetypeProfile.Get(CarPixelArchetype.MonsterTruck);
            BodyRowBounds shockRow = RowBounds(frame, monsterProfile, CarPixelArchetype.MonsterTruck, frame.QuarterLine);
            int shockW = Mathf.Max(2, Mathf.RoundToInt(shockRow.InnerSpan / PhiSq));
            (int shockLeft, int shockRight) = SymmetricPair(shockRow, shockW);
            FillRect(texture, shockLeft, frame.QuarterLine, shockLeft + shockW, frame.ThreeQuarterLine, palette.Outline);
            FillRect(texture, shockRight, frame.QuarterLine, shockRight + shockW, frame.ThreeQuarterLine, palette.Outline);
        }

        private static void SplatterMud(Texture2D texture, BodyFrame frame, Color mud, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = frame.Left; x <= frame.Right; x++)
                {
                    if (((x * 17 + y * 31) % 11) > 8)
                    {
                        Color existing = texture.GetPixel(x, y);
                        if (existing.a > 0.1f)
                        {
                            texture.SetPixel(x, y, Color.Lerp(existing, mud, 0.45f));
                        }
                    }
                }
            }
        }

        private static void DrawLimousineChrome(Texture2D texture, BodyFrame frame, CarPalette palette)
        {
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(CarPixelArchetype.Limousine);
            int chromeY = frame.TrunkEndLine + frame.SizeL(1f / 16f);
            BodyRowBounds chromeRow = RowBounds(frame, profile, CarPixelArchetype.Limousine, chromeY);
            FillRect(texture, chromeRow.InnerLeft, chromeY, chromeRow.InnerRight, chromeY + 1, palette.HoodMarker);
            int partition = frame.LineAt(0.38f);
            FillRect(texture, frame.CenterX - 1, frame.TrunkEndLine, frame.CenterX + 1, frame.HoodStartLine, palette.HoodMarker);
            BodyRowBounds partRow = RowBounds(frame, profile, CarPixelArchetype.Limousine, partition);
            FillRect(texture, partRow.InnerLeft, partition - 1, partRow.InnerRight, partition + 1, palette.RoofStripe);
        }

        private static void DrawSemiGrille(Texture2D texture, BodyFrame frame, CarPalette palette)
        {
            int grilleH = frame.SizeL(1f / 10f);
            int grilleW = frame.SizeW(0.45f);
            int left = frame.CenterX - grilleW / 2;
            FillRect(texture, left, frame.FrontEnd - grilleH, left + grilleW, frame.FrontEnd - 1, palette.Outline);
            FillRect(texture, left + 2, frame.FrontEnd - grilleH + 1, left + grilleW - 2, frame.FrontEnd - 2, palette.HoodMarker);
        }

        private static void DrawNoseWedge(Texture2D texture, BodyFrame frame, Color accent)
        {
            int tipH = frame.SizeL(1f / 7f);
            for (int i = 0; i < tipH; i++)
            {
                int halfW = Mathf.Max(1, frame.SizeW(0.12f) - i / 2);
                FillRect(texture, frame.CenterX - halfW, frame.FrontEnd - i, frame.CenterX + halfW, frame.FrontEnd - i, accent);
            }
        }

        private static void DrawBumperBars(
            Texture2D texture,
            BodyFrame frame,
            Color color,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            int barH = Mathf.Max(2, frame.SizeL(1f / 24f));
            BodyRowBounds frontRow = RowBounds(frame, profile, archetype, frame.FrontEnd);
            BodyRowBounds rearRow = RowBounds(frame, profile, archetype, frame.RearEnd);
            FillRect(texture, frontRow.InnerLeft, frame.FrontEnd - barH, frontRow.InnerRight, frame.FrontEnd, color);
            FillRect(texture, rearRow.InnerLeft, frame.RearEnd, rearRow.InnerRight, frame.RearEnd + barH, color);
        }

        private static void DrawSpoiler(Texture2D texture, BodyFrame frame, Color color)
        {
            int h = Mathf.Max(2, frame.SizeL(1f / 18f));
            int w = frame.SizeW(0.7f);
            int left = frame.CenterX - w / 2;
            FillRect(texture, left, frame.RearEnd, left + w, frame.RearEnd + h, color);
        }

        private static void DrawRollBar(
            Texture2D texture,
            BodyFrame frame,
            Color color,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            int y = frame.HoodStartLine - frame.SizeL(1f / 8f);
            BodyRowBounds row = RowBounds(frame, profile, archetype, y);
            FillRect(texture, row.InnerLeft, y, row.InnerRight, y + 2, color);
        }

        private static void DrawRoofStripe(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            BodyRowBounds cabin = RowBounds(frame, profile, archetype, frame.DriverLine);
            int stripeH = Mathf.Max(2, frame.SizeL(1f / 20f));
            float widthFraction = profile.DualStripe ? 1f / PhiSq : 1f / GoldenRatio;
            int stripeW = Mathf.RoundToInt(cabin.InnerSpan * widthFraction);
            (int stripeLeft, int stripeRight) = CenteredBand(cabin.Center, stripeW);
            int stripeBottom = frame.TrunkEndLine + frame.SizeL(1f / 14f);
            int stripeTop = frame.HoodStartLine - frame.SizeL(1f / 14f);
            FillRect(texture, stripeLeft, stripeBottom, stripeRight, stripeTop, palette.RoofStripe);
            FillRect(texture, stripeLeft, stripeBottom, stripeRight, stripeBottom + stripeH - 1, palette.RoofStripe);

            if (profile.DualStripe)
            {
                int accentW = Mathf.Max(2, Mathf.RoundToInt(cabin.InnerSpan / (PhiSq * GoldenRatio)));
                (int accentLeft, int accentRight) = CenteredBand(cabin.Center, accentW);
                FillRect(texture, accentLeft, stripeBottom, accentRight, stripeTop, palette.HoodMarker);
            }
        }

        private static void DrawHoodScoop(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile)
        {
            if (profile.HoodScoopDepth <= 0.05f)
            {
                return;
            }

            int scoopW = frame.SizeW(profile.HoodScoopDepth * 0.5f);
            int scoopL = frame.SizeL(1f / 5f);
            int scoopLeft = frame.CenterX - scoopW / 2;
            int scoopBottom = frame.HoodStartLine + frame.SizeL(1f / 24f);
            FillRect(texture, scoopLeft, scoopBottom, scoopLeft + scoopW, scoopBottom + scoopL, palette.HoodMarker);
        }

        private static void DrawArchetypeWindows(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            if (archetype == CarPixelArchetype.MonsterTruck)
            {
                DrawMonsterTruckWindows(texture, frame, palette.Window, palette.Outline, profile);
                return;
            }

            switch (archetype)
            {
                case CarPixelArchetype.Limousine:
                    DrawLimousineWindows(texture, frame, palette.Window, profile, archetype);
                    break;
                case CarPixelArchetype.SemiRig:
                    DrawSemiCabWindow(texture, frame, palette.Window, profile);
                    break;
                case CarPixelArchetype.Enforcer:
                    DrawBoxWindows(texture, frame, palette.Window, profile, archetype);
                    break;
                case CarPixelArchetype.Roadster:
                    DrawRoadsterCabin(texture, frame, palette.Window);
                    break;
                default:
                    DrawSedanWindows(texture, frame, palette.Window, profile, archetype);
                    break;
            }
        }

        private static void DrawLimousineWindows(
            Texture2D texture,
            BodyFrame frame,
            Color window,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            BodyRowBounds cabin = RowBounds(frame, profile, archetype, frame.DriverLine);
            int paneGap = Mathf.Max(1, Mathf.RoundToInt(cabin.InnerSpan / (PhiSq * PhiSq)));
            int paneW = (cabin.InnerSpan - paneGap * 2) / 3;
            int bottom = Mathf.Max(frame.TrunkEndLine, frame.MiddleStartLine) + frame.SizeL(1f / 20f);
            int top = Mathf.Min(frame.HoodStartLine, frame.MiddleEndLine) - frame.SizeL(1f / 20f);

            for (int pane = 0; pane < 3; pane++)
            {
                int left = cabin.InnerLeft + pane * (paneW + paneGap);
                FillRect(texture, left, bottom, left + paneW, top, window);
            }

            int windshieldH = frame.SizeL(1f / PhiSq);
            int windshieldW = Mathf.RoundToInt(cabin.Span / GoldenRatio);
            (int windLeft, int windRight) = CenteredBand(cabin.Center, windshieldW);
            FillRect(texture, windLeft, frame.HoodStartLine - windshieldH, windRight, frame.HoodStartLine - 1, window);
        }

        private static void DrawSemiCabWindow(Texture2D texture, BodyFrame frame, Color window, CarPixelArchetypeProfile profile)
        {
            int cabRear = frame.LineAt(0.72f);
            int winBottom = cabRear + frame.SizeL(1f / 20f);
            int winTop = frame.FrontEnd - frame.SizeL(1f / 10f);
            int cabinY = (winBottom + winTop) / 2;
            BodyRowBounds cabin = RowBounds(frame, profile, CarPixelArchetype.SemiRig, cabinY);
            FillRect(texture, cabin.InnerLeft, winBottom, cabin.InnerRight, winTop, window);
        }

        private static void DrawBoxWindows(
            Texture2D texture,
            BodyFrame frame,
            Color window,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            int bottom = Mathf.Max(frame.TrunkEndLine, frame.MiddleStartLine);
            int top = Mathf.Min(frame.HoodStartLine, frame.MiddleEndLine) - 1;
            BodyRowBounds cabin = RowBounds(frame, profile, archetype, frame.DriverLine);
            FillRect(texture, cabin.InnerLeft, bottom, cabin.InnerRight, top, window);
            int windshieldH = frame.SizeL(1f / PhiSq);
            int windshieldW = Mathf.RoundToInt(cabin.Span / GoldenRatio);
            (int windLeft, int windRight) = CenteredBand(cabin.Center, windshieldW);
            FillRect(texture, windLeft, frame.HoodStartLine - windshieldH, windRight, frame.HoodStartLine - 1, window);
        }

        private static void DrawRoadsterCabin(Texture2D texture, BodyFrame frame, Color window)
        {
            int cabinY = (frame.TrunkEndLine + frame.HoodStartLine) / 2;
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(CarPixelArchetype.Roadster);
            BodyRowBounds cabin = RowBounds(frame, profile, CarPixelArchetype.Roadster, cabinY);
            int cabinW = Mathf.RoundToInt(cabin.InnerSpan / GoldenRatio);
            (int cabinLeft, int cabinRight) = CenteredBand(cabin.Center, cabinW);
            int bottom = Mathf.Max(frame.TrunkEndLine, frame.MiddleStartLine) + frame.SizeL(1f / 10f);
            int top = Mathf.Min(frame.HoodStartLine, frame.MiddleEndLine) - frame.SizeL(1f / 12f);
            FillRect(texture, cabinLeft, bottom, cabinRight, top, window);
        }

        private static void DrawMonsterTruckWindows(
            Texture2D texture,
            BodyFrame frame,
            Color window,
            Color cage,
            CarPixelArchetypeProfile profile)
        {
            int cabinBottom = frame.TrunkEndLine + frame.SizeL(1f / 12f);
            int cabinTop = frame.HoodStartLine - frame.SizeL(1f / 10f);
            int cabinY = (cabinBottom + cabinTop) / 2;
            BodyRowBounds cabin = RowBounds(frame, profile, CarPixelArchetype.MonsterTruck, cabinY);
            FillRect(texture, cabin.InnerLeft, cabinBottom, cabin.InnerRight, cabinTop, window);
            FillRect(texture, cabin.InnerLeft, cabinBottom, cabin.InnerRight, cabinBottom + 2, cage);
            FillRect(texture, cabin.InnerLeft, cabinTop - 1, cabin.InnerRight, cabinTop + 1, cage);
            FillRect(texture, cabin.Center - 1, cabinBottom, cabin.Center + 1, cabinTop, cage);
        }

        private static void DrawSedanWindows(
            Texture2D texture,
            BodyFrame frame,
            Color window,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            BodyRowBounds cabin = RowBounds(frame, profile, archetype, frame.DriverLine);
            int windshieldH = frame.SizeL(1f / PhiSq);
            int windshieldW = Mathf.RoundToInt(cabin.Span / GoldenRatio);
            (int windLeft, int windRight) = CenteredBand(cabin.Center, windshieldW);
            int windshieldBottom = frame.HoodStartLine - windshieldH;
            FillRect(texture, windLeft, windshieldBottom, windRight, frame.HoodStartLine - 1, window);

            int sideW = Mathf.Max(2, Mathf.RoundToInt(cabin.InnerSpan / PhiSq));
            (int sideLeft, int sideRight) = SymmetricPair(cabin, sideW);
            int windowBottom = Mathf.Max(frame.TrunkEndLine, frame.MiddleStartLine);
            int windowTop = Mathf.Min(frame.HoodStartLine, frame.MiddleEndLine) - 1;
            FillRect(texture, sideLeft, windowBottom, sideLeft + sideW, windowTop, window);
            FillRect(texture, sideRight, windowBottom, sideRight + sideW, windowTop, window);
        }

        /// <summary>
        /// Standard 5-axle 18-wheeler (Wikipedia underside diagram):
        /// steer 1x1 + tractor drive 2x2 + tractor drive 2x2 + trailer 2x2 + trailer 2x2 = 18 tires.
        /// </summary>
        private enum SemiAxleKind
        {
            SteerSingle,
            DualPair,
        }

        private readonly struct SemiAxleSpec
        {
            public readonly float Position;
            public readonly SemiAxleKind Kind;

            public SemiAxleSpec(float position, SemiAxleKind kind)
            {
                Position = position;
                Kind = kind;
            }
        }

        private static void DrawArchetypeWheels(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype,
            CarDefinition definition)
        {
            if (archetype == CarPixelArchetype.SemiRig)
            {
                DrawSemiRigWheels(texture, frame, palette, definition.TruckStyle);
                return;
            }

            if (archetype == CarPixelArchetype.MonsterTruck)
            {
                DrawMonsterTruckWheels(texture, frame, palette.Wheel);
                return;
            }

            if (definition.UsesThreeSectionBody)
            {
                return;
            }

            IReadOnlyList<int> axleLines = GetStandardCarAxleLines(frame);
            int tireSize = archetype == CarPixelArchetype.Pursuit
                ? Mathf.Max(4, frame.SizeW(1f / 7f))
                : Mathf.Max(4, frame.SizeW(1f / 8f));
            for (int axleIndex = 0; axleIndex < axleLines.Count; axleIndex++)
            {
                int axleY = axleLines[axleIndex];
                bool isSteerAxle = axleY == frame.FrontAxleLine;
                BodyRowBounds row = RowBounds(frame, profile, archetype, axleY);
                (int leftX, int rightX) = SymmetricPair(row, tireSize);
                DrawTire(texture, leftX, axleY, tireSize, palette.Wheel);
                DrawTire(texture, rightX, axleY, tireSize, palette.Wheel);
                if (isSteerAxle)
                {
                    DrawSteerAxleCue(texture, leftX, rightX, axleY, tireSize, palette.Outline);
                }
            }
        }

        private static IReadOnlyList<SemiAxleSpec> GetStandardEighteenWheelerAxles(SemiTruckStyle style)
        {
            // lengthT: 0 = trailer rear bumper, 1 = cab nose. Trailer body ≈ 0..0.68.
            // Regular (grey/orange): rearmost dual sits ~85% back along the trailer (near bumper).
            float rearTrailerAxle = style == SemiTruckStyle.Regular ? 0.10f : 0.17f;

            return new[]
            {
                new SemiAxleSpec(0.90f, SemiAxleKind.SteerSingle),
                new SemiAxleSpec(0.78f, SemiAxleKind.DualPair),
                new SemiAxleSpec(0.73f, SemiAxleKind.DualPair),
                new SemiAxleSpec(0.44f, SemiAxleKind.DualPair),
                new SemiAxleSpec(rearTrailerAxle, SemiAxleKind.DualPair),
            };
        }

        private static void DrawSemiRigWheels(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            SemiTruckStyle style)
        {
            IReadOnlyList<SemiAxleSpec> axles = GetStandardEighteenWheelerAxles(style);

            CarPixelArchetypeProfile semiProfile = CarPixelArchetypeProfile.Get(CarPixelArchetype.SemiRig);
            int dualTire = Mathf.Max(5, frame.SizeW(1f / 6f));
            int steerTire = Mathf.Max(4, frame.SizeW(1f / 7f));
            Color bayColor = Darken(palette.Outline, 0.50f);

            foreach (SemiAxleSpec axle in axles)
            {
                int axleY = frame.LineAt(axle.Position);
                if (axle.Kind == SemiAxleKind.SteerSingle)
                {
                    DrawSteerWheelBay(texture, frame, axleY, bayColor, steerTire, semiProfile);
                    DrawSteerSingleAxle(texture, frame, axleY, steerTire, semiProfile, palette.Wheel);
                }
                else
                {
                    DrawDualWheelBay(texture, frame, axleY, bayColor, dualTire, semiProfile);
                    DrawDualPairAxle(texture, frame, axleY, dualTire, semiProfile, palette.Wheel);
                }
            }
        }

        private static void DrawSteerWheelBay(
            Texture2D texture,
            BodyFrame frame,
            int axleY,
            Color bayColor,
            int tireSize,
            CarPixelArchetypeProfile profile)
        {
            BodyRowBounds row = RowBounds(frame, profile, CarPixelArchetype.SemiRig, axleY);
            int halfH = (tireSize + 1) / 2;
            int depth = Mathf.Max(1, Mathf.RoundToInt(row.InnerSpan / PhiSq));
            FillRect(texture, row.InnerLeft, axleY - halfH, row.InnerLeft + depth, axleY + halfH, bayColor);
            FillRect(texture, row.InnerRight - depth, axleY - halfH, row.InnerRight, axleY + halfH, bayColor);
        }

        private static void DrawDualWheelBay(
            Texture2D texture,
            BodyFrame frame,
            int axleY,
            Color bayColor,
            int tireSize,
            CarPixelArchetypeProfile profile)
        {
            BodyRowBounds row = RowBounds(frame, profile, CarPixelArchetype.SemiRig, axleY);
            int halfH = (tireSize + 2) / 2;
            int depth = Mathf.Max(2, Mathf.RoundToInt(row.InnerSpan / GoldenRatio));
            FillRect(texture, row.InnerLeft, axleY - halfH, row.InnerLeft + depth, axleY + halfH, bayColor);
            FillRect(texture, row.InnerRight - depth, axleY - halfH, row.InnerRight, axleY + halfH, bayColor);
        }

        private static void DrawSteerSingleAxle(
            Texture2D texture,
            BodyFrame frame,
            int axleY,
            int tireSize,
            CarPixelArchetypeProfile profile,
            Color rim)
        {
            BodyRowBounds row = RowBounds(frame, profile, CarPixelArchetype.SemiRig, axleY);
            (int leftX, int rightX) = SymmetricPair(row, tireSize);
            DrawTire(texture, leftX, axleY, tireSize, rim);
            DrawTire(texture, rightX, axleY, tireSize, rim);
        }

        private static void DrawDualPairAxle(
            Texture2D texture,
            BodyFrame frame,
            int axleY,
            int tireSize,
            CarPixelArchetypeProfile profile,
            Color rim)
        {
            BodyRowBounds row = RowBounds(frame, profile, CarPixelArchetype.SemiRig, axleY);
            int gap = Mathf.Max(1, Mathf.RoundToInt(tireSize / GoldenRatio));
            DrawTire(texture, row.InnerLeft, axleY, tireSize, rim);
            DrawTire(texture, row.InnerLeft + tireSize + gap, axleY, tireSize, rim);
            DrawTire(texture, row.InnerRight - (tireSize * 2) - gap + 1, axleY, tireSize, rim);
            DrawTire(texture, row.InnerRight - tireSize + 1, axleY, tireSize, rim);
        }

        private static void DrawMonsterTruckWheels(Texture2D texture, BodyFrame frame, Color rim)
        {
            CarPixelArchetypeProfile profile = CarPixelArchetypeProfile.Get(CarPixelArchetype.MonsterTruck);
            int tireSize = Mathf.Max(8, frame.SizeW(1f / GoldenRatio));
            BodyRowBounds rear = RowBounds(frame, profile, CarPixelArchetype.MonsterTruck, frame.QuarterLine);
            BodyRowBounds front = RowBounds(frame, profile, CarPixelArchetype.MonsterTruck, frame.ThreeQuarterLine);
            (int rearLeft, int rearRight) = SymmetricPair(rear, tireSize);
            (int frontLeft, int frontRight) = SymmetricPair(front, tireSize);
            DrawTire(texture, rearLeft, frame.QuarterLine, tireSize, rim);
            DrawTire(texture, rearRight, frame.QuarterLine, tireSize, rim);
            DrawTire(texture, frontLeft, frame.ThreeQuarterLine, tireSize, rim);
            DrawTire(texture, frontRight, frame.ThreeQuarterLine, tireSize, rim);
        }

        /// <summary>Rear axle (fixed) then front axle (steer) — both on section boundaries.</summary>
        private static IReadOnlyList<int> GetStandardCarAxleLines(BodyFrame frame)
        {
            return new[] { frame.RearAxleLine, frame.FrontAxleLine };
        }

        /// <summary>Faint hinge lines at rear/middle and middle/front boundaries (axle lines).</summary>
        private static void DrawSectionHinges(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            Color seam = Darken(palette.BodyShadow, 0.92f);
            DrawSectionSeam(texture, frame, profile, archetype, frame.RearAxleLine, seam);
            DrawSectionSeam(texture, frame, profile, archetype, frame.FrontAxleLine, seam);
        }

        private static void DrawSectionSeam(
            Texture2D texture,
            BodyFrame frame,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype,
            int y,
            Color seam)
        {
            BodyRowBounds row = RowBounds(frame, profile, archetype, y);
            for (int x = row.InnerLeft; x <= row.InnerRight; x++)
            {
                Color existing = texture.GetPixel(x, y);
                if (existing.a > 0.05f)
                {
                    texture.SetPixel(x, y, Color.Lerp(existing, seam, 0.35f));
                }
            }
        }

        private static void DrawSteerAxleCue(
            Texture2D texture,
            int leftX,
            int rightX,
            int axleY,
            int tireSize,
            Color cue)
        {
            int y = axleY - tireSize / 2 - 1;
            if (y < 0)
            {
                return;
            }

            FillRect(texture, leftX, y, leftX + 1, y, cue);
            FillRect(texture, rightX + tireSize - 1, y, rightX + tireSize, y, cue);
        }

        private static void DrawTire(Texture2D texture, int left, int centerY, int size, Color rim)
        {
            int half = size / 2;
            int top = centerY - half;
            int bottom = centerY + half - 1;
            Color tread = WheelTread;
            Color hub = Color.Lerp(WheelHub, rim, 0.35f);

            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x < left + size; x++)
                {
                    bool edge = x == left || x == left + size - 1 || y == top || y == bottom;
                    bool hubCell = x >= left + 1 && x <= left + size - 2 && y >= top + 1 && y <= bottom - 1;
                    texture.SetPixel(x, y, edge ? tread : hubCell ? hub : tread);
                }
            }
        }

        private static void DrawArchetypeLights(
            Texture2D texture,
            BodyFrame frame,
            CarPalette palette,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype)
        {
            if (archetype == CarPixelArchetype.SemiRig)
            {
                BodyRowBounds front = RowBounds(frame, profile, archetype, frame.FrontEnd);
                BodyRowBounds rear = RowBounds(frame, profile, archetype, frame.RearEnd);
                int headW = Mathf.RoundToInt(front.InnerSpan / GoldenRatio);
                int tailW = Mathf.RoundToInt(rear.InnerSpan / GoldenRatio);
                (int rigHeadLeft, int rigHeadRight) = CenteredBand(front.Center, headW);
                (int rigTailLeft, int rigTailRight) = CenteredBand(rear.Center, tailW);
                FillRect(texture, rigHeadLeft, frame.FrontEnd - 3, rigHeadRight, frame.FrontEnd, palette.Headlight);
                FillRect(texture, rigTailLeft, frame.RearEnd, rigTailRight, frame.RearEnd + 3, palette.Taillight);
                return;
            }

            BodyRowBounds frontRow = RowBounds(frame, profile, archetype, frame.FrontEnd);
            BodyRowBounds rearRow = RowBounds(frame, profile, archetype, frame.RearEnd);
            int lampSize = Mathf.Max(2, Mathf.RoundToInt(frontRow.InnerSpan / PhiSq));
            if (archetype == CarPixelArchetype.Enforcer)
            {
                (int headLeft, int headRight) = SymmetricPair(frontRow, lampSize);
                FillRect(texture, headLeft, frame.FrontEnd - lampSize, headLeft + lampSize, frame.FrontEnd, palette.Headlight);
                FillRect(texture, headRight, frame.FrontEnd - lampSize, headRight + lampSize, frame.FrontEnd, palette.Headlight);
            }
            else
            {
                (int headLeft, int headRight) = CenteredBand(frontRow.Center, lampSize);
                FillRect(texture, headLeft, frame.FrontEnd - lampSize, headRight, frame.FrontEnd, palette.Headlight);
            }

            int tailSize = Mathf.Max(2, Mathf.RoundToInt(rearRow.InnerSpan / PhiSq));
            (int tailLeft, int tailRight) = SymmetricPair(rearRow, tailSize);
            FillRect(texture, tailLeft, frame.RearEnd, tailLeft + tailSize, frame.RearEnd + tailSize, palette.Taillight);
            FillRect(texture, tailRight, frame.RearEnd, tailRight + tailSize, frame.RearEnd + tailSize, palette.Taillight);
        }

        private static (int left, int right) BodyEdgesAt(
            BodyFrame frame,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype,
            int y)
        {
            float lengthT = frame.LengthT(y);
            float axleProximity = AxleProximity(frame, y);
            float widthScale = profile.WidthAt(lengthT, axleProximity, archetype);
            int halfBody = Mathf.RoundToInt(frame.Width * 0.5f * widthScale);
            return (frame.CenterX - halfBody, frame.CenterX + halfBody);
        }

        private readonly struct BodyRowBounds
        {
            public readonly int Left;
            public readonly int Right;
            public readonly int Center;
            public readonly int Span;
            public readonly int Inset;
            public int InnerLeft => Left + Inset;
            public int InnerRight => Right - Inset;
            public int InnerSpan => InnerRight - InnerLeft;

            public BodyRowBounds(int left, int right, int center, int inset)
            {
                Left = left;
                Right = right;
                Center = center;
                Span = right - left;
                Inset = inset;
            }
        }

        /// <summary>
        /// Symmetrical row bounds: inset = span / φ², mirrored on CenterX.
        /// </summary>
        private static BodyRowBounds RowBounds(
            BodyFrame frame,
            CarPixelArchetypeProfile profile,
            CarPixelArchetype archetype,
            int y)
        {
            (int left, int right) = BodyEdgesAt(frame, profile, archetype, y);
            int span = right - left;
            int inset = Mathf.Max(1, Mathf.RoundToInt(span / PhiSq));
            if (right - left <= inset * 2)
            {
                inset = Mathf.Max(0, span / 4);
            }

            return new BodyRowBounds(left, right, frame.CenterX, inset);
        }

        private static (int left, int right) CenteredBand(int center, int width)
        {
            int half = width / 2;
            return (center - half, center + half);
        }

        /// <summary>Mirror-matched pair: left slot at InnerLeft, right slot at InnerRight - width.</summary>
        private static (int leftX, int rightX) SymmetricPair(BodyRowBounds row, int elementWidth)
        {
            return (row.InnerLeft, row.InnerRight - elementWidth + 1);
        }

        private static float AxleProximity(BodyFrame frame, int y)
        {
            float spread = Mathf.Max(1f, frame.SizeL(1f / 6f));
            float rear = Mathf.Exp(-Mathf.Pow((y - frame.QuarterLine) / spread, 2f));
            float front = Mathf.Exp(-Mathf.Pow((y - frame.ThreeQuarterLine) / spread, 2f));
            return Mathf.Max(rear, front);
        }

        private static Color Darken(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
        }

        private static void DrawHoodCompass(Texture2D texture, BodyFrame frame, Color hoodMarker)
        {
            int compassW = frame.SizeW(1f / GoldenRatio);
            int compassLeft = frame.CenterX - compassW / 2;
            FillRect(texture, compassLeft, frame.HoodStartLine, compassLeft + compassW, frame.FrontEnd, hoodMarker);
        }

        public static Sprite CreateRallyDirtTile(int size = 64) =>
            ParkingBackgroundSprites.CreateRallyDirtTile(size);

        public static Sprite CreateRallyMudSplash(int width = 128, int height = 48) =>
            ParkingBackgroundSprites.CreateMudSplashOverlay(width, height);

        public static Sprite CreateLotTile(Color fill, Color stripe, int size = 64) =>
            ParkingBackgroundSprites.CreateAsphaltStripedTile(fill, stripe, size);

        public static Sprite CreateBayOutline(CarDefinition definition, Color line)
        {
            definition ??= CarDefinitionCatalog.PlayerSedan;
            CarSpriteMetrics metrics = GetMetrics(definition);
            RectInt bounds = metrics.PixelBounds;
            int width = bounds.width;
            int height = bounds.height;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(line.r, line.g, line.b, 0.22f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, clear);
                }
            }

            // Soft fill so the finish box reads on asphalt, then thick outline.
            FillRect(texture, 0, 0, width - 1, height - 1, fill);
            int stroke = Mathf.Max(3, Mathf.RoundToInt(Mathf.Min(width, height) / 18f));
            for (int i = 0; i < stroke; i++)
            {
                StrokeRect(texture, i, i, width - 1 - i, height - 1 - i, line);
            }

            // Curb-side hash (left edge) — classic parking-stall cue.
            int curbW = Mathf.Max(stroke + 1, Mathf.RoundToInt(width / 8f));
            FillRect(texture, 0, 0, curbW, height - 1, line);
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                definition.PixelsPerUnit);
        }

        /// <summary>
        /// Top-down tire with asymmetric tread so Z-rotation (steer) is readable in motion.
        /// Pivot = tire center. "Forward" notch points +Y (car hood) when local rotation is 0.
        /// </summary>
        public static Sprite CreateWheelSprite(float diameterWorld, Color rim, int pixelSize = 0)
        {
            int px = pixelSize > 0
                ? pixelSize
                : Mathf.Max(10, Mathf.RoundToInt(diameterWorld * PixelsPerUnit * 1.35f));
            // Slightly taller than wide = tire contact patch from overhead.
            int width = px;
            int height = Mathf.Max(px + 2, Mathf.RoundToInt(px * 1.25f));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color tread = WheelTread;
            Color hub = Color.Lerp(WheelHub, rim, 0.4f);
            Color highlight = Color.Lerp(rim, Color.white, 0.55f);
            Color sidewall = Darken(tread, 0.35f);
            int cx = width / 2;
            int cy = height / 2;
            float rx = width * 0.42f;
            float ry = height * 0.44f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - cx) / rx;
                    float ny = (y - cy) / ry;
                    float r2 = nx * nx + ny * ny;
                    if (r2 > 1f)
                    {
                        texture.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                        continue;
                    }

                    // Outer sidewall ring
                    if (r2 > 0.72f)
                    {
                        texture.SetPixel(x, y, sidewall);
                        continue;
                    }

                    // Hub disk
                    if (r2 < 0.18f)
                    {
                        texture.SetPixel(x, y, hub);
                        continue;
                    }

                    // Asymmetric tread bar across +Y (forward) — pivots with steer so lock is obvious.
                    bool forwardNotch = ny > 0.15f && Mathf.Abs(nx) < 0.28f && ny < 0.85f;
                    // Secondary side groove so left/right turn also reads.
                    bool sideGroove = Mathf.Abs(nx) > 0.35f && Mathf.Abs(ny) < 0.2f;

                    if (forwardNotch)
                    {
                        texture.SetPixel(x, y, highlight);
                    }
                    else if (sideGroove)
                    {
                        texture.SetPixel(x, y, Darken(tread, 0.15f));
                    }
                    else
                    {
                        texture.SetPixel(x, y, tread);
                    }
                }
            }

            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit);
        }

        public static Sprite CreateSolid(Color color, int size = 8)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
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

        private static void StrokeRect(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
        {
            FillRect(tex, x0, y0, x1, y0, color);
            FillRect(tex, x0, y1, x1, y1, color);
            FillRect(tex, x0, y0, x0, y1, color);
            FillRect(tex, x1, y0, x1, y1, color);
        }

        private readonly struct BodyFrame
        {
            public readonly int Left;
            public readonly int Right;
            public readonly int RearEnd;
            public readonly int FrontEnd;
            private readonly CarFrameLayout layout;

            public int Width => Right - Left;
            public int Length => FrontEnd - RearEnd;
            public int CenterX => (Left + Right) / 2;
            public int RearAxleLine => LineAt(layout.RearAxleFraction);
            public int FrontAxleLine => LineAt(layout.FrontAxleFraction);
            public int MiddleStartLine => RearAxleLine;
            public int MiddleEndLine => FrontAxleLine;
            public int TrunkEndLine => LineAt(layout.HoodTrunkLengthFraction);
            public int QuarterLine => RearAxleLine;
            public int DriverLine => LineAt(layout.DriverLineFraction);
            public int ThreeQuarterLine => FrontAxleLine;
            public int HoodStartLine => LineAt(1f - layout.HoodTrunkLengthFraction);

            public CarBodySection SectionAt(int y) => layout.SectionAt(LengthT(y));

            public static BodyFrame FromDefinition(CarDefinition definition)
            {
                int marginW = Mathf.Max(3, Mathf.RoundToInt(definition.BodyWidthPx / 10f));
                int marginL = Mathf.Max(3, Mathf.RoundToInt(definition.BodyHeightPx / 24f));
                return new BodyFrame(
                    marginW,
                    definition.BodyWidthPx - marginW - 1,
                    marginL,
                    definition.BodyHeightPx - marginL - 1,
                    definition.Layout);
            }

            private BodyFrame(int left, int right, int rearEnd, int frontEnd, CarFrameLayout frameLayout)
            {
                Left = left;
                Right = right;
                RearEnd = rearEnd;
                FrontEnd = frontEnd;
                layout = frameLayout;
            }

            public int LineAt(float fractionAlongLength)
            {
                return RearEnd + Mathf.RoundToInt(Length * fractionAlongLength);
            }

            public float LengthT(int y)
            {
                return Length <= 0 ? 0.5f : (y - RearEnd) / (float)Length;
            }

            public int SizeW(float fractionOfWidth) => Mathf.Max(1, Mathf.RoundToInt(Width * fractionOfWidth));
            public int SizeL(float fractionOfLength) => Mathf.Max(1, Mathf.RoundToInt(Length * fractionOfLength));
        }
    }
}