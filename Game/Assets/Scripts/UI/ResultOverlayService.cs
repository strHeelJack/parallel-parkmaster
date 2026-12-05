using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Owns result UI lifecycle so a failed banner never leaves a full-screen dark Image active.
    /// All result overlays live under one high-sort canvas that starts fully hidden.
    /// </summary>
    public static class ResultOverlayService
    {
        public const string HostCanvasName = "ResultOverlayCanvas";

        /// <summary>Hard clear — call on level start, stage advance, and soft-lock recovery.</summary>
        public static void ForceHideAll()
        {
            // Scene + runtime banners
            ResultMessageBanner[] banners = Object.FindObjectsByType<ResultMessageBanner>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < banners.Length; i++)
            {
                if (banners[i] != null)
                {
                    banners[i].DismissSilent();
                    banners[i].gameObject.SetActive(false);
                }
            }

            CrashLifeOverlay[] crashes = Object.FindObjectsByType<CrashLifeOverlay>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < crashes.Length; i++)
            {
                if (crashes[i] != null)
                {
                    crashes[i].ForceHide();
                    crashes[i].gameObject.SetActive(false);
                }
            }

            ParkSuccessOverlay[] wins = Object.FindObjectsByType<ParkSuccessOverlay>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < wins.Length; i++)
            {
                if (wins[i] != null)
                {
                    wins[i].ForceHide();
                    wins[i].gameObject.SetActive(false);
                }
            }

            // Kill orphan full-screen dimmers left by partial builds (dark screen soft-lock).
            Image[] images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null)
                {
                    continue;
                }

                string n = img.gameObject.name;
                if (n == "ParkSuccessOverlay" || n == "CrashLifeOverlay" || n == "ResultMessageBanner"
                    || n == "ResultDimmer" || n.Contains("Overlay"))
                {
                    Color c = img.color;
                    // Full-screen-ish dark panels that might be stuck on.
                    if (c.a > 0.4f && c.r < 0.25f && c.g < 0.25f && c.b < 0.25f)
                    {
                        img.gameObject.SetActive(false);
                    }
                }
            }

            Canvas host = FindHostCanvas();
            if (host != null)
            {
                host.gameObject.SetActive(true);
                // Children hidden; host stays available.
            }

            Debug.Log("[ResultUI] ForceHideAll — cleared banners / dark dimmers.");
        }

        public static Canvas GetOrCreateHostCanvas()
        {
            Canvas existing = FindHostCanvas();
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return existing;
            }

            var go = new GameObject(HostCanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Never cover the game until a banner explicitly shows a child.
            return canvas;
        }

        public static GameObject CreateOverlayRoot(string name)
        {
            Canvas host = GetOrCreateHostCanvas();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(host.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.SetActive(false);
            return go;
        }

        private static Canvas FindHostCanvas()
        {
            GameObject named = GameObject.Find(HostCanvasName);
            if (named != null)
            {
                return named.GetComponent<Canvas>();
            }

            return null;
        }
    }
}
