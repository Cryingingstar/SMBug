using UnityEngine;

public class PiercingBulletBuff : Buff {
    // 子弹种类序号
    [SerializeField] private int bulletTypeIndex = 1;

    // 重写拾取方法
    public override void Pickup() {
        // 通知BulletManager切换子弹对象池
        if (BulletManager.Instance != null) {
            BulletManager.Instance.SwitchBulletType(bulletTypeIndex);
        }

        // 调用基类销毁
        base.Pickup();
    }
}