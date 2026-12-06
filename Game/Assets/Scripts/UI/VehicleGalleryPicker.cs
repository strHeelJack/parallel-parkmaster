using ExpertParkmaster.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Click a car in the Game view. On the select screen, click launches parking immediately.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class VehicleGalleryPicker : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private string vehicleId = PlayerVehicleCatalog.DefaultId;
        [SerializeField] private bool playableSlot = true;
        [SerializeField] private bool launchParkingOnClick;
        [SerializeField] private string parkingSceneName = "MainGame";
        [SerializeField] private SpriteRenderer highlightRing;
        [SerializeField] private Color selectedTint = new Color(1f, 1f, 0.55f, 1f);

        private SpriteRenderer bodyRenderer;
        private Color baseColor;
        private static VehicleGalleryPicker currentHighlight;

        public string VehicleId => vehicleId;

        public void Configure(string id, bool playable, bool launchOnClick = false, string sceneName = "MainGame")
        {
            vehicleId = id;
            playableSlot = playable;
            launchParkingOnClick = launchOnClick;
            parkingSceneName = sceneName;
            RefreshLabel();
        }

        private void Start()
        {
            if (!playableSlot || SceneManager.GetActiveScene().name != SceneFlow.VehicleSelectScene)
            {
                return;
            }

            VehicleSelectCameraFit.ArrangeAndEnsure();
        }

        private void Awake()
        {
            bodyRenderer = GetComponent<SpriteRenderer>();
            if (bodyRenderer != null)
            {
                baseColor = bodyRenderer.color;
            }

            RefreshLabel();
            if (CarSelectionState.SelectedId == vehicleId)
            {
                SetHighlighted(true);
            }
        }

        private void OnEnable()
        {
            CarSelectionState.SelectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            CarSelectionState.SelectionChanged -= OnSelectionChanged;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            TryPick();
        }

        private void OnMouseDown()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            TryPick();
        }

        private void TryPick()
        {
            if (!playableSlot || !PlayerVehicleCatalog.IsPlayable(vehicleId))
            {
                Debug.Log($"[Gallery] {PlayerVehicleCatalog.DisplayName(vehicleId)} — obstacle only.");
                return;
            }

            if (!CarSelectionState.TrySelect(vehicleId))
            {
                return;
            }

            SetHighlighted(true);

            if (launchParkingOnClick)
            {
                SceneManager.LoadScene(parkingSceneName);
            }
        }

        private void OnSelectionChanged(string id)
        {
            SetHighlighted(id == vehicleId);
        }

        private void SetHighlighted(bool on)
        {
            if (currentHighlight != null && currentHighlight != this)
            {
                currentHighlight.SetHighlighted(false);
            }

            if (on)
            {
                currentHighlight = this;
            }
            else if (currentHighlight == this)
            {
                currentHighlight = null;
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.color = on ? selectedTint : baseColor;
            }

            if (highlightRing != null)
            {
                highlightRing.enabled = on;
            }
        }

        private void RefreshLabel()
        {
            gameObject.name = playableSlot ? $"Gallery_{vehicleId}" : $"Obstacle_{vehicleId}";
        }
    }
}