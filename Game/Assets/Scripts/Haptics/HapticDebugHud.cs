using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.Haptics
{
    /// <summary>
    /// On-device controls: cycle mode (OFF / INFO / FULL) and intensity.
    /// Visible so you can test without a full settings menu. Keyboard: H cycle, [ ] intensity.
    /// </summary>
    public class HapticDebugHud : MonoBehaviour
    {
        private Text label;
        private Button modeButton;
        private Button softerButton;
        private Button harderButton;

        public static HapticDebugHud Ensure()
        {
            HapticDebugHud existing = FindFirstObjectByType<HapticDebugHud>();
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject("HapticDebugHud");
            DontDestroyOnLoad(go);
            return go.AddComponent<HapticDebugHud>();
        }

        private void Awake()
        {
            BuildUi();
            HapticSettings.Changed += RefreshLabel;
            RefreshLabel();
        }

        private void OnDestroy()
        {
            HapticSettings.Changed -= RefreshLabel;
        }

        private void Update()
        {
            // Editor / desktop keyboard helpers (no feel, but tests wiring).
            if (UnityEngine.Input.GetKeyDown(KeyCode.H))
            {
                HapticSettings.CycleMode();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket))
            {
                HapticSettings.Intensity = HapticSettings.Intensity - 0.1f;
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket))
            {
                HapticSettings.Intensity = HapticSettings.Intensity + 0.1f;
            }
        }

        private void BuildUi()
        {
            EnsureEventSystem();

            Canvas canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 5000;
                CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(720f, 1280f);
                gameObject.AddComponent<GraphicRaycaster>();
            }

            // Compact strip top-right — does not block pedals (left).
            modeButton = MakeButton("HapticModeBtn", new Vector2(-12f, -12f), new Vector2(200f, 48f), CycleMode);
            softerButton = MakeButton("HapticSoftBtn", new Vector2(-168f, -68f), new Vector2(72f, 40f), Softer);
            harderButton = MakeButton("HapticHardBtn", new Vector2(-12f, -68f), new Vector2(72f, 40f), Harder);

            SetButtonText(softerButton, "−");
            SetButtonText(harderButton, "+");
            label = modeButton.GetComponentInChildren<Text>();
        }

        private Button MakeButton(string name, Vector2 anchoredTopRight, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredTopRight;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = new Color(0.08f, 0.1f, 0.14f, 0.82f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject textGo = new GameObject("Text");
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
            t.fontSize = 18;
            t.raycastTarget = false;
            return btn;
        }

        private static void SetButtonText(Button btn, string value)
        {
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.text = value;
            }
        }

        private void CycleMode() => HapticSettings.CycleMode();

        private void Softer() => HapticSettings.Intensity = HapticSettings.Intensity - 0.1f;

        private void Harder() => HapticSettings.Intensity = HapticSettings.Intensity + 0.1f;

        private void RefreshLabel()
        {
            if (label == null)
            {
                return;
            }

            string backend = HapticService.Current.BackendName;
            int pct = Mathf.RoundToInt(HapticSettings.Intensity * 100f);
            label.text = $"HAPTICS {HapticSettings.ModeLabel} {pct}%\n({backend})";
            label.fontSize = 16;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }
}
