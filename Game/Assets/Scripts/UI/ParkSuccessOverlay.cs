using System;
using ExpertParkmaster.Core;
using ExpertParkmaster.Game;
using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Green PARKED! banner. Always built under <see cref="ResultOverlayService"/> host canvas
    /// with a real RectTransform — never a plain Transform root.
    /// </summary>
    public class ParkSuccessOverlay : MonoBehaviour
    {
        [SerializeField] private float autoDismissSeconds = 5f;

        private ResultMessageBanner banner;

        public bool IsShowing => banner != null && banner.IsShowing;

        public void BuildUi(Transform parentHint)
        {
            // Prefer dedicated result canvas so HUD Image bugs cannot darken the lot.
            Canvas host = ResultOverlayService.GetOrCreateHostCanvas();
            Transform parent = host != null ? host.transform : parentHint;
            if (parent == null)
            {
                Debug.LogError("[ParkSuccess] No canvas parent.");
                return;
            }

            if (GetComponent<RectTransform>() == null)
            {
                Debug.LogError("[ParkSuccess] Root must be RectTransform — use CreateUnderCanvas.");
                return;
            }

            transform.SetParent(parent, false);
            transform.SetAsLastSibling();

            RectTransform rt = GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            banner = GetComponent<ResultMessageBanner>() ?? gameObject.AddComponent<ResultMessageBanner>();
            banner.Build(transform);
            gameObject.SetActive(false);
            Debug.Log($"[ParkSuccess] Built under '{parent.name}'");
        }

        public void Show(int score, int parksCompleted, int livesRemaining, float accuracy01, Action dismissCallback)
        {
            Show(score, parksCompleted, livesRemaining, accuracy01, ParkGrade.None, null, dismissCallback);
        }

        public void Show(
            int score,
            int parksCompleted,
            int livesRemaining,
            float accuracy01,
            ParkGrade grade,
            string coachLine,
            Action dismissCallback)
        {
            EnsureBanner();
            if (banner == null || !banner.IsBuilt)
            {
                Debug.LogError("[ParkSuccess] Banner missing — cannot show PARKED!");
                return;
            }

            int nextStage = 2;
            MainGameLevelSetup level = FindFirstObjectByType<MainGameLevelSetup>();
            if (level != null)
            {
                nextStage = level.StageIndex + 1;
            }

            string gradeText = grade != ParkGrade.None ? grade.ToString().ToUpperInvariant() : "PARKED";
            string coach = string.IsNullOrEmpty(coachLine)
                ? $"{GameIdentity.InstructorName}: nice slot — stage {nextStage} next"
                : $"{GameIdentity.InstructorName}: {coachLine}";
            string detail =
                $"{gradeText}   Accuracy {accuracy01:P0}   park #{parksCompleted}   lives {livesRemaining}\n" +
                $"{coach}\n" +
                "Tap / Enter / wait";

            banner.Show(
                ResultMessageBanner.Style.Win,
                "PARKED!",
                detail,
                scoreLine: $"+{score}",
                dismissCallback,
                autoDismissSeconds);

            Debug.Log($"[ParkSuccess] Show PARKED! grade={grade} +{score} next={nextStage}");
        }

        public void Show(int score, int parksCompleted, int livesRemaining, Action dismissCallback)
        {
            Show(score, parksCompleted, livesRemaining, 1f, dismissCallback);
        }

        public void ForceHide()
        {
            banner?.DismissSilent();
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

            BuildUi(null);
        }

        public static ParkSuccessOverlay CreateUnderCanvas(Canvas sceneCanvasHint)
        {
            GameObject go = ResultOverlayService.CreateOverlayRoot("ParkSuccessOverlay");
            ParkSuccessOverlay overlay = go.AddComponent<ParkSuccessOverlay>();
            Transform hint = sceneCanvasHint != null ? sceneCanvasHint.transform : null;
            overlay.BuildUi(hint);
            return overlay;
        }
    }
}
