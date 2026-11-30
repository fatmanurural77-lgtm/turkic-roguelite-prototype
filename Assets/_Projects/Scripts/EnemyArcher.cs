using UnityEngine;
using UnityEngine.AI;

// Uzaktan saldıran düşman. Oyuncuyla arasında belli bir mesafe korur:
// - Çok uzaktaysa ya da görüşü kapalıysa (siper!) yaklaşır
// - Çok yakındaysa geri çekilir
// - Arada ve görüş açıkken durur, parlar (uyarı) ve yavaş bir mermi atar
public class EnemyArcher : EnemyBase
{
    [Header("Mesafe")]
    [SerializeField] private float preferredRange = 12f;   // Bundan uzaktaysa yaklaş
    [SerializeField] private float minRange = 6f;          // Bundan yakındaysa geri çekil
    [SerializeField] private float retreatDistance = 5f;

    [Header("Atış")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private int projectileDamage = 12;
    [SerializeField] private float projectileSpeed = 14f;  // Yavaş: oyuncu görüp kaçabilsin
    [SerializeField] private float windupTime = 0.7f;      // Atıştan önce parlama süresi
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private float muzzleHeight = 0.6f;    // Merminin çıktığı yükseklik (merkezden)
    [SerializeField] private Color windupColor = new Color(1f, 0.45f, 0.1f);

    private bool isWindingUp;
    private float windupTimer;
    private float attackCooldownTimer;
    private ArcherBowRig rig;   // 3D modeldeki yay ve eldeki ok (model yoksa null)

    protected override void Awake()
    {
        base.Awake();
        rig = GetComponentInChildren<ArcherBowRig>();
    }

    protected override bool UpdateBehavior(float dt)
    {
        attackCooldownTimer -= dt;
        if (!PlayerAlive) return true;

        // --- Uyarı sürüyorsa: dur, oyuncuya dön, süre bitince ateş et ---
        if (isWindingUp)
        {
            FacePlayer(dt);
            windupTimer -= dt;
            if (windupTimer <= 0f)
            {
                isWindingUp = false;
                attackCooldownTimer = attackCooldown;
                Fire();
            }
            return true;
        }

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        float dist = flat.magnitude;
        bool canSee = HasLineOfSight();

        // --- Konumlanma (her frame değil, aralıklarla) ---
        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (dist < minRange)
            {
                // Geri çekil: oyuncudan uzağa bir nokta seç, NavMesh'e "yapıştır"
                Vector3 target = transform.position - flat.normalized * retreatDistance;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                    agent.SetDestination(hit.position);
            }
            else if (dist > preferredRange || !canSee)
            {
                agent.SetDestination(player.position);   // Yaklaş ya da siperin etrafından dolaş
            }
        }

        // --- İdeal mesafede ve görüş açıksa: dur ve ateşe hazırlan ---
        bool inSweetSpot = dist >= minRange && dist <= preferredRange && canSee;
        if (inSweetSpot)
        {
            FacePlayer(dt);
            if (attackCooldownTimer <= 0f && !IsStunned)
            {
                isWindingUp = true;
                windupTimer = windupTime;
                PlayAnim("Draw");                  // Kılıftan ok çek, ger
                if (rig != null) rig.SetArrowVisible(true);
            }
        }
        return inSweetSpot;
    }

    // Merminin çıkış noktası: okçunun gövdesinin hemen önü, oyuncuya doğru.
    // (Görüş kontrolü ve atış AYNI noktadan yapılsın ki tutarlı olsunlar.)
    private Vector3 MuzzlePosition
    {
        get
        {
            Vector3 flat = player.position - transform.position;
            flat.y = 0f;
            Vector3 toward = flat.sqrMagnitude > 0.0001f ? flat.normalized : transform.forward;
            return transform.position + Vector3.up * muzzleHeight + toward * 0.6f;
        }
    }

    // Atabileceğim mermi oyuncuya ulaşır mı? Mermiyle AYNI kalınlıkta bir "ışın" gönder.
    // İnce bir çizgi siperin kenarını sıyırıp geçebilir ama kalın mermi takılır;
    // bu yüzden görüş kontrolü de kalın olmalı. Yoksa okçu boşuna kenara ateş eder.
    private bool HasLineOfSight()
    {
        Vector3 from = MuzzlePosition;
        Vector3 to = player.position;
        Vector3 dir = to - from;
        float radius = projectilePrefab != null ? projectilePrefab.Radius : 0.2f;

        if (Physics.SphereCast(from, radius, dir.normalized, out RaycastHit hit, dir.magnitude,
                               ~0, QueryTriggerInteraction.Ignore))
        {
            // Önümüzdeki başka bir düşman görüşü kapatmaz (mermiler zaten içlerinden geçiyor)
            if (hit.collider.GetComponentInParent<EnemyBase>() != null) return true;
            return hit.collider.GetComponentInParent<PlayerHealth>() != null;
        }
        return true;
    }

    private void Fire()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("EnemyArcher: Projectile Prefab atanmamış!", this);
            return;
        }
        Vector3 from = MuzzlePosition;
        Vector3 dir = (player.position - from).normalized;   // Atış anındaki konuma: hareket edersen ıskalar
        if (rig != null) rig.SetArrowVisible(false);   // Elindeki ok gider, yerine gerçek mermi uçar
        PlayAnim("Shoot");
        EnemyProjectile p = Instantiate(projectilePrefab, from, Quaternion.LookRotation(dir));
        p.Launch(dir * projectileSpeed, projectileDamage);
        GameAudio.PlayAt("archer_shot", transform.position);   // Atış sesi: nereden geldiğini duy
    }

    // Yek Okçu: soluk, hastalıklı yeşil gözler
    protected override Color EyeColor => new Color(0.55f, 1f, 0.45f);

    protected override bool TryGetStateColor(out Color color)
    {
        color = windupColor;
        return isWindingUp;
    }

    protected override void OnHit()
    {
        isWindingUp = false;   // Okçuyu vurmak atışını bozar
        if (rig != null) rig.SetArrowVisible(false);
    }
}
