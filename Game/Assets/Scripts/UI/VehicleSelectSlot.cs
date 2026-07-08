using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Gallery row slot — click to highlight and move selection to the bottom dock.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class VehicleSelectSlot : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private PlayableVehicleKindData vehicleKind;
        [SerializeField] private SpriteRenderer highlightRing;
        [SerializeField] private Color selectedTint = new Color(1f, 1f, 0.55f, 1f);

        private SpriteRenderer bodyRenderer;
        private Color baseColor;
        private static VehicleSelectSlot currentHighlight;

        public PlayableVehicleKindData VehicleKind => vehicleKind;

        public void Configure(PlayableVehicleKindData kind)
        {
            vehicleKind = kind;
            RefreshName();
        }

        private void Awake()
        {
            bodyRenderer = GetComponent<SpriteRenderer>();
            if (bodyRenderer != null)
            {
                baseColor = bodyRenderer.color;
            }

            RefreshName();
            CarSelectionState.Load();
            if (vehicleKind != null && CarSelectionState.SelectedId == vehicleKind.VehicleId)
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

        public void OnPointerClick(PointerEventData eventData) => TrySelect();

        private void OnMouseDown()
        {
            if (Application.isPlaying)
            {
                TrySelect();
            }
        }

        private void TrySelect()
        {
            if (!Application.isPlaying || vehicleKind == null)
            {
                return;
            }

            if (!CarSelectionState.TrySelect(vehicleKind.VehicleId))
            {
                return;
            }

            SetHighlighted(true);
        }

        private void OnSelectionChanged(string vehicleId)
        {
            SetHighlighted(vehicleKind != null && vehicleKind.VehicleId == vehicleId);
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

        private void RefreshName()
        {
            if (vehicleKind != null)
            {
                gameObject.name = $"Slot_{vehicleKind.VehicleId}";
            }
        }
    }
}