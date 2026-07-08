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
    /// Rally bonus — unlock monster trucks by parallel parking one past the other.
    /// </summary>
    public static class RallyBonusSceneBuilder
    {
        private const string GreenMissionPath = "Assets/Scenes/RallyBonus_GreenVsBlue.unity";
        private const string BlueMissionPath = "Assets/Scenes/RallyBonus_BlueVsGreen.unity";

        [MenuItem("ParkMaster/Dev/Rally Bonus/Mission — Big Green Machine")]
        public static void OpenGreenMission() => BuildMission(
            GreenMissionPath,
            CarDefinitionCatalog.BigGreenMachine,
            CarDefinitionCatalog.BigBlueBomber,
            VehicleUnlockIds.MissionGreenVsBlue,
            "Park the Big Green Machine past the Blue Bomber!");

        [MenuItem("ParkMaster/Dev/Rally Bonus/Mission — Big Blue Bomber")]
        public static void OpenBlueMission() => BuildMission(
            BlueMissionPath,
            CarDefinitionCatalog.BigBlueBomber,
            CarDefinitionCatalog.BigGreenMachine,
            VehicleUnlockIds.MissionBlueVsGreen,
            "Park the Big Blue Bomber past the Green Machine!");

        private static void BuildMission(
            string scenePath,
            CarDefinition playerDef,
            CarDefinition leadDef,
            string missionId,
            string hudMessage)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = CreateCamera();
            ParkingBackgroundSpawner.SetupScene(ParkingBackgroundKind.RallyDirt, Vector3.zero, cam);
            GameObject player = CreatePlayer(playerDef);
            CreateLead(leadDef, playerDef);
            CreateParkingZone(playerDef);
            CreateSystems(player, missionId, playerDef.UnlockId, leadDef.UnlockId);
            CreateUi(hudMessage);

            EditorSceneManager.SaveScene(scene, scenePath);
            RegisterScenes();
            AssetDatabase.Refresh();
            Debug.Log($"[ParkMaster] Rally mission saved: {scenePath}");
        }

        private static void RegisterScenes()
        {
            ParkMasterSceneRegistry.RegisterAll();
        }

        private static Camera CreateCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(0f, 2f, -10f);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        private static GameObject CreatePlayer(CarDefinition definition)
        {
            var car = new GameObject("PlayerMonsterTruck");
            car.transform.SetPositionAndRotation(
                RallyBonusLayout.PlayerReady,
                Quaternion.Euler(0f, 0f, RallyBonusLayout.ReadyAngleDegrees));

            var body = car.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.angularDamping = 2.5f;
            body.linearDamping = 1.4f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            car.AddComponent<BoxCollider2D>();
            var vehicle = car.AddComponent<CarVehicle>();
            vehicle.ApplyDefinition(definition);
            car.GetComponent<SpriteRenderer>().sortingOrder = 2;
            car.AddComponent<CarController>();
            return car;
        }

        private static void CreateLead(CarDefinition definition, CarDefinition player)
        {
            var lead = new GameObject("RivalMonsterTruck");
            lead.transform.SetPositionAndRotation(
                RallyBonusLayout.LeadReady(player, definition),
                Quaternion.Euler(0f, 0f, RallyBonusLayout.ReadyAngleDegrees));

            lead.AddComponent<BoxCollider2D>();
            var vehicle = lead.AddComponent<CarVehicle>();
            vehicle.ApplyDefinition(definition);
            lead.GetComponent<SpriteRenderer>().sortingOrder = 2;

            var hazard = lead.AddComponent<ParkingHazard>();
            SetField(hazard, "hazardLabel", "rival truck");
        }

        private static void CreateParkingZone(CarDefinition player)
        {
            var zone = new GameObject("ParkingTarget");
            zone.transform.position = RallyBonusLayout.ParkingBay(player);
            zone.transform.rotation = Quaternion.Euler(0f, 0f, RallyBonusLayout.ReadyAngleDegrees);

            var renderer = zone.AddComponent<SpriteRenderer>();
            renderer.sprite = CompassSquareSprites.CreateBayOutline(
                player,
                new Color(0.55f, 0.85f, 0.25f, 0.9f));

            var collider = zone.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = player.ColliderSize;
            zone.AddComponent<ParkingZone>();
        }

        private static void CreateSystems(
            GameObject player,
            string missionId,
            string playerUnlockId,
            string obstacleUnlockId)
        {
            var root = new GameObject("GameSystems");
            root.AddComponent<GameBootstrap>();
            var aggregator = root.AddComponent<CarInputAggregator>();
            var training = root.AddComponent<TrainingModeManager>();
            root.AddComponent<LessonUnlockService>();
            var vehicleUnlocks = root.AddComponent<VehicleUnlockService>();
            var score = root.AddComponent<ScoreManager>();
            var session = root.AddComponent<ParkingSessionController>();
            root.AddComponent<SteeringGestureInput>();
            root.AddComponent<DesktopLuxuryInput>();

            var mission = root.AddComponent<MonsterTruckMissionController>();
            var carController = player.GetComponent<CarController>();
            aggregator.Bind(carController);
            training.Configure(carController, root.GetComponent<LessonUnlockService>());
            Object.FindFirstObjectByType<ParkingZone>()?.Configure(score);
            session.Configure(carController, score, RallyBonusLayout.PlayerReady, RallyBonusLayout.ReadyAngleDegrees);
            mission.Configure(playerUnlockId, obstacleUnlockId, missionId, score, vehicleUnlocks);
        }

        private static void CreateUi(string hudMessage)
        {
            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080f, 1920f);
            canvasGo.AddComponent<GraphicRaycaster>();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var aggregator = Object.FindFirstObjectByType<CarInputAggregator>();
            var training = Object.FindFirstObjectByType<TrainingModeManager>();
            Object.FindFirstObjectByType<SteeringGestureInput>()?.Configure(aggregator, training);
            Object.FindFirstObjectByType<DesktopLuxuryInput>()?.Configure(aggregator, training);

            CreatePedal(canvas.transform, "GasButton", new Vector2(0.14f, 0.1f), new Color(0.2f, 0.75f, 0.35f), PedalTouchInput.PedalZone.Forward, aggregator, "GAS");
            CreatePedal(canvas.transform, "ReverseButton", new Vector2(0.14f, 0.22f), new Color(0.25f, 0.45f, 0.85f), PedalTouchInput.PedalZone.Reverse, aggregator, "REV");
            CreatePedal(canvas.transform, "BrakeButton", new Vector2(0.14f, 0.34f), new Color(0.85f, 0.2f, 0.18f), PedalTouchInput.PedalZone.Brake, aggregator, "BRAKE");

            var labelGo = new GameObject("ScoreLabel");
            labelGo.transform.SetParent(canvas.transform, false);
            var rect = labelGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.82f);
            rect.anchorMax = new Vector2(0.5f, 0.82f);
            rect.sizeDelta = new Vector2(920f, 100f);
            var text = labelGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = 20;
            text.text = hudMessage + " Unlock on perfect park.";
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