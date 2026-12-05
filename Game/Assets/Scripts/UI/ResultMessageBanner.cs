using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Shared full-screen result card for win / fail / game over.
    /// Dimmer lives on a child so a partial build never leaves a root Image dark forever.
    /// </summary>
    public class ResultMessageBanner : MonoBehaviour, IPointerClickHandler
    {
        public enum Style
        {
            Fail,
            Win,
            GameOver,
        }

        [SerializeField] private float autoDismissSeconds = 5f;
        [SerializeField] private float minHoldSeconds = 0.45f;
        [SerializeField] private int fireworkCount = 32;

        private Image backdrop;
        private Image cardImage;
        private Text headlineText;
        private Text scoreText;
        private Text detailText;
        private RectTransform cardRect;
        private RectTransform fireworksRoot;
        private CanvasGroup canvasGroup;
        private float dismissTimer;
        private float holdTimer;
        private Action onDismissed;
        private bool showing;
        private bool built;
        private bool fireworksEnabled;
        private readonly List<FireworkBit> fireworks = new List<FireworkBit>(32);

        private struct FireworkBit
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
        }

        public bool IsShowing => showing;
        public bool IsBuilt => built;

        public void Build(Transform preferredParent)
        {
            if (built)
            {
                if (preferredParent != null)
                {
                    transform.SetParent(preferredParent, false);
                }

                transform.SetAsLastSibling();
                HideVisual();
                return;
            }

            if (GetComponent<RectTransform>() == null)
            {
                Debug.LogError(
                    $"[Banner] '{name}' has no RectTransform. Create with " +
                    "ResultOverlayService.CreateOverlayRoot or typeof(RectTransform).");
                return;
            }

            if (preferredParent != null && transform.parent != preferredParent)
            {
                transform.SetParent(preferredParent, false);
            }

            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            // Dimmer on CHILD — root itself never carries a permanent dark Image.
            Transform dimT = transform.Find("ResultDimmer");
            GameObject dimGo = dimT != null
                ? dimT.gameObject
                : new GameObject("ResultDimmer", typeof(RectTransform));
            if (dimT == null)
            {
                dimGo.transform.SetParent(transform, false);
            }

            RectTransform dimRt = dimGo.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;
            backdrop = dimGo.GetComponent<Image>() ?? dimGo.AddComponent<Image>();
            backdrop.sprite = UiOverlayFont.WhiteSprite();
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0f, 0f, 0f, 0.72f);
            backdrop.raycastTarget = true;

            // Strip accidental root Image left by older scene wiring (dark soft-lock).
            Image rootImage = GetComponent<Image>();
            if (rootImage != null && rootImage != backdrop)
            {
                rootImage.enabled = false;
                rootImage.raycastTarget = false;
                Color c = rootImage.color;
                c.a = 0f;
                rootImage.color = c;
            }

            // Always ensure CanvasGroup — missing component threw and aborted win/fail.
            EnsureCanvasGroup();

            var fxGo = new GameObject("Fireworks", typeof(RectTransform));
            fxGo.transform.SetParent(transform, false);
            fireworksRoot = fxGo.GetComponent<RectTransform>();
            fireworksRoot.anchorMin = Vector2.zero;
            fireworksRoot.anchorMax = Vector2.one;
            fireworksRoot.offsetMin = Vector2.zero;
            fireworksRoot.offsetMax = Vector2.zero;

            var cardGo = new GameObject("Card", typeof(RectTransform));
            cardGo.transform.SetParent(transform, false);
            cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(780f, 360f);

            cardImage = cardGo.AddComponent<Image>();
            cardImage.sprite = UiOverlayFont.WhiteSprite();
            cardImage.type = Image.Type.Simple;
            cardImage.color = new Color(0.12f, 0.12f, 0.14f, 0.98f);
            cardImage.raycastTarget = false;

            headlineText = CreateLabel(cardGo.transform, "Headline", new Vector2(0.5f, 0.72f), new Vector2(720f, 110f), 64);
            scoreText = CreateLabel(cardGo.transform, "Score", new Vector2(0.5f, 0.48f), new Vector2(720f, 80f), 52);
            detailText = CreateLabel(cardGo.transform, "Detail", new Vector2(0.5f, 0.24f), new Vector2(720f, 90f), 26);

            scoreText.gameObject.SetActive(false);
            built = true;
            HideVisual();
            transform.SetAsLastSibling();
        }

        public void Show(
            Style style,
            string headline,
            string detail,
            string scoreLine = null,
            Action dismissCallback = null,
            float? autoDismiss = null)
        {
            if (!built)
            {
                Canvas host = ResultOverlayService.GetOrCreateHostCanvas();
                Build(host != null ? host.transform : transform.parent);
            }

            if (!built)
            {
                Debug.LogError("[Banner] Show aborted — not built.");
                return;
            }

            onDismissed = dismissCallback;
            dismissTimer = autoDismiss ?? autoDismissSeconds;
            holdTimer = minHoldSeconds;
            showing = true;
            fireworksEnabled = style == Style.Win;

            ApplyStyle(style);

            if (headlineText != null)
            {
                headlineText.text = headline ?? string.Empty;
                headlineText.fontSize = style == Style.Win || style == Style.GameOver ? 64 : 58;
                headlineText.gameObject.SetActive(true);
            }

            bool hasScore = !string.IsNullOrEmpty(scoreLine);
            if (scoreText != null)
            {
                scoreText.gameObject.SetActive(hasScore);
                scoreText.text = scoreLine ?? string.Empty;
            }

            if (detailText != null)
            {
                detailText.text = detail ?? string.Empty;
                detailText.gameObject.SetActive(true);
            }

            EnsureCanvasGroup();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            if (cardRect != null)
            {
                cardRect.localScale = Vector3.one;
            }

            if (fireworksEnabled)
            {
                SpawnFireworks();
            }
            else
            {
                ClearFireworks();
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);

            Debug.Log($"[Banner] Show {style}: {headline} | {scoreLine}");
        }

        private void EnsureCanvasGroup()
        {
            if (canvasGroup != null)
            {
                return;
            }

            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                try
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Banner] CanvasGroup add failed: {e.Message}");
                }
            }
        }

        private void ApplyStyle(Style style)
        {
            Color head = Color.white;
            Color card = new Color(0.12f, 0.12f, 0.14f, 0.98f);
            Color dim = new Color(0f, 0f, 0f, 0.72f);

            switch (style)
            {
                case Style.Win:
                    head = new Color(0.35f, 1f, 0.5f);
                    card = new Color(0.04f, 0.28f, 0.12f, 0.98f);
                    dim = new Color(0.01f, 0.14f, 0.06f, 0.78f);
                    if (scoreText != null)
                    {
                        scoreText.color = new Color(1f, 0.95f, 0.4f);
                    }

                    if (detailText != null)
                    {
                        detailText.color = new Color(0.85f, 1f, 0.9f);
                    }

                    break;
                case Style.GameOver:
                    head = new Color(1f, 0.32f, 0.28f);
                    card = new Color(0.28f, 0.05f, 0.06f, 0.98f);
                    dim = new Color(0.15f, 0f, 0f, 0.78f);
                    if (detailText != null)
                    {
                        detailText.color = Color.white;
                    }

                    break;
                default:
                    head = new Color(1f, 0.4f, 0.25f);
                    card = new Color(0.35f, 0.08f, 0.06f, 0.98f);
                    dim = new Color(0.2f, 0f, 0f, 0.75f);
                    if (detailText != null)
                    {
                        detailText.color = Color.white;
                    }

                    break;
            }

            if (headlineText != null)
            {
                headlineText.color = head;
            }

            if (cardImage != null)
            {
                cardImage.color = card;
            }

            if (backdrop != null)
            {
                backdrop.color = dim;
                backdrop.enabled = true;
            }
        }

        private void SpawnFireworks()
        {
            ClearFireworks();
            if (fireworksRoot == null)
            {
                return;
            }

            Color[] palette =
            {
                new Color(1f, 0.92f, 0.35f),
                new Color(0.45f, 1f, 0.55f),
                new Color(1f, 0.55f, 0.85f),
                new Color(0.45f, 0.85f, 1f),
                new Color(1f, 0.7f, 0.3f),
            };

            for (int i = 0; i < fireworkCount; i++)
            {
                var go = new GameObject($"Spark{i}", typeof(RectTransform));
                go.transform.SetParent(fireworksRoot, false);
                var bitRect = go.GetComponent<RectTransform>();
                bitRect.anchorMin = new Vector2(0.5f, 0.5f);
                bitRect.anchorMax = new Vector2(0.5f, 0.5f);
                bitRect.pivot = new Vector2(0.5f, 0.5f);
                bitRect.sizeDelta = new Vector2(16f, 16f);
                bitRect.anchoredPosition = new Vector2(
                    UnityEngine.Random.Range(-50f, 50f),
                    UnityEngine.Random.Range(-30f, 50f));

                var img = go.AddComponent<Image>();
                img.sprite = UiOverlayFont.WhiteSprite();
                img.color = palette[i % palette.Length];
                img.raycastTarget = false;

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(300f, 780f);
                fireworks.Add(new FireworkBit
                {
                    Rect = bitRect,
                    Image = img,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                    Life = 0f,
                    MaxLife = UnityEngine.Random.Range(0.75f, 1.5f),
                });
            }
        }

        private void ClearFireworks()
        {
            fireworks.Clear();
            if (fireworksRoot == null)
            {
                return;
            }

            for (int i = fireworksRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(fireworksRoot.GetChild(i).gameObject);
            }
        }

        private void Update()
        {
            if (!showing)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                dt = 0.02f;
            }

            if (fireworksEnabled)
            {
                TickFireworks(dt);
            }

            if (holdTimer > 0f)
            {
                holdTimer -= dt;
            }

            if (holdTimer <= 0f && WasConfirmKeyPressed())
            {
                Dismiss();
                return;
            }

            dismissTimer -= dt;
            if (dismissTimer <= 0f)
            {
                Dismiss();
            }
        }

        private void TickFireworks(float dt)
        {
            for (int i = fireworks.Count - 1; i >= 0; i--)
            {
                FireworkBit bit = fireworks[i];
                bit.Life += dt;
                bit.Velocity += new Vector2(0f, -520f) * dt;
                if (bit.Rect != null)
                {
                    bit.Rect.anchoredPosition += bit.Velocity * dt;
                    float fade = 1f - Mathf.Clamp01(bit.Life / bit.MaxLife);
                    if (bit.Image != null)
                    {
                        Color c = bit.Image.color;
                        c.a = fade;
                        bit.Image.color = c;
                    }

                    bit.Rect.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.25f, 1f - fade);
                }

                fireworks[i] = bit;
                if (bit.Life >= bit.MaxLife && bit.Rect != null)
                {
                    Destroy(bit.Rect.gameObject);
                    fireworks.RemoveAt(i);
                }
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (holdTimer > 0f)
            {
                return;
            }

            Dismiss();
        }

        private static bool WasConfirmKeyPressed()
        {
            try
            {
                return UnityEngine.Input.GetKeyDown(KeyCode.Return)
                    || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)
                    || UnityEngine.Input.GetKeyDown(KeyCode.Space);
            }
            catch
            {
                return false;
            }
        }

        public void Dismiss()
        {
            if (!showing)
            {
                HideVisual();
                return;
            }

            showing = false;
            ClearFireworks();
            HideVisual();
            Action cb = onDismissed;
            onDismissed = null;
            cb?.Invoke();
        }

        public void DismissSilent()
        {
            showing = false;
            onDismissed = null;
            ClearFireworks();
            HideVisual();
        }

        private void HideVisual()
        {
            try
            {
                EnsureCanvasGroup();
                if (canvasGroup != null)
                {
                    canvasGroup.blocksRaycasts = false;
                }
            }
            catch
            {
                // Never let hide throw — that was a soft-lock path.
            }

            if (gameObject != null && gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private static Text CreateLabel(
            Transform parent,
            string name,
            Vector2 anchor,
            Vector2 size,
            int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            var text = go.AddComponent<Text>();
            text.font = UiOverlayFont.Resolve();
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = string.Empty;
            go.transform.SetAsLastSibling();
            return text;
        }
    }
}
