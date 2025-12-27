using UnityEngine;

public class PiercingBullet : Bullet {
    public int maxPierceTimes = 3; // 最大穿透次数
    public float pierceInterval = 0.15f; // 穿透间隔时间
}