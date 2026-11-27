using System.Collections.Generic;
using Music.Common;
using UnityEngine;

namespace Music.Markov {
    public class MarkovComposer : Composer {
        [Range(0f, 5f)] public float motifInfluence = 0.6f;
        [Range(3, 16)] public int barsPerPhrase = 8;
        public bool playThemeFirst = true;

        private MarkovModel model;
        private bool themePending;

        protected override void Setup() {
            model = new MarkovModel(theme, motifInfluence, random);
            themePending = playThemeFirst;
        }

        protected override void Compose(float tension) {
            if (themePending) {
                themePending = false;
                foreach (List<NoteEvent> notes in theme)
                    Add(new Bar("Motive", new List<NoteEvent>(notes), model.NextChordFor(notes, tension)));
                
                return;
            }

            for (int i = 0; i < barsPerPhrase - 2; i++)
                Enqueue(model.NextBar("Markov phrase", tension));

            foreach (Bar bar in MusicTheory.Cadence())
                Add(bar);
        }

        private void Add(Bar bar) {
            model.Follow(bar);
            Enqueue(bar);
        }
    }
}