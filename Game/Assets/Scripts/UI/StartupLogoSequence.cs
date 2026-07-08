using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Fades through company / partner logos on boot. Replace Image sprites in Inspector later.
    /// </summary>
    public class StartupLogoSequence : MonoBehaviour
    {
        [SerializeField] private Image logoImage;
        [SerializeField] private Text logoCaption;
        [SerializeField] private float holdSeconds = 1.1f;
        [SerializeField] private float fadeSeconds = 0.35f;
        [SerializeField] private string[] companyNames =
        {
            "Expert Parkmaster",
            "ParallelParkmaster's ParkMania",
            "Forge Flugelmeister Driving School",
            "Powered by Unity 6",
        };
        [SerializeField] private Color[] logoColors =
        {
            new Color(0.36f, 0.12f, 0.52f),
            new Color(0.85f, 0.2f, 0.18f),
            new Color(0.2f, 0.45f, 0.85f),
            new Color(0.12f, 0.14f, 0.18f),
        };

        public void Play(System.Action onComplete)
        {
            StartCoroutine(RunSequence(onComplete));
        }

        private IEnumerator RunSequence(System.Action onComplete)
        {
            gameObject.SetActive(true);
            int count = Mathf.Min(companyNames.Length, logoColors.Length);
            for (int i = 0; i < count; i++)
            {
                yield return ShowLogo(companyNames[i], logoColors[i]);
                yield return new WaitForSeconds(holdSeconds);
            }

            yield return FadeOut();
            gameObject.SetActive(false);
            onComplete?.Invoke();
        }

        private IEnumerator ShowLogo(string name, Color color)
        {
            if (logoCaption != null)
            {
                logoCaption.text = name;
            }

            if (logoImage != null)
            {
                logoImage.color = new Color(color.r, color.g, color.b, 0f);
                float elapsed = 0f;
                while (elapsed < fadeSeconds)
                {
                    elapsed += Time.deltaTime;
                    float a = Mathf.Clamp01(elapsed / fadeSeconds);
                    logoImage.color = new Color(color.r, color.g, color.b, a);
                    yield return null;
                }
            }
        }

        private IEnumerator FadeOut()
        {
            if (logoImage == null)
            {
                yield break;
            }

            Color start = logoImage.color;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(elapsed / fadeSeconds);
                logoImage.color = new Color(start.r, start.g, start.b, a);
                yield return null;
            }
        }
    }
}