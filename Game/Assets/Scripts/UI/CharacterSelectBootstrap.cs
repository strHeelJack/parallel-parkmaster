using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using UnityEngine;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Ensures the bottom confirm dock exists even if VehicleSelect.unity is stale.
    /// </summary>
    public class CharacterSelectBootstrap : MonoBehaviour
    {
        [SerializeField] private VehicleCatalogData catalog;

        private void Awake()
        {
            catalog ??= VehicleCatalog.Data;
        }

        private void Start()
        {
            Camera cam = Camera.main;
            if (cam != null && cam.GetComponent<VehicleSelectCameraFit>() == null)
            {
                cam.gameObject.AddComponent<VehicleSelectCameraFit>();
            }

            if (FindFirstObjectByType<VehicleSelectConfirmDock>() != null)
            {
                return;
            }

            Debug.LogWarning("[CharacterSelect] Dock missing — spawning runtime fallback. Run ParkMaster → Build Vehicle Select Scene.");
            SpawnDockFallback();
        }

        private void SpawnDockFallback()
        {
            Transform gameplay = GameObject.Find(SceneFlow.GameplayRoot)?.transform;
            if (gameplay == null)
            {
                gameplay = new GameObject(SceneFlow.GameplayRoot).transform;
            }

            Transform dockRoot = gameplay.Find(SceneFlow.CharacterSelectDock);
            if (dockRoot == null)
            {
                var dockGo = new GameObject(SceneFlow.CharacterSelectDock);
                dockGo.transform.SetParent(gameplay, false);
                dockRoot = dockGo.transform;
            }

            CarSelectionState.Load();
            string selectedId = CarSelectionState.SelectedId;
            PlayableVehicleKindData kind = catalog != null
                ? catalog.GetPlayable(selectedId)
                : VehicleCatalog.GetPlayable(selectedId);
            kind ??= VehicleCatalog.GetPlayable(PlayerVehicleCatalog.DefaultId);

            if (kind == null)
            {
                return;
            }

            GameObject dockCar = VehicleSpawnUtility.Spawn(
                kind,
                dockRoot,
                VehicleSelectLayout.SelectedDockPosition,
                VehicleSelectLayout.ReadyAngleDegrees,
                drivable: false);

            dockCar.name = "DockCar";
            dockCar.GetComponent<SpriteRenderer>().sortingOrder = 2;
            dockCar.GetComponent<BoxCollider2D>().isTrigger = false;
            dockCar.AddComponent<VehicleSelectConfirmDock>().Configure(SceneFlow.MainGameScene);
        }
    }
}