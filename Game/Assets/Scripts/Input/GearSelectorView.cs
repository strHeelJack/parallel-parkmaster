using ExpertParkmaster.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Vertical R / N / D / P selector (upper-right). Mouse-clickable and touch-friendly.
    /// </summary>
    public class GearSelectorView : MonoBehaviour
    {
        private TransmissionController transmission;
        private Button[] buttons;
        private Image[] images;
        private Text[] labels;

        private static readonly TransmissionGear[] Order =
        {
            TransmissionGear.Reverse,
            TransmissionGear.Neutral,
            TransmissionGear.Drive,
            TransmissionGear.Park,
        };

        private static readonly Color Dim = new Color(0.18f, 0.2f, 0.24f, 0.88f);
        private static readonly Color Active = new Color(0.95f, 0.78f, 0.2f, 0.95f);

        public static GearSelectorView EnsureOnCanvas(Canvas canvas)
        {
            if (canvas == null)
            {
                return null;
            }

            Transform existing = canvas.transform.Find("GearSelector");
            if (existing != null)
            {
                GearSelectorView view = existing.GetComponent<GearSelectorView>()
                    ?? existing.gameObject.AddComponent<GearSelectorView>();
                view.BuildIfNeeded();
                return view;
            }

            GameObject go = new GameObject("GearSelector", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            GearSelectorView created = go.AddComponent<GearSelectorView>();
            created.BuildIfNeeded();
            return created;
        }

        public void Bind(TransmissionController controller)
        {
            if (transmission != null)
            {
                transmission.GearChanged -= OnGearChanged;
            }

            transmission = controller ?? TransmissionController.Ensure();
            transmission.GearChanged += OnGearChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (transmission != null)
            {
                transmission.GearChanged -= OnGearChanged;
            }
        }

        private void OnGearChanged(TransmissionGear _) => Refresh();

        private void BuildIfNeeded()
        {
            if (buttons != null && buttons.Length == Order.Length)
            {
                return;
            }

            RectTransform root = gameObject.GetComponent<RectTransform>();
            if (root == null)
            {
                root = gameObject.AddComponent<RectTransform>();
            }
            // Upper-right vertical stack (score sits further right/top; leave room).
            root.anchorMin = new Vector2(1f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-24f, -140f);
            root.sizeDelta = new Vector2(88f, 320f);

            buttons = new Button[Order.Length];
            images = new Image[Order.Length];
            labels = new Text[Order.Length];

            float slotH = 72f;
            float gap = 8f;
            for (int i = 0; i < Order.Length; i++)
            {
                TransmissionGear gear = Order[i];
                GameObject slot = new GameObject($"Gear_{TransmissionController.Label(gear)}");
                slot.transform.SetParent(transform, false);
                RectTransform rt = slot.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -(i * (slotH + gap)));
                rt.sizeDelta = new Vector2(80f, slotH);

                Image img = slot.AddComponent<Image>();
                img.color = Dim;
                Button btn = slot.AddComponent<Button>();
                btn.targetGraphic = img;
                TransmissionGear captured = gear;
                btn.onClick.AddListener(() => OnSlotClicked(captured));

                GameObject textGo = new GameObject("Label");
                textGo.transform.SetParent(slot.transform, false);
                RectTransform tr = textGo.AddComponent<RectTransform>();
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = Vector2.zero;
                tr.offsetMax = Vector2.zero;
                Text t = textGo.AddComponent<Text>();
                t.font = UiOverlayFont.Resolve();
                t.alignment = TextAnchor.MiddleCenter;
                t.fontSize = 32;
                t.fontStyle = FontStyle.Bold;
                t.color = Color.white;
                t.raycastTarget = false;
                t.text = TransmissionController.Label(gear);

                buttons[i] = btn;
                images[i] = img;
                labels[i] = t;
            }

            Bind(TransmissionController.Ensure());
        }

        private void OnSlotClicked(TransmissionGear gear)
        {
            transmission ??= TransmissionController.Ensure();
            transmission.SetGear(gear);

            // Park gear + ready in bay → same as PARK / P confirm.
            if (gear == TransmissionGear.Park)
            {
                Training.ParkingZone zone = FindFirstObjectByType<Training.ParkingZone>();
                zone?.TryConfirmPark();
            }
        }

        private void Refresh()
        {
            if (images == null || transmission == null)
            {
                return;
            }

            TransmissionGear current = transmission.Gear;
            for (int i = 0; i < Order.Length; i++)
            {
                bool on = Order[i] == current;
                images[i].color = on ? Active : Dim;
                if (labels[i] != null)
                {
                    labels[i].color = on ? new Color(0.1f, 0.1f, 0.12f, 1f) : Color.white;
                }
            }
        }
    }
}
