using System;
using System.Collections.Generic;
using Music.Common;

namespace Music.Grammar {
    public static class MotifTransforms {
        public static List<List<NoteEvent>> Original(List<List<NoteEvent>> theme) {
            return Map(theme, degree => degree);
        }

        public static List<List<NoteEvent>> Transpose(List<List<NoteEvent>> theme, int shift) {
            return Map(theme, degree => degree + shift);
        }

        public static List<List<NoteEvent>> Invert(List<List<NoteEvent>> theme) {
            int axis = theme[0].Count > 0 ? theme[0][0].Degree : 0;
            return Map(theme, degree => 2 * axis - degree);
        }

        public static List<List<NoteEvent>> Fragment(List<List<NoteEvent>> theme) {
            var head = theme.GetRange(0, Math.Min(2, theme.Count));
            var result = Original(head);
            result.AddRange(Original(head));
            return result;
        }

        public static List<List<NoteEvent>> Faster(List<List<NoteEvent>> theme) {
            var result = new List<List<NoteEvent>>();
            for (int i = 0; i < theme.Count; i += 2) {
                var bar = new List<NoteEvent>();
                Compress(theme[i], 0f, bar);
                Compress(theme[Math.Min(i + 1, theme.Count - 1)], MusicTheory.BeatsPerBar / 2f, bar);
                result.Add(bar);
            }

            return result;
        }

        private static void Compress(List<NoteEvent> source, float offset, List<NoteEvent> target) {
            foreach (NoteEvent note in source)
                target.Add(new NoteEvent(offset + note.Beat / 2f, note.Length / 2f, note.Degree));
        }

        private static List<List<NoteEvent>> Map(List<List<NoteEvent>> theme, Func<int, int> change) {
            var result = new List<List<NoteEvent>>();
            foreach (List<NoteEvent> bar in theme) {
                var copy = new List<NoteEvent>();
                foreach (NoteEvent note in bar)
                    copy.Add(new NoteEvent(note.Beat, note.Length, change(note.Degree)));
                result.Add(copy);
            }

            return result;
        }
    }
}