using ExpertParkmaster.Audio;
using ExpertParkmaster.Core;
using ExpertParkmaster.Core.Vehicles;
using ExpertParkmaster.Input;
using ExpertParkmaster.Monetization;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Main game: Environment + empty car slots + Systems. MainGameLevelSetup spawns player + random lead at runtime.
    /// </summary>
    public static class MainGameSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("ParkMaster/Play Main Game", false, 0)]
        public static void PlayMainGame()
        {
            VehicleCatalogEditor.BakeCatalog();
            CarPrefabBaker.BakeAll();
            TitleSceneBuilder.BuildScene();
            VehicleSelectSceneBuilder.BuildScene();
            BuildScene();
            PlayModeStartScene.Apply();
            Debug.Log("[ParkMaster] Title → character select → parking ready. Press Play (always starts TitleScreen).");
        }

        [MenuItem("ParkMaster/Build Main Game Scene", false, 1)]
        public static void BuildScene()
        {
            VehicleCatalogEditor.BakeCatalog();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var environment = SceneHierarchyUtility.CreateRoot(SceneFlow.EnvironmentRoot);
            var gameplay = SceneHierarchyUtility.CreateRoot(SceneFlow.GameplayRoot);
            var systems = SceneHierarchyUtility.CreateRoot(SceneFlow.SystemsRoot);
            var uxRoot = SceneHierarchyUtility.CreateRoot(SceneFlow.MainGameHudRoot);

            Transform carsRoot = SceneHierarchyUtility.EnsureChild(gameplay.transform, SceneFlow.MainGameCarsRoot);

            Camera cam = SceneHierarchyUtility.CreateOrthographicCamera(
                "Main Camera",
                GameScale.MainGameOrthoSize,
                new Vector3(0f, 2f, -10f));
            cam.gameObject.AddComponent<ParkingCameraController>();

            ParkingBackgroundSpawner.SetupScene(ParkingBackgroundKind.AsphaltLot, Vector3.zero, cam, environment.transform);

            VehicleCatalogData catalog = AssetDatabase.LoadAssetAtPath<VehicleCatalogData>("Assets/Resources/VehicleCatalog.asset");
            var levelSetup = systems.AddComponent<MainGameLevelSetup>();
            SetField(levelSetup, "catalog", catalog);
            SetField(levelSetup, "carsRoot", carsRoot);

            CreateSystems(systems, levelSetup, cam);
            CreateUi(uxRoot.transform, systems);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ParkMasterSceneRegistry.RegisterPlayerFlow();
            AssetDatabase.Refresh();
            Focus2D();
            Debug.Log($"[ParkMaster] Main game saved to {ScenePath}.");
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

        private static void CreateSystems(GameObject systemsRoot, MainGameLevelSetup levelSetup, Camera cam)
        {
            systemsRoot.AddComponent<MainGameEngine>();
            var bootstrap = systemsRoot.AddComponent<GameBootstrap>();
            var aggregator = systemsRoot.AddComponent<CarInputAggregator>();
            var training = systemsRoot.AddComponent<TrainingModeManager>();
            var unlocks = systemsRoot.AddComponent<LessonUnlockService>();
            var iap = systemsRoot.AddComponent<IAPManager>();
            var leaderboard = systemsRoot.AddComponent<LeaderboardManager>();
            var score = systemsRoot.AddComponent<ScoreManager>();
            var session = systemsRoot.AddComponent<ParkingSessionController>();
            var instructor = systemsRoot.AddComponent<VikingInstructorUI>();
            systemsRoot.AddComponent<SteeringGestureInput>();
            systemsRoot.AddComponent<DesktopLuxuryInput>();
            systemsRoot.AddComponent<DiscreteSteeringInput>();
            systemsRoot.AddComponent<PlayModeInputHud>();
            systemsRoot.AddComponent<MusicCrossfader>();

            training.Configure(null, unlocks);
            iap.Configure(unlocks);
            score.Configure(leaderboard);

            SetField(levelSetup, "session", session);
            SetField(session, "levelSetup", levelSetup);
            SetField(session, "vehicleSelectSceneName", SceneFlow.VehicleSelectScene);

            SetField(bootstrap, "inputAggregator", aggregator);
            SetField(bootstrap, "trainingMode", training);
            SetField(bootstrap, "lessonUnlocks", unlocks);
            SetField(bootstrap, "iapManager", iap);
            SetField(bootstrap, "leaderboard", leaderboard);
            SetField(bootstrap, "scoreManager", score);
            SetField(bootstrap, "instructorUi", instructor);

            var cameraController = cam.GetComponent<ParkingCameraController>();
            SetField(cameraController, "mode", ParkingCameraMode.FixedLot);
            SetField(cameraController, "fixedPosition", new Vector3(0f, 2f, -10f));
        }

        private static void CreateUi(Transform uxRoot, GameObject systemsRoot)
        {
            Canvas canvas = SceneHierarchyUtility.CreateOverlayCanvas("Canvas", uxRoot, new Vector2(1080f, 1920f));

            var aggregator = systemsRoot.GetComponent<CarInputAggregator>();
            var training = systemsRoot.GetComponent<TrainingModeManager>();

            CreatePedal(canvas.transform, "GasButton", new Vector2(0.14f, 0.1f), new Color(0.2f, 0.75f, 0.35f), PedalTouchInput.PedalZone.Forward, aggregator, "GAS");
            CreatePedal(canvas.transform, "ReverseButton", new Vector2(0.14f, 0.22f), new Color(0.25f, 0.45f, 0.85f), PedalTouchInput.PedalZone.Reverse, aggregator, "REV");
            CreatePedal(canvas.transform, "BrakeButton", new Vector2(0.14f, 0.34f), new Color(0.85f, 0.2f, 0.18f), PedalTouchInput.PedalZone.Brake, aggregator, "BRAKE");
            CreateLabel(canvas.transform, "ScoreLabel", new Vector2(0.5f, 0.82f), new Vector2(920f, 120f), 22,
                $"Lives: {SceneFlow.StartingLives} — park behind the lead car.");

            var overlayGo = new GameObject("CrashLifeOverlay");
            var overlay = overlayGo.AddComponent<CrashLifeOverlay>();
            overlay.BuildUi(canvas.transform);

            systemsRoot.GetComponent<SteeringGestureInput>()?.Configure(aggregator, training);
            systemsRoot.GetComponent<DesktopLuxuryInput>()?.Configure(aggregator, training);
            systemsRoot.GetComponent<DiscreteSteeringInput>()?.Configure(aggregator, training);
            systemsRoot.GetComponent<MusicCrossfader>()?.Configure(training);

            Text banner = CreateLabel(canvas.transform, "InstructorBanner", new Vector2(0.5f, 0.74f), new Vector2(920f, 64f), 20, string.Empty).GetComponent<Text>();
            systemsRoot.GetComponent<VikingInstructorUI>()?.Configure(banner, training);
        }

        private static void CreatePedal(
            Transform parent,
            string name,
            Vector2 anchor,
            Color color,
            PedalTouchInput.PedalZone zone,
            CarInputAggregator aggregator,
            string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(200f, 200f);
            go.AddComponent<Image>().color = color;
            go.AddComponent<PedalTouchInput>().Configure(aggregator, zone);

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = 32;
            text.text = label;
        }

        private static GameObject CreateLabel(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize, string content)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = fontSize;
            text.text = content;
            return go;
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}