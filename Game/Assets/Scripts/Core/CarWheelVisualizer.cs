using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Four overlay tires — each pivots around its own center.
    /// Front pair steers with Ackermann angles; rear stays fixed at 0°.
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
        private CarWheelAxleLayout layout;
        private CarSteeringSpec steeringSpec;
        private bool built;
        private bool loggedMissing;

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

            if (!built)
            {
                return;
            }

            // Prefer live controller wheel state; if controller was added after Awake we still
            // re-resolve above. Fall back to computing angles from SteerInput directly.
            if (controller != null)
            {
                ApplyWheelState(controller.WheelState);
                // If physics has not written wheel state yet but steer is non-zero, drive art from input.
                if (Mathf.Abs(controller.SteerInput) > 0.02f
                    && Mathf.Abs(controller.WheelState.EquivalentSteerDegrees) < 0.5f)
                {
                    ApplyWheelState(ComputeFromSteer(controller.SteerInput));
                }
            }
        }

        public void Rebuild()
        {
            built = false;
            loggedMissing = false;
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
            if (vehicle == null)
            {
                return;
            }

            CarDefinition definition = vehicle.Definition;
            if (definition == null)
            {
                return;
            }

            layout = vehicle.AxleLayout;
            if (!layout.UsesThreeSectionCar || layout.TireDiameterWorld <= 0.01f)
            {
                // Still try a fallback layout from the definition for playable cars.
                layout = CarWheelAxleLayout.FromDefinition(definition);
                if (!layout.UsesThreeSectionCar)
                {
                    if (!loggedMissing)
                    {
                        Debug.LogWarning($"[Wheels] No axle layout on {name} — overlay tires skipped.");
                        loggedMissing = true;
                    }

                    return;
                }
            }

            steeringSpec = definition.SteeringSpec;
            CarPalette palette = definition.VisualStyle == CarVisualStyle.SpyHunter
                ? CarPalette.Get(definition.PaletteId)
                : CarPalette.FromLegacy(definition);

            // Slightly oversized so pivot is obvious in portrait lot view.
            float diameter = Mathf.Max(0.16f, layout.TireDiameterWorld * 1.15f);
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
            Debug.Log($"[Wheels] Built 4 overlay tires on {name} (diam={diameter:F2}).");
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
            go.transform.localScale = Vector3.one;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = wheelSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 5;
            return go.transform;
        }

        private CarWheelState ComputeFromSteer(float steerInput)
        {
            return CarSteeringGeometry.ComputeWheelState(
                steerInput,
                steeringSpec,
                layout.TrackWidth,
                layout.Wheelbase);
        }

        private void ApplyWheelState(CarWheelState state)
        {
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

            // Local Z rotation; forward tread notch faces +Y at 0°.
            wheels[index].localRotation = Quaternion.Euler(0f, 0f, -steerDegrees);
        }
    }
}
