using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Music.Common {
    public class TensionHandler : MonoBehaviour {
        public MusicPlayer musicPlayer;
        public MazeGenNew maze;
        public bool intenseNearExit = true;
        [Min(0.05f)] public float changeSpeed = 0.5f;
        [Min(0.05f)] public float checkInterval = 0.2f;
        public int stepsToExit;
        public TextMeshProUGUI distanceText;
        public Color minColor = new Color(139f / 255f, 214f / 255f, 195f / 255f);
        public Color maxColor = new Color(115f / 255f, 255f / 255f, 0f / 255f);

        private Vector2Int knownExit = new Vector2Int(-1, -1);
        private int knownSeed;
        private int startSteps;
        private float target;
        private float nextCheck;

        private void Update() {
            if (musicPlayer == null || maze == null || maze.player == null) return;

            if (Time.time >= nextCheck) {
                nextCheck = Time.time + checkInterval;
                Measure();
            }

            musicPlayer.tension = Mathf.MoveTowards(musicPlayer.tension, target, changeSpeed * Time.deltaTime);
        }

        private void Measure() {
            if (maze.ExitCell != knownExit || maze.seed != knownSeed) {
                List<Vector2Int> fullPath = maze.FindPathAStar(maze.StartCell, maze.ExitCell);
                if (fullPath == null) return;

                startSteps = Mathf.Max(1, fullPath.Count - 1);
                knownExit = maze.ExitCell;
                knownSeed = maze.seed;
            }

            List<Vector2Int> path = maze.FindPathAStar(maze.GetPlayerCell(), maze.ExitCell);
            if (path == null) return;

            stepsToExit = path.Count - 1;
            float closeness = 1f - Mathf.Clamp01(stepsToExit / (float)startSteps);
            target = intenseNearExit ? closeness : 1f - closeness;

            var nextPoint = maze.CellCenter(path[Mathf.Min(1, path.Count - 1)]);
            var metersToExit = Mathf.Max(0, path.Count - 2) +
                               Vector2.Distance(maze.player.transform.position, nextPoint);

            distanceText.text = metersToExit.ToString("F0") + " m";
            distanceText.color = Color.Lerp(maxColor, minColor, Mathf.InverseLerp(0f, GetMaxMeters(), metersToExit));
        }

        private int GetMaxMeters() {
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            var distances = new Dictionary<Vector2Int, int> { { maze.ExitCell, 0 } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(maze.ExitCell);
            int farthest = 0;

            while (queue.Count > 0) {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in directions) {
                    Vector2Int next = current + direction;
                    if (!maze.IsWalkableCell(next) || distances.ContainsKey(next)) continue;

                    distances[next] = distances[current] + 1;
                    farthest = Mathf.Max(farthest, distances[next]);
                    queue.Enqueue(next);
                }
            }

            return farthest;
        }
    }
}