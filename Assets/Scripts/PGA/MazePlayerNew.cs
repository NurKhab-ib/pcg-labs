using UnityEngine;

public class MazePlayerNew : MonoBehaviour {
    public MazeGenNew maze;
    public float speed = 5f;
    public float radius = 0.27f;

    private void Update() {
        if (Input.GetKeyDown(KeyCode.R)) {
            maze.Generate();
            return;
        }

        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Vector2 movement = input.normalized * speed * Time.deltaTime;
        Vector2 position = transform.position;
        if (maze.CanWalk(position + new Vector2(movement.x, 0f), radius)) {
            position.x += movement.x;
        }

        if (maze.CanWalk(position + new Vector2(0f, movement.y), radius)) {
            position.y += movement.y;
        }

        transform.position = position;
        maze.Collect(position);
        if (Input.GetKeyDown(KeyCode.H)) {
            maze.TogglePath(position);
        }

        maze.UpdatePath(position);
        Camera camera = Camera.main;
        camera.orthographicSize = Input.GetKey(KeyCode.Tab)
            ? Mathf.Max(maze.width, maze.height) * 0.55f
            : 8f;
        camera.transform.position = new Vector3(position.x, position.y, -10f);
    }
}