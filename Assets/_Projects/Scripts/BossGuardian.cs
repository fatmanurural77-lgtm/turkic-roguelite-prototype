using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Temir Han: ilk boss (Kül Bozkırı'nın bekçisi, Erlik'in demirci oğlu). Üç saldırı deseni arasında geçiş yapar ve canı yarıya inince öfkelenir.
//   Yer Sarsıntısı  -> genişleyen taş halkası          (zıpla!)
//   Ateş Yelpazesi  -> yelpaze şeklinde mermi dizisi    (boşluğa gir / sipere saklan)
//   Boğa Hücumu     -> arena boyunca atılma             (son anda yana dash)
// Beyni bir coroutine: saldırı sırası yukarıdan aşağı okunan düz bir hikâye gibi yazılı.
public class BossGuardian : EnemyBase
{
    private enum Attack { None, Slam, FireFan, Charge }

    [Header("Boss")]
    [SerializeField] private string bossName = "Temir Han";

    public string BossName => bossName;   // WaveManager giriş yazısında kullanır
    [SerializeField] private float restTime = 1.4f;        // Saldırılar arası kovalama süresi
    [SerializeField] private float phase2TimeScale = 0.65f; // 2. aşamada tüm süreler bu oranla kısalır

    [Header("Yer Sarsıntısı")]
    [SerializeField] private float slamWindup = 0.9f;
    [SerializeField] private int slamDamage = 20;
    [SerializeField] private float slamMaxRadius = 14f;
    [SerializeField] private float slamDuration = 1.4f;     // Halkanın en geniş hale gelme süresi
    [SerializeField] private float slamThickness = 0.9f;
    [SerializeField] private float slamRecover = 0.9f;
    [SerializeField] private float slamTrauma = 0.35f;
    [SerializeField] private Color shockwaveColor = new Color(1f, 0.45f, 0.1f);

    [Header("Ateş Yelpazesi")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private float fanWindup = 0.7f;
    [SerializeField] private int fanCount = 7;
    [SerializeField] private float fanAngle = 70f;          // Yelpazenin toplam açısı (derece)
    [SerializeField] private int fanDamage = 12;
    [SerializeField] private float fanSpeed = 13f;
    [SerializeField] private float fanRecover = 0.7f;

    [Header("Boğa Hücumu")]
    [SerializeField] private float chargeWindup = 0.8f;
    [SerializeField] private float chargeSpeed = 18f;
    [SerializeField] private float chargeDuration = 0.9f;
    [SerializeField] private int chargeDamage = 25;
    [SerializeField] private float chargeHitRadius = 2.2f;
    [SerializeField] private float chargeRecover = 0.8f;
    [SerializeField] private float wallStunTime = 1.5f;

    [Header("2. Aşama")]
    [SerializeField] private EnemyBase minionPrefab;        // Kükrerken çağırdığı yardımcılar (boş bırakılabilir)
    [SerializeField] private int minionCount = 2;
    [SerializeField] private float roarTime = 1.5f;
    [SerializeField] private float roarTrauma = 0.5f;

    [Header("Körük (zayıf nokta, sırtta)")]
    [SerializeField] private float bellowsMultiplier = 2f;   // Körüğe her vuruş x2
    [SerializeField] private Color bellowsColor = new Color(1f, 0.55f, 0.1f);

    [Header("Lav Büyümesi (2. aşama)")]
    [SerializeField] private float lavaGrowth = 1.5f;        // Lav alanları kükreyince bu kadar genişler
    [SerializeField] private float lavaGrowTime = 2.5f;

    [Header("Renkler")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.2f, 0.1f);
    [SerializeField] private Color angryColor = new Color(0.55f, 0.05f, 0.05f);

    private bool phase2;
    private bool pendingPhase2;
    private bool invulnerable;
    private bool telegraphing;
    private bool chasing;
    private Attack lastAttack = Attack.None;

    protected override bool CanTakeDamage => !invulnerable;
    protected override float ShoveResistance => 0.9f;
    protected override bool PlaysHitAnim => false;   // Dev: her okta sarsılmaz   // Dev bir demirci: mızrakla neredeyse kıpırdamaz

    // 2. aşamada süreleri kısalt
    private float T(float seconds) => phase2 ? seconds * phase2TimeScale : seconds;

    protected override void Awake()
    {
        base.Awake();      // Önce ortak kurulum (can, gözler...)
        CreateBellows();
    }

    private void Start()
    {
        StartCoroutine(Brain());
    }

    // Sırtına parlayan, nefes alır gibi şişip inen bir körük koy. Arkasına dolanıp
    // vurmak (özellikle tam gerilmiş okla) ödüllendirilir.
    private void CreateBellows()
    {
        // Gövdenin kutusu çarpışma kapsülünden (3D model takılınca kapsülün görüntüsü kapalı olur)
        Collider bodyCol = GetComponent<Collider>();
        if (bodyCol == null) return;
        Bounds b = bodyCol.bounds;
        float radius = Mathf.Min(b.extents.x, b.extents.z);

        float size = radius * 0.75f;
        Vector3 s = transform.lossyScale;

        // Kök: ölçeksiz, çarpışma burada. Oklar buna saplanır, o yüzden kök ASLA ölçeklenmez/şişmez.
        GameObject bellows = new GameObject("Bellows (Weak Point)");
        bellows.transform.SetParent(transform, false);
        bellows.transform.position = b.center + Vector3.up * (b.size.y * 0.1f) - transform.forward * (radius * 0.95f);
        SphereCollider col = bellows.AddComponent<SphereCollider>();
        col.radius = size * 0.5f / s.x;   // Boss ölçekliyse yerel birime çevir

        // Görüntü: ayrı bir child, nefes alıp şişen bu
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "Visual";
        Destroy(visual.GetComponent<Collider>());
        visual.transform.SetParent(bellows.transform, false);
        visual.transform.localScale = new Vector3(size / s.x, size / s.y, size / s.z);
        visual.GetComponent<Renderer>().sharedMaterial = GetEyeMaterial(bellowsColor);

        bellows.AddComponent<BossWeakPoint>().Init(this, bellowsMultiplier, visual.transform);
    }

    // Kükreyince ocağın sıcaklığı lavları genişletir: arena daralır
    private IEnumerator GrowLava()
    {
        HazardZone[] zones = FindObjectsByType<HazardZone>(FindObjectsSortMode.None);
        Vector3[] start = new Vector3[zones.Length];
        for (int i = 0; i < zones.Length; i++) start[i] = zones[i].transform.localScale;

        for (float t = 0f; t < lavaGrowTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / lavaGrowTime);
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i] == null) continue;
                Vector3 target = new Vector3(start[i].x * lavaGrowth, start[i].y, start[i].z * lavaGrowth);   // Sadece yatayda
                zones[i].transform.localScale = Vector3.Lerp(start[i], target, k);
            }
            yield return null;
        }
    }

    // Tabanın her-frame iskeleti çağırır: sadece kovalama modundaysak yürü
    protected override bool UpdateBehavior(float dt)
    {
        if (chasing && player != null)
        {
            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                agent.SetDestination(player.position);
                repathTimer = repathInterval;
            }
        }
        return !chasing;
    }

    // ================== BEYİN ==================
    private IEnumerator Brain()
    {
        yield return new WaitForSeconds(1f);   // Doğar doğmaz saldırmasın

        while (true)
        {
            if (!PlayerAlive) { chasing = false; yield return null; continue; }

            // 1) Biraz kovala (oyuncuya nefes alma payı)
            chasing = true;
            yield return new WaitForSeconds(T(restTime));
            chasing = false;

            // 2) Saldırı seç ve uygula
            Attack a = ChooseAttack();
            lastAttack = a;
            switch (a)
            {
                case Attack.Slam:    yield return SlamRoutine();   break;
                case Attack.FireFan: yield return FanRoutine();    break;
                case Attack.Charge:  yield return ChargeRoutine(); break;
            }

            // 3) Canı yarıya indiyse, saldırı bitince öfkelen
            if (pendingPhase2 && !phase2)
            {
                pendingPhase2 = false;
                yield return RoarRoutine();
            }
        }
    }

    // Ağırlıklı rastgele seçim: mesafeye göre mantıklı olanı tercih et, aynısını üst üste yapma
    private Attack ChooseAttack()
    {
        float dist = FlatDistanceToPlayer();
        float wSlam   = dist < 7f ? 3f : 1f;     // Yakındaysan: yere çakıl
        float wFan    = dist > 9f ? 3f : 1f;     // Uzaktaysan: ateş yağdır
        float wCharge = dist > 5f ? 2f : 0.5f;   // Arada mesafe varsa: hücum

        if (lastAttack == Attack.Slam)    wSlam = 0f;
        if (lastAttack == Attack.FireFan) wFan = 0f;
        if (lastAttack == Attack.Charge)  wCharge = 0f;

        float roll = Random.value * (wSlam + wFan + wCharge);
        if (roll < wSlam) return Attack.Slam;
        if (roll < wSlam + wFan) return Attack.FireFan;
        return Attack.Charge;
    }

    // ================== SALDIRILAR ==================
    private IEnumerator SlamRoutine()
    {
        telegraphing = true;
        PlayAnim("Slam");   // Çekici kaldırıp yere indirir: çekiç uyarının sonunda yere değer
        yield return WaitFacingPlayer(T(slamWindup));
        telegraphing = false;

        Vector3 ground = GroundPoint();
        if (shake != null) shake.AddTrauma(slamTrauma);
        Shockwave.Spawn(ground, 1.5f, slamMaxRadius, slamDuration, slamThickness, slamDamage, shockwaveColor, playerHealth);

        if (phase2)   // Öfkeliyken ikinci bir halka: ilkinden sonra hemen tekrar zıplaman gerekir
        {
            yield return new WaitForSeconds(0.5f);
            if (shake != null) shake.AddTrauma(slamTrauma);
            Shockwave.Spawn(ground, 1.5f, slamMaxRadius, slamDuration, slamThickness, slamDamage, shockwaveColor, playerHealth);
        }

        yield return new WaitForSeconds(T(slamRecover));
    }

    private IEnumerator FanRoutine()
    {
        telegraphing = true;
        PlayAnim("Cast");
        yield return WaitFacingPlayer(T(fanWindup));
        telegraphing = false;

        FireFan(0f);
        if (phase2)   // İkinci dalga yarım adım kaydırılmış: ilk dalganın boşlukları kapanır
        {
            yield return new WaitForSeconds(0.35f);
            FireFan(fanAngle / (fanCount - 1) * 0.5f);
        }

        yield return new WaitForSeconds(T(fanRecover));
    }

    private void FireFan(float angleOffset)
    {
        if (projectilePrefab == null || player == null)
        {
            if (projectilePrefab == null) Debug.LogWarning("BossGuardian: Projectile Prefab atanmamış!", this);
            return;
        }

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        Vector3 baseDir = flat.sqrMagnitude > 0.001f ? flat.normalized : transform.forward;

        // Mermiler oyuncunun boyunda, yere paralel uçsun (dev boss'un tepesinden değil)
        Vector3 origin = new Vector3(transform.position.x, player.position.y, transform.position.z) + baseDir * 1.8f;

        float step = fanCount > 1 ? fanAngle / (fanCount - 1) : 0f;
        for (int i = 0; i < fanCount; i++)
        {
            float angle = -fanAngle * 0.5f + i * step + angleOffset;
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * baseDir;
            EnemyProjectile p = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir));
            p.Launch(dir * fanSpeed, fanDamage);
        }
    }

    private IEnumerator ChargeRoutine()
    {
        int charges = phase2 ? 2 : 1;
        for (int c = 0; c < charges; c++)
        {
            telegraphing = true;
            yield return WaitFacingPlayer(T(chargeWindup));
            telegraphing = false;

            Vector3 dir = player != null ? player.position - transform.position : transform.forward;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;

            PlayAnim("Charge");
            bool hitPlayer = false;
            bool blocked = false;
            float t = 0f;
            while (t < chargeDuration)
            {
                float dt = Time.deltaTime;
                Vector3 before = transform.position;
                Vector3 step = dir * chargeSpeed * dt;
                agent.Move(step);
                transform.rotation = Quaternion.LookRotation(dir);

                if (!hitPlayer && PlayerAlive && FlatDistanceToPlayer() < chargeHitRadius)
                {
                    playerHealth.TakeDamage(chargeDamage, transform.position - dir);
                    hitPlayer = true;
                }

                if ((transform.position - before).magnitude < step.magnitude * 0.3f) { blocked = true; break; }

                t += dt;
                yield return null;
            }

            PlayAnim("Locomotion");
            if (blocked)
            {
                if (shake != null) shake.AddTrauma(0.25f);
                yield return new WaitForSeconds(wallStunTime);   // Duvara çarptı: uzun saldırı penceresi
                break;
            }
            yield return new WaitForSeconds(T(chargeRecover) * 0.5f);
        }
        yield return new WaitForSeconds(T(chargeRecover));
    }

    private IEnumerator RoarRoutine()
    {
        invulnerable = true;
        telegraphing = true;
        PlayAnim("Roar");
        if (shake != null) shake.AddTrauma(roarTrauma);
        SummonMinions();
        StartCoroutine(GrowLava());   // Beklemeden paralel çalışsın

        yield return new WaitForSeconds(roarTime);

        telegraphing = false;
        invulnerable = false;
        phase2 = true;
        agent.speed *= 1.3f;
        if (anim != null) anim.speed = 1f / phase2TimeScale;   // Öfkeliyken bütün hareketleri de hızlanır
    }

    private void SummonMinions()
    {
        if (minionPrefab == null) return;
        for (int i = 0; i < minionCount; i++)
        {
            Vector2 r = Random.insideUnitCircle.normalized * 4f;
            Vector3 candidate = transform.position + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                Instantiate(minionPrefab, hit.position + Vector3.up, Quaternion.identity);
        }
    }

    // ================== YARDIMCILAR ==================
    // Belirli bir süre bekle, bu sırada oyuncuya dön (saldırı uyarısı)
    private IEnumerator WaitFacingPlayer(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            FacePlayer(Time.deltaTime);
            t += Time.deltaTime;
            yield return null;
        }
    }

    private float FlatDistanceToPlayer()
    {
        if (player == null) return 999f;
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    // Boss'un ayak bastığı zemin noktası (aşağı ışın; kendi collider'ının içinden başladığı için onu görmez)
    private Vector3 GroundPoint()
    {
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 10f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point;
        return transform.position;
    }

    protected override void OnHit()
    {
        if (!phase2 && !pendingPhase2 && CurrentHealth <= MaxHealth / 2)
            pendingPhase2 = true;
    }

    // Temir Han: erimiş demir gibi sarı gözler
    protected override Color EyeColor => new Color(1f, 0.8f, 0.25f);

    protected override bool TryGetStateColor(out Color color)
    {
        if (telegraphing) { color = telegraphColor; return true; }
        if (phase2)       { color = angryColor;     return true; }
        color = default;
        return false;
    }

    // ================== CAN BARI ==================
    private void OnGUI()
    {
        if (IsDead || MaxHealth <= 0) return;

        float w = Screen.width * 0.5f, h = 18f;
        float x = (Screen.width - w) * 0.5f, y = 70f;
        Texture2D tex = Texture2D.whiteTexture;
        Color old = GUI.color;

        GUIStyle nameStyle = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 26, alignment = TextAnchor.LowerCenter };
        GUI.Label(new Rect(0, y - 32, Screen.width, 30), phase2 ? $"{bossName} — ÖFKELİ" : bossName, nameStyle);

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), tex);
        GUI.color = invulnerable ? Color.white : (phase2 ? new Color(0.9f, 0.3f, 0.1f) : new Color(0.8f, 0.1f, 0.1f));
        GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01((float)CurrentHealth / MaxHealth), h), tex);

        GUI.color = old;
    }
}
