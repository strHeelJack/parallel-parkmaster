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

        public void OnPointerDown(PointerEventData eventData) => isHeld = true;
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
                    inputAggregator.SetForward(1f);
                    break;
                case PedalZone.Reverse:
                    inputAggregator.SetReverse(1f);
                    break;
                case PedalZone.Brake:
                    inputAggregator.SetBrake(1f);
                    break;
            }
        }
    }
}