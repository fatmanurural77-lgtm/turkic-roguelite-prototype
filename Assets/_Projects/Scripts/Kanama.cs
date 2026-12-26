using UnityEngine;

public class Kanama : MonoBehaviour
{
    private EnemyBase enemy;
    private float timeLeft;
    private float tickTimer;
    private int damage;
    private const float Tick = 0.5f;

    public static void Apply(EnemyBase target, float seconds, int damagePerTick)
    {
        if (target == null || target.IsDead) return;
        Kanama k = target.GetComponent<Kanama>();
        if (k == null) k = target.gameObject.AddComponent<Kanama>();
        k.enemy = target;
        k.timeLeft = Mathf.Max(k.timeLeft, seconds);
        k.damage = Mathf.Max(k.damage, damagePerTick);
        if (k.tickTimer <= 0f) k.tickTimer = Tick;
    }

    private void Update()
    {
        if (enemy == null || enemy.IsDead) { Destroy(this); return; }
        timeLeft -= Time.deltaTime;
        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = Tick;
            enemy.TakeDot(damage);
        }
        if (timeLeft <= 0f) Destroy(this);
    }
}
