using ExpertParkmaster.Input;
using ExpertParkmaster.Training;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// One small start tip. It goes away the moment the car gets gas.
    /// </summary>
    public class VikingInstructorUI : MonoBehaviour
    {
        public const string StartTip =
            "Use gas, brake and directions to parallel park behind the vehicle!";

        [SerializeField] private Text bannerText;
        private CarInputAggregator input;
        private bool dismissed;

        public void Configure(Text text, TrainingModeManager modeManager)
        {
            bannerText = text;
            ShowTip();
        }

        private void ShowTip()
        {
            if (bannerText == null)
            {
                return;
            }

            bannerText.text = StartTip;
            bannerText.fontSize = 16;
            bannerText.alignment = TextAnchor.MiddleCenter;
            bannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bannerText.verticalOverflow = VerticalWrapMode.Overflow;
            bannerText.raycastTarget = false;

            RectTransform rect = bannerText.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.93f);
            rect.anchorMax = new Vector2(0.5f, 0.93f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(620f, 64f);
            bannerText.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (dismissed || bannerText == null)
            {
                return;
            }

            input ??= FindAnyObjectByType<CarInputAggregator>();
            if (input == null)
            {
                return;
            }

            if (input.LastGas > 0.05f || Mathf.Abs(input.LastThrottle) > 0.05f)
            {
                bannerText.gameObject.SetActive(false);
                dismissed = true;
            }
        }
    }
}