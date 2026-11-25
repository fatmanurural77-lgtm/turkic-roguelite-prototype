using UnityEngine;

// Yakın dövüşçü düşman. Ortak davranışlar EnemyBase'te; burada sadece:
// oyuncuyu kovala, yakına gelince sararıp (uyarı) vur.
public class Enemy : EnemyBase
{
    [Header("Saldırı")]
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackRange = 1.8f;     // Bu mesafede (yatay) saldırmaya başlar
    [SerializeField] private float windupTime = 0.35f;     // Vurmadan önceki uyarı süresi (sararır)
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private Color windupColor = new Color(1f, 0.85f, 0.1f);

    private bool isWindingUp;
    private float windupTimer;
    private float attackCooldownTimer;

    protected override bool UpdateBehavior(float dt)
    {
        // Kovalama: belli aralıklarla rota hesapla
        repathTimer -= dt;
        if (player != null && repathTimer <= 0f)
        {
            agent.SetDestination(player.position);
            repathTimer = repathInterval;
        }

        UpdateAttack(dt);
        return false;   // Yakın dövüşçü hiç "durmak istemez"
    }

    private void UpdateAttack(float dt)
    {
        attackCooldownTimer -= dt;
        if (!PlayerAlive) return;

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        bool inRange = flat.magnitude < attackRange;

        if (isWindingUp)
        {
            windupTimer -= dt;
            if (windupTimer <= 0f)
            {
                isWindingUp = false;
                attackCooldownTimer = attackCooldown;
                if (inRange) playerHealth.TakeDamage(attackDamage, transform.position);   // Kaçtıysa ıska!
            }
        }
        else if (inRange && attackCooldownTimer <= 0f && !IsStunned)
        {
            isWindingUp = true;
            windupTimer = windupTime;
        }
    }

    protected override bool TryGetStateColor(out Color color)
    {
        color = windupColor;
        return isWindingUp;
    }

    protected override void OnHit()
    {
        isWindingUp = false;   // Vurulmak saldırıyı böler: oyuncuya ödül
    }
}
