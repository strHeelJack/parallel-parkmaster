using ExpertParkmaster.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.EditorTools
{
    public static class BackgroundPreviewSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/BackgroundGallery.unity";

        [MenuItem("ParkMaster/Dev/Background Gallery")]
        public static void OpenScene()
        {
            BuildScene();
            Debug.Log("[ParkMaster] Background gallery ready — scroll Scene view to compare all floors.");
        }

        public static void BuildScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ParkingBackgroundSpawner.ApplyEnvironment(ParkingBackgroundCatalog.AsphaltLot);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            ParkingBackgroundSpawner.ApplyCamera(cam, ParkingBackgroundCatalog.AsphaltLot);

            var row = new GameObject("BackgroundGallery");
            for (int i = 0; i < ParkingBackgroundCatalog.PreviewGallery.Count; i++)
            {
                ParkingBackgroundDefinition def = ParkingBackgroundCatalog.PreviewGallery[i].Clone();
                def.LotWorldScale = BackgroundPreviewLayout.PreviewLotScale;
                ParkingBackgroundSpawner.Spawn(def, BackgroundPreviewLayout.PreviewSlot(i), row.transform, spawnHazards: false);
            }

            CreateLabels();

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterScenes();
            AssetDatabase.Refresh();

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.orthographic = true;
                view.in2DMode = true;
                view.AlignViewToObject(cam.transform);
            }

            Debug.Log($"[ParkMaster] Saved {ScenePath} with {BackgroundPreviewLayout.PanelCount} backgrounds.");
        }

        private static void CreateLabels()
        {
            var canvasGo = new GameObject("Labels");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);

            for (int i = 0; i < ParkingBackgroundCatalog.PreviewGallery.Count; i++)
            {
                ParkingBackgroundDefinition def = ParkingBackgroundCatalog.PreviewGallery[i];
                var go = new GameObject(def.Kind.ToString());
                go.transform.SetParent(canvas.transform, false);
                var rect = go.AddComponent<RectTransform>();
                float t = BackgroundPreviewLayout.PanelCount <= 1
                    ? 0.5f
                    : i / (float)(BackgroundPreviewLayout.PanelCount - 1);
                rect.anchorMin = new Vector2(t, 0.92f);
                rect.anchorMax = new Vector2(t, 0.92f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(420f, 48f);
                var text = go.AddComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.alignment = TextAnchor.MiddleCenter;
                text.fontSize = 22;
                text.color = Color.white;
                text.text = def.DisplayName;
            }
        }

        private static void RegisterScenes()
        {
            ParkMasterSceneRegistry.RegisterAll();
        }
    }
}