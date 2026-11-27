using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Music.Common {
    public class MusicPlayer : MonoBehaviour {
        [Range(0f, 300f)] public float minBpm = 40f;
        [Range(0f, 300f)] public float maxBpm = 120f;
        [Range(0f, 1f)] public float tension = 0f;
        [Range(0f, 1f)] public float volume = 0.3f;
        public float lookAhead = 0.5f;
        public bool logSections = true;
        public TMPro.TextMeshProUGUI bpmText;
        public TMPro.TextMeshProUGUI stateText;

        public CameraShake cameraShake;
        private readonly List<(double time, Voice voice)> pendingHits = new();

        private readonly List<AudioSource> sources = new();
        private readonly List<double> busyUntil = new();
        private Composer composer;
        private double nextBarTime;
        private string lastLabel;
        private int lastBpm;

        private void Start() {
            composer = GetComponent<Composer>();
            if (composer == null) {
                Debug.LogError("Add a composer component to this object");
                enabled = false;
                return;
            }

            nextBarTime = AudioSettings.dspTime + 0.5;
        }

        private void Update() {
            FireHits();

            double now = AudioSettings.dspTime;
            if (nextBarTime < now) {
                nextBarTime = now + 0.1;
            }

            while (nextBarTime < now + lookAhead) {
                float currentBpm = Mathf.Round(Mathf.Lerp(minBpm, maxBpm, tension) / 5f) * 5f;
                double secPerBeat = 60.0 / currentBpm;
                Bar bar = composer.NextBar(tension);

                foreach (var note in bar.Notes) {
                    Schedule(note, nextBarTime + note.Beat * secPerBeat, note.Length * secPerBeat);
                }

                int roundedBpm = Mathf.RoundToInt(currentBpm);

                if (logSections && (bar.Label != lastLabel || roundedBpm != lastBpm)) {
                    Debug.Log(bar.Label + ": BPM " + roundedBpm);
                }

                stateText.text = bar.Label;
                bpmText.text = currentBpm.ToString(CultureInfo.InvariantCulture);

                lastBpm = roundedBpm;

                lastLabel = bar.Label;
                nextBarTime += MusicTheory.BeatsPerBar * secPerBeat;
            }
        }

        private void Schedule(NoteEvent note, double start, double length) {
            int index = GetFreeSource();
            AudioSource source = sources[index];
            source.clip = ToneFactory.Get(note.Voice, MusicTheory.DegreeToMidi(note.Degree), (float)length);
            source.volume = volume * VoiceVolume(note.Voice);
            source.PlayScheduled(start);
            busyUntil[index] = start + source.clip.length + 0.05;

            if (note.Voice is Voice.Shaker or Voice.Bubna) {
                pendingHits.Add((start, note.Voice));
            }
        }

        private void FireHits() {
            double now = AudioSettings.dspTime;
            for (int i = pendingHits.Count - 1; i >= 0; i--) {
                if (pendingHits[i].time > now) continue;

                if (cameraShake) {
                    cameraShake.Hit(pendingHits[i].voice);
                }

                pendingHits.RemoveAt(i);
            }
        }

        private int GetFreeSource() {
            double now = AudioSettings.dspTime;
            for (int i = 0; i < sources.Count; i++)
                if (busyUntil[i] < now)
                    return i;

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            sources.Add(source);
            busyUntil.Add(0);
            return sources.Count - 1;
        }

        private static float VoiceVolume(Voice voice) {
            switch (voice) {
                case Voice.Lead: return 1f;
                case Voice.Bass: return 0.6f;
                case Voice.Pad: return 0.2f;
                case Voice.Shaker: return 0.5f;
                default: return 0.2f;
            }
        }

        private void OnDisable() {
            for (int i = 0; i < sources.Count; i++) {
                sources[i].Stop();
                busyUntil[i] = 0;
            }

            pendingHits.Clear();
            nextBarTime = 0;
            lastLabel = null;
        }
    }
}