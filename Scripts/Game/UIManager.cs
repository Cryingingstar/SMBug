using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Cinemachine;

public class UIManager : MonoBehaviour {
    // 操作组件引用
    [SerializeField] private Joystick leftJoystick; // 左侧移动摇杆
    [SerializeField] private Joystick rightJoystick; // 右侧射击摇杆
    [SerializeField] private Button dashButton; // 冲刺按钮
    [SerializeField] private Image dashCooldownFill; // 冲刺冷却扇形填充
    [SerializeField] private Button pickupButton; // 增益拾取按钮
    [SerializeField] private Image pickupShadow; // 增益按钮阴影

    // 信息组件引用
    [SerializeField] private Slider healthSlider; // 生命条
    [SerializeField] private TextMeshProUGUI healthText; // 生命文字
    [SerializeField] private Slider expSlider; // 经验条
    [SerializeField] private TextMeshProUGUI expText; // 经验文字
    [SerializeField] private TextMeshProUGUI levelText; // 当前等级
    [SerializeField] private TextMeshProUGUI stageText; // 当前层级号
    [SerializeField] private TextMeshProUGUI remainingEnemiesText; // 剩余敌人

    // 增益描述文本框
    [SerializeField] private GameObject descriptionPanel; // 描述Panel
    [SerializeField] private TextMeshProUGUI descriptionText; // 描述文字
    [SerializeField] private CanvasGroup descriptionCanvasGroup;

    // 伤害数字预制体
    [SerializeField] private GameObject damageTextPrefab; // TextMeshPro预制体

    // 单例实例
    public static UIManager Instance { get; private set; }

    void Awake() {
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
        SetDashCooldown(0f); // 初始无冷却
        DisablePickupButton(); // 初始增益按钮失效
        HideDescription(); // 初始隐藏描述
    }

    // 更新生命条
    public void UpdateHealth(float percent, float current, float max) {
        healthSlider.value = percent;
        healthText.text = $"{current}/{max}";
    }

    // 更新经验条
    public void UpdateExp(float percent, float current, float required) {
        expSlider.value = percent;
        expText.text = $"{current}/{required}";
    }

    // 更新等级
    public void UpdateLevel(int level) {
        levelText.text = $"Lv {level}";
    }

    // 更新层级号
    public void UpdateStage(int stage) {
        stageText.text = $"Stage {stage}";
    }

    // 更新剩余敌人
    public void UpdateRemainingEnemies(int remaining) {
        remainingEnemiesText.text = $"Remaining Enemies: {remaining}";
    }

    // 设置冲刺冷却填充
    public void SetDashCooldown(float percent) {
        dashCooldownFill.fillAmount = percent; // 0=完成，1=冷却中
    }

    // 启用增益按钮
    public void EnablePickupButton(string desc) {
        if (pickupButton != null) {
            pickupButton.interactable = true;
        }
        if (pickupShadow != null) {
            pickupShadow.gameObject.SetActive(false);
        }
        ShowDescription(desc);
    }

    // 禁用增益按钮
    public void DisablePickupButton() {
        if (pickupButton != null) {
            pickupButton.interactable = false;
        }
        if (pickupShadow != null) {
            pickupShadow.gameObject.SetActive(true);
        }
        HideDescription();
    }

    // 显示增益描述
    private void ShowDescription(string desc) {
        if (descriptionCanvasGroup != null && descriptionText != null) {
            descriptionText.text = desc;
            descriptionCanvasGroup.alpha = 1f; // 显示
            descriptionCanvasGroup.blocksRaycasts = true;
        }
    }

    // 隐藏增益描述
    private void HideDescription() {
        if (descriptionCanvasGroup != null) {
            descriptionCanvasGroup.alpha = 0f; // 隐藏
            descriptionCanvasGroup.blocksRaycasts = false;
        }
    }

    // 显示伤害数字
    public void ShowDamageText(Vector3 worldPosition, float damage) {
        GameObject dmgText = Instantiate(damageTextPrefab, worldPosition + Vector3.up * 1f + Random.insideUnitSphere * 0.2f, Quaternion.identity); // 世界空间
        TextMeshPro tmp = dmgText.GetComponent<TextMeshPro>();
        if (tmp != null) {
            tmp.text = damage.ToString();
            tmp.alignment = TextAlignmentOptions.Center; // 居中对齐
            tmp.enableWordWrapping = false; // 无换行
            tmp.fontSize = 2f; // 调整大小

            // 添加Billboard面向相机
            dmgText.AddComponent<Billboard>();

            StartCoroutine(FadeAndPopup(dmgText, tmp));
        }
    }

    // 伤害数字弹出渐隐
    private IEnumerator FadeAndPopup(GameObject dmgObj, TextMeshPro tmp) {
        Vector3 startPos = dmgObj.transform.position;
        float elapsed = 0f;
        float duration = 1.5f;

        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            // 向上弹出
            dmgObj.transform.position = startPos + Vector3.up * (elapsed / duration * 1f);
            // 渐隐
            tmp.alpha = 1f - (elapsed / duration);
            yield return null;
        }
        Destroy(dmgObj);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        StartCoroutine(DelayedRebindUI());
    }

    private IEnumerator DelayedRebindUI() {
        yield return null; // 确保场景对象加载

        // 重新查找并绑定UI组件
        leftJoystick = GameObject.Find("MoveJoystick").GetComponent<Joystick>();
        rightJoystick = GameObject.Find("ShootJoystick").GetComponent<Joystick>();
        dashButton = GameObject.Find("DashButton").GetComponent<Button>();
        dashCooldownFill = GameObject.Find("DashCooldownImage").GetComponent<Image>();
        pickupButton = GameObject.Find("PickupButton").GetComponent<Button>();
        pickupShadow = GameObject.Find("PickupButtonShadow").GetComponent<Image>();
        healthSlider = GameObject.Find("HealthSlider").GetComponent<Slider>();
        healthText = GameObject.Find("HealthText").GetComponent<TextMeshProUGUI>();
        expSlider = GameObject.Find("ExpSlider").GetComponent<Slider>();
        expText = GameObject.Find("ExpText").GetComponent<TextMeshProUGUI>();
        levelText = GameObject.Find("LevelText").GetComponent<TextMeshProUGUI>();
        stageText = GameObject.Find("StageText").GetComponent<TextMeshProUGUI>();
        remainingEnemiesText = GameObject.Find("RemainingEnemiesText").GetComponent<TextMeshProUGUI>();

        GameObject descriptionPanelObj = GameObject.Find("DescriptionPanel");
        if (descriptionPanelObj != null) {
            descriptionPanel = descriptionPanelObj;
            descriptionCanvasGroup = descriptionPanel.GetComponent<CanvasGroup>();
            if (descriptionCanvasGroup == null) {
                Debug.LogWarning("UIManager: CanvasGroup not found on DescriptionPanel.");
            }
            else {
                descriptionCanvasGroup.alpha = 0f; // 初始隐藏
                descriptionCanvasGroup.blocksRaycasts = false;
            }

            Transform descTextTransform = descriptionPanel.transform.Find("DescriptionText");
            if (descTextTransform != null) {
                descriptionText = descTextTransform.GetComponent<TextMeshProUGUI>();
                if (descriptionText == null) {
                    Debug.LogWarning("UIManager: DescriptionText component not found.");
                }
            }
            else {
                Debug.LogWarning("UIManager: DescriptionText child not found.");
            }
        }
        else {
            Debug.LogWarning("UIManager: DescriptionPanel not found in scene.");
        }

        // 重新添加按钮监听
        if (dashButton != null) {
            dashButton.onClick.RemoveAllListeners();
            dashButton.onClick.AddListener(Player.Instance.StartDash);
        }
        if (pickupButton != null) {
            pickupButton.onClick.RemoveAllListeners();
            pickupButton.onClick.AddListener(Player.Instance.OnPickupButtonClicked);
        }

        if (Player.Instance != null) {
            float healthPercent = Player.Instance.currentHealth / Player.Instance.maxHealth;
            UpdateHealth(healthPercent, Player.Instance.currentHealth, Player.Instance.maxHealth);
            float expPercent = Player.Instance.currentExp / Player.Instance.expToNextLevel;
            UpdateExp(expPercent, Player.Instance.currentExp, Player.Instance.expToNextLevel);
            UpdateLevel(Player.Instance.currentLevel);
        }

        if (GameManager.Instance != null) {
            UpdateStage(GameManager.Instance.currentLevel);
            UpdateRemainingEnemies(GameManager.Instance.remainingEnemies);
        }

        // 重置UI状态
        Start();
    }

    void OnDestroy() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}