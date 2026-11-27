using System;
using System.Collections.Generic;
using Music.Common;

namespace Music.Grammar {
    public class GrammarComposer : Composer {
        private Grammar grammar;
        private int cursor = -3;

        protected override void Setup() {
            grammar = new Grammar("Song", random);

            grammar.Add("Song", 1f, 1f, "Intro Cycle");
            grammar.Add("Intro", 1f, 1f, "Hold Hold Cadence");
            grammar.Add("Cycle", 1f, 1f, "Exposition Development Contrast Reprise Cycle");
            grammar.Add("Exposition", 1f, 1f, "M Bridge");
            grammar.Add("Development", 1f, 0f, "Seq Bridge");
            grammar.Add("Development", 0f, 1f, "Frag Fast Cadence");
            grammar.Add("Contrast", 1f, 0.3f, "Inv Bridge");
            grammar.Add("Contrast", 0f, 1f, "Fast Bridge");
            grammar.Add("Reprise", 1f, 1f, "M Cadence");
            grammar.Add("Bridge", 1f, 1f, "Cell Cell Cell Cell Cadence");
            grammar.Add("Cell", 1f, 0f, "Hold");
            grammar.Add("Cell", 1f, 0.7f, "Up");
            grammar.Add("Cell", 1f, 0.7f, "Down");
            grammar.Add("Cell", 0.2f, 1f, "Leap");
            grammar.Add("Cell", 0f, 1.5f, "Run");
        }

        protected override void Compose(float tension) {
            string symbol = grammar.NextTerminal(tension);
            switch (symbol) {
                case "M": AddTheme("Motive", MotifTransforms.Original(theme)); break;
                case "Seq": AddTheme("Motive Sequence", MotifTransforms.Transpose(theme, random.Next(2) == 0 ? 1 : -1)); break;
                case "Inv": AddTheme("Motive Inversion", MotifTransforms.Invert(theme)); break;
                case "Frag": AddTheme("Motive Fragment", MotifTransforms.Fragment(theme)); break;
                case "Fast": AddTheme("Motive Fast", MotifTransforms.Faster(theme)); break;
                case "Cadence":
                    foreach (Bar bar in MusicTheory.Cadence()) Add(bar);
                    break;
                case "Hold": AddCell(new[] { 0 }, new[] { 2f }); break;
                case "Up": AddCell(new[] { 0, 1 }, new[] { 1f, 1f }); break;
                case "Down": AddCell(new[] { 0, -1 }, new[] { 1f, 1f }); break;
                case "Leap": AddCell(new[] { 0, 3 }, new[] { 1.5f, 0.5f }); break;
                case "Run": AddCell(new[] { 0, 1, 2, 1 }, new[] { 0.5f, 0.5f, 0.5f, 0.5f }); break;
                default: throw new InvalidOperationException("Unknown symbol: " + symbol);
            }
        }

        private void AddTheme(string label, List<List<NoteEvent>> bars) {
            foreach (List<NoteEvent> notes in bars)
                Add(new Bar(label, notes, MusicTheory.BestChord(notes)));
        }

        private void AddCell(int[] offsets, float[] lengths) {
            int origin = Math.Max(-5, Math.Min(3, cursor));
            var notes = new List<NoteEvent>();
            float beat = 0f;
            for (int i = 0; i < offsets.Length; i++) {
                notes.Add(new NoteEvent(beat, lengths[i], origin + offsets[i]));
                beat += lengths[i];
            }

            Add(new Bar("Bridge", notes, MusicTheory.BestChord(notes)));
        }

        private void Add(Bar bar) {
            if (bar.Notes.Count > 0) cursor = bar.Notes[bar.Notes.Count - 1].Degree;
            Enqueue(bar);
        }
    }
}