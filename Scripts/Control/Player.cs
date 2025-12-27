using System.Collections;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Player : MonoBehaviour {
    // 可变属性
    public float maxHealth = 100f; // 最大生命值
    public float currentHealth = 100f; // 当前生命值
    public float moveSpeed = 5f; // 移动速度
    public float rotationSpeed = 720f; // 旋转速度
    public float dashSpeed = 35f; // 冲刺速度
    public float dashDuration = 0.1f; // 冲刺持续时间
    public float dashCooldown = 1f; // 冲刺冷却时间
    public int currentLevel = 1; // 当前等级
    public float expToNextLevel = 100f; // 升到下一级所需经验
    public float currentExp = 0f; // 当前已获得经验

    // 组件引用
    private Rigidbody rb;
    private Collider playerCollider;
    [SerializeField] private Joystick moveJoystick; // 左侧移动虚拟摇杆
    [SerializeField] private Button dashButton; // 右侧冲刺按钮
    [SerializeField] private Button pickupButton; // 增益拾取按钮

    // 冲刺状态
    private bool isDashing = false;
    private bool canDash = true;
    private bool isInvincible = false; // 无敌状态
    private Buff currentBuff; // 当前碰撞的增益

    // 虚拟摄像机
    [SerializeField] private CinemachineVirtualCamera virtualCamera;

    // 单例实例
    public static Player Instance { get; private set; }

    void Awake() {
        // 单例模式
        if (Instance == null) {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else {
            Destroy(gameObject);
        }

        // 获取组件
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() {
        // 设置虚拟摄像机跟随
        if (virtualCamera != null) {
            virtualCamera.Follow = transform;
            // 确保不跟随旋转
        }

        // 初始化冲刺按钮
        if (dashButton != null) {
            dashButton.onClick.AddListener(StartDash);
        }

        UIManager.Instance.SetDashCooldown(0f);

        // 初始化增益拾取
        if (pickupButton != null) {
            pickupButton.onClick.AddListener(OnPickupButtonClicked);
        }
        ClearCurrentBuff(); // 初始禁用
    }

    void FixedUpdate() {
        // 处理移动
        HandleMovement();
    }

    // 处理玩家移动
    private void HandleMovement() {
        if (isDashing) return; // 冲刺时不处理普通移动

        // 获取虚拟摇杆输入
        Vector2 input = moveJoystick != null ? moveJoystick.Direction : Vector2.zero;
        Vector3 moveDirection = new Vector3(input.x, 0f, input.y).normalized;

        // 应用移动
        rb.velocity = new Vector3(moveDirection.x * moveSpeed, 0, moveDirection.z * moveSpeed);

        // 如果有输入，更新旋转
        if (moveDirection != Vector3.zero) {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    // 开始冲刺
    public void StartDash() {
        if (!canDash || isDashing) return;

        StartCoroutine(Dash());
    }

    // 冲刺协程
    private IEnumerator Dash() {
        isDashing = true;
        canDash = false;
        isInvincible = true; // 冲刺期间无敌

        // 获取当前朝向
        Vector3 dashDirection = transform.forward;
        float elapsedTime = 0f;
        float accelerationTime = 0.05f; // 加速度过渡时间

        // 加速阶段
        while (elapsedTime < dashDuration) {
            float t = elapsedTime / accelerationTime;
            float currentSpeed = Mathf.Lerp(moveSpeed, dashSpeed, t);
            rb.velocity = dashDirection * currentSpeed;
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 保持冲刺速度
        rb.velocity = dashDirection * dashSpeed;
        yield return new WaitForSeconds(dashDuration - accelerationTime);

        // 减速阶段
        elapsedTime = 0f;
        while (elapsedTime < accelerationTime) {
            float t = elapsedTime / accelerationTime;
            float currentSpeed = Mathf.Lerp(dashSpeed, 0f, t);
            rb.velocity = dashDirection * currentSpeed;
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 冲刺结束
        rb.velocity = Vector3.zero;
        isDashing = false;
        isInvincible = false;

        // 开始冷却
        StartCoroutine(DashCooldown());
    }

    // 冲刺冷却协程
    private IEnumerator DashCooldown() {
        float elapsed = 0f;
        while (elapsed < dashCooldown) {
            elapsed += Time.deltaTime;
            UIManager.Instance.SetDashCooldown(1f - (elapsed / dashCooldown)); // 冷却填充
            yield return null;
        }
        canDash = true;
        UIManager.Instance.SetDashCooldown(0f);
    }

    // 受到伤害
    public void TakeDamage(float damage) {
        if (isInvincible) return;
        currentHealth -= damage;
        if (currentHealth <= 0) {
            Die();
        }
        float percent = currentHealth / maxHealth;
        UIManager.Instance.UpdateHealth(percent, currentHealth, maxHealth);
    }

    // 玩家死亡
    private void Die() {
        // 通知GameManager重置并重新加载场景
        GameManager.Instance.ResetOnPlayerDeath();
    }

    // 获得经验
    public void GainExperience(float exp) {
        currentExp += exp;
        while (currentExp >= expToNextLevel) {
            LevelUp();
        }
        float percent = currentExp / expToNextLevel;
        UIManager.Instance.UpdateExp(percent, currentExp, expToNextLevel);
    }

    // 升级
    private void LevelUp() {
        currentExp -= expToNextLevel;
        currentLevel++;
        float multiplier = GameManager.Instance.CalculateMultiplier();
        maxHealth *= multiplier;
        currentHealth = maxHealth;
        expToNextLevel *= multiplier;
        if (Weapon.Instance != null) Weapon.Instance.UpdateAttributesOnLevelUp(multiplier);
        if (BulletManager.Instance != null) BulletManager.Instance.UpdateAttributes(multiplier);
        UIManager.Instance.UpdateHealth(1f, currentHealth, maxHealth);
        UIManager.Instance.UpdateExp(0f, 0f, expToNextLevel);
        UIManager.Instance.UpdateLevel(currentLevel);
    }

    // 重置玩家属性
    public void ResetAttributes() {
        maxHealth = 100f;
        currentHealth = 100f;
        moveSpeed = 5f;
        rotationSpeed = 720f;
        dashSpeed = 35f;
        dashDuration = 0.1f;
        dashCooldown = 1f;
        currentLevel = 1;
        expToNextLevel = 100f;
        currentExp = 0f;

        // 重置冲刺状态
        isDashing = false;
        canDash = true;
        isInvincible = false;
        UIManager.Instance.SetDashCooldown(0f);

        // 停止移动
        rb.velocity = Vector3.zero;

        ClearCurrentBuff();

        // 通知UI重置
        UIManager.Instance.UpdateHealth(1f, 100f, 100f);
        UIManager.Instance.UpdateExp(0f, 0f, 100f);
        UIManager.Instance.UpdateLevel(1);
    }

    // 设置当前增益
    public void SetCurrentBuff(Buff buff) {
        currentBuff = buff;
        UIManager.Instance.EnablePickupButton(buff.description);
    }

    // 清空当前增益
    public void ClearCurrentBuff() {
        currentBuff = null;
        UIManager.Instance.DisablePickupButton();
    }

    // 拾取当前增益
    public void OnPickupButtonClicked() {
        if (currentBuff != null) {
            currentBuff.Pickup();
            ClearCurrentBuff();
        }
        else {
            Debug.LogWarning("Player: OnPickupButtonClicked called but currentBuff is null."); // 调试无buff情况
        }
    }

    public void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        StartCoroutine(DelayedCameraRebind());
    }

    private IEnumerator DelayedCameraRebind() {
        yield return new WaitForEndOfFrame(); // 确保相机加载

        // 重新查找摇杆和按钮
        moveJoystick = GameObject.Find("MoveJoystick").GetComponent<Joystick>();
        dashButton = GameObject.Find("DashButton").GetComponent<Button>();
        if (dashButton != null) {
            dashButton.onClick.RemoveAllListeners();
            dashButton.onClick.AddListener(StartDash);
        }
        pickupButton = GameObject.Find("PickupButton").GetComponent<Button>();
        if (pickupButton != null) {
            pickupButton.onClick.RemoveAllListeners();
            pickupButton.onClick.AddListener(OnPickupButtonClicked);
        }

        // 清空旧引用
        virtualCamera = null;

        // 重新查找虚拟摄像机
        GameObject cameraObj = GameObject.Find("Virtual Camera");
        if (cameraObj != null) {
            virtualCamera = cameraObj.GetComponent<CinemachineVirtualCamera>();
            if (virtualCamera != null) {
                virtualCamera.Follow = transform; // 重新绑定玩家Transform
                virtualCamera.LookAt = null; // 确保不跟随旋转
            }
            else {
                Debug.LogError("Player: CinemachineVirtualCamera component not found on VirtualCamera.");
            }
        }
        else {
            Debug.LogError("Player: VirtualCamera GameObject not found in scene.");
        }

        if (UIManager.Instance != null) {
            float healthPercent = currentHealth / maxHealth;
            UIManager.Instance.UpdateHealth(healthPercent, currentHealth, maxHealth);
            float expPercent = currentExp / expToNextLevel;
            UIManager.Instance.UpdateExp(expPercent, currentExp, expToNextLevel);
            UIManager.Instance.UpdateLevel(currentLevel);
        }
    }

    void OnDestroy() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}