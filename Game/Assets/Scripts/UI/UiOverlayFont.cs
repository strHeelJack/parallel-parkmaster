using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Unity 6 often returns null for LegacyRuntime.ttf — UI Text then draws nothing
    /// while Image cards still show (empty colored box). Always resolve a real Font.
    /// </summary>
    public static class UiOverlayFont
    {
        private static Font cached;

        public static Font Resolve()
        {
            if (cached != null)
            {
                return cached;
            }

            string[] builtins =
            {
                "LegacyRuntime.ttf",
                "Arial.ttf",
                "LegacyRuntime",
            };

            for (int i = 0; i < builtins.Length; i++)
            {
                Font f = Resources.GetBuiltinResource<Font>(builtins[i]);
                if (f != null)
                {
                    cached = f;
                    return cached;
                }
            }

            cached = Font.CreateDynamicFontFromOSFont(
                new[]
                {
                    "Segoe UI",
                    "Arial",
                    "Helvetica",
                    "Liberation Sans",
                    "DejaVu Sans",
                },
                48);

            if (cached == null)
            {
                Debug.LogError("[UI] Could not resolve any UI font — banners will be blank.");
            }
            else
            {
                Debug.Log($"[UI] Using font '{cached.name}' for result banners.");
            }

            return cached;
        }

        /// <summary>1×1 white sprite so Image tints correctly (null sprite = broken/blank UI).</summary>
        public static Sprite WhiteSprite()
        {
            Texture2D tex = Texture2D.whiteTexture;
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }
    }
}
