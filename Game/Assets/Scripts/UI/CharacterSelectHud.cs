using ExpertParkmaster.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Shows the currently selected vehicle name on the character select screen.
    /// </summary>
    public class CharacterSelectHud : MonoBehaviour
    {
        [SerializeField] private Text selectedNameLabel;

        private void Awake()
        {
            CarSelectionState.Load();
            Refresh(CarSelectionState.SelectedId);
        }

        private void OnEnable()
        {
            CarSelectionState.SelectionChanged += Refresh;
        }

        private void OnDisable()
        {
            CarSelectionState.SelectionChanged -= Refresh;
        }

        public void Bind(Text label)
        {
            selectedNameLabel = label;
            Refresh(CarSelectionState.SelectedId);
        }

        private void Refresh(string vehicleId)
        {
            if (selectedNameLabel == null)
            {
                return;
            }

            selectedNameLabel.text = "Selected: " + PlayerVehicleCatalog.DisplayName(vehicleId);
        }
    }
}