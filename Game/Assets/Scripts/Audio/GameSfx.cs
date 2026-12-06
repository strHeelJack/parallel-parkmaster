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
        private AudioSource engine;
        private AudioClip settleClip;
        private AudioClip curbClip;
        private AudioClip crashClip;
        private AudioClip engineClip;
        private float engineThrottle;
        private float enginePitch = 0.8f;
        private float engineVolume;
        private float engineDuckUntil;
        private bool engineAudible;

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
            EnsureEngineSource();
        }

        private void Update()
        {
            if (engine == null)
            {
                return;
            }

            // Sweep up while the pedal is down, fall off when it lifts.
            float targetPitch = Mathf.Lerp(0.82f, 1.85f, engineThrottle);
            float targetVolume = engineThrottle < 0.04f
                ? 0f
                : Mathf.Lerp(0.22f, 0.58f, engineThrottle) * masterVolume;
            if (Time.unscaledTime < engineDuckUntil)
            {
                targetVolume *= 0.2f;
            }

            enginePitch = Mathf.MoveTowards(enginePitch, targetPitch, Time.unscaledDeltaTime * 2.6f);
            engineVolume = Mathf.MoveTowards(engineVolume, targetVolume, Time.unscaledDeltaTime * 2.4f);
            engine.pitch = enginePitch;
            engine.volume = engineVolume;

            bool want = engineVolume > 0.01f;
            if (want && !engineAudible)
            {
                engine.Play();
                engineAudible = true;
            }
            else if (!want && engineAudible && engineThrottle < 0.04f && engineVolume <= 0.01f)
            {
                engine.Stop();
                engineAudible = false;
                enginePitch = 0.82f;
            }
        }

        /// <summary>0 = silent. 1 = held gas or reverse pedal. Pitch rises into a rev.</summary>
        public void SetThrottle(float throttle01)
        {
            engineThrottle = Mathf.Clamp01(Mathf.Abs(throttle01));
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
            engineDuckUntil = Time.unscaledTime + 0.3f;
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

            if (engineClip == null)
            {
                engineClip = Synth.EngineLoop("sfx_engine");
            }
        }

        private void EnsureEngineSource()
        {
            if (engine != null)
            {
                return;
            }

            engine = gameObject.AddComponent<AudioSource>();
            engine.playOnAwake = false;
            engine.loop = true;
            engine.spatialBlend = 0f;
            engine.volume = 0f;
            engine.pitch = 0.82f;
            engine.clip = engineClip;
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

            /// <summary>
            /// Seamless idle loop. Pitch on the source sweeps it up into a rev.
            /// Frequencies are whole cycles in 0.5s so the loop point does not click.
            /// </summary>
            public static AudioClip EngineLoop(string name)
            {
                const float seconds = 0.5f;
                int n = Mathf.RoundToInt(seconds * SampleRate);
                float[] data = new float[n];
                const float firingHz = 28f;

                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float frac = (t * firingHz) - Mathf.Floor(t * firingHz);
                    float pop = Mathf.Pow(1f - frac, 4f);
                    float hum = Mathf.Sin(2f * Mathf.PI * 28f * t) * 0.46f
                        + Mathf.Sin(2f * Mathf.PI * 56f * t) * 0.32f
                        + Mathf.Sin(2f * Mathf.PI * 84f * t) * 0.12f
                        + Mathf.Sin(2f * Mathf.PI * 112f * t) * 0.08f;
                    data[i] = Mathf.Clamp(hum * (0.38f + 0.62f * pop), -1f, 1f) * 0.9f;
                }

                AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
                clip.SetData(data, 0);
                return clip;
            }
        }
    }
}
