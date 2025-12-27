using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour {
    // 可变属性
    public float maxHealth = 20f; // 最大生命值
    public float currentHealth = 20f; // 当前生命值
    public float attackCooldown = 1.5f; // 攻击冷却时间
    public float attackCooldownTimer = 0f; // 攻击冷却计时器
    public float damage = 10f; // 攻击伤害
    public float stunTime = 1.5f; // 受击眩晕时间
    public float attackRange = 1.5f; // 攻击检测范围
    public float dropExp = 10f; // 掉落经验

    // 组件
    public NavMeshAgent agent;
    protected Collider enemyCollider;

    // 状态
    protected bool isStunned = false;
    protected float stunTimer = 0f;

    void Awake() {
        agent = GetComponent<NavMeshAgent>();
        enemyCollider = GetComponent<Collider>();
    }

    // 追逐玩家
    public virtual void Chase(Transform player) {
        // 设置目标为玩家
        if (agent != null && !isStunned) {
            agent.SetDestination(player.position);
        }
    }

    // 攻击玩家
    public virtual void Attack(Transform player) { }

    // 受到伤害
    public virtual void TakeDamage(float dmg) {
        currentHealth -= dmg;
        if (currentHealth <= 0) {
            Die();
        }
        else {
            isStunned = true;
            stunTimer = stunTime;
            if (agent != null) agent.isStopped = true;
        }
    }

    // 死亡
    public virtual void Die() {
        // 通知 Player 获得经验
        if (Player.Instance != null) {
            Player.Instance.GainExperience(dropExp);
        }

        // 通知 GameManager 敌人击败
        GameManager.Instance.EnemyDefeated();

        // 通知 EnemyManager 回收
        EnemyManager.Instance.RecycleEnemy(gameObject);
    }

    // 更新眩晕状态
    public void UpdateStun() {
        if (isStunned) {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0) {
                isStunned = false;
                if (agent != null) {
                    agent.isStopped = false;
                }
            }
        }
    }
}