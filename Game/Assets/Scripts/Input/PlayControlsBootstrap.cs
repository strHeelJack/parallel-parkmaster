using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Runtime HUD fix-up so existing MainGame scenes get:
    /// BRAKE / REV / GAS in one row along the bottom,
    /// LEFT / RIGHT just above that row, and R/N/D/P upper-right.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayControlsBootstrap : MonoBehaviour
    {
        private void Start()
        {
            TransmissionController.Ensure();
            EnsureEventSystem();
            Canvas canvas = FindPlayCanvas();
            if (canvas == null)
            {
                Debug.LogWarning("[Controls] No Canvas — pedals/gear not fixed up.");
                return;
            }

            CarInputAggregator aggregator = FindFirstObjectByType<CarInputAggregator>();
            FixPedals(canvas, aggregator);
            EnsureSteerButtons(canvas.transform);
            GearSelectorView.EnsureOnCanvas(canvas)?.Bind(TransmissionController.Ensure());
            UpdateParkPromptCopy();
        }

        private static void FixPedals(Canvas canvas, CarInputAggregator aggregator)
        {
            EnsurePedal(
                canvas.transform,
                "BrakeButton",
                new Vector2(0.03f, 0.02f),
                new Vector2(0.33f, 0.09f),
                new Color(0.85f, 0.2f, 0.18f, 0.92f),
                PedalTouchInput.PedalZone.Brake,
                aggregator,
                "BRAKE");

            EnsurePedal(
                canvas.transform,
                "ReverseButton",
                new Vector2(0.35f, 0.02f),
                new Vector2(0.65f, 0.09f),
                new Color(0.25f, 0.45f, 0.85f, 0.92f),
                PedalTouchInput.PedalZone.Reverse,
                aggregator,
                "REV");

            EnsurePedal(
                canvas.transform,
                "GasButton",
                new Vector2(0.67f, 0.02f),
                new Vector2(0.97f, 0.09f),
                new Color(0.2f, 0.75f, 0.35f, 0.92f),
                PedalTouchInput.PedalZone.Forward,
                aggregator,
                "GAS");

            // PARK sits above the brake so it does not cover the pedal row.
            Transform park = canvas.transform.Find("ParkButton");
            if (park != null)
            {
                RectTransform parkRect = park.GetComponent<RectTransform>();
                if (parkRect != null)
                {
                    PlaceStrip(parkRect, 0.03f, 0.33f, 0.17f, 0.26f);
                }

                if (park.GetComponent<ParkGearOnConfirm>() == null)
                {
                    park.gameObject.AddComponent<ParkGearOnConfirm>();
                }
            }
        }

        private static void PlaceStrip(RectTransform rect, float xMin, float xMax, float yMin, float yMax)
        {
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        private static void EnsurePedal(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Color color,
            PedalTouchInput.PedalZone zone,
            CarInputAggregator aggregator,
            string label)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.SetActive(true);
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                go.AddComponent<Image>().color = color;
            }

            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                PlaceStrip(rect, anchorMin.x, anchorMax.x, anchorMin.y, anchorMax.y);
            }

            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            // Button helps mouse click highlighting; hold still uses pointer events.
            if (go.GetComponent<Button>() == null)
            {
                Button b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.ColorTint;
                b.targetGraphic = img;
            }

            PedalTouchInput pedal = go.GetComponent<PedalTouchInput>() ?? go.AddComponent<PedalTouchInput>();
            pedal.Configure(aggregator, zone);

            // Ensure pointer handlers work for mouse + touch.
            if (go.GetComponent<PedalHoldVisual>() == null)
            {
                go.AddComponent<PedalHoldVisual>();
            }

            Text text = go.GetComponentInChildren<Text>();
            if (text == null)
            {
                GameObject textGo = new GameObject("Label");
                textGo.transform.SetParent(go.transform, false);
                RectTransform tr = textGo.AddComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                text = textGo.AddComponent<Text>();
                text.font = UiOverlayFont.Resolve();
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.fontSize = 28;
                text.raycastTarget = false;
            }

            text.text = label;
            text.font = UiOverlayFont.Resolve();
            text.fontSize = 20;
            text.fontStyle = FontStyle.Bold;
        }

        private static void EnsureSteerButtons(Transform parent)
        {
            EnsureSteerButton(parent, "SteerLeftButton", new Vector2(0.62f, 0.17f), new Vector2(0.78f, 0.26f), -1, "LEFT");
            EnsureSteerButton(parent, "SteerRightButton", new Vector2(0.80f, 0.17f), new Vector2(0.97f, 0.26f), 1, "RIGHT");
        }

        private static void EnsureSteerButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int direction, string label)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.SetActive(true);
            }
            else
            {
                go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
            }

            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = go.AddComponent<RectTransform>();
            }

            PlaceStrip(rect, anchorMin.x, anchorMax.x, anchorMin.y, anchorMax.y);

            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.color = new Color(0.15f, 0.18f, 0.24f, 0.92f);
            img.raycastTarget = true;

            if (go.GetComponent<Button>() == null)
            {
                Button b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.ColorTint;
                b.targetGraphic = img;
            }

            SteerNotchButton notch = go.GetComponent<SteerNotchButton>() ?? go.AddComponent<SteerNotchButton>();
            notch.Direction = direction;

            Text text = go.GetComponentInChildren<Text>();
            if (text == null)
            {
                GameObject textGo = new GameObject("Label");
                textGo.transform.SetParent(go.transform, false);
                RectTransform tr = textGo.AddComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                text = textGo.AddComponent<Text>();
                text.font = UiOverlayFont.Resolve();
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
                text.raycastTarget = false;
            }

            text.text = label;
            text.font = UiOverlayFont.Resolve();
            text.fontSize = 15;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
        }

        private static void UpdateParkPromptCopy()
        {
            Text prompt = GameObject.Find("ParkPromptLabel")?.GetComponent<Text>();
            if (prompt != null)
            {
                prompt.text = "P / PARK when ready";
            }
        }

        private static Canvas FindPlayCanvas()
        {
            Canvas[] all = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == "Canvas")
                {
                    return all[i];
                }
            }

            return all.Length > 0 ? all[0] : null;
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

    /// <summary>One click turns the wheel one notch. Left is −1, right is +1.</summary>
    public class SteerNotchButton : MonoBehaviour, IPointerClickHandler
    {
        public int Direction = 1;

        public void OnPointerClick(PointerEventData eventData)
        {
            DiscreteSteeringInput discrete = FindFirstObjectByType<DiscreteSteeringInput>();
            if (discrete == null)
            {
                return;
            }

            if (Direction < 0)
            {
                discrete.StepLeft();
            }
            else
            {
                discrete.StepRight();
            }
        }
    }

    /// <summary>PARK button also shifts transmission to Park.</summary>
    public class ParkGearOnConfirm : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
        {
            TransmissionController.Ensure().SetGear(TransmissionGear.Park);
        }
    }

    /// <summary>Slight press visual while pedal held (mouse or finger).</summary>
    public class PedalHoldVisual : MonoBehaviour,
        UnityEngine.EventSystems.IPointerDownHandler,
        UnityEngine.EventSystems.IPointerUpHandler
    {
        private Image image;
        private Color baseColor;

        private void Awake()
        {
            image = GetComponent<Image>();
            if (image != null)
            {
                baseColor = image.color;
            }
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (image != null)
            {
                image.color = Color.Lerp(baseColor, Color.white, 0.25f);
            }
        }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (image != null)
            {
                image.color = baseColor;
            }
        }

        private void OnDisable()
        {
            if (image != null)
            {
                image.color = baseColor;
            }
        }
    }
}
