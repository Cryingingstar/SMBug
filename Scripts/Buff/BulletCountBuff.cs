using UnityEngine;

public class BulletCountBuff : Buff {
    // 属性变化倍数
    [SerializeField] private int increment = 1;

    public override void Pickup() {
        // 调用Weapon的SetBulletCountPerShot改变单次发射子弹数
        if (Weapon.Instance != null) {
            Weapon.Instance.SetBulletCountPerShot(increment);
        }

        // 调用基类销毁
        base.Pickup();
    }
}