using ExpertParkmaster.Core;
using ExpertParkmaster.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.EditorTools
{
    public static class TitleSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/TitleScreen.unity";

        [MenuItem("ParkMaster/Build Title Screen", false, 2)]
        public static void BuildScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var uxRoot = SceneHierarchyUtility.CreateRoot(SceneFlow.TitleUxRoot);
            SceneHierarchyUtility.CreateOrthographicCamera(
                "Main Camera",
                5f,
                new Vector3(0f, 0f, -10f)).backgroundColor = new Color(0.08f, 0.09f, 0.12f);

            Canvas canvas = SceneHierarchyUtility.CreateOverlayCanvas("Canvas", uxRoot.transform, new Vector2(1080f, 1920f));
            var logoRoot = CreateLogoSequence(canvas.transform);
            var menuRoot = CreateMainMenu(canvas.transform);
            var options = CreateOptionsPanel(canvas.transform);
            var title = CreateTitleController(logoRoot, menuRoot, options);

            var testimonialGo = CreateLabel(menuRoot.transform, "TestimonialQuote", new Vector2(0.5f, 0.08f),
                new Vector2(960f, 120f), 20, string.Empty);
            var rotator = title.gameObject.AddComponent<TestimonialRotator>();
            SetField(rotator, "quoteText", testimonialGo.GetComponent<Text>());
            SetField(rotator, "rotateIntervalSeconds", 5f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ParkMasterSceneRegistry.RegisterPlayerFlow();
            AssetDatabase.Refresh();
            Debug.Log($"[ParkMaster] Title screen saved to {ScenePath}.");
        }

        private static GameObject CreateLogoSequence(Transform parent)
        {
            var root = new GameObject("StartupLogos");
            root.transform.SetParent(parent, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var plate = new GameObject("LogoPlate");
            plate.transform.SetParent(root.transform, false);
            var plateRect = plate.AddComponent<RectTransform>();
            plateRect.anchorMin = new Vector2(0.5f, 0.5f);
            plateRect.anchorMax = new Vector2(0.5f, 0.5f);
            plateRect.sizeDelta = new Vector2(700f, 280f);
            var image = plate.AddComponent<Image>();
            image.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);

            var caption = CreateLabel(root.transform, "LogoCaption", new Vector2(0.5f, 0.5f),
                new Vector2(680f, 80f), 36, "Copyright 2026 G. F. Edward");

            var sequence = root.AddComponent<StartupLogoSequence>();
            SetField(sequence, "logoImage", image);
            SetField(sequence, "logoCaption", caption.GetComponent<Text>());
            return root;
        }

        private static GameObject CreateMainMenu(Transform parent)
        {
            var root = new GameObject("MainMenu");
            root.transform.SetParent(parent, false);
            var rect = root.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            CreateLabel(root.transform, "Title", new Vector2(0.5f, 0.72f), new Vector2(900f, 160f), 48,
                GameIdentity.ShortTitle);
            CreateLabel(root.transform, "Subtitle", new Vector2(0.5f, 0.64f), new Vector2(900f, 80f), 24,
                "Parallel parking with " + GameIdentity.InstructorName);

            CreateButton(root.transform, "StartButton", new Vector2(0.5f, 0.44f), "START", new Color(0.2f, 0.75f, 0.35f));
            CreateButton(root.transform, "OptionsButton", new Vector2(0.5f, 0.36f), "OPTIONS", new Color(0.25f, 0.45f, 0.85f));

            return root;
        }

        private static GameObject CreateOptionsPanel(Transform parent)
        {
            var panel = new GameObject("OptionsPanel");
            panel.transform.SetParent(parent, false);
            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

            CreateLabel(panel.transform, "OptionsTitle", new Vector2(0.5f, 0.72f), new Vector2(600f, 80f), 36, "Options");
            CreateLabel(panel.transform, "OptionsHint", new Vector2(0.5f, 0.58f), new Vector2(800f, 80f), 20,
                "Haptics + controls (built at runtime too).");
            CreateButton(panel.transform, "CloseOptionsButton", new Vector2(0.5f, 0.12f), "BACK", new Color(0.5f, 0.5f, 0.55f));
            panel.SetActive(false);
            return panel;
        }

        private static TitleScreenController CreateTitleController(GameObject logos, GameObject menu, GameObject options)
        {
            var go = new GameObject("TitleScreenController");
            var controller = go.AddComponent<TitleScreenController>();
            SetField(controller, "logoSequence", logos.GetComponent<StartupLogoSequence>());
            SetField(controller, "mainMenuRoot", menu);
            SetField(controller, "optionsPanel", options);
            SetField(controller, "vehicleSelectSceneName", SceneFlow.VehicleSelectScene);

            WireButton(menu.transform.Find("StartButton")?.gameObject, controller, nameof(TitleScreenController.OnStartPressed));
            WireButton(menu.transform.Find("OptionsButton")?.gameObject, controller, nameof(TitleScreenController.OnOptionsPressed));
            WireButton(options.transform.Find("CloseOptionsButton")?.gameObject, controller, nameof(TitleScreenController.OnOptionsClosePressed));
            return controller;
        }

        private static GameObject CreateLabel(Transform parent, string name, Vector2 anchor, Vector2 size, int fontSize, string text)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var label = go.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.fontSize = fontSize;
            label.text = text ?? string.Empty;
            return go;
        }

        private static GameObject CreateButton(Transform parent, string name, Vector2 anchor, string label, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(420f, 88f);
            go.AddComponent<Image>().color = color;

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
            return go;
        }

        private static void WireButton(GameObject buttonGo, Object target, string methodName)
        {
            if (buttonGo == null || target == null)
            {
                return;
            }

            var button = buttonGo.GetComponent<Button>() ?? buttonGo.AddComponent<Button>();
            var method = target.GetType().GetMethod(methodName);
            if (method != null)
            {
                UnityEventTools.AddPersistentListener(button.onClick, (UnityEngine.Events.UnityAction)System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction), target, method));
            }
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }
    }
}