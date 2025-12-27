using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Weapon : MonoBehaviour {
    // 可变属性
    public float rotationSpeed = 720f; // 旋转速度
    public float shootCooldown = 0.75f; // 射击冷却时间
    public float shootCooldownTimer = 0.75f; // 射击冷却计时器
    public int bulletCountPerShot = 1; // 单次发射子弹数
    public float maxSpreadAngle = 0f; // 子弹最大扩散角度

    // 组件引用
    [SerializeField] private Joystick shootJoystick; // 右侧射击虚拟摇杆
    [SerializeField] private Transform firePoint; // 子弹发射点
    private Transform playerTransform; // 玩家Transform

    // 武器与玩家的距离
    [SerializeField] private float orbitRadius = 1f; // 武器绕玩家旋转的半径

    // 单例实例
    public static Weapon Instance { get; private set; }

    void Awake() {
        // 单例模式
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else {
            Destroy(gameObject);
        }

        // 获取玩家Transform
        playerTransform = transform.parent;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() {
        // 确保firePoint已赋值
        if (firePoint == null) {
            firePoint = transform;
        }
    }

    void Update() {
        // 处理武器移动
        HandleMovement();

        // 更新射击冷却计时器
        if (shootCooldownTimer < shootCooldown) {
            shootCooldownTimer += Time.deltaTime;
        }

        // 自动射击
        if (shootJoystick != null && shootCooldownTimer >= shootCooldown && shootJoystick.Direction != Vector2.zero) {
            Shoot();
        }
    }

    // 处理武器移动
    private void HandleMovement() {
        Vector2 input = shootJoystick != null ? shootJoystick.Direction : Vector2.zero;

        if (input != Vector2.zero) {
            // 计算绝对方向
            Vector3 worldDirection = new Vector3(input.x, 0f, input.y).normalized;

            // 更新武器位置
            transform.position = playerTransform.position + worldDirection * orbitRadius;

            // 更新旋转
            Quaternion targetRotation = Quaternion.LookRotation(worldDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        else {
            // 无输入时默认在前方
            transform.position = playerTransform.position + playerTransform.forward * orbitRadius;
            transform.rotation = playerTransform.rotation;
        }
    }

    // 射击逻辑
    private void Shoot() {
        shootCooldownTimer = 0f;

        // 计算基础方向
        Vector3 baseDirection = (transform.position - playerTransform.position).normalized;

        float startAngle = -maxSpreadAngle / 2f;
        float angleStep = bulletCountPerShot > 1 ? maxSpreadAngle / (bulletCountPerShot - 1) : 0f;
        for (int i = 0; i < bulletCountPerShot; i++) {
            float currentAngle = startAngle + (i * angleStep);
            // 计算旋转
            Quaternion spreadRotation = Quaternion.Euler(0f, currentAngle, 0f);
            Vector3 bulletDirection = spreadRotation * baseDirection;
            BulletManager.Instance.SpawnBullet(firePoint.position, bulletDirection);
        }
    }

    // 更新属性
    public void UpdateAttributesOnLevelUp(float multiplier) {
        // 减少射击冷却时间
        shootCooldown /= multiplier;
        shootCooldownTimer = Mathf.Min(shootCooldownTimer, shootCooldown); // 确保计时器不超冷却时间
    }

    // 重置属性
    public void ResetAttributes() {
        rotationSpeed = 720f;
        shootCooldown = 0.75f;
        shootCooldownTimer = 0.75f;
        bulletCountPerShot = 1;
        maxSpreadAngle = 0f;

        // 通知子弹管理器重置
        if (BulletManager.Instance != null) {
            BulletManager.Instance.ResetAttributes();
        }
    }

    // 设置单次发射子弹数
    public void SetBulletCountPerShot(int increment) {
        bulletCountPerShot = Mathf.RoundToInt(bulletCountPerShot + increment);
        bulletCountPerShot = Mathf.Clamp(bulletCountPerShot, 1, 10);

        // 线性计算扩散角度
        maxSpreadAngle = 90f * (bulletCountPerShot - 1f) / 9f;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        // 重新获取玩家Transform和摇杆
        playerTransform = transform.parent;
        if (playerTransform == null) {
            Debug.LogWarning("Weapon: Player parent not found after scene load.");
        }

        shootJoystick = GameObject.Find("ShootJoystick").GetComponent<Joystick>();
        if (shootJoystick == null) {
            Debug.LogWarning("Weapon: ShootJoystick not found after scene load.");
        }
    }

    void OnDestroy() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}