using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// All wheels for a car sprite. Built from <see cref="CarSpriteProfile"/> — count/size/pos
    /// depend on car type. Replaces ad-hoc overlay placement.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarVehicle))]
    public class CarWheelSet : MonoBehaviour
    {
        private CarVehicle vehicle;
        private CarController controller;
        private CarWheel[] wheels = System.Array.Empty<CarWheel>();
        private CarSpriteProfile profile;
        private bool built;
        private static Sprite sharedTreadSprite;

        public bool IsBuilt => built;
        public CarSpriteProfile Profile => profile;
        public int WheelCount => wheels != null ? wheels.Length : 0;

        private void Awake()
        {
            vehicle = GetComponent<CarVehicle>();
            controller = GetComponent<CarController>();
            Rebuild();
        }

        private void OnEnable()
        {
            built = false;
            Rebuild();
        }

        private void LateUpdate()
        {
            if (!built)
            {
                Rebuild();
            }

            if (controller == null)
            {
                controller = GetComponent<CarController>();
            }

            if (controller != null)
            {
                ApplySteer(controller.WheelState.FrontLeftDegrees, controller.WheelState.FrontRightDegrees);
            }
        }

        public void Rebuild()
        {
            vehicle ??= GetComponent<CarVehicle>();
            CarDefinition def = vehicle != null ? vehicle.Definition : CarDefinitionCatalog.PlayerSedan;
            profile = CarSpriteProfile.FromDefinition(def);
            BuildWheels(profile);
            built = wheels != null && wheels.Length > 0;
            if (built)
            {
                Debug.Log(
                    $"[CarWheelSet] {name} type={profile.SpriteType} count={wheels.Length} " +
                    $"diam={profile.Wheels.DiameterM:F3}m");
            }
        }

        public void ForceApplyFrontAngles(float frontLeftDegrees, float frontRightDegrees)
        {
            if (!built)
            {
                Rebuild();
            }

            ApplySteer(frontLeftDegrees, frontRightDegrees);
        }

        private void ApplySteer(float fl, float fr)
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null)
                {
                    continue;
                }

                if (i == 0)
                {
                    wheels[i].SetSteerDegrees(fl);
                }
                else if (i == 1)
                {
                    wheels[i].SetSteerDegrees(fr);
                }
                else
                {
                    wheels[i].SetSteerDegrees(0f);
                }
            }
        }

        private void BuildWheels(CarSpriteProfile spriteProfile)
        {
            CarWheelLayout layout = spriteProfile.Wheels;
            // Clear old wheel children
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null && child.name.StartsWith("Wheel_"))
                {
                    if (Application.isPlaying)
                    {
                        Destroy(child.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(child.gameObject);
                    }
                }
            }

            sharedTreadSprite ??= CreateTopDownTreadSprite();
            var list = new System.Collections.Generic.List<CarWheel>(layout.Count);
            Vector2[] centers = layout.LocalCenters;
            int n = Mathf.Min(layout.Count, centers.Length);

            for (int i = 0; i < n; i++)
            {
                string wname = $"Wheel_{i}";
                var go = new GameObject(wname);
                go.transform.SetParent(transform, false);
                CarWheel wheel = go.AddComponent<CarWheel>();
                bool steer = layout.IsSteerIndex(i);
                wheel.Configure(
                    i,
                    steer,
                    centers[i],
                    layout.DiameterM,
                    layout.TreadWidthM,
                    layout.TreadLengthM,
                    sharedTreadSprite,
                    sortingOrder: steer ? 20 : 18);
                list.Add(wheel);
            }

            wheels = list.ToArray();
        }

        private static Sprite CreateTopDownTreadSprite()
        {
            const int w = 16;
            const int h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rubber = new Color(0.07f, 0.07f, 0.09f, 1f);
            Color sidewall = new Color(0.18f, 0.18f, 0.2f, 1f);
            Color groove = new Color(0.12f, 0.12f, 0.14f, 1f);
            Color mark = new Color(0.2f, 0.95f, 0.9f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2f - 1f;
                    float ny = (y + 0.5f) / h * 2f - 1f;
                    float rx = Mathf.Abs(nx);
                    float ry = Mathf.Abs(ny);
                    bool inBody = rx <= 0.92f && ry <= 0.92f
                        && (rx * rx * 0.55f + ry * ry) <= 1.05f;
                    if (!inBody)
                    {
                        tex.SetPixel(x, y, clear);
                        continue;
                    }

                    bool edge = rx > 0.72f || ry > 0.78f;
                    bool g = (y % 4 == 0) && rx < 0.65f;
                    tex.SetPixel(x, y, edge ? sidewall : (g ? groove : rubber));
                    if (x >= w / 2 - 1 && x <= w / 2 && y >= h - 8 && y <= h - 3)
                    {
                        tex.SetPixel(x, y, mark);
                    }
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
