using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Music.Common {
    public abstract class Composer : MonoBehaviour {
        [TextArea(3, 8)] public string motive =
            "E4 1, E4 1, A4 1, A4 1, E4 1, E4 1, A4 1, A4 1, E4 1, E4 1, A4 1, A4 1, E4 1, F4 1, G4 1, A4 1, E4 1";

        public int seed = 12345;

        protected Random random;
        protected List<List<NoteEvent>> theme;
        private readonly Queue<Bar> queue = new Queue<Bar>();
        private bool ready;

        public Bar NextBar(float tension) {
            if (!ready) {
                random = new Random(seed);
                theme = MusicTheory.ParseMotive(motive);
                Setup();
                ready = true;
            }

            while (queue.Count == 0) Compose(tension);

            Bar bar = queue.Dequeue();
            AddAccompaniment(bar, tension);
            return bar;
        }

        protected abstract void Setup();

        protected abstract void Compose(float tension);

        protected void Enqueue(Bar bar) {
            queue.Enqueue(bar);
        }

        private void AddAccompaniment(Bar bar, float tension) {
            for (int offset = 0; offset <= 4; offset += 2)
                bar.Notes.Add(new NoteEvent(0f, MusicTheory.BeatsPerBar, bar.Chord + offset - 7, Voice.Pad));

            int bass = (bar.Chord > 2 ? bar.Chord - 7 : bar.Chord) - 14;
            if (tension > 0.5f) {
                bar.Notes.Add(new NoteEvent(0f, 1f, bass, Voice.Bass));
                bar.Notes.Add(new NoteEvent(1f, 1f, bass, Voice.Bass));
            }
            else {
                bar.Notes.Add(new NoteEvent(0f, 2f, bass, Voice.Bass));
            }

            if (tension > 0.3f) bar.Notes.Add(new NoteEvent(0f, 0.5f, 0, Voice.Shaker));
            if (tension > 0.7f) bar.Notes.Add(new NoteEvent(1f, 0.5f, 0, Voice.Shaker));

            if (tension > 0.6f)
                for (float beat = 0f; beat < MusicTheory.BeatsPerBar; beat += 0.5f)
                    bar.Notes.Add(new NoteEvent(beat, 0.25f, 0, Voice.Bubna));
        }

        private void OnEnable() {
            ready = false;
            queue.Clear();
        }
    }
}