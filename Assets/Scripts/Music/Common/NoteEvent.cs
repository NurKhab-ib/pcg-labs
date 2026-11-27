using System.Collections.Generic;

namespace Music.Common {
    public enum Voice {
        Lead,
        Bass,
        Pad,
        Shaker,
        Bubna
    }

    public struct NoteEvent {
        public float Beat;
        public float Length;
        public int Degree;
        public Voice Voice;

        public NoteEvent(float beat, float length, int degree, Voice voice = Voice.Lead) {
            Beat = beat;
            Length = length;
            Degree = degree;
            Voice = voice;
        }
    }

    public class Bar {
        public readonly string Label;
        public readonly List<NoteEvent> Notes;
        public readonly int Chord;

        public Bar(string label, List<NoteEvent> notes, int chord) {
            Label = label;
            Notes = notes;
            Chord = chord;
        }
    }
}