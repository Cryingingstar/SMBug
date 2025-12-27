using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyManager : MonoBehaviour {
    // 活跃敌人列表
    private List<ActiveEnemy> activeEnemies = new List<ActiveEnemy>();

    // 生成参数
    [SerializeField] private float spawnInterval = 5f; // 生成间隔时间
    [SerializeField] private float spawnRadius = 25f; // 生成半径
    private float spawnTimer = 0f;
    private int spawnedCount = 0; // 当前层已生成敌人数

    // 分频更新参数
    [SerializeField] private float nearUpdateInterval = 0.1f; // 近距离更新间隔
    [SerializeField] private float farUpdateInterval = 1f; // 远距离更新间隔
    [SerializeField] private float farDistanceThreshold = 10f; // 远近阈值

    // 玩家引用
    private Transform playerTransform;

    // 单例实例
    public static EnemyManager Instance { get; private set; }

    // 活跃敌人结构体
    private struct ActiveEnemy {
        public GameObject go; // 敌人 GameObject
        public Enemy enemyScript; // Enemy 脚本
        public float lastUpdateTime; // 上次更新时间
        public int type; // 类型序号
    }

    void Awake() {
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else {
            Destroy(gameObject);
        }
    }

    void Update() {
        if (playerTransform == null && Player.Instance != null) {
            playerTransform = Player.Instance.transform;
        }
        if (playerTransform == null) return;

        // 更新生成计时器
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval && spawnedCount < GameManager.Instance.maxEnemiesPerLevel) {
            SpawnEnemy();
            spawnTimer = 0f;
        }

        // 仅当有活跃敌人时才执行统一更新和 AI
        if (activeEnemies.Count > 0) {
            // 统一更新所有敌人的计时器
            for (int i = 0; i < activeEnemies.Count; i++) {
                ActiveEnemy ae = activeEnemies[i];
                if (ae.enemyScript.attackCooldownTimer < ae.enemyScript.attackCooldown) {
                    ae.enemyScript.attackCooldownTimer += Time.deltaTime;
                }
                ae.enemyScript.UpdateStun();
                activeEnemies[i] = ae;
            }

            // 批量处理活跃敌人 AI
            BatchUpdateAI();
        }
    }

    // 生成敌人
    private void SpawnEnemy() {
        // 随机类型
        int type = Random.Range(0, EnemyPool.Instance.enemyPrefabs.Count);
        Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
        Vector3 position = new Vector3(randomCircle.x, 0f, randomCircle.y);

        // 检查位置是否在 NavMesh 上
        NavMeshHit hit;
        if (NavMesh.SamplePosition(position, out hit, 5f, NavMesh.AllAreas)) {
            position = hit.position;
        }
        else {
            return; // 无效位置不生成
        }

        GameObject go = EnemyPool.Instance.GetEnemy(type);
        go.transform.position = position;

        Enemy enemyScript = go.GetComponent<Enemy>();
        if (enemyScript != null) {
            enemyScript.Chase(playerTransform);
            // 更新属性为当前层级值
            UpdateEnemyAttributes(enemyScript);
        }

        ActiveEnemy newEnemy = new ActiveEnemy {
            go = go,
            enemyScript = enemyScript,
            lastUpdateTime = Time.time,
            type = type
        };

        activeEnemies.Add(newEnemy);
        spawnedCount++;
    }

    // 批量更新 AI
    private void BatchUpdateAI() {
        for (int i = activeEnemies.Count - 1; i >= 0; i--) {
            if (i >= activeEnemies.Count || i < 0) continue;

            ActiveEnemy ae = activeEnemies[i];
            float distToPlayer = Vector3.Distance(ae.go.transform.position, playerTransform.position);
            float updateInterval = distToPlayer > farDistanceThreshold ? farUpdateInterval : nearUpdateInterval;

            if (Time.time >= ae.lastUpdateTime + updateInterval) {
                bool recycled = false;
                if (distToPlayer <= ae.enemyScript.attackRange && ae.enemyScript.attackCooldownTimer >= ae.enemyScript.attackCooldown) {
                    ae.enemyScript.Attack(playerTransform);
                    recycled = IsEnemyRecycled(ae.go);
                }
                else {
                    ae.enemyScript.Chase(playerTransform);
                    if (ae.enemyScript.agent != null) {
                        ae.enemyScript.agent.isStopped = false;
                    }
                    recycled = IsEnemyRecycled(ae.go);
                }

                ae.lastUpdateTime = Time.time;

                if (!recycled && i < activeEnemies.Count && i >= 0)
                {
                    activeEnemies[i] = ae;
                }
            }
        }
    }

    // 检查敌人是否已被回收
    private bool IsEnemyRecycled(GameObject enemyGo) {
        return !enemyGo.activeSelf || !activeEnemies.Exists(ae => ae.go == enemyGo);
    }

    // 更新所有敌人属性
    public void UpdateAllEnemies() {
        foreach (ActiveEnemy ae in activeEnemies) {
            UpdateEnemyAttributes(ae.enemyScript);
        }
    }

    // 更新单个敌人属性
    private void UpdateEnemyAttributes(Enemy enemy) {
        enemy.maxHealth = GameManager.Instance.baseEnemyMaxHP;
        enemy.currentHealth = enemy.maxHealth; // 新生成或更新时满血
        enemy.damage = GameManager.Instance.baseEnemyDamage;
        enemy.attackRange = GameManager.Instance.baseEnemyAttackRange;
        enemy.dropExp = GameManager.Instance.baseEnemyDropExp;
        enemy.attackCooldown = GameManager.Instance.baseEnemyAttackCooldown;
        enemy.attackCooldownTimer = 0f;
    }

    // 回收敌人
    public void RecycleEnemy(GameObject enemyGo) {
        for (int i = 0; i < activeEnemies.Count; i++) {
            if (activeEnemies[i].go == enemyGo) {
                EnemyPool.Instance.ReturnEnemy(enemyGo, activeEnemies[i].type);
                activeEnemies.RemoveAt(i);
                return;
            }
        }
    }

    // 重置
    public void Reset() {
        // 清空活跃敌人
        for (int i = activeEnemies.Count - 1; i >= 0; i--) {
            RecycleEnemy(activeEnemies[i].go);
        }
        spawnedCount = 0;
        spawnTimer = 0f;

        // 重置池子
        if (EnemyPool.Instance != null) {
            EnemyPool.Instance.ResetPools();
        }
    }
}