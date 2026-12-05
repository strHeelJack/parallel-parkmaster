using UnityEngine;

namespace ExpertParkmaster.Audio
{
    /// <summary>
    /// Lightweight SFX for driving feel. Uses procedurally generated clips so the project
    /// ships without external WAV packs. Settle = soft thud; collision = abrasive scrape/hit.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class GameSfx : MonoBehaviour
    {
        public static GameSfx Current { get; private set; }

        [SerializeField] [Range(0f, 1f)] private float masterVolume = 0.85f;
        [SerializeField] [Range(0f, 1f)] private float settleVolume = 0.45f;
        [SerializeField] [Range(0f, 1f)] private float curbVolume = 0.7f;
        [SerializeField] [Range(0f, 1f)] private float crashVolume = 0.9f;

        private AudioSource oneShot;
        private AudioClip settleClip;
        private AudioClip curbClip;
        private AudioClip crashClip;

        public static GameSfx Ensure()
        {
            if (Current != null)
            {
                return Current;
            }

            GameSfx found = FindFirstObjectByType<GameSfx>();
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

            Current = systems.GetComponent<GameSfx>() ?? systems.AddComponent<GameSfx>();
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
            oneShot = gameObject.GetComponent<AudioSource>();
            if (oneShot == null)
            {
                oneShot = gameObject.AddComponent<AudioSource>();
            }

            oneShot.playOnAwake = false;
            oneShot.loop = false;
            oneShot.spatialBlend = 0f;
            BuildClipsIfNeeded();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        public void PlaySettle()
        {
            Play(settleClip, settleVolume, pitchJitter: 0.04f);
        }

        public void PlayCurb()
        {
            Play(curbClip, curbVolume, pitchJitter: 0.08f);
        }

        public void PlayCrash()
        {
            Play(crashClip, crashVolume, pitchJitter: 0.1f);
        }

        private void Play(AudioClip clip, float volume, float pitchJitter)
        {
            if (clip == null || oneShot == null)
            {
                return;
            }

            oneShot.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            oneShot.PlayOneShot(clip, Mathf.Clamp01(masterVolume * volume));
        }

        private void BuildClipsIfNeeded()
        {
            if (settleClip == null)
            {
                // Soft low thump — natural stop / weight transfer.
                settleClip = Synth.Thud("sfx_settle", 0.09f, 95f, 0.55f, noise: 0.15f);
            }

            if (curbClip == null)
            {
                // Sharp scrape + grit — abrasive curb kiss.
                curbClip = Synth.AbrasiveHit("sfx_curb", 0.14f, 220f, grit: 0.75f);
            }

            if (crashClip == null)
            {
                // Longer harsh impact — lead car collision.
                crashClip = Synth.AbrasiveHit("sfx_crash", 0.22f, 140f, grit: 0.95f);
            }
        }

        /// <summary>Tiny procedural synth (no asset files).</summary>
        private static class Synth
        {
            private const int SampleRate = 22050;

            public static AudioClip Thud(string name, float seconds, float hz, float punch, float noise)
            {
                int n = Mathf.Max(64, Mathf.RoundToInt(seconds * SampleRate));
                float[] data = new float[n];
                System.Random rng = new System.Random(name.GetHashCode());
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * 28f) * punch;
                    float tone = Mathf.Sin(2f * Mathf.PI * hz * t);
                    // Soften with a lower sub.
                    float sub = Mathf.Sin(2f * Mathf.PI * (hz * 0.5f) * t) * 0.6f;
                    float grit = ((float)rng.NextDouble() * 2f - 1f) * noise * Mathf.Exp(-t * 40f);
                    data[i] = Mathf.Clamp((tone + sub) * env + grit, -1f, 1f) * 0.9f;
                }

                AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
                clip.SetData(data, 0);
                return clip;
            }

            public static AudioClip AbrasiveHit(string name, float seconds, float baseHz, float grit)
            {
                int n = Mathf.Max(64, Mathf.RoundToInt(seconds * SampleRate));
                float[] data = new float[n];
                System.Random rng = new System.Random(name.GetHashCode() ^ 0x5f3759df);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    // Dual envelope: hard attack + longer scrape tail.
                    float attack = Mathf.Exp(-t * 55f);
                    float scrape = Mathf.Exp(-t * 12f) * 0.65f;
                    float env = Mathf.Max(attack, scrape);

                    float metal = Mathf.Sin(2f * Mathf.PI * baseHz * t)
                        + 0.45f * Mathf.Sin(2f * Mathf.PI * baseHz * 2.7f * t)
                        + 0.25f * Mathf.Sin(2f * Mathf.PI * baseHz * 5.1f * t);

                    // Harsh band-limited noise (abrasive).
                    float noise = 0f;
                    for (int k = 0; k < 3; k++)
                    {
                        noise += ((float)rng.NextDouble() * 2f - 1f);
                    }

                    noise = (noise / 3f) * grit;

                    // Occasional click spikes for bumper / plastic.
                    float click = (rng.NextDouble() < 0.012) ? (float)rng.NextDouble() * attack * 0.8f : 0f;

                    data[i] = Mathf.Clamp((metal * 0.35f + noise) * env + click, -1f, 1f);
                }

                AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
                clip.SetData(data, 0);
                return clip;
            }
        }
    }
}
