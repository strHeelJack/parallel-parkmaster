using System;
using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Fail / game-over facade over <see cref="ResultMessageBanner"/>.
    /// Scene-baked copies may have a root Image — BuildUi disables it and uses banner dimmer child.
    /// </summary>
    public class CrashLifeOverlay : MonoBehaviour
    {
        [SerializeField] private float autoDismissSeconds = 3.5f;

        private ResultMessageBanner banner;

        public bool IsShowing => banner != null && banner.IsShowing;

        public void BuildUi(Transform parent)
        {
            // Scene CrashLifeOverlay often has a root Image (a=0.72). Kill it so inactive→active
            // without a built banner never darkens the whole screen.
            UnityEngine.UI.Image rootImage = GetComponent<UnityEngine.UI.Image>();
            if (rootImage != null)
            {
                rootImage.enabled = false;
                rootImage.raycastTarget = false;
                Color c = rootImage.color;
                c.a = 0f;
                rootImage.color = c;
            }

            Canvas host = ResultOverlayService.GetOrCreateHostCanvas();
            Transform useParent = host != null ? host.transform : parent;
            if (useParent != null && transform.parent != useParent)
            {
                // Keep scene wiring if already under Canvas with RectTransform.
                if (GetComponent<RectTransform>() != null && transform.parent != null
                    && transform.parent.GetComponentInParent<Canvas>() != null)
                {
                    // stay put
                }
                else if (GetComponent<RectTransform>() != null)
                {
                    transform.SetParent(useParent, false);
                }
            }

            banner = GetComponent<ResultMessageBanner>() ?? gameObject.AddComponent<ResultMessageBanner>();
            banner.Build(transform);
            gameObject.SetActive(false);
        }

        public void Show(string hazardLabel, int livesRemaining, Action dismissCallback)
        {
            Show(hazardLabel, livesRemaining, coachLine: null, dismissCallback);
        }

        public void Show(string hazardLabel, int livesRemaining, string coachLine, Action dismissCallback)
        {
            EnsureBanner();
            bool isCurb = IsCurbHazard(hazardLabel);
            string head = isCurb ? "CURB" : "CRASH!";
            string coach = string.IsNullOrEmpty(coachLine) ? string.Empty : $"\n{coachLine}";
            string detail =
                $"-1 Life   {livesRemaining} left{coach}\nTap / Enter or wait — same level";
            banner.Show(
                ResultMessageBanner.Style.Fail,
                head,
                detail,
                scoreLine: null,
                dismissCallback,
                autoDismissSeconds);
        }

        public void ShowGameOver(string hazardLabel, Action dismissCallback)
        {
            ShowGameOver(hazardLabel, coachLine: null, dismissCallback);
        }

        public void ShowGameOver(string hazardLabel, string coachLine, Action dismissCallback)
        {
            EnsureBanner();
            string cause = IsCurbHazard(hazardLabel) ? "CURB" : "CRASH!";
            string coach = string.IsNullOrEmpty(coachLine) ? string.Empty : $"\n{coachLine}";
            banner.Show(
                ResultMessageBanner.Style.GameOver,
                "GAME OVER",
                $"{cause} took the last life{coach}\nTap / Enter or wait — car select",
                scoreLine: null,
                dismissCallback,
                autoDismissSeconds);
        }

        public void ForceHide()
        {
            if (banner != null)
            {
                banner.DismissSilent();
            }

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void EnsureBanner()
        {
            if (banner != null && banner.IsBuilt)
            {
                return;
            }

            Canvas canvas = FindFirstObjectByType<Canvas>();
            BuildUi(canvas != null ? canvas.transform : transform.parent);
        }

        private static bool IsCurbHazard(string hazardLabel)
        {
            if (string.IsNullOrEmpty(hazardLabel))
            {
                return false;
            }

            string lower = hazardLabel.ToLowerInvariant();
            return lower.Contains("curb") || lower.Contains("wall") || lower.Contains("boundary");
        }
    }
}
