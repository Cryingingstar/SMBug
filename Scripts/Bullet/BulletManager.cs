using UnityEngine;
using System.Collections.Generic;

public class BulletManager : MonoBehaviour {
    // 当前使用的子弹类型序号
    public int currentBulletType = 0;

    // 子弹模板列表
    private List<Bullet> templates = new List<Bullet>();

    // 活跃子弹列表
    private List<ActiveBullet> activeBullets = new List<ActiveBullet>();

    // 层级掩码
    private int enemyLayer;
    private int wallLayer;

    // 单例实例
    public static BulletManager Instance { get; private set; }

    // 活跃子弹结构体
    private struct ActiveBullet {
        public GameObject go; // 子弹 GameObject
        public Bullet template; // 共享属性模板
        public float currentDistance; // 当前飞行距离
        public Vector3 velocity; // 速度矢量
        public int type; // 类型序号

        // 穿透专有字段
        public int currentPierce;
        public bool detectCollision;
        public float pierceTimer;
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

    void Start() {
        // 初始化模板
        if (templates.Count == 0) {
            templates.Add(new Bullet()); // 普通
            templates.Add(new PiercingBullet()); // 穿透
        }

        // 设置层级掩码
        enemyLayer = LayerMask.NameToLayer("Enemy");
        wallLayer = LayerMask.NameToLayer("Wall");
    }

    void FixedUpdate() {
        for (int i = activeBullets.Count - 1; i >= 0; i--) {
            ActiveBullet bullet = activeBullets[i];

            if (bullet.go == null) // 检查是否销毁
            {
                activeBullets.RemoveAt(i); // 移除无效bullet
                continue;
            }

            if (bullet.type == 1) {
                if (bullet.pierceTimer > 0f) {
                    bullet.pierceTimer -= Time.fixedDeltaTime;
                    if (bullet.pierceTimer <= 0f && !bullet.detectCollision) {
                        bullet.detectCollision = true;
                    }
                }
            }

            Vector3 oldPos = bullet.go.transform.position;
            Vector3 displacement = bullet.velocity * Time.fixedDeltaTime;

            int layerMask = (1 << wallLayer);
            if (bullet.type != 1 || bullet.detectCollision) {
                layerMask |= (1 << enemyLayer);
            }

            RaycastHit hit;
            if (Physics.Raycast(oldPos, bullet.velocity.normalized, out hit, displacement.magnitude, layerMask)) {
                bullet.go.transform.position = hit.point;
                bool recycled = HandleCollision(ref bullet, hit.collider);
                if (recycled || bullet.go == null) // 检查回收或销毁
                {
                    continue;
                }
                activeBullets[i] = bullet;
            }
            else {
                bullet.go.transform.position += displacement;
                bullet.currentDistance += displacement.magnitude;
                activeBullets[i] = bullet;

                if (bullet.currentDistance >= bullet.template.maxDistance) {
                    RecycleBullet(i);
                }
            }
        }
    }

    // 生成子弹
    public void SpawnBullet(Vector3 position, Vector3 direction) {
        // 确保模板存在
        while (templates.Count <= currentBulletType) {
            templates.Add(new Bullet());
        }

        GameObject go = BulletPool.Instance.GetBullet(currentBulletType);
        go.transform.position = position;
        go.transform.rotation = Quaternion.LookRotation(direction);

        ActiveBullet newBullet = new ActiveBullet {
            go = go,
            template = templates[currentBulletType], // 共享模板
            currentDistance = 0f,
            velocity = direction * templates[currentBulletType].speed,
            type = currentBulletType,

            currentPierce = 0,
            detectCollision = true,
            pierceTimer = 0f
        };

        activeBullets.Add(newBullet);
    }

    // 处理碰撞
    private bool HandleCollision(ref ActiveBullet bullet, Collider other) {
        int layer = other.gameObject.layer;
        if (layer == wallLayer) {
            RecycleBullet(activeBullets.IndexOf(bullet));
            return true;
        }
        else if (layer == enemyLayer) {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null) {
                float dmg = bullet.template.damage;
                enemy.TakeDamage(dmg);
                if (UIManager.Instance != null) {
                    UIManager.Instance.ShowDamageText(other.transform.position, dmg); // 使用敌人位置弹出伤害数字
                }
            }

            if (bullet.type == 1) {
                bullet.currentPierce++;
                bullet.detectCollision = false;
                bullet.pierceTimer = (bullet.template as PiercingBullet).pierceInterval;

                if (bullet.currentPierce >= (bullet.template as PiercingBullet).maxPierceTimes) {
                    RecycleBullet(activeBullets.IndexOf(bullet));
                    return true;
                }
                return false;
            }
            else {
                RecycleBullet(activeBullets.IndexOf(bullet));
                return true;
            }
        }
        return false;
    }

    // 回收子弹
    private void RecycleBullet(int index) {
        ActiveBullet bullet = activeBullets[index];
        BulletPool.Instance.ReturnBullet(bullet.go, bullet.type);
        activeBullets.RemoveAt(index);
    }

    // 切换子弹类型
    public void SwitchBulletType(int type) {
        currentBulletType = type;
    }

    // 更新属性
    public void UpdateAttributes(float multiplier) {
        // 更新所有模板的属性
        foreach (Bullet template in templates) {
            template.damage *= multiplier;
            if (template is PiercingBullet piercing) {
                piercing.maxPierceTimes = Mathf.RoundToInt(piercing.maxPierceTimes * multiplier);
            }
        }
    }

    // 重置属性
    public void ResetAttributes() {
        // 清空活跃子弹
        for (int i = activeBullets.Count - 1; i >= 0; i--) {
            RecycleBullet(i);
        }

        // 重置模板
        templates.Clear();
        templates.Add(new Bullet());
        templates.Add(new PiercingBullet());
        currentBulletType = 0;

        // 重置池子
        if (BulletPool.Instance != null) {
            BulletPool.Instance.ResetPools();
        }
    }
}