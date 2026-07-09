using UnityEngine;

namespace ExpertParkmaster.Core
{
    /// <summary>
    /// Runtime guides on the player car: bumper lines, centerline, and steer arc (ICR).
    /// Helps scale tuning now; can later feed a rear-view / teaching overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public class ParkingGeometryGuides : MonoBehaviour
    {
        [SerializeField] private CarController car;
        [SerializeField] private CarVehicle vehicle;
        [SerializeField] private bool showBumpers = true;
        [SerializeField] private bool showCenterline = true;
        [SerializeField] private bool showSteerArc = true;
        [SerializeField] private int arcSegments = 28;
        [SerializeField] private float arcLengthMeters = 6f;

        private LineRenderer centerLine;
        private LineRenderer frontBumper;
        private LineRenderer rearBumper;
        private LineRenderer steerArc;
        private LineRenderer icrSpoke;

        public void Configure(CarController controller)
        {
            car = controller;
            vehicle = controller != null ? controller.GetComponent<CarVehicle>() : null;
        }

        private void Awake()
        {
            car ??= GetComponent<CarController>();
            vehicle ??= GetComponent<CarVehicle>();
            EnsureLines();
        }

        private void LateUpdate()
        {
            if (car == null)
            {
                return;
            }

            EnsureLines();
            CarDefinition def = vehicle != null ? vehicle.Definition : null;
            float halfL = def != null ? def.WorldLength * 0.5f : GameScale.ToWorld(GameScale.CompactLengthM) * 0.5f;
            float halfW = def != null ? def.WorldWidth * 0.5f : GameScale.ToWorld(GameScale.CompactWidthM) * 0.5f;

            Vector3 origin = transform.position;
            Vector3 forward = transform.up;
            Vector3 right = transform.right;

            if (showCenterline && centerLine != null)
            {
                centerLine.enabled = true;
                centerLine.positionCount = 2;
                centerLine.SetPosition(0, origin - forward * halfL);
                centerLine.SetPosition(1, origin + forward * halfL);
            }

            if (showBumpers)
            {
                if (frontBumper != null)
                {
                    frontBumper.enabled = true;
                    Vector3 front = origin + forward * halfL;
                    frontBumper.positionCount = 2;
                    frontBumper.SetPosition(0, front - right * halfW);
                    frontBumper.SetPosition(1, front + right * halfW);
                }

                if (rearBumper != null)
                {
                    rearBumper.enabled = true;
                    Vector3 rear = origin - forward * halfL;
                    rearBumper.positionCount = 2;
                    rearBumper.SetPosition(0, rear - right * halfW);
                    rearBumper.SetPosition(1, rear + right * halfW);
                }
            }

            if (showSteerArc && steerArc != null && icrSpoke != null)
            {
                DrawSteerArc(origin, forward, right, halfL);
            }
        }

        private void DrawSteerArc(Vector3 origin, Vector3 forward, Vector3 right, float halfLength)
        {
            float r = car.DebugTurnRadius;
            float steerDeg = car.FrontSteerAngleDegrees;
            if (Mathf.Abs(steerDeg) < 0.5f || Mathf.Abs(r) < 0.3f || Mathf.Abs(r) > 40f)
            {
                steerArc.enabled = false;
                icrSpoke.enabled = false;
                return;
            }

            // Rear axle ≈ body center − forward * (halfLength − overhang). Use controller rear plant.
            Vector3 rear = car.DebugPlantWorld;
            Vector3 icr = rear + right * r;

            steerArc.enabled = true;
            icrSpoke.enabled = true;
            icrSpoke.positionCount = 2;
            icrSpoke.SetPosition(0, rear);
            icrSpoke.SetPosition(1, icr);

            // Arc along the circle the front axle rides (radius |front−ICR|).
            Vector3 frontAxle = origin + forward * (halfLength * 0.55f);
            Vector3 fromIcr = frontAxle - icr;
            float radius = fromIcr.magnitude;
            if (radius < 0.2f)
            {
                radius = Mathf.Abs(r);
            }

            float startAngle = Mathf.Atan2(fromIcr.y, fromIcr.x);
            // Sweep in direction of motion (sign of ω / longSpeed).
            float sweep = arcLengthMeters / Mathf.Max(0.5f, radius);
            if (car.DebugLongSpeed < 0f)
            {
                sweep = -sweep;
            }

            // Match Unity ω sign: right lock → CW when going forward.
            if (steerDeg > 0f)
            {
                sweep = -Mathf.Abs(sweep) * Mathf.Sign(car.DebugLongSpeed == 0f ? 1f : car.DebugLongSpeed);
            }
            else
            {
                sweep = Mathf.Abs(sweep) * Mathf.Sign(car.DebugLongSpeed == 0f ? 1f : -car.DebugLongSpeed);
            }

            int n = Mathf.Max(8, arcSegments);
            steerArc.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float a = startAngle + sweep * t;
                Vector3 p = icr + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                steerArc.SetPosition(i, p);
            }
        }

        private void EnsureLines()
        {
            centerLine = EnsureLine("Guide_Centerline", new Color(1f, 1f, 1f, 0.55f), 0.04f, centerLine);
            frontBumper = EnsureLine("Guide_FrontBumper", new Color(0.2f, 1f, 0.4f, 0.7f), 0.05f, frontBumper);
            rearBumper = EnsureLine("Guide_RearBumper", new Color(1f, 0.55f, 0.15f, 0.7f), 0.05f, rearBumper);
            steerArc = EnsureLine("Guide_SteerArc", new Color(1f, 0.3f, 1f, 0.75f), 0.06f, steerArc);
            icrSpoke = EnsureLine("Guide_IcrSpoke", new Color(0.6f, 0.4f, 1f, 0.5f), 0.03f, icrSpoke);
        }

        private LineRenderer EnsureLine(string name, Color color, float width, LineRenderer existing)
        {
            if (existing != null)
            {
                return existing;
            }

            Transform child = transform.Find(name);
            GameObject go = child != null ? child.gameObject : new GameObject(name);
            if (child == null)
            {
                go.transform.SetParent(transform, false);
            }

            var lr = go.GetComponent<LineRenderer>();
            if (lr == null)
            {
                lr = go.AddComponent<LineRenderer>();
            }

            lr.useWorldSpace = true;
            lr.loop = false;
            lr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = color;
            lr.endColor = color;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 2;
            lr.sortingOrder = 40;
            return lr;
        }
    }
}
