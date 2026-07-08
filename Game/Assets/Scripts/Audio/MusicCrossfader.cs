using System.Collections;
using ExpertParkmaster.Training;
using UnityEngine;

namespace ExpertParkmaster.Audio
{
    /// <summary>
    /// Crossfades Music(0) -> Music(1) style beds. Assign AudioClips in Inspector or load from Resources/MusicBeds/.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicCrossfader : MonoBehaviour
    {
        [SerializeField] private AudioSource sourceA;
        [SerializeField] private AudioSource sourceB;
        [SerializeField] private float crossfadeSeconds = 2.5f;
        [SerializeField] private MusicBedId startBed = MusicBedId.LouisianaSwampRock;
        [SerializeField] private TrainingModeManager trainingMode;

        private bool aIsActive = true;
        private MusicBedId currentBed;

        public MusicBedId CurrentBed => currentBed;

        public void Configure(TrainingModeManager modeManager)
        {
            trainingMode = modeManager;
        }

        private void Awake()
        {
            EnsureSources();
            PlayBed(startBed, immediate: true);
        }

        private void Update()
        {
            if (trainingMode == null)
            {
                return;
            }

            MusicBedId lessonBed = MusicBedCatalog.GetDefaultForLesson(trainingMode.ActiveLesson);
            if (lessonBed != currentBed)
            {
                PlayBed(lessonBed);
            }
        }

        public void PlayBed(MusicBedId bed, bool immediate = false)
        {
            AudioClip clip = LoadClip(bed);
            if (clip == null)
            {
                Debug.LogWarning($"[Music] Missing clip for {bed} — add {MusicBedCatalog.GetFileName(bed)} to Resources/MusicBeds/");
                return;
            }

            currentBed = bed;
            if (immediate)
            {
                sourceA.clip = clip;
                sourceA.volume = 0.65f;
                sourceA.loop = true;
                sourceA.Play();
                aIsActive = true;
                sourceB.Stop();
                return;
            }

            StartCoroutine(CrossfadeTo(clip));
        }

        private IEnumerator CrossfadeTo(AudioClip nextClip)
        {
            AudioSource fadeOut = aIsActive ? sourceA : sourceB;
            AudioSource fadeIn = aIsActive ? sourceB : sourceA;
            aIsActive = !aIsActive;

            fadeIn.clip = nextClip;
            fadeIn.loop = true;
            fadeIn.volume = 0f;
            fadeIn.Play();

            float elapsed = 0f;
            float startOut = fadeOut.volume;
            while (elapsed < crossfadeSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / crossfadeSeconds);
                fadeOut.volume = Mathf.Lerp(startOut, 0f, t);
                fadeIn.volume = Mathf.Lerp(0f, 0.65f, t);
                yield return null;
            }

            fadeOut.Stop();
            fadeOut.volume = 0f;
            fadeIn.volume = 0.65f;
        }

        private void EnsureSources()
        {
            if (sourceA == null)
            {
                sourceA = GetComponent<AudioSource>();
            }

            if (sourceB == null)
            {
                sourceB = gameObject.AddComponent<AudioSource>();
            }

            sourceA.playOnAwake = false;
            sourceB.playOnAwake = false;
        }

        private static AudioClip LoadClip(MusicBedId bed)
        {
            string file = System.IO.Path.GetFileNameWithoutExtension(MusicBedCatalog.GetFileName(bed));
            return Resources.Load<AudioClip>($"MusicBeds/{file}");
        }
    }
}