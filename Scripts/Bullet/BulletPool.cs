using UnityEngine;
using System.Collections.Generic;

public class BulletPool : MonoBehaviour {
    // 子弹预制体列表
    [SerializeField] private List<GameObject> bulletPrefabs = new List<GameObject>();

    // 每个类型初始池大小
    [SerializeField] private int initialPoolSize = 50;

    // 对象池字典
    private Dictionary<int, Queue<GameObject>> pools = new Dictionary<int, Queue<GameObject>>();

    // 单例实例
    public static BulletPool Instance { get; private set; }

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
        for (int type = 0; type < bulletPrefabs.Count; type++) {
            InitializePool(type);
        }
    }

    // 初始化特定类型的池子
    private void InitializePool(int type) {
        if (!pools.ContainsKey(type)) {
            pools[type] = new Queue<GameObject>();
        }

        for (int i = 0; i < initialPoolSize; i++) {
            GameObject bullet = Instantiate(bulletPrefabs[type], transform); // 设为池的子对象
            bullet.SetActive(false);
            // 添加 Collider 并设为 Trigger
            if (bullet.GetComponent<Collider>() == null) {
                SphereCollider collider = bullet.AddComponent<SphereCollider>();
                collider.isTrigger = true;
                collider.radius = 0.25f;
            }
            pools[type].Enqueue(bullet);
        }
    }

    // 获取子弹
    public GameObject GetBullet(int type) {
        if (!pools.ContainsKey(type)) {
            InitializePool(type);
        }

        if (pools[type].Count == 0) {
            // 扩展池子
            for (int i = 0; i < initialPoolSize / 2; i++) {
                GameObject bullet = Instantiate(bulletPrefabs[type], transform); // 设为池的子对象
                bullet.SetActive(false);
                if (bullet.GetComponent<Collider>() == null) {
                    SphereCollider collider = bullet.AddComponent<SphereCollider>();
                    collider.isTrigger = true;
                    collider.radius = 0.25f;
                }
                pools[type].Enqueue(bullet);
            }
        }

        GameObject activeBullet = pools[type].Dequeue();
        //if (activeBullet == null)
        //{
        //    activeBullet = Instantiate(bulletPrefabs[type]);
        //    activeBullet.SetActive(false);
        //}
        activeBullet.SetActive(true);
        return activeBullet;
    }

    // 回收子弹
    public void ReturnBullet(GameObject bullet, int type) {
        bullet.SetActive(false);
        bullet.transform.SetParent(transform);
        pools[type].Enqueue(bullet);
    }

    public void ResetPools() {
        foreach (var kvp in pools) {
            Queue<GameObject> pool = kvp.Value;
            while (pool.Count > 0) {
                GameObject bullet = pool.Dequeue();
                if (bullet != null) {
                    Destroy(bullet); // 显式销毁旧 GameObject
                }
            }
        }
        pools.Clear();

        // 重新初始化所有类型池子
        for (int type = 0; type < bulletPrefabs.Count; type++) {
            InitializePool(type);
        }
    }
}