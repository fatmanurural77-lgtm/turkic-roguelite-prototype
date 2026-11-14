using UnityEngine;
using UnityEngine.AI;

// Düşman kapsüle takılır. NavMesh üzerinde oyuncuyu kovalar,
// yakına gelince sararıp (uyarı) saldırır, vurulunca beyaz yanıp söner ve sendeler,
// ölünce parçalara ayrılır.
[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Can")]
    [SerializeField] private int maxHealth = 4;

    [Header("Kovalama")]
    [SerializeField] private float repathInterval = 0.2f;  // Rotayı kaç saniyede bir yeniden hesapla
    [SerializeField] private float scatterSpeed = 4f;      // Oyuncu kafamızdaysa altından çekilme hızı

    [Header("Saldırı")]
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private float attackRange = 1.8f;     // Bu mesafede (yatay) saldırmaya başlar
    [SerializeField] private float windupTime = 0.35f;     // Vurmadan önceki uyarı süresi (sararır)
    [SerializeField] private float attackCooldown = 1f;    // İki saldırı arası bekleme
    [SerializeField] private Color windupColor = new Color(1f, 0.85f, 0.1f);

    [Header("Vurulma Hissi")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashTime = 0.08f;
    [SerializeField] private float hitStun = 0.12f;        // Vurulunca bu kadar duraksar (saniye)
    [SerializeField] private float knockbackDistance = 0.25f;

    [Header("Ölüm")]
    [SerializeField] private int gibCount = 6;             // Ölünce saçılan küp sayısı
    [SerializeField] private float gibForce = 5f;
    [SerializeField] private float killTrauma = 0.25f;     // Öldürünce ekran sarsıntısı
    [SerializeField] private float gibLifetime = 3f;       // Parçalar bu kadar saniye sonra silinir

    private NavMeshAgent agent;
    private Transform player;
    private PlayerHealth playerHealth;
    private Renderer rend;
    private CameraShake shake;
    private Color baseColor;

    private int health;
    private float repathTimer;
    private float stunTimer;
    private float flashTimer;
    private Color currentColor;

    private bool isWindingUp;
    private float windupTimer;
    private float attackCooldownTimer;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rend = GetComponentInChildren<Renderer>();   // Child'da arıyoruz: ileride Blender modeli child olacak
        baseColor = rend.material.GetColor(BaseColorId);
        currentColor = baseColor;
        health = maxHealth;

        // Sahnede bir kez ara ve sakla. (Her frame aramak pahalıdır: tüm sahneyi tarar.)
        PlayerMotor p = FindFirstObjectByType<PlayerMotor>();
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        if (Camera.main != null) shake = Camera.main.GetComponent<CameraShake>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // --- Sendeleme (hit stun) ---
        stunTimer -= dt;

        // --- Oyuncu kafamızın üstünde mi? O zaman kovalamayı bırak, altından çekil ---
        bool playerOnTop = false;
        if (player != null)
        {
            Vector3 toPlayer = player.position - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            playerOnTop = toPlayer.y > 1f && flat.magnitude < 1.2f;

            if (playerOnTop)
            {
                Vector3 away = -flat;
                if (away.sqrMagnitude < 0.0001f)
                {
                    Vector2 r = Random.insideUnitCircle;
                    away = new Vector3(r.x, 0f, r.y);
                }
                agent.Move(away.normalized * scatterSpeed * dt);
            }
        }

        // Tek yerden karar: sendeliyorsa ya da oyuncu tepesindeyse yürüme
        agent.isStopped = stunTimer > 0f || playerOnTop;

        // --- Kovalama: her frame değil, belli aralıklarla rota hesapla ---
        repathTimer -= dt;
        if (player != null && repathTimer <= 0f)
        {
            agent.SetDestination(player.position);
            repathTimer = repathInterval;
        }

        // --- Saldırı ---
        UpdateAttack(dt);

        // --- Renk: öncelik sırası -> vurulma > uyarı > normal ---
        flashTimer -= dt;
        Color desired = flashTimer > 0f ? flashColor : (isWindingUp ? windupColor : baseColor);
        if (desired != currentColor)   // Sadece değiştiğinde yaz
        {
            currentColor = desired;
            rend.material.SetColor(BaseColorId, desired);
        }
    }

    private void UpdateAttack(float dt)
    {
        attackCooldownTimer -= dt;
        if (player == null || playerHealth == null || playerHealth.IsDead) return;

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
                // Uyarı bittiğinde oyuncu hâlâ menzildeyse vur. Kaçtıysa ıska!
                if (inRange) playerHealth.TakeDamage(attackDamage, transform.position);
            }
        }
        else if (inRange && attackCooldownTimer <= 0f && stunTimer <= 0f)
        {
            isWindingUp = true;
            windupTimer = windupTime;
        }
    }

    // Doğduktan hemen sonra WaveManager çağırır: derin odalarda daha güçlü düşman
    public void ApplyScaling(float healthMultiplier, float speedMultiplier)
    {
        health = Mathf.CeilToInt(maxHealth * healthMultiplier);
        agent.speed *= speedMultiplier;
        agent.acceleration *= speedMultiplier;
    }

    public void TakeHit(int damage, Vector3 point, Vector3 direction)
    {
        health -= damage;
        flashTimer = flashTime;
        isWindingUp = false;   // Vurulmak saldırıyı böler: oyuncuya ödül

        // Kısa duraksama + hafif geri itilme (durdurma kararı Update'te)
        stunTimer = hitStun;
        Vector3 push = new Vector3(direction.x, 0f, direction.z).normalized * knockbackDistance;
        agent.Move(push);   // NavMesh sınırları içinde kalarak it (duvarın içine girmez)

        if (health <= 0) Die(direction);
    }

    private void Die(Vector3 direction)
    {
        if (shake != null) shake.AddTrauma(killTrauma);

        // Greybox "parçalanma": birkaç küçük küp, fiziğe bırakılır
        for (int i = 0; i < gibCount; i++)
        {
            GameObject gib = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gib.transform.position = transform.position + Random.insideUnitSphere * 0.5f;
            gib.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f);
            gib.GetComponent<Renderer>().material.SetColor(BaseColorId, baseColor);

            Rigidbody rb = gib.AddComponent<Rigidbody>();
            Vector3 dir = (direction + Random.insideUnitSphere + Vector3.up).normalized;
            rb.AddForce(dir * gibForce, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * gibForce, ForceMode.Impulse);

            Destroy(gib, gibLifetime);   // Sahnede birikip FPS düşürmesinler
        }

        Destroy(gameObject);
    }
}
