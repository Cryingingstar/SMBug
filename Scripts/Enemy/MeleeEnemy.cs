using UnityEngine;
using UnityEngine.AI;

public class MeleeEnemy : Enemy {
    public override void Chase(Transform player) {
        if (agent != null && !isStunned) {
            agent.SetDestination(player.position);
        }
    }

    public override void Attack(Transform player) {
        if (attackCooldownTimer >= attackCooldown) {
            // æ‡¿Î<=∑∂Œß ±Õ£÷π“∆∂Ø
            if (agent != null) {
                agent.isStopped = true;
            }

            // ‘Ï≥……À∫¶
            if (Player.Instance != null) {
                Player.Instance.TakeDamage(damage);
            }

            // ø™ º¿‰»¥
            attackCooldownTimer = 0f;

            // ¡¢º¥ºÏ≤Èæ‡¿Î
            float distToPlayer = Vector3.Distance(transform.position, player.position);
            if (distToPlayer > attackRange && agent != null) {
                agent.isStopped = false;
            }
        }
    }
}