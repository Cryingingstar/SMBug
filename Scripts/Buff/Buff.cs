using UnityEngine;

public class Buff : MonoBehaviour {
    // 增益描述字符串
    public string description = "Description";

    // 碰撞检测
    void OnTriggerEnter(Collider other) {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player")) {
            // 通知Player启用按钮并显示描述
            if (Player.Instance != null) {
                Player.Instance.SetCurrentBuff(this);
            }
        }
    }

    void OnTriggerExit(Collider other) {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player")) {
            // 通知Player禁用按钮并隐藏描述
            if (Player.Instance != null) {
                Player.Instance.ClearCurrentBuff();
            }
        }
    }

    // 拾取增益
    public virtual void Pickup() {
        // 销毁增益物体
        Destroy(gameObject);
    }
}