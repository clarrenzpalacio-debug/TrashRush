using UnityEngine;

namespace TrashRush.UI
{
    /// <summary>
    /// Sounds made in code (no audio files needed), in the same spirit as the game's own
    /// ProceduralAudioGenerator. Used by the Soundscape.
    /// </summary>
    public static class ProceduralSounds
    {
        private const int SampleRate = 44100;

        /// <summary>A soft footstep on grass: a short, muffled burst of noise plus a low thump.</summary>
        public static AudioClip Footstep(int seed, bool sprint)
        {
            int n = (int)(SampleRate * 0.18f);
            float[] d = new float[n];
            System.Random rng = new System.Random(seed);

            float lowpass = 0f;
            float a = sprint ? 0.34f : 0.20f;     // sprinting steps are a little brighter
            float decay = sprint ? 24f : 18f;
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowpass += (noise - lowpass) * a;

                float freq = Mathf.Max(45f, 95f - 200f * t); // the thump sinks in pitch
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 30f);

                float env = Mathf.Exp(-t * decay) * (1f - Mathf.Exp(-t * 900f)); // quick attack, smooth decay
                d[i] = (lowpass * 1.7f + thump * 0.7f) * env * 0.9f;
            }

            return MakeClip("Footstep", d);
        }

        /// <summary>A very short, soft "tick" like a shaker.</summary>
        public static AudioClip Shaker(int seed)
        {
            int n = (int)(SampleRate * 0.07f);
            float[] d = new float[n];
            System.Random rng = new System.Random(seed);

            float previous = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float highpass = noise - previous; // keeps only the bright part
                previous = noise;

                float env = Mathf.Exp(-t * 70f) * (1f - Mathf.Exp(-t * 1500f));
                d[i] = highpass * 0.5f * env;
            }

            return MakeClip("Shaker", d);
        }

        /// <summary>A gentle bell / pluck note.</summary>
        public static AudioClip Bell(float frequency)
        {
            int n = (int)(SampleRate * 1.0f);
            float[] d = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 4.5f) * (1f - Mathf.Exp(-t * 400f));

                float v = Mathf.Sin(2f * Mathf.PI * frequency * t)
                        + 0.45f * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * Mathf.Exp(-t * 7f)
                        + 0.20f * Mathf.Sin(2f * Mathf.PI * frequency * 3f * t) * Mathf.Exp(-t * 10f);

                d[i] = v * 0.35f * env;
            }

            return MakeClip("Bell", d);
        }

        /// <summary>
        /// A clear but friendly "uh-oh" for a wrong bin: two falling notes (about A#4 then D#4) with bright
        /// overtones, so it can be heard on small speakers (the original low buzz could not).
        /// </summary>
        public static AudioClip WrongBin()
        {
            int n = (int)(SampleRate * 0.45f);
            float[] d = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float freq = t < 0.2f ? 466f : 311f;
                float local = t < 0.2f ? t : t - 0.2f;

                float env = Mathf.Exp(-local * 9f) * (1f - Mathf.Exp(-local * 600f));
                float w = 2f * Mathf.PI * freq * t;
                float v = Mathf.Sin(w) + 0.30f * Mathf.Sin(3f * w) + 0.12f * Mathf.Sin(5f * w);

                d[i] = v * env * 0.5f;
            }

            return MakeClip("WrongBin", d);
        }

        /// <summary>A soft wind that can be looped without a click.</summary>
        public static AudioClip WindLoop()
        {
            const float seconds = 4f;
            const float fade = 0.4f;
            int n = (int)(SampleRate * seconds);
            int extra = (int)(SampleRate * fade);

            float[] buf = new float[n + extra];
            System.Random rng = new System.Random(4242);

            float slow = 0f;
            float medium = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                slow += (noise - slow) * 0.015f;
                medium += (noise - medium) * 0.05f;

                float gust = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / seconds); // one gust per loop
                buf[i] = (slow * 7f + medium * 1.5f) * gust * 0.5f;
            }

            // Blend the end into the start so the loop is seamless.
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < extra)
                {
                    float k = i / (float)extra;
                    d[i] = buf[i] * k + buf[n + i] * (1f - k);
                }
                else
                {
                    d[i] = buf[i];
                }
            }

            return MakeClip("Wind", d);
        }

        /// <summary>A short bird call: three quick chirps. Different variants sound a little different.</summary>
        public static AudioClip Bird(int variant)
        {
            float[] baseFreq = { 2500f, 3100f, 3600f };
            float[] sweep = { 700f, -600f, 450f };
            float f0 = baseFreq[variant % baseFreq.Length];
            float sw = sweep[variant % sweep.Length];

            int n = (int)(SampleRate * 0.6f);
            float[] d = new float[n];
            float phase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int syllable = Mathf.FloorToInt(t / 0.18f);
                float local = t - syllable * 0.18f;
                float u = local / 0.1f;

                float value = 0f;
                if (syllable < 3 && u < 1f)
                {
                    float freq = f0 + sw * u + 40f * Mathf.Sin(2f * Mathf.PI * 28f * local); // sweep with a little vibrato
                    phase += 2f * Mathf.PI * freq / SampleRate;
                    float env = Mathf.Sin(Mathf.PI * u);
                    env *= env;
                    value = Mathf.Sin(phase) * env * 0.5f;
                }
                d[i] = value;
            }

            return MakeClip("Bird" + variant, d);
        }

        private static AudioClip MakeClip(string clipName, float[] data)
        {
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
