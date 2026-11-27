using Music.Common;
using TMPro;
using UnityEngine;

namespace Misc {
    public class MusicSwitcher : MonoBehaviour {
        public KeyCode key = KeyCode.T;
        public MusicPlayer[] players;
        public TensionHandler tensionSource;
        public CameraShake cameraShake;
        public MazeGenNew maze;
        public TextMeshProUGUI methodText;

        private int current;

        private void Awake() {
            Activate(0);
        }

        private void Update() {
            if (!Input.GetKeyDown(key) || players.Length == 0) return;

            Activate((current + 1) % players.Length);
            if (maze != null) maze.Generate();
        }

        private void Activate(int index) {
            if (players.Length == 0) return;

            float tension = players[current].tension;
            current = index;

            for (int i = 0; i < players.Length; i++)
                if (i != current)
                    players[i].gameObject.SetActive(false);

            MusicPlayer player = players[current];
            player.tension = tension;
            player.cameraShake = cameraShake;
            if (tensionSource != null) {
                tensionSource.musicPlayer = player;
            }

            player.gameObject.SetActive(true);

            methodText.text = player.gameObject.name.Remove(0, 5); // removing "music"

            if (methodText.text.Contains("Markov")) {
                methodText.color = Color.chartreuse;
            }
            else if (methodText.text.Contains("Grammar")) {
                methodText.color = Color.coral;
            }
            else if (methodText.text.Contains("Hybrid")) {
                methodText.color = Color.white;
            }
        }
    }
}