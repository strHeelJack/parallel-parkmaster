using ExpertParkmaster.Audio;
using ExpertParkmaster.Haptics;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExpertParkmaster.Input
{
    /// <summary>
    /// Left-thumb gas/brake zones for portrait play.
    /// </summary>
    public class GasBrakeTouchInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum PedalZone
        {
            Gas,
            Brake
        }

        [SerializeField] private PedalZone zone = PedalZone.Gas;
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
            if (zone != PedalZone.Gas)
            {
                return;
            }

            GameSfx.Ensure().SetThrottle(1f);
            if (HapticSettings.Enabled && HapticSettings.Mode == HapticMode.Full)
            {
                HapticService.Current.SetEngineRumble(0.55f * HapticSettings.Intensity);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isHeld = false;
        }

        private void OnDisable()
        {
            isHeld = false;
        }

        private void Update()
        {
            // Only write while held — never push 0 (would clobber keyboard/trackball same frame).
            if (inputAggregator == null || !isHeld)
            {
                return;
            }

            if (zone == PedalZone.Gas)
            {
                inputAggregator.SetGas(1f);
            }
            else
            {
                inputAggregator.SetBrake(1f);
            }
        }
    }
}