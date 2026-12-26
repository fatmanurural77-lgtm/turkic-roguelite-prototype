using UnityEngine;

// Demir Körmös: Temir Han'ın dövdüğü kalkanı taşıyan ağır Körmös.
//  - Önünden gelen ok, mızrak ve şok dalgası kalkana çarpar: hasar yok, kıvılcım + çınlama.
//  - Kafası açıkta: kalkanın üst kenarından yukarısı (okçunun kafadan vuruşu) geçer.
//  - Yavaş döner: atılıp (dash) arkasına geçersen sırtı savunmasız.
//  - Mızrağın kombo SON vuruşu (ya da duvara çarptırma) kalkanı elinden düşürür.
//    Kalkansız kalınca öfkelenir, hızlanır; ama artık sıradan bir Körmös gibi hasar alır.
//  - Gökten inen yıldırım (Tengri) kalkanı umursamaz.
// Prefab'ı elle kurma: Tamu > Demir Körmös Prefabını Oluştur.
public class DemirKormos : EnemyBase
{
    [Header("Saldırı (Körmös'ten ağır ve yavaş)")]
    [SerializeField] private int attackDamage = 15;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float windupTime = 0.55f;
    [SerializeField] private float attackCooldown = 1.4f;
    [SerializeField] private Color windupColor = new Color(1f, 0.85f, 0.1f);

    [Header("Kalkan")]
    [SerializeField] private Transform shield;                 // Önündeki kalkan (child)
    [SerializeField] private float guardTurnSpeed = 110f;      // Derece/sn: yavaş, arkasına geçilebilir
    [SerializeField, Range(-1f, 1f)] private float guardArc = 0.35f;  // Önündeki ~140°'lik koni korunur (cos)
    [SerializeField] private float shieldTop = 0.4f;           // Merkezden bu kadar yukarısı (kafa) açık
    [SerializeField] private float guardBreakStagger = 0.8f;   // En az bu kadar sendeleten darbe kalkanı düşürür (son vuruş 0.9)
    [SerializeField] private float guardShoveResistance = 0.6f; // Kalkanlıyken itmeye direnç
    [SerializeField] private float enragedSpeed = 1.35f;       // Kalkansız kalınca hız çarpanı

    private bool guarding = true;
    private bool isWindingUp;
    private float windupTimer;
    private float attackCooldownTimer;

    // İlk karşılaşmada kısa bir ipucu yazısı (oyuncu ne yapacağını bilsin)
    public const string MetId = "met_demir_kormos";
    private static DemirKormos hintOwner;
    private static float hintUntil;

    protected override float ShoveResistance => guarding ? guardShoveResistance : 0f;
    protected override Color EyeColor => new Color(1f, 0.45f, 0.05f);   // Demir ocağı turuncusu

    protected override void Awake()
    {
        base.Awake();
        agent.updateRotation = false;   // Dönmeyi biz yapıyoruz (yavaş): arkası açık kalsın

        if (!SaveSystem.HasSeen(MetId))
        {
            SaveSystem.MarkSeen(MetId);   // Bolat Usta artık bunun hakkında konuşabilir
            hintOwner = this;
            hintUntil = Time.time + 6f;
        }
    }

    protected override bool UpdateBehavior(float dt)
    {
        repathTimer -= dt;
        if (player != null && repathTimer <= 0f)
        {
            agent.SetDestination(player.position);
            repathTimer = repathInterval;
        }

        // Sersemken dönemez: arkasına geçmek için en iyi an
        if (!IsStunned) FacePlayer(dt, guarding ? guardTurnSpeed : 400f);

        UpdateAttack(dt);
        return false;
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
                if (inRange) playerHealth.TakeDamage(attackDamage, transform.position, "demir");
            }
        }
        else if (inRange && attackCooldownTimer <= 0f && !IsStunned)
        {
            isWindingUp = true;
            windupTimer = windupTime;
            PlayAnim("Attack");   // Kılıç savurma: kılıç tam uyarı bitince iner
        }
    }

    // --- Kalkan ---

    protected override bool BlocksHit(Vector3 point, Vector3 direction)
    {
        if (!guarding) return false;

        Vector3 incoming = -direction;   // Darbenin geldiği yön (bizden saldırana doğru)
        incoming.y = 0f;
        if (incoming.sqrMagnitude < 0.0001f) return false;

        bool fromFront = Vector3.Dot(incoming.normalized, transform.forward) > guardArc;
        bool belowRim = point.y < transform.position.y + shieldTop;
        return fromFront && belowRim;
    }

    protected override void OnBlocked(Vector3 point, Vector3 direction)
    {
        GameAudio.PlayAt("arrow_wall", point, 1f, 1.6f);   // Tiz "çın"
        Color spark = new Color(1f, 0.8f, 0.4f);
        FxPulse.Spawn(PrimitiveType.Sphere, point, Quaternion.identity,
                      Vector3.one * 0.15f, Vector3.one * 0.5f, spark, 0.12f);
    }

    protected override void OnShoved(Vector3 direction, float stagger)
    {
        if (guarding && stagger >= guardBreakStagger) BreakGuard(direction);
    }

    private void BreakGuard(Vector3 direction)
    {
        guarding = false;
        isWindingUp = false;
        agent.speed *= enragedSpeed;
        agent.acceleration *= enragedSpeed;

        GameAudio.PlayAt("boss_slam", transform.position, 0.7f, 1.5f);   // Kalkan yere çarpar
        if (shake != null) shake.AddTrauma(0.3f);

        // 3D modelde kalkanı kol taşıyor: görüntüyü o düşürür, görünmez çarpışma kutusu hemen gider
        ShieldRig rig = GetComponentInChildren<ShieldRig>();
        if (rig != null && rig.Release(direction))
        {
            if (shield != null) Destroy(shield.gameObject);
            shield = null;
            return;
        }

        if (shield == null) return;
        // Kalkan elinden fırlar: artık kimsenin değil, fizikle düşer ve bir süre sonra kaybolur
        shield.SetParent(null, true);
        Rigidbody rb = shield.gameObject.AddComponent<Rigidbody>();
        rb.mass = 3f;
        rb.AddForce((direction.normalized * 3f + Vector3.up * 3f), ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
        Destroy(shield.gameObject, 6f);
        shield = null;
    }

    private void OnDestroy()
    {
        // Kalkan elindeyse child'ı: düşmanla birlikte silinir. İpucu yazısının sahibi gidiyorsa bırak.
        if (hintOwner == this) hintOwner = null;
    }

    // --- Görünüm ---

    protected override bool TryGetStateColor(out Color color)
    {
        color = windupColor;
        return isWindingUp;
    }

    protected override void OnHit()
    {
        isWindingUp = false;   // Kalkanı geçen darbe saldırısını böler
    }

    private void OnGUI()
    {
        if (hintOwner != this || Time.time > hintUntil || PauseMenu.IsPaused) return;
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            font = GameFonts.Heading, fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true
        };
        style.normal.textColor = new Color(1f, 0.75f, 0.45f);
        GUI.Label(new Rect(0, Screen.height * 0.2f, Screen.width, 60),
                  "DEMİR KÖRMÖS — kalkanı önünü korur.\nArkasına dolan, başına nişan al ya da mızrağın son vuruşuyla kalkanı düşür.", style);
    }
}
