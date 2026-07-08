using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Rotates parking success quotes and exposes a share hook for mobile later.
    /// </summary>
    public class TestimonialRotator : MonoBehaviour
    {
        [SerializeField] private Text quoteText;
        [SerializeField] private float rotateIntervalSeconds = 6f;
        [SerializeField] private string[] quotes =
        {
            "I parallel parked so clean the examiner asked if I was a NPC.",
            "Forge Flugelmeister called my S-curve 'poetry with tire smoke.'",
            "My bumper kissed the curb once. We are not speaking.",
            "Passed the road test. Still can't merge on the highway. One boss fight at a time.",
            "New Winners Every Week — put Franklin Square on the map!",
            "The yellow lead car is rude. I parked behind it anyway.",
            "Inch lesson unlocked my soul. And my wallet. Worth it.",
        };

        private int index;

        public void Configure(Text targetText)
        {
            quoteText = targetText;
        }

        private void OnEnable()
        {
            ShowCurrent();
            StartCoroutine(RotateLoop());
        }

        private IEnumerator RotateLoop()
        {
            var wait = new WaitForSeconds(rotateIntervalSeconds);
            while (enabled)
            {
                yield return wait;
                index = (index + 1) % quotes.Length;
                ShowCurrent();
            }
        }

        private void ShowCurrent()
        {
            if (quoteText != null && quotes.Length > 0)
            {
                quoteText.text = quotes[index];
            }
        }

        public void ShareCurrentTestimonial()
        {
            string message = quotes.Length > 0 ? quotes[index] : "Expert Parkmaster Mania";
#if UNITY_ANDROID || UNITY_IOS
            Debug.Log($"[Share] TODO native share sheet: {message}");
#else
            GUIUtility.systemCopyBuffer = message;
            Debug.Log($"[Share] Copied to clipboard: {message}");
#endif
        }
    }
}