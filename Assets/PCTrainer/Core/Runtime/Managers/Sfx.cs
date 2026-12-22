using System.Collections.Generic;
using UnityEngine;

namespace PCTrainer
{
    /// <summary>Small procedural sound effects (no audio files needed).</summary>
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public static void Good() => Play(Tone("good", 660f, 990f, 0.18f, 0.35f, false));
        public static void Bad() => Play(Tone("bad", 220f, 150f, 0.25f, 0.18f, true));
        public static void Click() => Play(Tone("click", 1400f, 900f, 0.04f, 0.25f, false));
        public static void Beep() => Play(Tone("beep", 1800f, 1800f, 0.08f, 0.2f, false));
        public static void Honk() => Play(Tone("honk", 330f, 320f, 0.45f, 0.15f, true));
        public static void Alarm() => Play(Tone("alarm", 900f, 600f, 0.4f, 0.2f, true));
        public static void Whoosh() => Play(Tone("whoosh", 300f, 120f, 0.12f, 0.08f, false));

        static void Play(AudioClip c) => GameManager.Instance.PlayClip(c);

        static AudioClip Tone(string key, float f0, float f1, float duration, float volume, bool square)
        {
            if (cache.TryGetValue(key, out var clip) && clip) return clip;
            const int rate = 44100;
            int n = Mathf.Max(1, (int)(rate * duration));
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float f = Mathf.Lerp(f0, f1, k);
                phase += 2.0 * Mathf.PI * f / rate;
                float s = Mathf.Sin((float)phase);
                if (square) s = Mathf.Sign(s);
                float env = Mathf.Clamp01(i / (rate * 0.005f)) * (1f - k);
                data[i] = s * env * volume;
            }
            clip = AudioClip.Create("sfx_" + key, n, 1, rate, false);
            clip.SetData(data, 0);
            cache[key] = clip;
            return clip;
        }
    }
}
