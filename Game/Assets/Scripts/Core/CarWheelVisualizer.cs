using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four overlay tires. Front pair pivots by CarController.WheelState degrees; rear fixed.
    /// </summary>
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
        private Sprite wheelSprite;
        private bool built;

        private void Awake()
        {
            vehicle = GetComponent<CarVehicle>();
            ResolveController();
            BuildIfNeeded();
        }

        private void OnEnable()
        {
            built = false;
            ResolveController();
            BuildIfNeeded();
        }

        private void LateUpdate()
        {
            ResolveController();
            if (!built)
            {
                BuildIfNeeded();
            }

            if (!built || controller == null)
            {
                return;
            }

            CarWheelState state = controller.WheelState;
            SetWheelAngle(0, state.FrontLeftDegrees);
            SetWheelAngle(1, state.FrontRightDegrees);
            SetWheelAngle(2, 0f);
            SetWheelAngle(3, 0f);
        }

        public void Rebuild()
        {
            built = false;
            ResolveController();
            BuildIfNeeded();
        }

        private void ResolveController()
        {
            if (controller == null)
            {
                controller = GetComponent<CarController>();
            }
        }

        private void BuildIfNeeded()
        {
            if (built)
            {
                return;
            }

            vehicle ??= GetComponent<CarVehicle>();
            if (vehicle?.Definition == null)
            {
                return;
            }

            CarDefinition definition = vehicle.Definition;
            CarWheelAxleLayout layout = vehicle.AxleLayout;
            if (!layout.UsesThreeSectionCar)
            {
                layout = CarWheelAxleLayout.FromDefinition(definition);
            }

            if (!layout.UsesThreeSectionCar || layout.TireDiameterWorld <= 0.01f)
            {
                return;
            }

            CarPalette palette = definition.VisualStyle == CarVisualStyle.SpyHunter
                ? CarPalette.Get(definition.PaletteId)
                : CarPalette.FromLegacy(definition);

            // Larger + more elongated = lock angle is obvious at a glance.
            float diameter = Mathf.Max(0.2f, layout.TireDiameterWorld * 1.4f);
            wheelSprite = CompassSquareSprites.CreateWheelSprite(diameter, palette.Wheel);

            Vector2[] locals =
            {
                layout.FrontLeftWheelLocal,
                layout.FrontRightWheelLocal,
                layout.RearLeftWheelLocal,
                layout.RearRightWheelLocal,
            };

            for (int i = 0; i < 4; i++)
            {
                wheels[i] = EnsureWheel(WheelNames[i], locals[i]);
            }

            built = true;
            Debug.Log(
                $"[Wheels] Built on {name}. " +
                $"FL local={locals[0]} FR={locals[1]} diam={diameter:F2}");
        }

        private Transform EnsureWheel(string name, Vector2 localPosition)
        {
            Transform existing = transform.Find(name);
            GameObject go = existing != null
                ? existing.gameObject
                : new GameObject(name);

            if (existing == null)
            {
                go.transform.SetParent(transform, false);
                go.AddComponent<SpriteRenderer>();
            }

            go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            go.transform.localScale = Vector3.one;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = wheelSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 8;
            return go.transform;
        }

        private void SetWheelAngle(int index, float steerDegrees)
        {
            if (wheels[index] == null)
            {
                return;
            }

            // Top-down: +Y hood, Z rotation steers. Negative Z = turn left on screen when car faces up.
            wheels[index].localRotation = Quaternion.Euler(0f, 0f, -steerDegrees);
        }
    }
}
