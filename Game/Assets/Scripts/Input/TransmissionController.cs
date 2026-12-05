using System;
using UnityEngine;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Shared gear state for keyboard (U/I/O/P), vertical UI selector, and input aggregator.
    /// </summary>
    [DefaultExecutionOrder(-180)]
    public class TransmissionController : MonoBehaviour
    {
        public static TransmissionController Current { get; private set; }

        [SerializeField] private TransmissionGear gear = TransmissionGear.Drive;

        public TransmissionGear Gear => gear;

        public event Action<TransmissionGear> GearChanged;

        public static TransmissionController Ensure()
        {
            if (Current != null)
            {
                return Current;
            }

            TransmissionController found = FindFirstObjectByType<TransmissionController>();
            if (found != null)
            {
                Current = found;
                return found;
            }

            GameObject systems = GameObject.Find("Systems");
            if (systems == null)
            {
                systems = new GameObject("Systems");
            }

            Current = systems.GetComponent<TransmissionController>()
                ?? systems.AddComponent<TransmissionController>();
            return Current;
        }

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(this);
                return;
            }

            Current = this;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        public void SetGear(TransmissionGear next)
        {
            if (gear == next)
            {
                return;
            }

            gear = next;
            Debug.Log($"[Gear] → {gear}");
            GearChanged?.Invoke(gear);
        }

        public void CycleGear()
        {
            // Order on vertical stick: R → N → D → P → R
            SetGear(gear switch
            {
                TransmissionGear.Reverse => TransmissionGear.Neutral,
                TransmissionGear.Neutral => TransmissionGear.Drive,
                TransmissionGear.Drive => TransmissionGear.Park,
                _ => TransmissionGear.Reverse,
            });
        }

        public static string Label(TransmissionGear g) => g switch
        {
            TransmissionGear.Reverse => "R",
            TransmissionGear.Neutral => "N",
            TransmissionGear.Drive => "D",
            TransmissionGear.Park => "P",
            _ => "?",
        };

        public static string LongLabel(TransmissionGear g) => g switch
        {
            TransmissionGear.Reverse => "REVERSE",
            TransmissionGear.Neutral => "NEUTRAL",
            TransmissionGear.Drive => "DRIVE",
            TransmissionGear.Park => "PARK",
            _ => "?",
        };
    }
}
