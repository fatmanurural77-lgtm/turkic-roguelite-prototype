using UnityEngine;
using UnityEngine.AI;

// Tüm düşmanların ORTAK davranışı: can, vurulunca yanıp sönme, sendeleme, geri itilme,
// oyuncu kafadayken altından çekilme, derinliğe göre güçlenme ve parçalanarak ölme.
// "abstract": Bu sınıftan doğrudan nesne oluşturulamaz, sadece miras alınır
// (C++: en az bir saf sanal fonksiyonu olan sınıf).
[RequireComponent(typeof(NavMeshAgent))]
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    [Header("Can")]
    [SerializeField] private int maxHealth = 4;

    [Header("Hareket")]
    [SerializeField] protected float repathInterval = 0.2f;  // Rotayı kaç saniyede bir yeniden hesapla
    [SerializeField] private float scatterSpeed = 4f;        // Oyuncu kafamızdaysa altından çekilme hızı

    [Header("Vurulma Hissi")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashTime = 0.08f;
    [SerializeField] private float hitStun = 0.12f;
    [SerializeField] private float knockbackDistance = 0.25f;

    [Header("Ölüm")]
    [SerializeField] private int gibCount = 6;
    [SerializeField] private float gibForce = 5f;
    [SerializeField] private float killTrauma = 0.25f;
    [SerializeField] private float gibLifetime = 3f;

    // protected: alt sınıflar (Enemy, EnemyArcher) erişebilir, dışarıdakiler erişemez
    protected NavMeshAgent agent;
    protected Transform player;
    protected PlayerHealth playerHealth;
    protected float repathTimer;

    private Renderer rend;
    protected CameraShake shake;
    private Color baseColor;
    private Color currentColor;
    private int health;
    private float stunTimer;
    private float flashTimer;
    private bool isDead;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public bool IsDead => isDead;
    public int CurrentHealth => health;
    public int MaxHealth { get; private set; }   // Ölçeklenmiş maksimum can (can barları için)

    // Alt sınıf "şu an hasar almıyorum" diyebilir (ör. boss'un kükreme anı)
    protected virtual bool CanTakeDamage => true;
    protected bool IsStunned => stunTimer > 0f;
    protected bool PlayerAlive => player != null && playerHealth != null && !playerHealth.IsDead;

    // virtual: alt sınıf isterse genişletebilir (override edip base.Awake() çağırarak)
    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rend = GetComponentInChildren<Renderer>();   // Child'da: ileride Blender modeli child olacak
        baseColor = rend.material.GetColor(BaseColorId);
        currentColor = baseColor;
        health = maxHealth;
        MaxHealth = maxHealth;

        PlayerMotor p = FindFirstObjectByType<PlayerMotor>();
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        if (Camera.main != null) shake = Camera.main.GetComponent<CameraShake>();
    }

    // Update ortak iskeleti sabit tutar; türe özel kısım UpdateBehavior'da.
    // (Template Method deseni: algoritmanın iskeleti tabanda, adımlar alt sınıfta.)
    private void Update()
    {
        float dt = Time.deltaTime;
        stunTimer -= dt;

        bool playerOnTop = HandlePlayerOnTop(dt);
        bool wantsToStop = UpdateBehavior(dt);

        // Yürüyüp yürümeme kararı TEK yerden verilir
        agent.isStopped = IsStunned || playerOnTop || wantsToStop;

        // Renk önceliği: vurulma > türe özel durum (ör. uyarı) > normal
        flashTimer -= dt;
        Color desired = baseColor;
        if (flashTimer > 0f) desired = flashColor;
        else if (TryGetStateColor(out Color stateColor)) desired = stateColor;

        if (desired != currentColor)
        {
            currentColor = desired;
            rend.material.SetColor(BaseColorId, desired);
        }
    }

    // --- Alt sınıfların dolduracağı "boşluklar" ---

    // Türe özel davranış. Dönüş değeri: bu frame durmak istiyor mu?
    protected abstract bool UpdateBehavior(float dt);   // C++: virtual bool UpdateBehavior(float) = 0;

    // Türe özel renk (ör. saldırı uyarısı). Yoksa false döner.
    protected virtual bool TryGetStateColor(out Color color)
    {
        color = default;
        return false;
    }

    // Vurulunca türe özel tepki (ör. saldırıyı iptal et)
    protected virtual void OnHit() { }

    // --- Ortak işlevler ---

    private bool HandlePlayerOnTop(float dt)
    {
        if (player == null) return false;

        Vector3 toPlayer = player.position - transform.position;
        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
        bool onTop = toPlayer.y > 1f && flat.magnitude < 1.2f;

        if (onTop)
        {
            Vector3 away = -flat;
            if (away.sqrMagnitude < 0.0001f)
            {
                Vector2 r = Random.insideUnitCircle;
                away = new Vector3(r.x, 0f, r.y);
            }
            agent.Move(away.normalized * scatterSpeed * dt);
        }
        return onTop;
    }

    // Durduğumuz yerde oyuncuya doğru dön (NavMeshAgent sadece yürürken döndürür)
    protected void FacePlayer(float dt, float degreesPerSecond = 540f)
    {
        if (player == null) return;
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(flat), degreesPerSecond * dt);
    }

    // Doğduktan hemen sonra WaveManager çağırır: derin odalarda daha güçlü düşman
    public void ApplyScaling(float healthMultiplier, float speedMultiplier)
    {
        health = Mathf.CeilToInt(maxHealth * healthMultiplier);
        MaxHealth = health;
        agent.speed *= speedMultiplier;
        agent.acceleration *= speedMultiplier;
    }

    public void TakeHit(int damage, Vector3 point, Vector3 direction)
    {
        if (isDead || !CanTakeDamage) return;   // Ölüyse ya da dokunulmazsa hasar alma

        health -= damage;
        flashTimer = flashTime;
        OnHit();

        stunTimer = hitStun;
        Vector3 push = new Vector3(direction.x, 0f, direction.z).normalized * knockbackDistance;
        agent.Move(push);

        if (health <= 0) Die(direction);
    }

    private void Die(Vector3 direction)
    {
        isDead = true;
        GameEvents.RaiseEnemyKilled(this, transform.position);
        if (shake != null) shake.AddTrauma(killTrauma);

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

            Destroy(gib, gibLifetime);
        }

        Destroy(gameObject);
    }
}
