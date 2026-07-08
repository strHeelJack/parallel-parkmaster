using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Character select: pick a car in the row, then tap the dock car below to start MainGame.
    /// </summary>
    public static class VehicleSelectSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/VehicleSelect.unity";

        [MenuItem("ParkMaster/Build Vehicle Select Scene", false, 3)]
        public static void BuildScene()
        {
            VehicleCatalogEditor.BakeCatalog();
            CarPrefabBaker.BakeAll();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var environment = SceneHierarchyUtility.CreateRoot(SceneFlow.EnvironmentRoot);
            var uxRoot = SceneHierarchyUtility.CreateRoot(SceneFlow.CharacterSelectUxRoot);
            var gameplay = SceneHierarchyUtility.CreateRoot(SceneFlow.GameplayRoot);
            gameplay.AddComponent<CharacterSelectBootstrap>();

            Camera cam = SceneHierarchyUtility.CreateOrthographicCamera(
                "Main Camera",
                7f,
                new Vector3(0f, 0f, -10f));
            cam.gameObject.AddComponent<Physics2DRaycaster>();

            ParkingBackgroundSpawner.SetupScene(ParkingBackgroundKind.AsphaltLot, Vector3.zero, cam, environment.transform);

            VehicleCatalogData catalog = AssetDatabase.LoadAssetAtPath<VehicleCatalogData>("Assets/Resources/VehicleCatalog.asset");
            CreatePlayableSlots(gameplay.transform, catalog);
            CreateSelectedDock(gameplay.transform, catalog);
            CreateUi(uxRoot.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ParkMasterSceneRegistry.RegisterPlayerFlow();
            AssetDatabase.Refresh();
            Focus2D();
            Debug.Log($"[ParkMaster] Vehicle select saved to {ScenePath}.");
        }

        private static void Focus2D()
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null)
            {
                return;
            }

            view.orthographic = true;
            view.in2DMode = true;
            if (Camera.main != null)
            {
                view.AlignViewToObject(Camera.main.transform);
            }
        }

        private static void CreatePlayableSlots(Transform gameplayRoot, VehicleCatalogData catalog)
        {
            Transform slotsRoot = SceneHierarchyUtility.EnsureChild(gameplayRoot, SceneFlow.CharacterSelectSlots);

            if (catalog == null)
            {
                Debug.LogWarning("[ParkMaster] VehicleCatalog missing — run ParkMaster/Dev/Bake Vehicle Catalog.");
                return;
            }

            for (int i = 0; i < catalog.PlayableKinds.Count; i++)
            {
                PlayableVehicleKindData kind = catalog.PlayableKinds[i];
                if (kind == null)
                {
                    continue;
                }

                Vector3 slotPosition = VehicleSelectLayout.PlayableSlot(i);
                GameObject showcase = VehicleSpawnUtility.Spawn(
                    kind,
                    slotsRoot,
                    slotPosition,
                    VehicleSelectLayout.ReadyAngleDegrees,
                    drivable: false);

                showcase.GetComponent<BoxCollider2D>().isTrigger = false;
                var slot = showcase.AddComponent<VehicleSelectSlot>();
                slot.Configure(kind);
            }
        }

        private static void CreateSelectedDock(Transform gameplayRoot, VehicleCatalogData catalog)
        {
            Transform dockRoot = SceneHierarchyUtility.EnsureChild(gameplayRoot, SceneFlow.CharacterSelectDock);

            CarSelectionState.Load();
            string initialId = CarSelectionState.SelectedId;
            PlayableVehicleKindData kind = catalog != null
                ? catalog.GetPlayable(initialId)
                : null;
            kind ??= VehicleCatalog.GetPlayable(PlayerVehicleCatalog.DefaultId);

            if (kind == null)
            {
                Debug.LogWarning("[ParkMaster] Cannot create selected dock — no playable kind.");
                return;
            }

            GameObject dockCar = VehicleSpawnUtility.Spawn(
                kind,
                dockRoot,
                VehicleSelectLayout.SelectedDockPosition,
                VehicleSelectLayout.ReadyAngleDegrees,
                drivable: false);

            dockCar.name = "DockCar";
            dockCar.GetComponent<BoxCollider2D>().isTrigger = false;
            dockCar.GetComponent<SpriteRenderer>().sortingOrder = 2;

            var confirm = dockCar.AddComponent<VehicleSelectConfirmDock>();
            confirm.Configure(SceneFlow.MainGameScene);
        }

        private static void CreateUi(Transform uxRoot)
        {
            Canvas canvas = SceneHierarchyUtility.CreateOverlayCanvas("Canvas", uxRoot, new Vector2(1080f, 1920f));

            var hint = new GameObject("Hint");
            hint.transform.SetParent(canvas.transform, false);
            var rect = hint.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.92f);
            rect.anchorMax = new Vector2(0.5f, 0.92f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(800f, 48f);
            var text = hint.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.92f, 0.92f, 0.95f, 0.9f);
            text.fontSize = 22;
            text.raycastTarget = false;
            text.text = "Pick a car above, then tap your car below to start";

            var selectedLabel = new GameObject("SelectedVehicleName");
            selectedLabel.transform.SetParent(canvas.transform, false);
            var selectedRect = selectedLabel.AddComponent<RectTransform>();
            selectedRect.anchorMin = new Vector2(0.5f, 0.2f);
            selectedRect.anchorMax = new Vector2(0.5f, 0.2f);
            selectedRect.pivot = new Vector2(0.5f, 0.5f);
            selectedRect.sizeDelta = new Vector2(800f, 44f);
            var selectedText = selectedLabel.AddComponent<Text>();
            selectedText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            selectedText.alignment = TextAnchor.MiddleCenter;
            selectedText.color = Color.white;
            selectedText.fontSize = 24;
            selectedText.raycastTarget = false;
            selectedText.text = "Selected: —";

            var hud = uxRoot.gameObject.AddComponent<CharacterSelectHud>();
            SetField(hud, "selectedNameLabel", selectedText);

            var dockHint = new GameObject("DockHint");
            dockHint.transform.SetParent(canvas.transform, false);
            var dockRect = dockHint.AddComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0.5f, 0.12f);
            dockRect.anchorMax = new Vector2(0.5f, 0.12f);
            dockRect.pivot = new Vector2(0.5f, 0.5f);
            dockRect.sizeDelta = new Vector2(800f, 40f);
            var dockText = dockHint.AddComponent<Text>();
            dockText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dockText.alignment = TextAnchor.MiddleCenter;
            dockText.color = new Color(0.75f, 0.95f, 0.55f, 0.95f);
            dockText.fontSize = 20;
            dockText.raycastTarget = false;
            dockText.text = "TAP SELECTED CAR TO PARK";
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}