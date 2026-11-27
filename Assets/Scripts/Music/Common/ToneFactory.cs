using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Music.Common {
    public static class ToneFactory {
        private static readonly Dictionary<(Voice, int, int), AudioClip> Cache =
            new Dictionary<(Voice, int, int), AudioClip>();

        public static AudioClip Get(Voice voice, int midi, float seconds) {
            if (voice == Voice.Lead) {
                seconds += 1.2f;
            }

            if (voice == Voice.Bubna) {
                seconds += 0.3f;
            }

            int milliseconds = Mathf.Max(1, Mathf.CeilToInt(seconds * 10f)) * 100;
            var key = (voice, midi, milliseconds);
            if (Cache.TryGetValue(key, out AudioClip cached) && cached != null) return cached;

            int rate = AudioSettings.outputSampleRate;
            int count = rate * milliseconds / 1000;
            float duration = milliseconds / 1000f;
            float frequency = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            float attack = voice == Voice.Pad ? 0.15f : voice == Voice.Lead ? 0.012f : 0.005f;
            float release = voice == Voice.Pad ? 0.2f : voice == Voice.Lead ? 0.5f : 0.03f;
            var noise = new Random(1);
            var data = new float[count];

            for (int i = 0; i < count; i++) {
                float time = i / (float)rate;
                float envelope = Mathf.Clamp01(time / attack) * Mathf.Clamp01((duration - time) / release);
                data[i] = Sample(voice, frequency, time, noise) * envelope;
            }

            AudioClip clip = AudioClip.Create(voice + "_" + midi + "_" + milliseconds, count, 1, rate, false);
            clip.SetData(data, 0);
            Cache[key] = clip;
            return clip;
        }

        private static float Sample(Voice voice, float frequency, float time, Random noise) {
            float angle = 2f * Mathf.PI * frequency * time;

            switch (voice) {
                case Voice.Lead:
                    return MainInstrument(angle, time);
                case Voice.Bass:
                    return (Mathf.PingPong(frequency * time * 4f, 2f) - 1f) * Mathf.Exp(-1f * time);
                case Voice.Pad:
                    return Mathf.Sin(angle);
                case Voice.Shaker:
                    return Shaker(time, noise);
                default:
                    return Bubna(time, noise);
                // case Voice.Shaker:
                //     float sweep = 50f * time + 100f / 30f * (1f - Mathf.Exp(-30f * time));
                //     return Mathf.Sin(2f * Mathf.PI * sweep) * Mathf.Exp(-12f * time);
                // default:
                //     return (float)(noise.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-60f * time);
            }
        }

        private static float MainInstrument(float angle, float time) {
            float body = Mathf.Sin(angle) * Mathf.Exp(-5f * time);
            float wood = 0.3f * Mathf.Sin(4f * angle) * Mathf.Exp(-14f * time);
            return (body + wood) / 1.3f;
            // float body = Mathf.Sin(angle) * Mathf.Exp(-2.2f * time);
            // float shimmer = 0.15f * Mathf.Sin(angle * 1.003f) * Mathf.Exp(-1.5f * time);
            // float octave = 0.45f * Mathf.Sin(2f * angle) * Mathf.Exp(-3f * time);
            // float fifth = 0.25f * Mathf.Sin(3f * angle) * Mathf.Exp(-4f * time);
            // float tap = 0.08f * Mathf.Sin(5.4f * angle) * Mathf.Exp(-40f * time);
            //
            // return (body + shimmer + octave + fifth + tap) / 1.6f;
        }

        private static float Shaker(float time, Random noise) {
            float grain = (float)(noise.NextDouble() - noise.NextDouble());
            float swell = Mathf.Clamp01(time / 0.03f) * Mathf.Exp(-18f * time);

            return grain * swell;
        }

        private static readonly float[] JingleDelays =
            { 0f, 0.007f, 0.013f, 0.022f, 0.031f, 0.043f }; // 0.058f, 0.074f, 0.093f, 0.115f
        private static readonly float[] JinglePitches =
            { 5200f, 6700f, 4600f, 7900f, 5900f, 8800f }; // 4900f, 7300f, 6200f, 8300f

        private static float Bubna(float time, Random noise) {
            float grain = (float)(noise.NextDouble() - noise.NextDouble());
            float sound = 0f;

            for (int i = 0; i < JingleDelays.Length; i++) {
                float local = time - JingleDelays[i];
                if (local < 0f) continue;

                float ring = Mathf.Exp(-28f * local) * (1f - 5f * JingleDelays[i]);
                float turn = 2f * Mathf.PI * local * JinglePitches[i];
                float cymbal = Mathf.Sin(turn) + 0.6f * Mathf.Sin(1.37f * turn) + 0.4f * Mathf.Sin(1.83f * turn);
                float click = 2f * grain * Mathf.Exp(-200f * local);
                sound += (cymbal + click) * ring;
            }

            return Mathf.Clamp(sound / 6f, -1f, 1f);
        }
    }
}