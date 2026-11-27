using System;
using System.Collections.Generic;
using Music.Common;
using Music.Grammar;
using Music.Markov;
using UnityEngine;

namespace Music.Hybrid {
    public class HybridComposer : Composer {
        [Range(0f, 5f)] public float motifInfluence = 0.6f;

        private Grammar.Grammar grammar;
        private MarkovModel model;

        protected override void Setup() {
            model = new MarkovModel(theme, motifInfluence, random);
            grammar = new Grammar.Grammar("Song", random);

            grammar.Add("Song", 1f, 1f, "Intro Cycle");
            grammar.Add("Intro", 1f, 1f, "Fill Cadence");
            grammar.Add("Cycle", 1f, 1f, "A Avar B Avar Cycle");
            grammar.Add("A", 1f, 1f, "M Fill Seq Cadence");
            grammar.Add("Avar", 1f, 0f, "M Fill Mend Cadence");
            grammar.Add("Avar", 0f, 1f, "Frag Frag Fast Cadence");
            grammar.Add("B", 1f, 1f, "Fill Inv Fill Cadence");
        }

        protected override void Compose(float tension) {
            string symbol = grammar.NextTerminal(tension);
            switch (symbol) {
                case "M": AddTheme("Motive", MotifTransforms.Original(theme), tension); break;
                case "Seq":
                    AddTheme("Motive Sequence", MotifTransforms.Transpose(theme, random.Next(2) == 0 ? 1 : -1), tension); break;
                case "Inv": AddTheme("Motive Inversion", MotifTransforms.Invert(theme), tension); break;
                case "Frag": AddTheme("Motive Fragment", MotifTransforms.Fragment(theme), tension); break;
                case "Fast": AddTheme("Motive Fast", MotifTransforms.Faster(theme), tension); break;
                case "Mend": AddNewEnding(tension); break;
                case "Fill": AddMarkovBars("Markov fill", 4, tension); break;
                case "Cadence":
                    foreach (Bar bar in MusicTheory.Cadence()) Add(bar);
                    break;
                default: throw new InvalidOperationException("Unknown symbol: " + symbol);
            }
        }

        private void AddNewEnding(float tension) {
            int kept = Math.Max(1, theme.Count - 3);
            AddTheme("Motive with new ending", MotifTransforms.Original(theme.GetRange(0, kept)), tension);
            AddMarkovBars("New ending", Math.Max(1, theme.Count - kept), tension);
        }

        private void AddTheme(string label, List<List<NoteEvent>> bars, float tension) {
            foreach (List<NoteEvent> notes in bars)
                Add(new Bar(label, notes, model.NextChordFor(notes, tension)));
        }

        private void AddMarkovBars(string label, int count, float tension) {
            for (int i = 0; i < count; i++)
                Enqueue(model.NextBar(label, tension));
        }

        private void Add(Bar bar) {
            model.Follow(bar);
            Enqueue(bar);
        }
    }
}