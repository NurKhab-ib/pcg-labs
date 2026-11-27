using System;
using System.Collections.Generic;
using Music.Common;

namespace Music.Markov {
    public class MarkovModel {
        private const int Low = -7;
        private const int High = 7;

        private static readonly MarkovChain CalmChords = new MarkovChain(new[] {
            new[] { 0.2f, 0f, 0.15f, 0.25f, 0.15f, 0.2f, 0.05f },
            new[] { 0f, 0f, 0f, 0f, 1f, 0f, 0f },
            new[] { 0.1f, 0f, 0.1f, 0.2f, 0f, 0.4f, 0.2f },
            new[] { 0.4f, 0f, 0f, 0.1f, 0.3f, 0f, 0.2f },
            new[] { 0.7f, 0f, 0f, 0.1f, 0f, 0.2f, 0f },
            new[] { 0.2f, 0f, 0.3f, 0.2f, 0.1f, 0f, 0.2f },
            new[] { 0.4f, 0f, 0.4f, 0f, 0f, 0.2f, 0f }
        });

        private static readonly MarkovChain DangerChords = new MarkovChain(new[] {
            new[] { 0.1f, 0f, 0f, 0.3f, 0.4f, 0.1f, 0.1f },
            new[] { 0f, 0f, 0f, 0f, 1f, 0f, 0f },
            new[] { 0f, 0f, 0f, 0.4f, 0.3f, 0f, 0.3f },
            new[] { 0.1f, 0f, 0f, 0.1f, 0.7f, 0f, 0.1f },
            new[] { 0.4f, 0f, 0f, 0.1f, 0.2f, 0.3f, 0f },
            new[] { 0f, 0f, 0f, 0.4f, 0.4f, 0f, 0.2f },
            new[] { 0.2f, 0f, 0f, 0f, 0.4f, 0.4f, 0f }
        });

        private static readonly float[][] Rhythms = {
            new[] { 2f },
            new[] { 1f, 1f },
            new[] { 1.5f, 0.5f },
            new[] { 0.5f, 0.5f, 1f },
            new[] { 0.5f, 0.5f, 0.5f, 0.5f }
        };

        private static readonly MarkovChain CalmRhythm = new MarkovChain(new[] {
            new[] { 0.2f, 0.5f, 0.3f, 0f, 0f },
            new[] { 0.2f, 0.4f, 0.2f, 0.2f, 0f },
            new[] { 0.3f, 0.5f, 0.1f, 0.1f, 0f },
            new[] { 0.2f, 0.5f, 0.2f, 0.1f, 0f },
            new[] { 0.3f, 0.5f, 0.2f, 0f, 0f }
        });

        private static readonly MarkovChain DangerRhythm = new MarkovChain(new[] {
            new[] { 0f, 0.3f, 0.1f, 0.4f, 0.2f },
            new[] { 0f, 0.2f, 0.1f, 0.4f, 0.3f },
            new[] { 0f, 0.2f, 0.1f, 0.4f, 0.3f },
            new[] { 0f, 0.2f, 0.1f, 0.3f, 0.4f },
            new[] { 0f, 0.2f, 0.1f, 0.4f, 0.3f }
        });

        private readonly MarkovChain melody = new MarkovChain(High - Low + 1);
        private readonly Random random;
        private int chord = 0;
        private int rhythm = 1;
        private int degree = -3;

        public MarkovModel(List<List<NoteEvent>> theme, float motifInfluence, Random random) {
            this.random = random;

            for (int from = Low; from <= High; from++)
            for (int to = Low; to <= High; to++)
                melody.Add(from - Low, to - Low, IntervalWeight(Math.Abs(to - from)));

            int previous = int.MinValue;
            foreach (List<NoteEvent> bar in theme) {
                foreach (NoteEvent note in bar) {
                    int current = Clamp(note.Degree);
                    if (previous != int.MinValue)
                        melody.Add(previous - Low, current - Low, motifInfluence);
                    previous = current;
                }
            }
        }

        public int NextChordFor(List<NoteEvent> notes, float tension) {
            chord = MarkovChain.Blend(CalmChords, DangerChords, tension).Next(chord, random, candidate => {
                float fit = MusicTheory.ChordFit(notes, candidate);
                return 0.05f + fit * fit;
            });
            return chord;
        }

        public Bar NextBar(string label, float tension) {
            chord = MarkovChain.Blend(CalmChords, DangerChords, tension).Next(chord, random);
            rhythm = MarkovChain.Blend(CalmRhythm, DangerRhythm, tension).Next(rhythm, random);

            var notes = new List<NoteEvent>();
            float beat = 0f;
            foreach (float length in Rhythms[rhythm]) {
                degree = NextDegree(beat, tension);
                notes.Add(new NoteEvent(beat, length, degree));
                beat += length;
            }

            return new Bar(label, notes, chord);
        }

        public void Follow(Bar bar) {
            chord = bar.Chord;
            if (bar.Notes.Count > 0) degree = Clamp(bar.Notes[bar.Notes.Count - 1].Degree);
        }

        private int NextDegree(float beat, float tension) {
            int next = melody.Next(degree - Low, random, index => {
                int candidate = index + Low;
                float weight = 1f;
                if (Math.Abs(candidate - degree) >= 3) weight *= 1f + 2f * tension;
                if (beat % 1f == 0f) weight *= MusicTheory.IsChordTone(candidate, chord) ? 4f : 0.2f;
                return weight;
            });
            return next + Low;
        }

        private static int Clamp(int value) {
            return Math.Max(Low, Math.Min(High, value));
        }

        private static float IntervalWeight(int interval) {
            switch (interval) {
                case 0: return 0.4f;
                case 1: return 1f;
                case 2: return 0.5f;
                case 3: return 0.2f;
                case 4: return 0.15f;
                default: return 0.02f;
            }
        }
    }
}