using System.Collections.Generic;
using PGA;
using UnityEngine;

public class MazeGenNew : MonoBehaviour {
    public Texture2D eaPicture;
    public int eaPicturesCount = 3;
    public float eaPictureScale = 0.8f;

    public int width = 31;
    public int height = 31;
    public int seed = 42;
    public bool randomSeed = true;

    public MazePlayerNew player;
    public PotatoAco antColony;

    private bool[,] paths;
    private int[,] distances;
    private bool[,] occupied;
    private bool[,] temporaryBlocked;
    
    private readonly List<Object> generatedAssets = new();
    
    [Min(1)] public int additionalPassages = 12;

    public Vector2Int StartCell => new(1, 1);
    public Vector2Int ExitCell => exitCell;
    private readonly List<Pickup> pickups = new();
    private Vector2Int exitCell;
    private int maxDistance;
    private int collectedRelics;
    private int collectedBonuses;
    private int totalRelics;
    private bool finished;

    private LineRenderer pathLine;
    private bool showPath;
    private Vector2Int lastPathCell = new Vector2Int(-1, -1);

    private static readonly Vector2Int[] Directions = {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };

    private class Pickup {
        public Vector2Int Cell;
        public bool Relic;
        public GameObject Visual;
    }

    private void Start() {
        Generate();
    }

    private void Update() {
        if (player == null || paths == null) {
            return;
        }

        if (Vector2.Distance(player.transform.position, CellCenter(exitCell)) < 0.5f) {
            Generate();
        }
    }
    
    public void Generate() {
        ReleaseAssets();
                
        foreach (Transform child in transform) {
            Destroy(child.gameObject);
        }

        pathLine = null;
        lastPathCell = new Vector2Int(-1, -1);
        width = Mathf.Max(7, width);
        height = Mathf.Max(7, height);
        if (width % 2 == 0) {
            width++;
        }

        if (height % 2 == 0) {
            height++;
        }

        if (randomSeed) {
            seed = Random.Range(1, 1000000);
        }

        Random.InitState(seed);
        paths = new bool[width, height];
        occupied = new bool[width, height];
        temporaryBlocked = new bool[width, height];
        pickups.Clear();
        collectedRelics = 0;
        collectedBonuses = 0;
        finished = false;
        CarveMaze();
        AddAlternativePassages(additionalPassages);
        BuildDijkstraMap();
        DrawLandscape();
        occupied[1, 1] = true;
        occupied[exitCell.x, exitCell.y] = true;
        // PlacePickups("Relic", true, 5, 0.55f, 0.95f, new Color(1f, 0.76f, 0.13f));
        // PlacePickups("Bonus", false, 4, 0.15f, 0.55f, new Color(0.25f, 0.8f, 1f));
        MakeMarker("EXIT", exitCell, new Color(0.35f, 1f, 0.45f), 0.85f);
        PlaceEaPictures();
        if (player == null) {
            GameObject body = new GameObject("Player");
            body.AddComponent<SpriteRenderer>().sprite = MakeDisc(Color.white);
            body.GetComponent<SpriteRenderer>().color = new Color(0.95f, 0.25f, 0.22f);
            body.GetComponent<SpriteRenderer>().sortingOrder = 3;
            player = body.AddComponent<MazePlayerNew>();
            player.maze = this;
        }

        player.transform.position = CellCenter(new Vector2Int(1, 1));
        CreatePathLine();
        UpdatePath(player.transform.position, true);
        SetupCamera();

        if (!antColony) {
            antColony = GetComponent<PotatoAco>();
        }

        if (!antColony) {
            antColony = FindAnyObjectByType<PotatoAco>();
        }

        if (antColony) {
            antColony.maze = this;
            antColony.OnMazeGenerated();
        }
    }

    private void CarveMaze() {
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        Vector2Int start = new Vector2Int(1, 1);
        paths[1, 1] = true;
        stack.Push(start);
        while (stack.Count > 0) {
            Vector2Int current = stack.Peek();
            List<Vector2Int> options = new List<Vector2Int>();
            foreach (Vector2Int direction in Directions) {
                Vector2Int next = current + direction * 2;
                if (Inside(next) && !paths[next.x, next.y]) {
                    options.Add(next);
                }
            }

            if (options.Count == 0) {
                stack.Pop();
            }
            else {
                Vector2Int next = options[Random.Range(0, options.Count)];
                Vector2Int middle = (current + next) / 2;
                paths[middle.x, middle.y] = true;
                paths[next.x, next.y] = true;
                stack.Push(next);
            }
        }
    }
    
    private void AddAlternativePassages(int requestedCount) {
        List<Vector2Int> candidates = new List<Vector2Int>();

        for (int x = 1; x < width - 1; x++) {
            for (int y = 1; y < height - 1; y++) {
                if (paths[x, y]) {
                    continue;
                }

                bool joinsHorizontalPaths = paths[x - 1, y] && paths[x + 1, y];
                bool joinsVerticalPaths = paths[x, y - 1] && paths[x, y + 1];
                if (joinsHorizontalPaths || joinsVerticalPaths) {
                    candidates.Add(new Vector2Int(x, y));
                }
            }
        }

        for (int i = 0; i < candidates.Count; i++) {
            int swapIndex = Random.Range(i, candidates.Count);
            (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
        }

        int passagesToOpen = Mathf.Min(Mathf.Max(1, requestedCount), candidates.Count);
        for (int i = 0; i < passagesToOpen; i++) {
            Vector2Int cell = candidates[i];
            paths[cell.x, cell.y] = true;
        }

        // if (passagesToOpen == 0) {
        //     Debug.LogWarning("MazeGenNew: no suitable walls were found for extra passages.");
        // }
        // else {
        //     Debug.Log($"MazeGenNew: opened {passagesToOpen} extra passages; the map now contains loops.");
        // }
    }

    // All edges cost 1, so BFS computes the same distance map as Dijkstra.
    private void BuildDijkstraMap() {
        distances = new int[width, height];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        exitCell = new Vector2Int(1, 1);
        maxDistance = 0;
        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                distances[x, y] = -1;
            }
        }

        distances[1, 1] = 0;
        queue.Enqueue(new Vector2Int(1, 1));
        while (queue.Count > 0) {
            Vector2Int current = queue.Dequeue();
            foreach (Vector2Int direction in Directions) {
                Vector2Int next = current + direction;
                if (!Inside(next) || !paths[next.x, next.y] || distances[next.x, next.y] >= 0) {
                    continue;
                }

                distances[next.x, next.y] = distances[current.x, current.y] + 1;
                queue.Enqueue(next);
                if (distances[next.x, next.y] > maxDistance) {
                    maxDistance = distances[next.x, next.y];
                    exitCell = next;
                }
            }
        }
    }

    public List<Vector2Int> FindPathAStar(Vector2Int start, Vector2Int goal) {
        if (!IsPath(start) || !IsPath(goal)) {
            return null;
        }

        int[][] g = new int[width][];
        for (int index = 0; index < width; index++) {
            g[index] = new int[height];
        }

        Vector2Int[,] cameFrom = new Vector2Int[width, height];
        bool[][] closed = new bool[width][];
        for (int index = 0; index < width; index++) {
            closed[index] = new bool[height];
        }

        for (int x = 0; x < width; x++) {
            for (int y = 0; y < height; y++) {
                g[x][y] = int.MaxValue;
            }
        }

        SortedSet<(int f, int h, int x, int y)> open = new SortedSet<(int f, int h, int x, int y)>();
        g[start.x][start.y] = 0;
        int startH = Heuristic(start, goal);
        open.Add((startH, startH, start.x, start.y));

        while (open.Count > 0) {
            (int f, int h, int x, int y) best = open.Min;
            open.Remove(best);
            Vector2Int current = new Vector2Int(best.x, best.y);
            if (current == goal) {
                return RebuildPath(cameFrom, start, goal);
            }

            closed[current.x][current.y] = true;
            foreach (Vector2Int direction in Directions) {
                Vector2Int next = current + direction;
                if (!IsPath(next) || closed[next.x][next.y]) {
                    continue;
                }

                int tentative = g[current.x][current.y] + 1;
                if (tentative >= g[next.x][next.y]) {
                    continue;
                }

                int nextH = Heuristic(next, goal);
                if (g[next.x][next.y] != int.MaxValue) {
                    open.Remove((g[next.x][next.y] + nextH, nextH, next.x, next.y));
                }

                g[next.x][next.y] = tentative;
                cameFrom[next.x, next.y] = current;
                open.Add((tentative + nextH, nextH, next.x, next.y));
            }
        }

        return null;
    }

    private static int Heuristic(Vector2Int a, Vector2Int b) {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private List<Vector2Int> RebuildPath(Vector2Int[,] cameFrom, Vector2Int start, Vector2Int goal) {
        List<Vector2Int> result = new List<Vector2Int>();
        Vector2Int current = goal;
        result.Add(current);
        while (current != start) {
            current = cameFrom[current.x, current.y];
            result.Add(current);
        }

        result.Reverse();
        return result;
    }

    private bool IsPath(Vector2Int cell) {
        return IsWalkableCell(cell);
    }

    public bool IsBasePathCell(Vector2Int cell) {
        return cell.x >= 0 && cell.x < width &&
               cell.y >= 0 && cell.y < height && paths[cell.x, cell.y];
    }

    public bool IsWalkableCell(Vector2Int cell) {
        return IsBasePathCell(cell) &&
               (temporaryBlocked == null || !temporaryBlocked[cell.x, cell.y]);
    }

    public bool IsBlockedCell(Vector2Int cell) {
        return cell.x >= 0 && cell.x < width &&
               cell.y >= 0 && cell.y < height &&
               temporaryBlocked != null && temporaryBlocked[cell.x, cell.y];
    }

    public bool IsCellReserved(Vector2Int cell) {
        return cell.x >= 0 && cell.x < width &&
               cell.y >= 0 && cell.y < height &&
               occupied != null && occupied[cell.x, cell.y];
    }

    public bool SetTemporaryBlock(Vector2Int cell, bool blocked) {
        if (!IsBasePathCell(cell) || temporaryBlocked == null) {
            return false;
        }

        temporaryBlocked[cell.x, cell.y] = blocked;
        if (showPath && player != null) {
            UpdatePath(player.transform.position, true);
        }

        return true;
    }

    public Vector2Int GetPlayerCell() {
        if (player == null) {
            return StartCell;
        }

        Vector3 position = player.transform.position;
        return new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
    }

    public bool HasPathBetween(Vector2Int start, Vector2Int goal) {
        if (!IsWalkableCell(start) || !IsWalkableCell(goal)) {
            return false;
        }

        bool[][] visited = new bool[width][];
        for (int i = 0; i < width; i++) {
            visited[i] = new bool[height];
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited[start.x][start.y] = true;

        while (queue.Count > 0) {
            Vector2Int current = queue.Dequeue();
            if (current == goal) {
                return true;
            }

            foreach (Vector2Int direction in Directions) {
                Vector2Int next = current + direction;
                if (!IsWalkableCell(next) || visited[next.x][next.y]) {
                    continue;
                }

                visited[next.x][next.y] = true;
                queue.Enqueue(next);
            }
        }

        return false;
    }

    private void CreatePathLine() {
        GameObject lineObject = new GameObject("A* path");
        lineObject.transform.SetParent(transform);
        pathLine = lineObject.AddComponent<LineRenderer>();
        pathLine.material = new Material(Shader.Find("Sprites/Default"));
        generatedAssets.Add(pathLine.sharedMaterial);
        pathLine.startColor = new Color(1f, 1f, 1f, 0.9f);
        pathLine.endColor = new Color(0.35f, 1f, 0.45f, 0.9f);
        pathLine.startWidth = 0.2f;
        pathLine.endWidth = 0.2f;
        pathLine.numCapVertices = 4;
        pathLine.numCornerVertices = 4;
        pathLine.sortingOrder = 1;
        pathLine.positionCount = 0;
        pathLine.enabled = showPath;
    }

    public void TogglePath(Vector2 position) {
        showPath = !showPath;
        if (pathLine != null) {
            pathLine.enabled = showPath;
        }

        UpdatePath(position, true);
    }

    // Recomputes the hint path only when the player enters a new cell.
    public void UpdatePath(Vector2 position, bool force = false) {
        if (!showPath || pathLine == null) {
            return;
        }

        Vector2Int cell = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
        if (!force && cell == lastPathCell) {
            return;
        }

        lastPathCell = cell;
        List<Vector2Int> path = FindPathAStar(cell, exitCell);
        if (path == null) {
            pathLine.positionCount = 0;
            return;
        }

        pathLine.positionCount = path.Count;
        for (int i = 0; i < path.Count; i++) {
            pathLine.SetPosition(i, CellCenter(path[i]));
        }
    }

    private void DrawLandscape() {
        const int tilePixels = 24;
        Texture2D texture = new Texture2D(width * tilePixels, height * tilePixels);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < texture.height; y++) {
            for (int x = 0; x < texture.width; x++) {
                bool rock = !paths[x / tilePixels, y / tilePixels];
                float largeNoise = Mathf.PerlinNoise((x + seed) * 0.025f, (y + seed) * 0.025f);
                float smallNoise = Mathf.PerlinNoise((x + 73) * 0.17f, (y + 21) * 0.17f);
                Color color;
                if (rock) {
                    color = Color.Lerp(new Color(0.17f, 0.19f, 0.17f),
                        new Color(0.49f, 0.49f, 0.42f), largeNoise * 0.65f + smallNoise * 0.35f);
                    float crack = Mathf.Abs(Mathf.Sin(x * 0.27f + y * 0.38f + largeNoise * 7f));
                    if (crack < 0.08f) {
                        color *= 0.65f;
                    }

                    int cellX = x / tilePixels;
                    int cellY = y / tilePixels;
                    if (y % tilePixels > tilePixels - 5 && cellY < height - 1 && paths[cellX, cellY + 1]) {
                        color *= 1.24f;
                    }

                    if (y % tilePixels < 4 && cellY > 0 && paths[cellX, cellY - 1]) {
                        color *= 0.65f;
                    }
                }
                else {
                    color = Color.Lerp(new Color(0.25f, 0.34f, 0.16f),
                        new Color(0.52f, 0.55f, 0.29f), largeNoise);
                    if (largeNoise < 0.32f) {
                        color = Color.Lerp(color, new Color(0.53f, 0.46f, 0.28f), 0.4f);
                    }

                    if (smallNoise > 0.78f) {
                        color += new Color(0.07f, 0.08f, 0.02f);
                    }
                }

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            Vector2.zero, tilePixels);
        
        generatedAssets.Add(sprite);
        generatedAssets.Add(texture);
        
        var ground = new GameObject("Grass & Rocks");
        ground.transform.SetParent(transform);
        ground.AddComponent<SpriteRenderer>().sprite = sprite;
    }

    // private void PlacePickups(string pickupName, bool relic, int count, float minRatio, float maxRatio, Color color) {
    //     List<Vector2Int> choices = new List<Vector2Int>();
    //     for (int x = 1; x < width - 1; x++) {
    //         for (int y = 1; y < height - 1; y++) {
    //             if (paths[x, y] && !occupied[x, y] &&
    //                 distances[x, y] >= maxDistance * minRatio &&
    //                 distances[x, y] <= maxDistance * maxRatio) {
    //                 choices.Add(new Vector2Int(x, y));
    //             }
    //         }
    //     }
    //
    //     for (int i = 0; i < count && choices.Count > 0; i++) {
    //         int index = Random.Range(0, choices.Count);
    //         Vector2Int cell = choices[index];
    //         choices.RemoveAt(index);
    //         occupied[cell.x, cell.y] = true;
    //         pickups.Add(new Pickup {
    //             Cell = cell,
    //             Relic = relic,
    //             Visual = MakeMarker(pickupName, cell, color, 0.62f)
    //         });
    //     }
    //
    //     if (relic) {
    //         totalRelics = pickups.Count;
    //     }
    // }

    private void MakeMarker(string mName, Vector2Int cell, Color color, float scale) {
        GameObject marker = new GameObject(mName);
        marker.transform.SetParent(transform);
        marker.transform.position = CellCenter(cell);
        marker.transform.localScale = Vector3.one * scale;
        var renderer = marker.AddComponent<SpriteRenderer>();
        // renderer.sprite = MakeDisc(color);
        
        var disc = MakeDisc(color);
        renderer.sprite = disc;
        generatedAssets.Add(disc);
        generatedAssets.Add(disc.texture);
        
        renderer.sortingOrder = 2;
    }

    private Sprite MakeDisc(Color color) {
        Texture2D texture = new Texture2D(16, 16);
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < 16; y++) {
            for (int x = 0; x < 16; x++) {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                texture.SetPixel(x, y, radius < 7f ? color : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f, 16f);
    }

    private void SetupCamera() {
        Camera camera = Camera.main;
        if (camera == null) {
            GameObject objectCamera = new GameObject("Main Camera");
            objectCamera.tag = "MainCamera";
            camera = objectCamera.AddComponent<Camera>();
        }

        camera.orthographic = true;
        camera.orthographicSize = 8f;
        camera.backgroundColor = new Color(0.12f, 0.17f, 0.11f);
        camera.transform.position = player.transform.position + Vector3.back * 10f;
    }

    private bool Inside(Vector2Int cell) {
        return cell.x > 0 && cell.x < width - 1 && cell.y > 0 && cell.y < height - 1;
    }

    public Vector3 CellCenter(Vector2Int cell) {
        return new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
    }

    public bool CanWalk(Vector2 position, float radius) {
        for (int x = -1; x <= 1; x += 2) {
            for (int y = -1; y <= 1; y += 2) {
                Vector2 corner = position + new Vector2(x * radius, y * radius);
                int cellX = Mathf.FloorToInt(corner.x);
                int cellY = Mathf.FloorToInt(corner.y);
                if (!IsWalkableCell(new Vector2Int(cellX, cellY))) {
                    return false;
                }
            }
        }

        return true;
    }

    public void Collect(Vector2 position) {
        for (int i = pickups.Count - 1; i >= 0; i--) {
            if (Vector2.Distance(position, CellCenter(pickups[i].Cell)) < 0.55f) {
                if (pickups[i].Relic) {
                    collectedRelics++;
                }
                else {
                    collectedBonuses++;
                }

                Destroy(pickups[i].Visual);
                pickups.RemoveAt(i);
            }
        }

        if (Vector2.Distance(position, CellCenter(exitCell)) < 0.5f) {
            finished = true;
        }
    }


    private void PlaceEaPictures() {
        if (!eaPicture) {
            return;
        }

        List<Vector2Int> candidates = new List<Vector2Int>();

        // Find wall cells adjacent to corridors.
        for (int x = 1; x < width - 1; x++) {
            for (int y = 1; y < height - 1; y++) {
                if (paths[x, y]) continue;

                bool adjacentToPath =
                    paths[x + 1, y] ||
                    paths[x - 1, y] ||
                    paths[x, y + 1] ||
                    paths[x, y - 1];

                if (adjacentToPath) {
                    candidates.Add(new Vector2Int(x, y));
                }
            }
        }

        // Shuffle candidates.
        for (int i = 0; i < candidates.Count; i++) {
            int j = Random.Range(i, candidates.Count);
            (candidates[i], candidates[j]) =
                (candidates[j], candidates[i]);
        }

        Sprite pictureSprite = Sprite.Create(
            eaPicture,
            new Rect(0, 0, eaPicture.width, eaPicture.height),
            new Vector2(0.5f, 0.5f),
            Mathf.Max(eaPicture.width, eaPicture.height)
        );

        Texture2D frameTexture = new Texture2D(1, 1);
        frameTexture.SetPixel(0, 0, new Color(0.16f, 0.10f, 0.06f));
        frameTexture.Apply();

        Sprite frameSprite = Sprite.Create(
            frameTexture,
            new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f),
            1
        );
        
        generatedAssets.Add(pictureSprite);
        generatedAssets.Add(frameSprite);
        generatedAssets.Add(frameTexture);

        int count = Mathf.Min(eaPicturesCount, candidates.Count);

        for (int i = 0; i < count; i++) {
            Vector2Int cell = candidates[i];

            GameObject frame = new GameObject("EA Picture Frame");
            frame.transform.SetParent(transform);
            frame.transform.position = CellCenter(cell);
            frame.transform.localScale =
                Vector3.one * eaPictureScale;

            SpriteRenderer frameRenderer =
                frame.AddComponent<SpriteRenderer>();

            frameRenderer.sprite = frameSprite;
            frameRenderer.sortingOrder = 2;

            GameObject picture = new GameObject("ea pic");
            picture.transform.SetParent(frame.transform);
            picture.transform.localPosition = Vector3.zero;
            picture.transform.localScale = Vector3.one * 0.85f;

            SpriteRenderer pictureRenderer = picture.AddComponent<SpriteRenderer>();

            pictureRenderer.sprite = pictureSprite;
            pictureRenderer.sortingOrder = 3;
        }
    }

    private void ReleaseAssets() {
        foreach (Object asset in generatedAssets) {
            if (asset != null) {
                Destroy(asset);
            }
        }

        generatedAssets.Clear();
    }

    private void OnDestroy() {
        ReleaseAssets();
    }
}