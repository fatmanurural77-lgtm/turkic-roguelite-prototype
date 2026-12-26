using System.Collections.Generic;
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

    [Header("Gözler (karanlıkta parlar)")]
    [SerializeField] private bool glowingEyes = true;
    [SerializeField] private bool auraLight = true;
    [SerializeField] private float auraIntensity = 1.4f;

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

    // 3D model (Mixamo) varsa: kapsülün yerine o görünür ve Animator ile oynar.
    // Yoksa eski kapsül görünümü aynen çalışır.
    protected Animator anim;
    private bool hasModel;
    private Color baseEmission;
    private bool wasFlashing;
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private Color baseColor;
    private Color currentColor;
    private int health;
    private float stunTimer;
    private float flashTimer;
    private bool isDead;
    private Vector3 shoveVelocity;   // İtilme hızı (mızrak darbesi): birkaç frame'e yayılır, sönerek biter
    private const float ShoveDecay = 30f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    // Aynı renkteki gözler aynı materyali paylaşsın (12 düşman = 12 kopya materyal olmasın)
    private static readonly Dictionary<Color, Material> eyeMaterials = new Dictionary<Color, Material>();
    private static Material eyeTemplate;

    // true iken kalkanlar hiçbir şeyi engellemez (gökten inen yıldırım kalkanın üstünden gelir)
    public static bool BypassGuard;

    // Ölüm parçaları için sade (parlamayan) URP materyali, renk başına bir tane
    private static readonly Dictionary<Color, Material> gibMaterials = new Dictionary<Color, Material>();

    private static Material GibMaterial(Color color)
    {
        if (gibMaterials.TryGetValue(color, out Material m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor(BaseColorId, color);
        m.SetFloat("_Smoothness", 0.1f);
        gibMaterials[color] = m;
        return m;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEyeCache()
    {
        gibMaterials.Clear();
        eyeMaterials.Clear();
        eyeTemplate = null;
        BypassGuard = false;
    }

    // Modelin ön-üst kısmına iki küçük parlayan küre koy. Model boyutundan hesaplanır:
    // kapsül de olsa ileride Blender modeli de olsa, boss da olsa oranlar korunur.
    private void CreateEyes()
    {
        Bounds b = rend.bounds;                                  // Modelin dünyadaki kutusu
        float radius = Mathf.Min(b.extents.x, b.extents.z);      // Gövdenin yarıçapı
        float size = radius * 0.24f;
        Vector3 front = b.center + Vector3.up * (b.size.y * 0.28f) + transform.forward * (radius * 0.9f);

        Material mat = GetEyeMaterial(EyeColor);
        for (int side = -1; side <= 1; side += 2)                // -1 = sol göz, +1 = sağ göz
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            Destroy(eye.GetComponent<Collider>());               // Oklar gözlere takılmasın
            Renderer r = eye.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            eye.transform.position = front + transform.right * (side * radius * 0.35f);
            eye.transform.SetParent(transform, true);            // true = dünyadaki yerini koru
            // Ebeveyn ölçekliyse göz de ölçeklenmesin diye dünya boyutuna göre ayarla
            Vector3 s = transform.lossyScale;
            eye.transform.localScale = new Vector3(size / s.x, size / s.y, size / s.z);
        }
    }

    private void CreateAura()
    {
        Bounds b = rend.bounds;
        GameObject go = new GameObject("Aura");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(b.center.x, b.center.y + b.extents.y * 0.3f, b.center.z) + transform.forward * Mathf.Max(0.4f, Mathf.Min(b.extents.x, b.extents.z) * 1.2f);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Color.Lerp(EyeColor, new Color(1f, 0.8f, 0.6f), 0.55f);
        l.range = Mathf.Clamp(b.size.y * 1.8f, 2.5f, 7f);
        l.intensity = auraIntensity;
        l.shadows = LightShadows.None;
    }

    // Düşman olmayan parlayan şeyler (mermiler) de aynı paylaşılan materyalleri kullansın
    public static Material GlowMaterial(Color color) => GetEyeMaterial(color);

    // protected: boss'un körüğü gibi başka parlayan parçalar da kullanabilsin
    protected static Material GetEyeMaterial(Color color)
    {
        if (eyeMaterials.TryGetValue(color, out Material cached)) return cached;

        if (eyeTemplate == null)
        {
            // Assets/_Projects/Resources/M_EnemyEye (Emission açık). Build'de parlamanın çalışması için gerekli.
            eyeTemplate = Resources.Load<Material>("M_EnemyEye");
            if (eyeTemplate == null)
            {
                Debug.LogWarning("M_EnemyEye bulunamadı (Resources klasörü). Editörde çalışır ama build'de gözler parlamayabilir.");
                eyeTemplate = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }
        }

        Material m = new Material(eyeTemplate);
        m.SetColor(BaseColorId, color);
        m.EnableKeyword("_EMISSION");
        m.SetColor(EmissionColorId, color * 4f);
        eyeMaterials[color] = m;
        return m;
    }

    public bool IsDead => isDead;
    public bool LastHitBlocked { get; private set; }   // Son darbe kalkana mı geldi? (ok buna göre saplanır)

    // Bu darbe kalkana gelir mi? (Ok, delip geçmeden önce sorar)
    public bool WouldBlock(Vector3 point, Vector3 direction) => !isDead && !BypassGuard && BlocksHit(point, direction);
    public int CurrentHealth => health;
    public int MaxHealth { get; private set; }   // Ölçeklenmiş maksimum can (can barları için)

    // Alt sınıf "şu an hasar almıyorum" diyebilir (ör. boss'un kükreme anı)
    protected virtual bool CanTakeDamage => true;
    // Alınan hasar çarpanı (ör. hücumcu yorgunken 2x). 1 = normal
    protected virtual float DamageTakenMultiplier => 1f;
    // İtilmeye direnç: 0 = tam itilir, 1 = hiç kıpırdamaz (boss)
    protected virtual float ShoveResistance => 0f;
    protected bool IsStunned => stunTimer > 0f;
    protected bool PlayerAlive => player != null && playerHealth != null && !playerHealth.IsDead;

    // virtual: alt sınıf isterse genişletebilir (override edip base.Awake() çağırarak)
    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        // Modelin derili (skinned) gövdesi varsa onu kullan; yoksa kapsülün kendisi
        SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
        hasModel = skin != null;
        rend = hasModel ? skin : GetComponentInChildren<Renderer>();
        anim = hasModel ? GetComponentInChildren<Animator>() : null;
        baseColor = rend.material.GetColor(BaseColorId);
        if (rend.material.HasProperty(EmissionColorId)) baseEmission = rend.material.GetColor(EmissionColorId);
        currentColor = baseColor;
        if (glowingEyes) CreateEyes();
        if (auraLight) CreateAura();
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

        // İtilme: hız sönene kadar NavMesh üzerinde kaydır (duvarın ve lavın içine girmez)
        if (shoveVelocity.sqrMagnitude > 0.001f)
        {
            agent.Move(shoveVelocity * dt);
            shoveVelocity = Vector3.MoveTowards(shoveVelocity, Vector3.zero, ShoveDecay * dt);
        }

        bool playerOnTop = HandlePlayerOnTop(dt);
        bool wantsToStop = UpdateBehavior(dt);

        // Yürüyüp yürümeme kararı TEK yerden verilir
        agent.isStopped = IsStunned || playerOnTop || wantsToStop;

        // Animasyon: yürüme/koşma hızı NavMeshAgent'ın gerçek hızından (Animator'daki blend tree bunu kullanır)
        if (anim != null) anim.SetFloat(SpeedId, agent.velocity.magnitude, 0.1f, dt);

        // Renk önceliği: vurulma > türe özel durum (ör. uyarı) > normal
        flashTimer -= dt;
        bool flashing = flashTimer > 0f;
        Color desired = baseColor;
        if (flashing) desired = flashColor;
        else if (TryGetStateColor(out Color stateColor)) desired = stateColor;

        if (desired != currentColor || flashing != wasFlashing)
        {
            currentColor = desired;
            wasFlashing = flashing;
            ApplyColor(desired, flashing);
        }
    }

    // Kapsül: rengi doğrudan boya. Model: dokusu bozulmasın diye sadece hafif TON ver,
    // vurulma parlamasını da ışıma (emission) ile yap.
    private void ApplyColor(Color desired, bool flashing)
    {
        if (!hasModel)
        {
            rend.material.SetColor(BaseColorId, desired);
            return;
        }
        // Doku hep kendi rengi; durumlar (vurulma, saldırı uyarısı) gövdenin IŞIMASIYLA gösterilir:
        // saldırmadan önce kor çatlakları sarı-turuncu alevlenir, vurulunca bir an beyaz parlar.
        Color glow = baseEmission;
        if (flashing) glow = baseEmission + new Color(0.9f, 0.9f, 0.9f);
        else if (desired != baseColor) glow = baseEmission + desired * 2.5f;
        rend.material.SetColor(EmissionColorId, glow);
    }

    // Darbe animasyonu oynasın mı? (Kara Buğa hücumdayken sarsılmaz: "zırhlı")
    protected virtual bool PlaysHitAnim => true;

    // Animator'da bir duruma geç (model yoksa hiçbir şey yapmaz).
    // startAt: klibin neresinden başlasın (0 = baş, 0.5 = ortası)
    protected void PlayAnim(string state, float startAt = 0f)
    {
        if (anim == null) return;
        int hash = Animator.StringToHash(state);
        if (anim.HasState(0, hash)) anim.CrossFade(hash, 0.05f, 0, startAt);   // O animasyon yoksa sessizce geç
    }

    // Mızrak darbesi: düşmanı "distance" metre geri iter ve "stagger" saniye sendeletir.
    // Hız, sönme ile tam o mesafeyi gidecek şekilde hesaplanır: v = √(2·a·d)  (zıplamadaki formülün aynısı)
    public void Shove(Vector3 direction, float distance, float stagger)
    {
        if (isDead) return;
        float k = 1f - ShoveResistance;
        Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
        shoveVelocity = flat * Mathf.Sqrt(2f * ShoveDecay * distance * k);
        stunTimer = Mathf.Max(stunTimer, stagger * k);
        OnStagger();
        OnShoved(flat, stagger);
    }

    // --- Alt sınıfların dolduracağı "boşluklar" ---

    // Sendeletilince (mızrak) türe özel tepki. Ör. hücumcunun atılması bölünür.
    protected virtual void OnStagger() { }

    // İtilince, itmenin YÖNÜ ve GÜCÜ ile (direnç uygulanmadan önceki sendeletme süresi).
    // Ör. Demir Körmös: yeterince sert bir darbe kalkanını elinden düşürür.
    protected virtual void OnShoved(Vector3 direction, float stagger) { }

    // Kalkan: bu darbeyi engelliyor mu? (point: isabet noktası, direction: darbenin gidiş yönü)
    protected virtual bool BlocksHit(Vector3 point, Vector3 direction) => false;

    // Engellenen darbeye tepki (kıvılcım, çınlama)
    protected virtual void OnBlocked(Vector3 point, Vector3 direction) { }

    // Türün göz rengi. Varsayılan: Körmös kızılı. Okçu, hücumcu ve boss kendi rengini verir.
    protected virtual Color EyeColor => new Color(1f, 0.12f, 0.05f);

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
        LastHitBlocked = false;
        if (isDead || !CanTakeDamage) return;   // Ölüyse ya da dokunulmazsa hasar alma

        if (!BypassGuard && BlocksHit(point, direction))   // Kalkana geldi: hasar yok
        {
            LastHitBlocked = true;
            OnBlocked(point, direction);
            return;
        }

        damage = BuffEffects.ModifyOutgoing(this, damage);
        health -= Mathf.Max(1, Mathf.RoundToInt(damage * DamageTakenMultiplier));
        flashTimer = flashTime;
        OnHit();
        BuffEffects.NotifyHit(this, point);
        if (health > 0 && PlaysHitAnim) PlayAnim("Hit");

        stunTimer = hitStun;
        Vector3 push = new Vector3(direction.x, 0f, direction.z).normalized * knockbackDistance;
        agent.Move(push);

        if (health <= 0) Die(direction);
    }

    public void TakeDot(int damage)
    {
        if (isDead || !CanTakeDamage || damage <= 0) return;
        health -= damage;
        flashTimer = flashTime * 0.5f;
        if (health <= 0) Die(Vector3.up);
    }

    private void Die(Vector3 direction)
    {
        isDead = true;
        GameEvents.RaiseEnemyKilled(this, transform.position);
        if (shake != null) shake.AddTrauma(killTrauma);

        // Model varsa: gövdeden ayır, ölme animasyonunu oynat, biraz sonra sil (kapsül hemen gider)
        Color gibColor = baseColor;
        if (hasModel && anim != null)
        {
            anim.transform.SetParent(null, true);
            HammerRig hammer = anim.GetComponent<HammerRig>();   // Temir Han: çekiç elinden düşer
            if (hammer != null) hammer.Drop();
            PlayAnim("Death");
            Destroy(anim.gameObject, 3.5f);
            gibColor = new Color(0.1f, 0.08f, 0.08f);   // Kül rengi parçalar
        }

        for (int i = 0; i < gibCount; i++)
        {
            GameObject gib = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gib.transform.position = transform.position + Random.insideUnitSphere * 0.5f;
            gib.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f);
            // CreatePrimitive'in varsayılan materyali URP'de PEMBE görünür (shader'ı yok): kendi materyalimizi ver
            gib.GetComponent<Renderer>().sharedMaterial = GibMaterial(gibColor);

            Rigidbody rb = gib.AddComponent<Rigidbody>();
            Vector3 dir = (direction + Random.insideUnitSphere + Vector3.up).normalized;
            rb.AddForce(dir * gibForce, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * gibForce, ForceMode.Impulse);

            Destroy(gib, gibLifetime);
        }

        Destroy(gameObject);
    }
}
