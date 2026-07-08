using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Full-screen crash banner: "CRASH, -1 Life" — tap or 5s to continue.
    /// </summary>
    public class CrashLifeOverlay : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private float autoDismissSeconds = 5f;

        private Text headlineText;
        private Text detailText;
        private CanvasGroup canvasGroup;
        private float dismissTimer;
        private Action onDismissed;
        private bool showing;

        public bool IsShowing => showing;

        public void BuildUi(Transform parent)
        {
            transform.SetParent(parent, false);
            var rect = gameObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.72f);
            backdrop.raycastTarget = true;

            canvasGroup = gameObject.AddComponent<CanvasGroup>();

            var card = new GameObject("Card");
            card.transform.SetParent(transform, false);
            var cardRect = card.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(720f, 280f);
            card.AddComponent<Image>().color = new Color(0.12f, 0.1f, 0.14f, 0.95f);

            var headlineGo = new GameObject("Headline");
            headlineGo.transform.SetParent(card.transform, false);
            var headlineRect = headlineGo.AddComponent<RectTransform>();
            headlineRect.anchorMin = new Vector2(0.5f, 0.62f);
            headlineRect.anchorMax = new Vector2(0.5f, 0.62f);
            headlineRect.sizeDelta = new Vector2(680f, 90f);
            headlineText = headlineGo.AddComponent<Text>();
            headlineText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            headlineText.alignment = TextAnchor.MiddleCenter;
            headlineText.fontSize = 48;
            headlineText.color = new Color(1f, 0.35f, 0.3f);
            headlineText.raycastTarget = false;

            var detailGo = new GameObject("Detail");
            detailGo.transform.SetParent(card.transform, false);
            var detailRect = detailGo.AddComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(0.5f, 0.32f);
            detailRect.anchorMax = new Vector2(0.5f, 0.32f);
            detailRect.sizeDelta = new Vector2(680f, 60f);
            detailText = detailGo.AddComponent<Text>();
            detailText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            detailText.alignment = TextAnchor.MiddleCenter;
            detailText.fontSize = 26;
            detailText.color = Color.white;
            detailText.raycastTarget = false;

            gameObject.SetActive(false);
        }

        public void Show(int livesRemaining, Action dismissCallback)
        {
            onDismissed = dismissCallback;
            dismissTimer = autoDismissSeconds;
            showing = true;

            if (headlineText != null)
            {
                headlineText.text = "CRASH, -1 Life";
            }

            if (detailText != null)
            {
                detailText.text = $"{livesRemaining} lives left — tap to retry";
            }

            gameObject.SetActive(true);
        }

        public void ShowGameOver(Action dismissCallback)
        {
            onDismissed = dismissCallback;
            dismissTimer = autoDismissSeconds;
            showing = true;

            if (headlineText != null)
            {
                headlineText.text = "GAME OVER";
            }

            if (detailText != null)
            {
                detailText.text = "No lives left — tap to pick another car";
            }

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!showing)
            {
                return;
            }

            dismissTimer -= Time.unscaledDeltaTime;
            if (dismissTimer <= 0f)
            {
                Dismiss();
            }
        }

        public void OnPointerClick(PointerEventData eventData) => Dismiss();

        private void Dismiss()
        {
            if (!showing)
            {
                return;
            }

            showing = false;
            gameObject.SetActive(false);
            onDismissed?.Invoke();
            onDismissed = null;
        }
    }
}