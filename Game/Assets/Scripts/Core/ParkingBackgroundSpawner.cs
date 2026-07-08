using ExpertParkmaster.Training;
using UnityEngine;
using UnityEngine.Rendering;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Spawns a complete parking background from a ParkingBackgroundDefinition.
    /// </summary>
    public static class ParkingBackgroundSpawner
    {
        public static void ApplyEnvironment(ParkingBackgroundDefinition definition)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = definition.AmbientLight;
        }

        public static void ApplyCamera(Camera camera, ParkingBackgroundDefinition definition)
        {
            if (camera == null)
            {
                return;
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = definition.CameraClearColor;
        }

        /// <summary>
        /// One-call setup: ambient + optional camera tint + floor/curb/walls at world position.
        /// </summary>
        public static GameObject SetupScene(
            ParkingBackgroundKind kind,
            Vector3 worldPosition,
            Camera camera = null,
            Transform parent = null,
            bool spawnHazards = true)
        {
            ParkingBackgroundDefinition definition = ParkingBackgroundCatalog.Get(kind);
            ApplyEnvironment(definition);
            ApplyCamera(camera, definition);
            return Spawn(definition, worldPosition, parent, spawnHazards);
        }

        public static GameObject Spawn(
            ParkingBackgroundDefinition definition,
            Vector3 worldPosition,
            Transform parent = null,
            bool spawnHazards = true)
        {
            var root = new GameObject($"Background_{definition.Kind}");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            root.transform.position = worldPosition;

            var lot = new GameObject("Floor");
            lot.transform.SetParent(root.transform, false);
            var renderer = lot.AddComponent<SpriteRenderer>();
            renderer.sprite = ParkingBackgroundSprites.CreateFloorTile(definition);
            renderer.drawMode = SpriteDrawMode.Tiled;
            lot.transform.localScale = new Vector3(definition.LotWorldScale.x, definition.LotWorldScale.y, 1f);

            if (definition.SpawnMudOverlay)
            {
                var splash = new GameObject("MudOverlay");
                splash.transform.SetParent(root.transform, false);
                splash.transform.localPosition = definition.MudOverlayLocalPosition;
                var splashRenderer = splash.AddComponent<SpriteRenderer>();
                splashRenderer.sprite = ParkingBackgroundSprites.CreateMudSplashOverlay();
                splashRenderer.sortingOrder = 1;
            }

            if (definition.SpawnLeftCurb)
            {
                var curb = new GameObject("LeftCurb");
                curb.transform.SetParent(lot.transform, false);
                curb.transform.localPosition = new Vector3(-definition.LotWorldScale.x * 0.475f, 0f, 0f);
                curb.transform.localScale = new Vector3(0.4f, definition.LotWorldScale.y, 1f);
                var curbRenderer = curb.AddComponent<SpriteRenderer>();
                curbRenderer.sprite = CompassSquareSprites.CreateSolid(definition.CurbColor);
                if (spawnHazards)
                {
                    AddHazard(curb, definition.LeftHazardLabel);
                }
            }

            if (definition.SpawnBoundaryWalls && spawnHazards)
            {
                float halfW = definition.LotWorldScale.x * 0.5f;
                float halfH = definition.LotWorldScale.y * 0.5f;
                SpawnWall(lot.transform, "BoundaryRight", new Vector3(halfW - 0.2f, 0f, 0f), new Vector3(0.35f, definition.LotWorldScale.y, 1f), definition.CurbColor, definition.LeftHazardLabel);
                SpawnWall(lot.transform, "BoundaryTop", new Vector3(0f, halfH - 0.2f, 0f), new Vector3(definition.LotWorldScale.x, 0.35f, 1f), definition.CurbColor, definition.LeftHazardLabel);
                SpawnWall(lot.transform, "BoundaryBottom", new Vector3(0f, -halfH + 0.2f, 0f), new Vector3(definition.LotWorldScale.x, 0.35f, 1f), definition.CurbColor, definition.LeftHazardLabel);
            }

            return root;
        }

        private static void SpawnWall(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Color color,
            string hazardLabel)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPosition;
            wall.transform.localScale = localScale;
            wall.AddComponent<SpriteRenderer>().sprite = CompassSquareSprites.CreateSolid(color);
            AddHazard(wall, hazardLabel);
        }

        private static void AddHazard(GameObject target, string hazardLabel)
        {
            target.AddComponent<BoxCollider2D>().size = Vector2.one;
            var hazard = target.AddComponent<ParkingHazard>();
            var field = typeof(ParkingHazard).GetField(
                "hazardLabel",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field?.SetValue(hazard, hazardLabel);
        }
    }
}