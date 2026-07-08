using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four overlay tires — each pivots around its own center.
    /// Front pair steers with Ackermann angles from CarController; rear stays fixed at 0°.
    /// Body sprites for three-section cars skip baked wheels so these overlays are the truth.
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
        private Color wheelColor = Color.black;
        private bool built;

        private void Awake()
        {
            vehicle = GetComponent<CarVehicle>();
            controller = GetComponent<CarController>();
            BuildIfNeeded();
        }

        private void OnEnable()
        {
            // Definition / palette may land after spawn ApplyKind — rebuild once live.
            built = false;
            BuildIfNeeded();
        }

        private void LateUpdate()
        {
            if (!built)
            {
                BuildIfNeeded();
            }

            if (!built)
            {
                return;
            }

            if (controller != null)
            {
                ApplyWheelState(controller.WheelState);
            }
            else
            {
                ApplyWheelState(CarWheelState.Straight);
            }
        }

        public void Rebuild()
        {
            built = false;
            BuildIfNeeded();
        }

        private void BuildIfNeeded()
        {
            if (built || vehicle == null)
            {
                return;
            }

            CarDefinition definition = vehicle.Definition;
            if (definition == null)
            {
                return;
            }

            // Overlay tires only where body art leaves wheel wells empty.
            if (!definition.UsesThreeSectionBody)
            {
                return;
            }

            CarWheelAxleLayout layout = vehicle.AxleLayout;
            if (!layout.UsesThreeSectionCar || layout.TireDiameterWorld <= 0.01f)
            {
                return;
            }

            CarPalette palette = definition.VisualStyle == CarVisualStyle.SpyHunter
                ? CarPalette.Get(definition.PaletteId)
                : CarPalette.FromLegacy(definition);
            wheelColor = palette.Wheel;
            wheelSprite = CompassSquareSprites.CreateWheelSprite(layout.TireDiameterWorld, wheelColor);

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
        }

        private Transform EnsureWheel(string name, Vector2 localPosition)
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
                go.AddComponent<SpriteRenderer>();
            }

            go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = wheelSprite;
            renderer.color = Color.white; // color baked into sprite; keep white so highlight stays visible
            renderer.sortingOrder = 3;
            return go.transform;
        }

        private void ApplyWheelState(CarWheelState state)
        {
            // Fronts: independent Ackermann angles. Rears: always 0° (no rear-steer on passenger).
            SetWheelAngle(0, state.FrontLeftDegrees);
            SetWheelAngle(1, state.FrontRightDegrees);
            SetWheelAngle(2, 0f);
            SetWheelAngle(3, 0f);
        }

        private void SetWheelAngle(int index, float steerDegrees)
        {
            if (wheels[index] == null)
            {
                return;
            }

            // Local +Z rotation; sprite forward notch faces +Y when angle is 0.
            wheels[index].localRotation = Quaternion.Euler(0f, 0f, -steerDegrees);
        }
    }
}