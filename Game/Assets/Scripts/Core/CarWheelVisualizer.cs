using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four child tire objects under the car. Front pair Z-rotates to match lock degrees.
    /// Does not rely on body-sprite baked wheels (those stay fixed).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarVehicle))]
    public class CarWheelVisualizer : MonoBehaviour
    {
        private static readonly string[] WheelNames =
        {
            "Wheel_FL",
            "Wheel_FR",
            "Wheel_RL",
            "Wheel_RR",
        };

        private CarVehicle vehicle;
        private CarController controller;
        private readonly Transform[] wheels = new Transform[4];
        private readonly SpriteRenderer[] wheelRenderers = new SpriteRenderer[4];
        private bool built;
        private float lastLoggedFl = float.NaN;

        public bool IsBuilt => built;
        public float DebugFrontLeftZ { get; private set; }
        public float DebugFrontRightZ { get; private set; }

        private void Awake()
        {
            vehicle = GetComponent<CarVehicle>();
            controller = GetComponent<CarController>();
            EnsureBuilt();
        }

        private void OnEnable()
        {
            built = false;
            EnsureBuilt();
        }

        private void LateUpdate()
        {
            EnsureBuilt();
            if (controller == null)
            {
                controller = GetComponent<CarController>();
            }

            if (controller != null)
            {
                ApplyAngles(controller.WheelState.FrontLeftDegrees, controller.WheelState.FrontRightDegrees);
            }
        }

        public void Rebuild()
        {
            built = false;
            EnsureBuilt();
        }

        /// <summary>Called every frame from DiscreteSteeringInput — does not depend on LateUpdate order.</summary>
        public void ForceApplyFrontAngles(float frontLeftDegrees, float frontRightDegrees)
        {
            EnsureBuilt();
            ApplyAngles(frontLeftDegrees, frontRightDegrees);
        }

        private void ApplyAngles(float frontLeftDegrees, float frontRightDegrees)
        {
            SetWheelZ(0, frontLeftDegrees);
            SetWheelZ(1, frontRightDegrees);
            SetWheelZ(2, 0f);
            SetWheelZ(3, 0f);
            DebugFrontLeftZ = frontLeftDegrees;
            DebugFrontRightZ = frontRightDegrees;

            // Log when lock jumps so Console proves transforms are written.
            if (!Mathf.Approximately(frontLeftDegrees, lastLoggedFl) && Mathf.Abs(frontLeftDegrees) > 1f)
            {
                lastLoggedFl = frontLeftDegrees;
                float actualZ = wheels[0] != null ? wheels[0].localEulerAngles.z : -1f;
                Debug.Log(
                    $"[Wheels] Apply FL={frontLeftDegrees:F1}° FR={frontRightDegrees:F1}° " +
                    $"child localEuler.z={actualZ:F1} built={built} name={name}");
            }
        }

        private void SetWheelZ(int index, float steerDegrees)
        {
            if (wheels[index] == null)
            {
                return;
            }

            // Physics δ sign is correct for the bicycle arc; art was mirrored on screen —
            // negate Z so left lock toes left and right lock toes right for the player.
            wheels[index].localRotation = Quaternion.Euler(0f, 0f, -steerDegrees);
        }

        private void EnsureBuilt()
        {
            if (built && wheels[0] != null && wheels[1] != null)
            {
                return;
            }

            vehicle ??= GetComponent<CarVehicle>();
            controller ??= GetComponent<CarController>();

            Vector2[] locals = ResolveWheelLocals();
            Sprite tireSprite = CreateObviousTireSprite();

            for (int i = 0; i < 4; i++)
            {
                wheels[i] = EnsureWheelObject(WheelNames[i], locals[i], tireSprite, i < 2);
            }

            built = wheels[0] != null && wheels[1] != null;
            if (built)
            {
                Debug.Log(
                    $"[Wheels] OVERLAY READY on '{name}' FL@{locals[0]} FR@{locals[1]} " +
                    $"(these children must pivot; body paint does not).");
            }
        }

        private Vector2[] ResolveWheelLocals()
        {
            CarWheelAxleLayout layout = default;
            if (vehicle != null && vehicle.Definition != null)
            {
                layout = vehicle.AxleLayout;
                if (!layout.UsesThreeSectionCar)
                {
                    layout = CarWheelAxleLayout.FromDefinition(vehicle.Definition);
                }
            }

            if (layout.UsesThreeSectionCar && layout.TireDiameterWorld > 0.01f)
            {
                return new[]
                {
                    layout.FrontLeftWheelLocal,
                    layout.FrontRightWheelLocal,
                    layout.RearLeftWheelLocal,
                    layout.RearRightWheelLocal,
                };
            }

            // Fallback from sprite bounds so tires always exist even if layout is empty.
            var sr = GetComponent<SpriteRenderer>();
            Bounds b = sr != null && sr.sprite != null
                ? sr.sprite.bounds
                : new Bounds(Vector3.zero, new Vector3(1.2f, 2.4f, 0f));

            float halfW = Mathf.Max(0.25f, b.extents.x * 0.72f);
            float frontY = b.center.y + b.extents.y * 0.32f;
            float rearY = b.center.y - b.extents.y * 0.32f;
            return new[]
            {
                new Vector2(-halfW, frontY),
                new Vector2(halfW, frontY),
                new Vector2(-halfW, rearY),
                new Vector2(halfW, rearY),
            };
        }

        private Transform EnsureWheelObject(string name, Vector2 localPosition, Sprite sprite, bool isSteer)
        {
            Transform existing = transform.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(transform, false);
            }

            go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            go.transform.localScale = Vector3.one;
            go.transform.localRotation = Quaternion.identity;

            var renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = go.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = sprite;
            renderer.color = Color.white;
            // Above body (1) and anything else on the car.
            renderer.sortingOrder = isSteer ? 20 : 18;
            renderer.sortingLayerID = GetComponent<SpriteRenderer>() != null
                ? GetComponent<SpriteRenderer>().sortingLayerID
                : 0;

            int index = System.Array.IndexOf(WheelNames, name);
            if (index >= 0)
            {
                wheelRenderers[index] = renderer;
            }

            return go.transform;
        }

        /// <summary>
        /// Unmistakable top-down tire: dark rectangle + bright cyan arrow pointing local +Y (hood).
        /// When this child rotates, the arrow must swing with lock angle.
        /// </summary>
        private static Sprite CreateObviousTireSprite()
        {
            const int w = 20;
            const int h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rubber = new Color(0.08f, 0.08f, 0.1f, 1f);
            Color sidewall = new Color(0.2f, 0.2f, 0.22f, 1f);
            Color arrow = new Color(0.15f, 1f, 0.95f, 1f); // cyan — easy to see on asphalt
            Color tip = new Color(1f, 0.95f, 0.2f, 1f);     // yellow tip = "forward"

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Rounded-rect tire body
                    bool inBody = x >= 2 && x < w - 2 && y >= 1 && y < h - 1;
                    bool edge = inBody && (x <= 3 || x >= w - 4 || y <= 2 || y >= h - 3);
                    if (!inBody)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    tex.SetPixel(x, y, edge ? sidewall : rubber);

                    // Center shaft (vertical = straight ahead)
                    if (x >= w / 2 - 1 && x <= w / 2 + 1 && y >= 6 && y <= h - 6)
                    {
                        tex.SetPixel(x, y, arrow);
                    }

                    // Arrow head at +Y (top of texture = local +Y with default sprite orientation)
                    int cy = h - 5;
                    int dx = x - w / 2;
                    int dy = y - cy;
                    if (dy >= 0 && dy <= 6 && Mathf.Abs(dx) <= (6 - dy))
                    {
                        tex.SetPixel(x, y, tip);
                    }
                }
            }

            tex.Apply(false, false);
            // Pivot center — rotation is around tire middle.
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
