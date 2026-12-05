using ExpertParkmaster.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.Game
{
    /// <summary>
    /// Single HUD owner for score / lives / stage / park prompt.
    /// Listens to Lives + Points; polls bay only for the "Hit P" hint.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        private Text scoreLabel;
        private Text parkPromptLabel;
        private Lives lives;
        private Points points;
        private ParallelParkStage stage;
        private FailFlow failFlow;
        private WinFlow winFlow;

        public void Bind(Lives livesObj, Points pointsObj, FailFlow fail, WinFlow win)
        {
            if (lives != null)
            {
                lives.Changed -= OnLivesChanged;
            }

            if (points != null)
            {
                points.Changed -= OnPointsChanged;
            }

            lives = livesObj;
            points = pointsObj;
            failFlow = fail;
            winFlow = win;

            scoreLabel = GameObject.Find("ScoreLabel")?.GetComponent<Text>()
                ?? GameObject.Find("HudLabel")?.GetComponent<Text>();
            parkPromptLabel = GameObject.Find("ParkPromptLabel")?.GetComponent<Text>();
            StyleScore();
            EnsureParkPrompt();

            if (lives != null)
            {
                lives.Changed += OnLivesChanged;
            }

            if (points != null)
            {
                points.Changed += OnPointsChanged;
            }

            Refresh();
        }

        public void SetStage(ParallelParkStage parkStage)
        {
            stage = parkStage;
            Refresh();
        }

        private void OnDestroy()
        {
            if (lives != null)
            {
                lives.Changed -= OnLivesChanged;
            }

            if (points != null)
            {
                points.Changed -= OnPointsChanged;
            }
        }

        private void OnLivesChanged(int _) => Refresh();

        private void OnPointsChanged(int total, int last, int parks) => Refresh();

        private void Update()
        {
            if (parkPromptLabel == null)
            {
                return;
            }

            bool block = (failFlow != null && failFlow.IsBusy)
                || (winFlow != null && winFlow.IsBusy);
            if (block)
            {
                parkPromptLabel.enabled = false;
                return;
            }

            if (stage == null)
            {
                stage = FindFirstObjectByType<ParallelParkStage>();
            }

            var bay = stage != null ? stage.Bay : null;
            bool show = bay != null && bay.ParkPromptVisible;
            parkPromptLabel.enabled = show;
            if (show)
            {
                parkPromptLabel.text = "P / PARK when ready";
            }
        }

        public void Refresh()
        {
            if (scoreLabel == null || lives == null || points == null)
            {
                return;
            }

            int stageNum = stage != null ? stage.StageIndex : 1;
            string grade = points.LastGrade != ParkGrade.None
                ? $"\nLast {points.LastGrade}"
                : string.Empty;
            scoreLabel.text =
                $"SCORE\n{points.Total}\nLives {lives.Current}\nStage {stageNum}{grade}";
        }

        private void StyleScore()
        {
            if (scoreLabel == null)
            {
                return;
            }

            RectTransform rect = scoreLabel.rectTransform;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -24f);
            rect.sizeDelta = new Vector2(340f, 120f);
            scoreLabel.alignment = TextAnchor.UpperRight;
            scoreLabel.fontSize = 28;
            scoreLabel.fontStyle = FontStyle.Bold;
            scoreLabel.color = new Color(1f, 0.92f, 0.35f, 1f);
            scoreLabel.raycastTarget = false;
        }

        private void EnsureParkPrompt()
        {
            if (parkPromptLabel != null)
            {
                return;
            }

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            var go = new GameObject("ParkPromptLabel");
            go.transform.SetParent(canvas.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.18f);
            rect.anchorMax = new Vector2(0.5f, 0.18f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(640f, 64f);
            parkPromptLabel = go.AddComponent<Text>();
            parkPromptLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            parkPromptLabel.alignment = TextAnchor.MiddleCenter;
            parkPromptLabel.fontSize = 36;
            parkPromptLabel.fontStyle = FontStyle.Bold;
            parkPromptLabel.color = new Color(0.45f, 1f, 0.55f, 1f);
            parkPromptLabel.raycastTarget = false;
            parkPromptLabel.enabled = false;
        }
    }
}
