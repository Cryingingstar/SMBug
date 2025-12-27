using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour {
    // 当前层级号
    public int currentLevel = 1;
    // 当前层级最大生成敌人数
    public int maxEnemiesPerLevel = 10;
    // 增长系数
    public float growthFactor = 0.1f;

    // 敌人相关基础属性
    public float baseEnemyMaxHP = 20f; // 敌人最大生命值基础
    public float baseEnemyDamage = 10f; // 敌人攻击伤害基础
    public float baseEnemyAttackRange = 1.5f; // 敌人攻击检测范围基础
    public float baseEnemyDropExp = 10f; // 敌人掉落经验基础
    public float baseEnemyAttackCooldown = 1.5f; // 敌人攻击冷却基础

    // 当前层级剩余敌人数
    public int remainingEnemies;

    // 增益预制体列表
    [SerializeField] private List<GameObject> buffPrefabs = new List<GameObject>();

    // 单例实例
    public static GameManager Instance { get; private set; }

    void Awake() {
        // 确保不销毁
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else {
            Destroy(gameObject);
        }
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() {
        // 初始化第一层
        InitializeLevel();
    }

    // 初始化层级
    private void InitializeLevel() {
        remainingEnemies = maxEnemiesPerLevel;
        // 重置敌人生成计数
        if (EnemyManager.Instance != null) {
            EnemyManager.Instance.Reset();
        }
        int buffsToSpawn = Random.Range(0, 3); // 随机0-2个增益
        StartCoroutine(SpawnBuffs(buffsToSpawn));
        if (UIManager.Instance != null) {
            UIManager.Instance.UpdateStage(currentLevel);
            UIManager.Instance.UpdateRemainingEnemies(remainingEnemies);
        }
    }

    // 计算难度变化倍数
    public float CalculateMultiplier() {
        // 更新增长系数以确保平缓变化
        growthFactor = 0.1f / (1 + currentLevel * 0.01f);
        return 1 + Mathf.Sqrt(currentLevel) * growthFactor;
    }

    // 更新层级系统
    public void UpdateLevelAttributes() {
        float multiplier = CalculateMultiplier();

        // 增加属性
        maxEnemiesPerLevel = Mathf.RoundToInt(10 * multiplier);
        baseEnemyMaxHP *= multiplier;
        baseEnemyDamage *= multiplier;
        baseEnemyAttackRange *= multiplier;
        baseEnemyDropExp *= multiplier;

        // 减少属性
        baseEnemyAttackCooldown /= multiplier;

        // 通知 EnemyManager 更新所有敌人
        if (EnemyManager.Instance != null) {
            EnemyManager.Instance.UpdateAllEnemies();
        }
    }

    // 敌人死亡时调用
    public void EnemyDefeated() {
        remainingEnemies--;
        UIManager.Instance.UpdateRemainingEnemies(remainingEnemies);
        if (remainingEnemies <= 0) {
            StartCoroutine(WaitAndEnterNextLevel());
        }
    }

    // 进入下一层逻辑
    private IEnumerator WaitAndEnterNextLevel() {
        yield return new WaitForSeconds(3f); // 等待3秒
        currentLevel++;
        UpdateLevelAttributes(); // 更新属性
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        InitializeLevel(); // 重新初始化层级
    }

    // 玩家死亡重置
    public void ResetOnPlayerDeath() {
        // 重置游戏管理器属性
        currentLevel = 1;
        maxEnemiesPerLevel = 10;
        growthFactor = 0.1f;

        // 重置敌人基础属性
        baseEnemyMaxHP = 20f;
        baseEnemyDamage = 10f;
        baseEnemyAttackRange = 1.5f;
        baseEnemyDropExp = 10f;
        baseEnemyAttackCooldown = 1.5f;

        UIManager.Instance.UpdateStage(1);
        UIManager.Instance.UpdateRemainingEnemies(10);

        // 通知玩家重置
        if (Player.Instance != null) {
            Player.Instance.ResetAttributes();
        }
        // 通知武器重置
        if (Weapon.Instance != null) {
            Weapon.Instance.ResetAttributes();
        }
        // 通知敌人管理器重置
        if (EnemyManager.Instance != null) {
            EnemyManager.Instance.Reset();
        }

        StartCoroutine(ReloadSceneAfterDelay(0.1f));
    }

    private IEnumerator ReloadSceneAfterDelay(float delay) {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        if (Player.Instance != null) {
            Player.Instance.transform.position = Vector3.zero;
        }
        InitializeLevel();
    }

    // 生成增益
    private IEnumerator SpawnBuffs(int count) {
        for (int i = 0; i < count; i++) {
            if (i > 0) {
                yield return new WaitForSeconds(10f); // 间隔10秒生成后续增益
            }
            SpawnSingleBuff();
        }
    }

    // 生成单个增益
    private void SpawnSingleBuff() {
        if (buffPrefabs.Count == 0) return;
        int index = Random.Range(0, buffPrefabs.Count);
        // 以地图中心为圆心，半径25内随机位置
        Vector2 randomCircle = Random.insideUnitCircle * 25f;
        Vector3 position = new Vector3(randomCircle.x, 0f, randomCircle.y);
        Instantiate(buffPrefabs[index], position, Quaternion.identity);
    }

    // 场景加载
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        // 初始化玩家位置并通知摄像机
        if (Player.Instance != null) {
            Player.Instance.transform.position = Vector3.zero;
            // 强制触发OnSceneLoaded以确保摄像机绑定
            Player.Instance.OnSceneLoaded(scene, mode); // 手动调用
        }
        else {
            Debug.LogWarning("GameManager: Player.Instance is null in OnSceneLoaded.");
        }
        InitializeLevel();
    }

    void OnDestroy() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}