using ExpertParkmaster.Audio;
using ExpertParkmaster.Haptics;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpertParkmaster.Input
{
    public class PedalTouchInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum PedalZone
        {
            Forward,
            Reverse,
            Brake
        }

        [SerializeField] private PedalZone zone = PedalZone.Forward;
        [SerializeField] private CarInputAggregator inputAggregator;

        private bool isHeld;

        public void Configure(CarInputAggregator aggregator, PedalZone pedalZone)
        {
            inputAggregator = aggregator;
            zone = pedalZone;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isHeld = true;
            if (zone == PedalZone.Brake)
            {
                return;
            }

            // Same browser tap that presses the pedal, so audio and vibration are allowed to start.
            GameSfx.Ensure().SetThrottle(1f);
            if (HapticSettings.Enabled && HapticSettings.Mode == HapticMode.Full)
            {
                HapticService.Current.SetEngineRumble(0.55f * HapticSettings.Intensity);
            }
        }

        public void OnPointerUp(PointerEventData eventData) => isHeld = false;

        private void OnDisable() => isHeld = false;

        private void Update()
        {
            if (inputAggregator == null || !isHeld)
            {
                return;
            }

            switch (zone)
            {
                case PedalZone.Forward:
                    // Accelerator only — direction from TransmissionController gear.
                    inputAggregator.SetGas(1f);
                    break;
                case PedalZone.Reverse:
                    // Legacy: force Reverse gear + gas while held (old REV button).
                    TransmissionController.Ensure().SetGear(TransmissionGear.Reverse);
                    inputAggregator.SetGas(1f);
                    break;
                case PedalZone.Brake:
                    inputAggregator.SetBrake(1f);
                    break;
            }
        }
    }
}