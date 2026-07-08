using ExpertParkmaster.Audio;
using ExpertParkmaster.Core;
using ExpertParkmaster.Input;
using ExpertParkmaster.Monetization;
using ExpertParkmaster.Training;
using ExpertParkmaster.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpertParkmaster.EditorTools
{
    /// <summary>
    /// Physics + movement test scene — two-car parallel parking, no sprite gallery.
    /// Menu: ParkMaster/Physics Playground/Open or Build
    /// </summary>
    public static class PhysicsPlaygroundSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PhysicsPlayground.unity";

        [MenuItem("ParkMaster/Dev/Legacy Physics Playground")]
        public static void OpenScene()
        {
            MainGameSceneBuilder.PlayMainGame();
            Debug.Log("[ParkMaster] Redirected to Main Game — Physics Playground merged into main engine.");
        }

        [MenuItem("ParkMaster/Dev/Build Legacy Physics Playground")]
        public static void BuildScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = CreateCamera();
            ParkingBackgroundSpawner.SetupScene(ParkingBackgroundKind.AsphaltLot, Vector3.zero, cam);
            GameObject player = CreatePlayerCar();
            CreateLeadCar();
            CreateParkingZone();
            CreateSystems(player);
            CreateUi();

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterScenes();
            AssetDatabase.Refresh();
            Focus2D();
            Debug.Log($"[ParkMaster] Physics Playground saved to {ScenePath}.");
        }

        private static void RegisterScenes()
        {
            ParkMasterSceneRegistry.RegisterAll();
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

        private static Camera CreateCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.transform.position = new Vector3(0f, 2f, -10f);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        private static GameObject CreatePlayerCar()
        {
            CarDefinition definition = PhysicsPlaygroundLayout.PlayerCarDefinition;
            var car = new GameObject("PlayerCar");
            car.transform.SetPositionAndRotation(
                PhysicsPlaygroundLayout.PlayerReady,
                Quaternion.Euler(0f, 0f, PhysicsPlaygroundLayout.ReadyAngleDegrees));

            var body = car.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.angularDamping = 3f;
            body.linearDamping = 1.2f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            car.AddComponent<BoxCollider2D>();
            var vehicle = car.AddComponent<CarVehicle>();
            vehicle.ApplyDefinition(definition);
            car.GetComponent<SpriteRenderer>().sortingOrder = 1;
            car.AddComponent<CarController>();
            return car;
        }

        private static void CreateLeadCar()
        {
            CarDefinition definition = PhysicsPlaygroundLayout.LeadCarDefinition;
            var lead = new GameObject("LeadCar");
            lead.transform.SetPositionAndRotation(
                PhysicsPlaygroundLayout.LeadReady,
                Quaternion.Euler(0f, 0f, PhysicsPlaygroundLayout.ReadyAngleDegrees));

            lead.AddComponent<BoxCollider2D>();
            var vehicle = lead.AddComponent<CarVehicle>();
            vehicle.ApplyDefinition(definition);
            lead.GetComponent<SpriteRenderer>().sortingOrder = 1;

            var hazard = lead.AddComponent<ParkingHazard>();
            SetField(hazard, "hazardLabel", "lead car");
        }

        private static void CreateParkingZone()
        {
            var zone = new GameObject("ParkingTarget");
            zone.transform.position = PhysicsPlaygroundLayout.ParkingBay;
            zone.transform.rotation = Quaternion.Euler(0f, 0f, PhysicsPlaygroundLayout.ReadyAngleDegrees);

            var renderer = zone.AddComponent<SpriteRenderer>();
            renderer.sprite = CompassSquareSprites.CreateBayOutline(
                PhysicsPlaygroundLayout.ParkingBayDefinition,
                new Color(0.2f, 0.85f, 0.4f, 0.9f));

            var collider = zone.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = PhysicsPlaygroundLayout.ParkingBayDefinition.ColliderSize;
            zone.AddComponent<ParkingZone>();
        }

        private static void CreateSystems(GameObject car)
        {
            var root = new GameObject("GameSystems");
            var bootstrap = root.AddComponent<GameBootstrap>();
            var aggregator = root.AddComponent<CarInputAggregator>();
            var training = root.AddComponent<TrainingModeManager>();
            var unlocks = root.AddComponent<LessonUnlockService>();
            var iap = root.AddComponent<IAPManager>();
            var leaderboard = root.AddComponent<LeaderboardManager>();
            var score = root.AddComponent<ScoreManager>();
            var session = root.AddComponent<ParkingSessionController>();
            var instructor = root.AddComponent<VikingInstructorUI>();
            var testimonials = root.AddComponent<TestimonialRotator>();
            root.AddComponent<SteeringGestureInput>();
            root.AddComponent<DesktopLuxuryInput>();
            var music = root.AddComponent<MusicCrossfader>();

            var carController = car.GetComponent<CarController>();
            aggregator.Bind(carController);
            training.Configure(carController, unlocks);
            iap.Configure(unlocks);
            score.Configure(leaderboard);
            music.Configure(training);

            Object.FindFirstObjectByType<ParkingZone>()?.Configure(score);
            session.Configure(
                carController,
                score,
                PhysicsPlaygroundLayout.PlayerReady,
                PhysicsPlaygroundLayout.ReadyAngleDegrees);

            SetField(bootstrap, "car", carController);
            SetField(bootstrap, "inputAggregator", aggregator);
            SetField(bootstrap, "trainingMode", training);
            SetField(bootstrap, "lessonUnlocks", unlocks);
            SetField(bootstrap, "iapManager", iap);
            SetField(bootstrap, "leaderboard", leaderboard);
            SetField(bootstrap, "scoreManager", score);
            SetField(bootstrap, "instructorUi", instructor);
            SetField(bootstrap, "testimonialRotator", testimonials);
        }

        private static void CreateUi()
        {
            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080f, 1920f);
            canvasGo.AddComponent<GraphicRaycaster>();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<StandaloneInputModule>();
            }

            var aggregator = Object.FindFirstObjectByType<CarInputAggregator>();
            var training = Object.FindFirstObjectByType<TrainingModeManager>();
            Object.FindFirstObjectByType<SteeringGestureInput>()?.Configure(aggregator, training);
            Object.FindFirstObjectByType<DesktopLuxuryInput>()?.Configure(aggregator, training);

            CreatePedal(canvas.transform, "GasButton", new Vector2(0.14f, 0.1f), new Color(0.2f, 0.75f, 0.35f), PedalTouchInput.PedalZone.Forward, aggregator, "GAS");
            CreatePedal(canvas.transform, "ReverseButton", new Vector2(0.14f, 0.22f), new Color(0.25f, 0.45f, 0.85f), PedalTouchInput.PedalZone.Reverse, aggregator, "REV");
            CreatePedal(canvas.transform, "BrakeButton", new Vector2(0.14f, 0.34f), new Color(0.85f, 0.2f, 0.18f), PedalTouchInput.PedalZone.Brake, aggregator, "BRAKE");
            CreateLabel(canvas.transform, "HudLabel", new Vector2(0.5f, 0.82f), new Vector2(900f, 80f), 22,
                "Physics Playground — parallel parking tune. Gallery is in Phase 1 scene.");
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

        private static void CreateLabel(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize, string content)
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
        }

        private static void AddHazard(GameObject target, string label)
        {
            target.AddComponent<BoxCollider2D>().size = Vector2.one;
            var hazard = target.AddComponent<ParkingHazard>();
            SetField(hazard, "hazardLabel", label);
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}