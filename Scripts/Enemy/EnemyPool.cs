using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyPool : MonoBehaviour {
    // 敌人预制体列表
    public List<GameObject> enemyPrefabs = new List<GameObject>();

    // 每个类型初始池大小
    [SerializeField] private int initialPoolSize = 50;

    // 对象池字典
    private Dictionary<int, Queue<GameObject>> pools = new Dictionary<int, Queue<GameObject>>();

    // 单例实例
    public static EnemyPool Instance { get; private set; }

    void Awake() {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else {
            Destroy(gameObject);
        }
    }

    void Start() {
        // 为每个类型预实例化对象池
        for (int type = 0; type < enemyPrefabs.Count; type++) {
            InitializePool(type);
        }
    }

    // 初始化特定类型的池子
    private void InitializePool(int type) {
        if (!pools.ContainsKey(type)) {
            pools[type] = new Queue<GameObject>();
        }

        for (int i = 0; i < initialPoolSize; i++) {
            GameObject enemy = Instantiate(enemyPrefabs[type], transform); // 设为池的子对象
            enemy.SetActive(false);
            // 添加 NavMeshAgent 和 Collider
            if (enemy.GetComponent<NavMeshAgent>() == null) {
                enemy.AddComponent<NavMeshAgent>();
            }
            if (enemy.GetComponent<Collider>() == null) {
                enemy.AddComponent<BoxCollider>();
            }
            pools[type].Enqueue(enemy);
        }
    }

    // 从池中获取敌人
    public GameObject GetEnemy(int type) {
        if (!pools.ContainsKey(type)) {
            InitializePool(type);
        }

        if (pools[type].Count == 0) {
            // 扩展池子
            for (int i = 0; i < initialPoolSize / 2; i++) {
                GameObject enemy = Instantiate(enemyPrefabs[type], transform); // 设为池的子对象
                enemy.SetActive(false);
                if (enemy.GetComponent<NavMeshAgent>() == null) {
                    enemy.AddComponent<NavMeshAgent>();
                }
                if (enemy.GetComponent<Collider>() == null) {
                    enemy.AddComponent<BoxCollider>();
                }
                pools[type].Enqueue(enemy);
            }
        }

        GameObject activeEnemy = pools[type].Dequeue();
        //if (activeEnemy == null) // 检查 null
        //{
        //    activeEnemy = Instantiate(enemyPrefabs[type]); // 重新实例化
        //    activeEnemy.SetActive(false);
        //}
        activeEnemy.SetActive(true);
        return activeEnemy;
    }

    // 回收敌人到池子
    public void ReturnEnemy(GameObject enemy, int type) {
        enemy.SetActive(false);
        enemy.transform.SetParent(transform);
        pools[type].Enqueue(enemy);
    }

    // 重置池子
    public void ResetPools() {
        foreach (var kvp in pools) {
            Queue<GameObject> pool = kvp.Value;
            while (pool.Count > 0) {
                GameObject enemy = pool.Dequeue();
                if (enemy != null) {
                    Destroy(enemy); // 显式销毁旧 GameObject
                }
            }
        }
        pools.Clear();

        // 重新初始化所有类型池子
        for (int type = 0; type < enemyPrefabs.Count; type++) {
            InitializePool(type);
        }
    }
}