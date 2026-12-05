using ExpertParkmaster.Haptics;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Fills the title Options panel with haptics prefs (PlayerPrefs via HapticSettings).
    /// Safe to call every time Options opens.
    /// </summary>
    public class OptionsMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject optionsPanel;

        private Text modeLabel;
        private Text intensityLabel;
        private bool built;

        public void Configure(GameObject panel)
        {
            optionsPanel = panel;
        }

        public void ShowAndBuild()
        {
            if (optionsPanel == null)
            {
                return;
            }

            optionsPanel.SetActive(true);
            BuildOnce();
            RefreshLabels();
        }

        public void Hide()
        {
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }

        private void BuildOnce()
        {
            if (built || optionsPanel == null)
            {
                return;
            }

            built = true;

            // Hide placeholder hint if present.
            Transform hint = optionsPanel.transform.Find("OptionsHint");
            if (hint != null)
            {
                hint.gameObject.SetActive(false);
            }

            Transform title = optionsPanel.transform.Find("OptionsTitle");
            if (title != null)
            {
                Text t = title.GetComponent<Text>();
                if (t != null)
                {
                    t.text = "Options";
                }
            }

            modeLabel = CreateOrGetLabel(
                "HapticsModeLabel",
                new Vector2(0.5f, 0.54f),
                new Vector2(720f, 48f),
                26);

            CreateButton(
                "HapticsModeButton",
                new Vector2(0.5f, 0.46f),
                "HAPTICS: cycle OFF / INFO / FULL",
                new Color(0.25f, 0.5f, 0.85f),
                () =>
                {
                    HapticSettings.CycleMode();
                    RefreshLabels();
                });

            intensityLabel = CreateOrGetLabel(
                "HapticsIntensityLabel",
                new Vector2(0.5f, 0.38f),
                new Vector2(720f, 40f),
                24);

            CreateButton(
                "HapticsSofterButton",
                new Vector2(0.35f, 0.30f),
                "− Softer",
                new Color(0.4f, 0.4f, 0.48f),
                () =>
                {
                    HapticSettings.Intensity -= 0.1f;
                    RefreshLabels();
                },
                new Vector2(220f, 72f));

            CreateButton(
                "HapticsHarderButton",
                new Vector2(0.65f, 0.30f),
                "+ Harder",
                new Color(0.4f, 0.4f, 0.48f),
                () =>
                {
                    HapticSettings.Intensity += 0.1f;
                    RefreshLabels();
                },
                new Vector2(220f, 72f));

            CreateOrGetLabel(
                "ControlsHelp",
                new Vector2(0.5f, 0.18f),
                new Vector2(900f, 100f),
                18).text =
                "Drive: W gas · S brake · A/D steer · U/I/O/P = R/N/D/P\n" +
                "Phone: hold GAS/BRAKE · gear stick upper-right";
        }

        private void RefreshLabels()
        {
            if (modeLabel != null)
            {
                modeLabel.text =
                    $"Haptics: {HapticSettings.ModeLabel}  ({HapticService.Current.BackendName})";
            }

            if (intensityLabel != null)
            {
                int pct = Mathf.RoundToInt(HapticSettings.Intensity * 100f);
                intensityLabel.text = $"Intensity: {pct}%";
            }
        }

        private Text CreateOrGetLabel(string name, Vector2 anchor, Vector2 size, int fontSize)
        {
            Transform existing = optionsPanel.transform.Find(name);
            if (existing != null)
            {
                return existing.GetComponent<Text>();
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(optionsPanel.transform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Text text = go.AddComponent<Text>();
            text.font = UiOverlayFont.Resolve();
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = fontSize;
            text.raycastTarget = false;
            return text;
        }

        private void CreateButton(
            string name,
            Vector2 anchor,
            string label,
            Color color,
            UnityEngine.Events.UnityAction onClick,
            Vector2? size = null)
        {
            if (optionsPanel.transform.Find(name) != null)
            {
                return;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(optionsPanel.transform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size ?? new Vector2(520f, 72f);

            Image img = go.AddComponent<Image>();
            img.color = color;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            RectTransform tr = textGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            Text t = textGo.AddComponent<Text>();
            t.font = UiOverlayFont.Resolve();
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.fontSize = 22;
            t.raycastTarget = false;
            t.text = label;
        }
    }
}
