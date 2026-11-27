using System.Collections.Generic;
using UnityEngine;

namespace PGA {
    [DefaultExecutionOrder(100)]
    public class PotatoAco : MonoBehaviour {
        public MazeGenNew maze;
        public Sprite potatoSprite;
        public GameObject obstaclePrefab;

        [Min(1)] public int antCount = 12;
        [Min(0.1f)] public float antSpeed = 2.4f;
        [Min(0.01f)] public float alpha = 1f;
        [Min(0.01f)] public float beta = 3f;
        [Range(0.01f, 0.99f)] public float evaporationRate = 0.18f;
        [Min(0.01f)] public float pheromoneDeposit = 18f;
        [Min(0.0001f)] public float initialPheromone = 0.8f;
        [Min(0.0001f)] public float minimumPheromone = 0.02f;

        [Min(0)] public int maxObstacles = 4;
        [Min(0.5f)] public float minObstacleSpawnInterval = 3f;
        [Min(0.5f)] public float maxObstacleSpawnInterval = 6f;
        [Min(1f)] public float minObstacleLifetime = 5f;
        [Min(1f)] public float maxObstacleLifetime = 9f;

        [Range(0.1f, 1f)] public float antScale = 0.9f;
        [Range(0.1f, 1f)] public float obstacleScale = 1.0f;
        // public bool showStats = true;

        private static readonly Vector2Int[] Directions = {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        private static readonly int[] OppositeDirection = { 1, 0, 3, 2 };

        private class Ant {
            public GameObject Visual;
            public Vector2Int CurrentCell;
            public Vector2Int NextCell;
            public bool Moving;
            public Vector3 VisualOffset;
            public readonly List<Vector2Int> Route = new();
            public readonly HashSet<int> Visited = new();
        }

        private class DynamicObstacle {
            public Vector2Int Cell;
            public GameObject Visual;
            public float RemoveAt;
        }

        private readonly List<Ant> _ants = new();
        private readonly List<DynamicObstacle> _obstacles = new();

        private float[,,] _pheromone;
        private int[,] _distance;
        private Sprite _generatedPotatoSprite;
        private Sprite _generatedObstacleSprite;
        private bool _initialized;
        private bool _simulationRunning = true;
        private float _nextObstacleSpawnTime;
        private float _nextEvaporationTime;
        private int _completedTours;
        private int _failedTours;
        private int _bestPathLength = int.MaxValue;

        private void Start() {
            if (!_initialized) {
                OnMazeGenerated();
            }
        }

        public void OnMazeGenerated() {
            if (!maze) {
                maze = GetComponent<MazeGenNew>();
            }

            if (!maze) {
                return;
            }

            _ants.Clear();
            _obstacles.Clear();
            _completedTours = 0;
            _failedTours = 0;
            _bestPathLength = int.MaxValue;
            _simulationRunning = true;

            _pheromone = new float[maze.width, maze.height, 4];
            _distance = new int[maze.width, maze.height];
            BuildGoalDistances();
            InitializePheromones();
            CreateAnts();

            _nextObstacleSpawnTime = Time.time + Random.Range(
                minObstacleSpawnInterval, Mathf.Max(minObstacleSpawnInterval, maxObstacleSpawnInterval));
            _nextEvaporationTime = Time.time + 1f;
            _initialized = true;
        }

        private void Update() {
            if (!_initialized || maze == null) {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space)) {
                _simulationRunning = !_simulationRunning;
            }

            if (Input.GetKeyDown(KeyCode.O)) {
                TrySpawnObstacle();
            }

            if (!_simulationRunning) {
                return;
            }

            UpdateAnts(Time.deltaTime);
            UpdateObstacles();

            if (Time.time >= _nextEvaporationTime) {
                EvaporatePheromones();
                _nextEvaporationTime = Time.time + 1f;
            }

            if (Time.time >= _nextObstacleSpawnTime) {
                TrySpawnObstacle();
                _nextObstacleSpawnTime = Time.time + Random.Range(
                    minObstacleSpawnInterval, Mathf.Max(minObstacleSpawnInterval, maxObstacleSpawnInterval));
            }
        }

        private void CreateAnts() {
            Sprite sprite = potatoSprite != null ? potatoSprite : GetGeneratedPotatoSprite();
            int count = Mathf.Max(1, antCount);

            for (int i = 0; i < count; i++) {
                float angle = (Mathf.PI * 2f * i) / count;
                Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.25f;

                GameObject antObject = new GameObject("potato " + (i + 1));
                antObject.transform.SetParent(maze.transform, true);
                antObject.transform.position = maze.CellCenter(maze.StartCell) + offset;
                antObject.transform.localScale = Vector3.one * antScale;

                SpriteRenderer renderer = antObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 5;

                Ant ant = new Ant();
                ant.Visual = antObject;
                ant.CurrentCell = maze.StartCell;
                ant.NextCell = maze.StartCell;
                ant.VisualOffset = offset;
                ant.Route.Add(maze.StartCell);
                ant.Visited.Add(CellKey(maze.StartCell));
                _ants.Add(ant);
            }
        }

        private void UpdateAnts(float deltaTime) {
            for (int i = 0; i < _ants.Count; i++) {
                Ant ant = _ants[i];
                if (ant.Visual == null) {
                    continue;
                }

                if (ant.Moving) {
                    Vector3 targetPosition = maze.CellCenter(ant.NextCell) + ant.VisualOffset;
                    ant.Visual.transform.position = Vector3.MoveTowards(
                        ant.Visual.transform.position, targetPosition, antSpeed * deltaTime);

                    if ((ant.Visual.transform.position - targetPosition).sqrMagnitude < 0.0001f) {
                        ant.Visual.transform.position = targetPosition;
                        ant.CurrentCell = ant.NextCell;
                        ant.Moving = false;
                        ant.Route.Add(ant.CurrentCell);
                        ant.Visited.Add(CellKey(ant.CurrentCell));

                        if (ant.CurrentCell == maze.ExitCell) {
                            CompleteTour(ant);
                        }
                        else if (ant.Route.Count > maze.width * maze.height) {
                            _failedTours++;
                            ResetAnt(ant);
                        }
                    }
                }
                else {
                    if (ant.CurrentCell == maze.ExitCell) {
                        CompleteTour(ant);
                        continue;
                    }

                    Vector2Int next;
                    if (TryChooseNextCell(ant, out next)) {
                        ant.NextCell = next;
                        ant.Moving = true;
                    }
                    else {
                        _failedTours++;
                        ResetAnt(ant);
                    }
                }
            }
        }

        private bool TryChooseNextCell(Ant ant, out Vector2Int chosenCell) {
            chosenCell = ant.CurrentCell;
            Vector2Int[] candidates = new Vector2Int[4];
            float[] weights = new float[4];
            int candidateCount = 0;
            float totalWeight = 0f;

            for (int direction = 0; direction < Directions.Length; direction++) {
                Vector2Int next = ant.CurrentCell + Directions[direction];
                if (!maze.IsWalkableCell(next) || ant.Visited.Contains(CellKey(next))) {
                    continue;
                }

                int remainingDistance = _distance[next.x, next.y];
                if (remainingDistance < 0) {
                    continue;
                }

                float trail = Mathf.Max(minimumPheromone,
                    _pheromone[ant.CurrentCell.x, ant.CurrentCell.y, direction]);
                float visibility = 1f / (remainingDistance + 1f);
                float weight = Mathf.Pow(trail, alpha) * Mathf.Pow(visibility, beta);

                if (weight <= 0f || float.IsNaN(weight) || float.IsInfinity(weight)) {
                    continue;
                }

                candidates[candidateCount] = next;
                weights[candidateCount] = weight;
                candidateCount++;
                totalWeight += weight;
            }

            if (candidateCount == 0 || totalWeight <= 0f) {
                return false;
            }

            float roll = Random.value * totalWeight;
            for (int i = 0; i < candidateCount; i++) {
                roll -= weights[i];
                if (roll <= 0f) {
                    chosenCell = candidates[i];
                    return true;
                }
            }

            chosenCell = candidates[candidateCount - 1];
            return true;
        }

        private void CompleteTour(Ant ant) {
            int edgeCount = ant.Route.Count - 1;
            if (edgeCount > 0) {
                bool newBest = edgeCount < _bestPathLength;
                if (newBest) {
                    _bestPathLength = edgeCount;
                }

                float amount = pheromoneDeposit / edgeCount;
                if (newBest) {
                    amount *= 2f;
                }

                for (int i = 0; i < ant.Route.Count - 1; i++) {
                    DepositOnEdge(ant.Route[i], ant.Route[i + 1], amount);
                }
            }

            _completedTours++;
            ResetAnt(ant);
        }

        private void DepositOnEdge(Vector2Int from, Vector2Int to, float amount) {
            int direction = DirectionIndex(to - from);
            if (direction < 0) {
                return;
            }

            int reverse = OppositeDirection[direction];
            _pheromone[from.x, from.y, direction] += amount;
            _pheromone[to.x, to.y, reverse] += amount;
        }

        private void EvaporatePheromones() {
            float retention = 1f - Mathf.Clamp(evaporationRate, 0f, 1f);

            for (int x = 0; x < maze.width; x++) {
                for (int y = 0; y < maze.height; y++) {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (!maze.IsBasePathCell(cell)) {
                        continue;
                    }

                    for (int direction = 0; direction < Directions.Length; direction++) {
                        Vector2Int next = cell + Directions[direction];
                        if (!maze.IsBasePathCell(next)) {
                            continue;
                        }

                        _pheromone[x, y, direction] = Mathf.Max(
                            minimumPheromone, _pheromone[x, y, direction] * retention);
                    }
                }
            }
        }

        private void ResetAnt(Ant ant) {
            ant.CurrentCell = maze.StartCell;
            ant.NextCell = maze.StartCell;
            ant.Moving = false;
            ant.Route.Clear();
            ant.Route.Add(maze.StartCell);
            ant.Visited.Clear();
            ant.Visited.Add(CellKey(maze.StartCell));

            if (ant.Visual != null) {
                ant.Visual.transform.position = maze.CellCenter(maze.StartCell) + ant.VisualOffset;
            }
        }

        private void BuildGoalDistances() {
            for (int x = 0; x < maze.width; x++) {
                for (int y = 0; y < maze.height; y++) {
                    _distance[x, y] = -1;
                }
            }

            Vector2Int goal = maze.ExitCell;
            if (!maze.IsWalkableCell(goal)) {
                return;
            }

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(goal);
            _distance[goal.x, goal.y] = 0;

            while (queue.Count > 0) {
                Vector2Int current = queue.Dequeue();
                for (int i = 0; i < Directions.Length; i++) {
                    Vector2Int next = current + Directions[i];
                    if (!maze.IsWalkableCell(next) || _distance[next.x, next.y] >= 0) {
                        continue;
                    }

                    _distance[next.x, next.y] = _distance[current.x, current.y] + 1;
                    queue.Enqueue(next);
                }
            }
        }

        private void InitializePheromones() {
            for (int x = 0; x < maze.width; x++) {
                for (int y = 0; y < maze.height; y++) {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (!maze.IsBasePathCell(cell)) {
                        continue;
                    }

                    for (int direction = 0; direction < Directions.Length; direction++) {
                        if (maze.IsBasePathCell(cell + Directions[direction])) {
                            _pheromone[x, y, direction] = initialPheromone;
                        }
                    }
                }
            }
        }

        private void UpdateObstacles() {
            for (int i = _obstacles.Count - 1; i >= 0; i--) {
                if (Time.time < _obstacles[i].RemoveAt) {
                    continue;
                }

                maze.SetTemporaryBlock(_obstacles[i].Cell, false);
                if (_obstacles[i].Visual) {
                    Destroy(_obstacles[i].Visual);
                }

                _obstacles.RemoveAt(i);
                BuildGoalDistances();
            }
        }

        private void TrySpawnObstacle() {
            if (_obstacles.Count >= maxObstacles || maxObstacles <= 0) {
                return;
            }

            List<Vector2Int> candidates = new List<Vector2Int>();
            Vector2Int playerCell = maze.GetPlayerCell();

            for (int x = 1; x < maze.width - 1; x++) {
                for (int y = 1; y < maze.height - 1; y++) {
                    Vector2Int cell = new Vector2Int(x, y);

                    if (!maze.IsBasePathCell(cell) || maze.IsBlockedCell(cell) || maze.IsCellReserved(cell)) {
                        continue;
                    }

                    if (cell == maze.StartCell || cell == maze.ExitCell || cell == playerCell) {
                        continue;
                    }

                    if (IsAntUsingCell(cell)) {
                        continue;
                    }

                    candidates.Add(cell);
                }
            }

            for (int i = 0; i < candidates.Count; i++) {
                int swapI = Random.Range(i, candidates.Count);
                (candidates[i], candidates[swapI]) = (candidates[swapI], candidates[i]);
            }

            for (int i = 0; i < candidates.Count; i++) {
                Vector2Int cell = candidates[i];
                if (!maze.SetTemporaryBlock(cell, true)) {
                    continue;
                }

                bool keepsRoutesOpen = maze.HasPathBetween(maze.StartCell, maze.ExitCell)
                                       && maze.HasPathBetween(playerCell, maze.ExitCell);

                if (keepsRoutesOpen) {
                    for (int antIndex = 0; antIndex < _ants.Count; antIndex++) {
                        Ant ant = _ants[antIndex];
                        if (!maze.HasPathBetween(ant.CurrentCell, maze.ExitCell)) {
                            keepsRoutesOpen = false;
                            break;
                        }

                        if (ant.Moving && !maze.HasPathBetween(ant.NextCell, maze.ExitCell)) {
                            keepsRoutesOpen = false;
                            break;
                        }
                    }
                }

                if (!keepsRoutesOpen) {
                    maze.SetTemporaryBlock(cell, false);
                    continue;
                }

                GameObject obstacleObject = CreateObstacleVisual(cell);
                float lifetime = Random.Range(minObstacleLifetime,
                    Mathf.Max(minObstacleLifetime, maxObstacleLifetime));

                DynamicObstacle obstacle = new DynamicObstacle();
                obstacle.Cell = cell;
                obstacle.Visual = obstacleObject;
                obstacle.RemoveAt = Time.time + lifetime;
                _obstacles.Add(obstacle);

                BuildGoalDistances();
                return;
            }
        }

        private bool IsAntUsingCell(Vector2Int cell) {
            for (int i = 0; i < _ants.Count; i++) {
                Ant ant = _ants[i];
                if (ant.CurrentCell == cell || (ant.Moving && ant.NextCell == cell)) {
                    return true;
                }
            }

            return false;
        }

        private GameObject CreateObstacleVisual(Vector2Int cell) {
            Vector3 position = maze.CellCenter(cell);
            GameObject obstacleObject;

            // if (obstaclePrefab != null) {
            //     obstacleObject = Instantiate(obstaclePrefab, position, Quaternion.identity, maze.transform);
            // }
            // else {
            //     obstacleObject = new GameObject("obstacle");
            //     obstacleObject.transform.SetParent(maze.transform, true);
            //     obstacleObject.transform.position = position;
            //     SpriteRenderer renderer = obstacleObject.AddComponent<SpriteRenderer>();
            //     renderer.sprite = GetGeneratedObstacleSprite();
            //     renderer.color = new Color(0.78f, 0.78f, 0.78f, 1f);
            //     renderer.sortingOrder = 4;
            // }
        
            obstacleObject = Instantiate(obstaclePrefab, position, Quaternion.identity, maze.transform);

            obstacleObject.transform.localScale = Vector3.one * obstacleScale;
            obstacleObject.name = "obstacle";
        
            return obstacleObject;
        }

        private Sprite GetGeneratedPotatoSprite() {
            if (_generatedPotatoSprite != null) {
                return _generatedPotatoSprite;
            }

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];

            Color32 transparent = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(91, 54, 28, 255);
            Color32 skin = new Color32(190, 143, 77, 255);
            Color32 light = new Color32(225, 184, 111, 255);
            Color32 dark = new Color32(126, 83, 43, 255);

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float nx = (x - 7.5f) / 6.5f;
                    float ny = (y - 7.5f) / 5.5f;
                    float wobble = Mathf.Sin(x * 1.7f + y * 0.9f) * 0.035f;
                    float shape = nx * nx + ny * ny;
                    Color32 color = transparent;

                    if (shape < 1.08f + wobble) {
                        if (shape > 0.82f) {
                            color = outline;
                        }
                        else if ((x == 4 && y == 10) || (x == 11 && y == 5) ||
                                 (x == 9 && y == 11) || (x == 3 && y == 5)) {
                            color = dark;
                        }
                        else if (x < 7 && y > 7 && shape < 0.62f) {
                            color = light;
                        }
                        else {
                            color = skin;
                        }
                    }

                    if ((x == 5 && y == 8) || (x == 10 && y == 8)) {
                        color = new Color32(45, 30, 20, 255);
                    }

                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            _generatedPotatoSprite = Sprite.Create(texture,
                new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _generatedPotatoSprite.name = "Generated Pixel Potato";
            return _generatedPotatoSprite;
        }

        // private Sprite GetGeneratedObstacleSprite() {
        //     if (_generatedObstacleSprite != null) {
        //         return _generatedObstacleSprite;
        //     }
        //
        //     const int size = 16;
        //     Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        //     texture.filterMode = FilterMode.Point;
        //     texture.wrapMode = TextureWrapMode.Clamp;
        //     Color32[] pixels = new Color32[size * size];
        //     Color32 transparent = new Color32(0, 0, 0, 0);
        //     Color32 outline = new Color32(57, 59, 53, 255);
        //     Color32 rock = new Color32(113, 119, 108, 255);
        //     Color32 highlight = new Color32(158, 163, 149, 255);
        //     Color32 shadow = new Color32(78, 84, 77, 255);
        //
        //     for (int y = 0; y < size; y++) {
        //         for (int x = 0; x < size; x++) {
        //             bool inside = x >= 2 && x <= 13 && y >= 2 && y <= 13 &&
        //                           !(x <= 3 && y <= 3) && !(x >= 12 && y <= 3) &&
        //                           !(x <= 2 && y >= 12) && !(x >= 13 && y >= 12);
        //             Color32 color = transparent;
        //             if (inside) {
        //                 color = (x == 3 || x == 12 || y == 3 || y == 12) ? outline : rock;
        //                 if (x >= 5 && x <= 8 && y >= 8 && y <= 11) {
        //                     color = highlight;
        //                 }
        //
        //                 if (x >= 9 && y <= 6) {
        //                     color = shadow;
        //                 }
        //             }
        //
        //             pixels[y * size + x] = color;
        //         }
        //     }
        //
        //     texture.SetPixels32(pixels);
        //     texture.Apply();
        //     _generatedObstacleSprite = Sprite.Create(texture,
        //         new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        //     _generatedObstacleSprite.name = "Generated Rock Obstacle";
        //     return _generatedObstacleSprite;
        // }

        private static int DirectionIndex(Vector2Int delta) {
            if (delta == Vector2Int.up) return 0;
            if (delta == Vector2Int.down) return 1;
            if (delta == Vector2Int.left) return 2;
            if (delta == Vector2Int.right) return 3;
            return -1;
        }

        private static int CellKey(Vector2Int cell) {
            return cell.x * 100000 + cell.y;
        }

        // private void OnGUI() {
        //     if (!showStats || !_initialized) {
        //         return;
        //     }
        //
        //     string best = _bestPathLength == int.MaxValue ? "--" : _bestPathLength.ToString();
        //     string state = _simulationRunning ? "RUNNING" : "PAUSED";
        //     GUI.Label(new Rect(10f, 10f, 420f, 72f),
        //         "ACO: " + state +
        //         " | completed tours: " + _completedTours +
        //         " | failed tours: " + _failedTours +
        //         " | best route: " + best +
        //         " | obstacles: " + _obstacles.Count + "\n" +
        //         "Space - pause/resume, O - spawn obstacle, R - regenerate maze");
        // }
    }
}