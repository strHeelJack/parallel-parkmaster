using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Bottom dock: shows the selected car. Tap it to enter the main game loop.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class VehicleSelectConfirmDock : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private string mainGameSceneName = SceneFlow.MainGameScene;
        [SerializeField] private CarVehicle vehicle;
        [SerializeField] private float pulseScale = 1.06f;

        private Vector3 baseScale;
        private float pulseTimer;

        public void Configure(string sceneName = null)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                mainGameSceneName = sceneName;
            }
        }

        private void Awake()
        {
            vehicle ??= GetComponent<CarVehicle>();
            baseScale = transform.localScale;

            if (TryGetComponent(out VehicleGalleryPicker legacyPicker))
            {
                Destroy(legacyPicker);
            }

            CarSelectionState.Load();
            ApplySelection(CarSelectionState.SelectedId);
        }

        private void OnEnable()
        {
            CarSelectionState.SelectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            CarSelectionState.SelectionChanged -= OnSelectionChanged;
        }

        private void Update()
        {
            pulseTimer += Time.deltaTime * 3f;
            float pulse = 1f + (Mathf.Sin(pulseTimer) * 0.5f + 0.5f) * (pulseScale - 1f);
            transform.localScale = baseScale * pulse;
        }

        public void OnPointerClick(PointerEventData eventData) => TryLaunch();

        private void OnMouseDown()
        {
            if (Application.isPlaying)
            {
                TryLaunch();
            }
        }

        private void OnSelectionChanged(string vehicleId) => ApplySelection(vehicleId);

        private void ApplySelection(string vehicleId)
        {
            if (vehicle == null)
            {
                return;
            }

            PlayableVehicleKindData kind = VehicleCatalog.GetPlayable(vehicleId);
            if (kind != null)
            {
                vehicle.ApplyDefinition(kind.CreateDefinition());
            }
            else
            {
                vehicle.ApplyDefinition(PlayerVehicleCatalog.Get(vehicleId));
            }

            gameObject.name = $"Dock_{vehicleId}";
        }

        private void TryLaunch()
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(CarSelectionState.SelectedId))
            {
                return;
            }

            Debug.Log($"[CharacterSelect] Starting with {PlayerVehicleCatalog.DisplayName(CarSelectionState.SelectedId)}");
            SceneManager.LoadScene(mainGameSceneName);
        }
    }
}