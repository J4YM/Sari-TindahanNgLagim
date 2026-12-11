using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Simple stand-in sounds made from math, so the audio tells work before real recordings exist.
    /// If a TellSO has its own audioClip, that is used instead (see AudioTell).
    /// Each clip is built once and cached.
    /// </summary>
    public static class ProceduralSounds
    {
        private const int Rate = 22050;
        private static AudioClip clop, tikTik, babyCry, clatter, ball, clang, typeTick, thunder, rumble, drone;

        /// <summary>Hooves on concrete: "clop-clop ... clop-clop".</summary>
        public static AudioClip Clop() => clop != null ? clop : clop = Build("Clop", 1.2f, (data) =>
        {
            foreach (float start in new[] { 0f, 0.22f, 0.6f, 0.82f })
                Add(data, start, 0.14f, t => Mathf.Sin(2f * Mathf.PI * (190f - 400f * t) * t) * Mathf.Exp(-t * 28f) * 0.9f
                                              + (Random.value * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.5f);
        });

        /// <summary>Dry, high "tik-tik-tik" ticks (the Aswang).</summary>
        public static AudioClip TikTik() => tikTik != null ? tikTik : tikTik = Build("TikTik", 1.6f, (data) =>
        {
            foreach (float start in new[] { 0f, 0.14f, 0.28f })
                Add(data, start, 0.05f, t => Mathf.Sin(2f * Mathf.PI * 2600f * t) * Mathf.Exp(-t * 110f) * 0.8f);
        });

        /// <summary>A baby's cry: two rising "waaah" bursts with a wobble.</summary>
        public static AudioClip BabyCry() => babyCry != null ? babyCry : babyCry = Build("BabyCry", 2.6f, (data) =>
        {
            foreach (float start in new[] { 0.1f, 1.4f })
                Add(data, start, 1.0f, t =>
                {
                    float pitch = 420f + 260f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.0f)) + 14f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                    float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.0f));
                    float ph = 2f * Mathf.PI * pitch * t;
                    return (Mathf.Sin(ph) + 0.5f * Mathf.Sin(2f * ph) + 0.25f * Mathf.Sin(3f * ph)) * env * 0.45f;
                });
        });

        /// <summary>A wooden cross (or stick) falling and rattling on the floor.</summary>
        public static AudioClip Clatter() => clatter != null ? clatter : clatter = Build("Clatter", 1.0f, (data) =>
        {
            float[] when = { 0f, 0.11f, 0.2f, 0.27f, 0.32f, 0.355f };
            float[] loud = { 1f, 0.7f, 0.5f, 0.35f, 0.25f, 0.15f };
            for (int i = 0; i < when.Length; i++)
            {
                float a = loud[i];
                Add(data, when[i], 0.2f, t => (Mathf.Sin(2f * Mathf.PI * (260f - 500f * t) * t) * 0.7f + (Random.value * 2f - 1f) * 0.6f) * Mathf.Exp(-t * 30f) * a);
            }
        });

        /// <summary>A ball bouncing on the floor, the bounces getting quicker and softer.</summary>
        public static AudioClip Ball() => ball != null ? ball : ball = Build("Ball", 1.7f, (data) =>
        {
            float t0 = 0f, gap = 0.5f, a = 1f;
            while (t0 < 1.5f)
            {
                float amp = a;
                Add(data, t0, 0.25f, t => Mathf.Sin(2f * Mathf.PI * (130f - 120f * t) * t) * Mathf.Exp(-t * 22f) * amp);
                t0 += gap; gap *= 0.68f; a *= 0.72f;
            }
        });

        /// <summary>A metal pan or can knocked over: a ringing clang.</summary>
        public static AudioClip Clang() => clang != null ? clang : clang = Build("Clang", 1.8f, (data) =>
        {
            Add(data, 0f, 1.7f, t =>
            {
                float v = 0f;
                foreach (float hz in new[] { 520f, 1130f, 1790f, 2430f }) v += Mathf.Sin(2f * Mathf.PI * hz * t) * Mathf.Exp(-t * (hz / 260f));
                return (v * 0.3f + (Random.value * 2f - 1f) * Mathf.Exp(-t * 80f)) * 0.9f;
            });
        });

        /// <summary>A thunderclap: a sharp crack, then a long low roll that fades away (about 5 seconds).</summary>
        public static AudioClip Thunder() => thunder != null ? thunder : thunder = Build("Thunder", 5f, (data) =>
        {
            float low = 0f;   // the rumble is noise passed through a slow filter, so it sounds deep
            Add(data, 0f, 5f, t =>
            {
                float noise = Random.value * 2f - 1f;
                low += (noise - low) * 0.02f;
                float crack = noise * Mathf.Exp(-t * 14f) * 1.2f;                       // the bright snap
                float roll = low * 9f * Mathf.Exp(-t * 0.7f) * (0.6f + 0.4f * Mathf.Sin(t * 9f));   // the long rolling boom
                float boom = Mathf.Sin(2f * Mathf.PI * (55f - 8f * t) * t) * Mathf.Exp(-t * 1.6f) * 0.7f;
                return Mathf.Clamp(crack + roll + boom, -1f, 1f);
            });
        });

        /// <summary>A short low growl and a tearing sound: the moment Berto changes (about 2.5 seconds).</summary>
        public static AudioClip Rumble() => rumble != null ? rumble : rumble = Build("Rumble", 2.6f, (data) =>
        {
            float low = 0f;
            Add(data, 0f, 2.6f, t =>
            {
                float noise = Random.value * 2f - 1f;
                low += (noise - low) * 0.05f;
                float swell = Mathf.Clamp01(t / 0.6f) * Mathf.Exp(-Mathf.Max(0f, t - 1.4f) * 2.5f);
                float growl = Mathf.Sin(2f * Mathf.PI * (48f + 6f * Mathf.Sin(t * 7f)) * t) * 0.6f;
                return (low * 5f + growl) * swell * 0.8f;
            });
        });

        /// <summary>A very low, slowly pulsing hum that loops. Plays under the first part of the ending.</summary>
        public static AudioClip Drone() => drone != null ? drone : drone = Build("Drone", 4f, (data) =>
        {
            // Whole number of cycles in 4 seconds, so the loop has no click.
            Add(data, 0f, 4f, t =>
                (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.3f)
                * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.5f * t)));
        });

        /// <summary>One tiny dry click, played for each typed letter (an old typewriter / keyboard feel).</summary>
        public static AudioClip TypeTick() => typeTick != null ? typeTick : typeTick = Build("TypeTick", 0.04f, (data) =>
        {
            Add(data, 0f, 0.035f, t => (Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.6f + (Random.value * 2f - 1f) * 0.5f) * Mathf.Exp(-t * 170f));
        });

        private static AudioClip Build(string name, float seconds, System.Action<float[]> fill)
        {
            var data = new float[(int)(seconds * Rate)];
            fill(data);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Mixes a short sound (a function of seconds since its start) into the buffer.
        private static void Add(float[] data, float start, float length, System.Func<float, float> sound)
        {
            int first = (int)(start * Rate);
            int count = (int)(length * Rate);
            for (int i = 0; i < count && first + i < data.Length; i++)
                data[first + i] += sound(i / (float)Rate);
        }
    }
}
