using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour {
    // 网格参数
    private const int GridSize = 50; // 网格大小 50x50
    private bool[,] passableGrid = new bool[GridSize, GridSize]; // 可通行网格标记
    // 障碍预制体
    [SerializeField] private GameObject obstaclePrefab;
    // 主干道生成参数
    [SerializeField] private int walkSteps = 10; // 每次随机游走步数
    [SerializeField] private int walkIterations = 20; // 游走迭代次数
    // 障碍放置概率
    [SerializeField] private float obstacleProbability = 0.3f;
    // 地面
    private Transform groundTransform;
    void Awake() {
        groundTransform = transform;
        GenerateMap();
    }
    // 生成地图
    public void GenerateMap() {
        // 清空现有障碍
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        foreach (GameObject obj in obstacles) {
            Destroy(obj);
        }
        // 生成主干道
        GenerateMainPath();
        // 随机放置障碍
        PlaceObstacles();
        // 验证连通并修复
        ValidateAndRepairConnectivity();
        // 烘焙
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface != null) {
            surface.BuildNavMesh();
        }
    }
    // 使用随机游走生成主干道
    private void GenerateMainPath() {
        // 初始化所有网格为不可通行
        for (int x = 0; x < GridSize; x++) {
            for (int z = 0; z < GridSize; z++) {
                passableGrid[x, z] = false;
            }
        }
        // 从中心开始
        Vector2Int currentPos = new Vector2Int(GridSize / 2, GridSize / 2);
        passableGrid[currentPos.x, currentPos.y] = true;
        for (int iter = 0; iter < walkIterations; iter++) {
            // 从随机已通行点开始
            Vector2Int startPos = GetRandomPassablePoint();
            currentPos = startPos;
            for (int step = 0; step < walkSteps; step++) {
                // 随机方向
                Vector2Int[] directions = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) };
                Vector2Int dir = directions[Random.Range(0, directions.Length)];
                Vector2Int newPos = currentPos + dir;
                if (IsInBounds(newPos)) {
                    passableGrid[newPos.x, newPos.y] = true;
                    currentPos = newPos;
                }
                else {
                    break; // 出界停止
                }
            }
        }
    }
    // 获取随机已通行点
    private Vector2Int GetRandomPassablePoint() {
        List<Vector2Int> passablePoints = new List<Vector2Int>();
        for (int x = 0; x < GridSize; x++) {
            for (int z = 0; z < GridSize; z++) {
                if (passableGrid[x, z]) {
                    passablePoints.Add(new Vector2Int(x, z));
                }
            }
        }
        return passablePoints[Random.Range(0, passablePoints.Count)];
    }
    // 随机放置障碍
    private void PlaceObstacles() {
        for (int x = 0; x < GridSize; x++) {
            for (int z = 0; z < GridSize; z++) {
                if (!passableGrid[x, z] && Random.value < obstacleProbability) {
                    // 检查是否会产生 1x1 或 2x2 封闭
                    if (!CreatesSmallClosure(x, z)) {
                        // 放置障碍
                        Vector3 position = new Vector3(x - GridSize / 2, 0, z - GridSize / 2);
                        GameObject obstacle = Instantiate(obstaclePrefab, position, Quaternion.identity);
                        obstacle.tag = "Obstacle"; // 用于清空
                        obstacle.transform.localScale = Vector3.one;
                    }
                }
            }
        }
    }
    // 检查放置是否产生封闭
    private bool CreatesSmallClosure(int x, int z) {
        // 模拟放置后检查周边
        // 四周均不可通行或边界
        int blockedCount = 0;
        Vector2Int[] dirs = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) };
        foreach (Vector2Int dir in dirs) {
            Vector2Int adj = new Vector2Int(x, z) + dir;
            if (!IsInBounds(adj) || !passableGrid[adj.x, adj.y]) {
                blockedCount++;
            }
        }
        if (blockedCount == 4) return true; // 1x1 封闭
        // 检查相邻网格形成封闭
        for (int dx = -1; dx <= 0; dx++) {
            for (int dz = -1; dz <= 0; dz++) {
                bool isClosed = true;
                for (int i = 0; i < 2; i++) {
                    for (int j = 0; j < 2; j++) {
                        Vector2Int pos = new Vector2Int(x + dx + i, z + dz + j);
                        if (IsInBounds(pos) && passableGrid[pos.x, pos.y]) {
                            isClosed = false;
                        }
                    }
                }
                if (isClosed) return true; // 2x2 封闭
            }
        }
        return false;
    }
    // BFS 验证连通并修复
    private void ValidateAndRepairConnectivity() {
        bool[,] visited = new bool[GridSize, GridSize];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        // 从中心开始 BFS
        Vector2Int center = new Vector2Int(GridSize / 2, GridSize / 2);
        queue.Enqueue(center);
        visited[center.x, center.y] = true;
        while (queue.Count > 0) {
            Vector2Int pos = queue.Dequeue();
            Vector2Int[] dirs = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) };
            foreach (Vector2Int dir in dirs) {
                Vector2Int adj = pos + dir;
                if (IsInBounds(adj) && !visited[adj.x, adj.y] && passableGrid[adj.x, adj.y]) {
                    visited[adj.x, adj.y] = true;
                    queue.Enqueue(adj);
                }
            }
        }
        // 找到未访问的可通行网格，连接到最近主区域
        for (int x = 0; x < GridSize; x++) {
            for (int z = 0; z < GridSize; z++) {
                if (passableGrid[x, z] && !visited[x, z]) {
                    // 找到最近已访问点
                    Vector2Int islandPos = new Vector2Int(x, z);
                    Vector2Int nearestMain = FindNearestMainPoint(islandPos, visited);
                    // 移除沿最短路径的障碍
                    RemoveObstaclesAlongPath(islandPos, nearestMain);
                }
            }
        }
    }
    // 找到最近主区域点
    private Vector2Int FindNearestMainPoint(Vector2Int island, bool[,] visited) {
        // 从孤岛找最近主区域点
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        bool[,] tempVisited = new bool[GridSize, GridSize];
        queue.Enqueue(island);
        tempVisited[island.x, island.y] = true;
        while (queue.Count > 0) {
            Vector2Int pos = queue.Dequeue();
            if (visited[pos.x, pos.y]) return pos;
            Vector2Int[] dirs = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) };
            foreach (Vector2Int dir in dirs) {
                Vector2Int adj = pos + dir;
                if (IsInBounds(adj) && !tempVisited[adj.x, adj.y]) {
                    tempVisited[adj.x, adj.y] = true;
                    queue.Enqueue(adj);
                }
            }
        }
        return new Vector2Int(GridSize / 2, GridSize / 2);
    }
    // 移除路径上障碍
    private void RemoveObstaclesAlongPath(Vector2Int start, Vector2Int end) {
        Vector2 direction = (new Vector2(end.x - start.x, end.y - start.y)).normalized;
        float distance = Vector2.Distance(new Vector2(start.x, start.y), new Vector2(end.x, end.y));
        for (float d = 0; d <= distance; d += 0.5f) {
            Vector2Int pos = new Vector2Int(Mathf.RoundToInt(start.x + direction.x * d), Mathf.RoundToInt(start.y + direction.y * d));
            if (IsInBounds(pos) && !passableGrid[pos.x, pos.y]) {
                passableGrid[pos.x, pos.y] = true;
                // 移除对应障碍 GameObject
                Vector3 worldPos = new Vector3(pos.x - GridSize / 2 + 0.5f, 0.5f, pos.y - GridSize / 2 + 0.5f);
                Collider[] colliders = Physics.OverlapSphere(worldPos, 0.1f);
                foreach (Collider col in colliders) {
                    if (col.CompareTag("Obstacle")) {
                        Destroy(col.gameObject);
                    }
                }
            }
        }
    }
    // 检查边界
    private bool IsInBounds(Vector2Int pos) {
        return pos.x >= 0 && pos.x < GridSize && pos.y >= 0 && pos.y < GridSize;
    }
}
// 辅助结构体
public struct Vector2Int {
    public int x;
    public int y;
    public Vector2Int(int x, int y) {
        this.x = x;
        this.y = y;
    }
    public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
}