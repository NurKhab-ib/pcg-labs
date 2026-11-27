using System;
using System.Collections.Generic;
using System.Globalization;

namespace Music.Common {
    public static class MusicTheory {
        public const float BeatsPerBar = 2f;
        private const int RootMidi = 69;
        private static readonly int[] Scale = { 0, 2, 3, 5, 7, 8, 10 };
        private static readonly int[] ChordPriority = { 0, 5, 3, 4, 6, 2 };

        public static int Mod(int value, int divisor) {
            return (value % divisor + divisor) % divisor;
        }

        public static int DegreeToMidi(int degree) {
            int index = Mod(degree, 7);
            int octave = (degree - index) / 7;
            return RootMidi + octave * 12 + Scale[index];
        }

        public static int MidiToDegree(int midi) {
            int best = 0;
            int bestDistance = int.MaxValue;
            for (int degree = -35; degree <= 35; degree++) {
                int distance = Math.Abs(DegreeToMidi(degree) - midi);
                if (distance < bestDistance) {
                    best = degree;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public static List<List<NoteEvent>> ParseMotive(string text) {
            var bars = new List<List<NoteEvent>>();
            float position = 0f;

            foreach (string token in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) {
                string[] parts = token.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;
                if (parts.Length != 2) throw new FormatException("Wrong note: " + token);

                int degree = MidiToDegree(ParsePitch(parts[0]));
                float length = float.Parse(parts[1], CultureInfo.InvariantCulture);
                int barIndex = (int)((position + 0.001f) / BeatsPerBar);

                while ((bars.Count * BeatsPerBar) < position + length - 0.001f)
                    bars.Add(new List<NoteEvent>());

                bars[barIndex].Add(new NoteEvent(position - barIndex * BeatsPerBar, length, degree));
                position += length;
            }

            return bars;
        }

        private static int ParsePitch(string name) {
            int[] letters = { 9, 11, 0, 2, 4, 5, 7 };
            int semitone = letters[char.ToUpperInvariant(name[0]) - 'A'];
            int index = 1;
            if (name[index] == '#') {
                semitone++;
                index++;
            }
            else if (name[index] == 'b') {
                semitone--;
                index++;
            }

            int octave = int.Parse(name.Substring(index), CultureInfo.InvariantCulture);
            return (octave + 1) * 12 + semitone;
        }

        public static bool IsChordTone(int degree, int chord) {
            int interval = Mod(degree - chord, 7);
            return interval == 0 || interval == 2 || interval == 4;
        }

        public static float ChordFit(List<NoteEvent> notes, int chord) {
            float fit = 0f;
            foreach (NoteEvent note in notes)
                if (IsChordTone(note.Degree, chord))
                    fit += note.Length;
            return fit;
        }

        public static int BestChord(List<NoteEvent> notes) {
            int best = 0;
            float bestFit = -1f;
            foreach (int chord in ChordPriority) {
                float fit = ChordFit(notes, chord);
                if (fit > bestFit) {
                    best = chord;
                    bestFit = fit;
                }
            }

            return best;
        }

        public static List<Bar> Cadence() {
            return new List<Bar> {
                new Bar("Cadence", new List<NoteEvent> { new NoteEvent(0f, 1f, -1), new NoteEvent(1f, 1f, 1) }, 4),
                new Bar("Cadence", new List<NoteEvent> { new NoteEvent(0f, 2f, 0) }, 0)
            };
        }

        public static int PickWeighted(IList<float> weights, Random random) {
            float total = 0f;
            foreach (float weight in weights) total += weight;

            double roll = random.NextDouble() * total;
            int last = 0;
            for (int i = 0; i < weights.Count; i++) {
                if (weights[i] <= 0f) continue;
                last = i;
                roll -= weights[i];
                if (roll < 0) return i;
            }

            return last;
        }
    }
}