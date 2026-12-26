using System;
using UnityEngine;

// Ocak Odası'nın yükselen lavı. Büyük bir küpe takılır (HazardZone + trigger collider ile birlikte).
// Küpün ÜST yüzeyi "lav seviyesi"dir: küp yukarı kaydıkça oda dolar.
//
// Akış (WaveManager çağırır):  Begin()  ->  aşama aşama yükselir  ->  Recede()  ->  geri çekilir
// Her aşamadan önce birkaç saniye uyarı: tavandan kor damlar, yazı çıkar, yer gürler.
// Lavın altında kalan düşmanlar da yanar: onları lava çekmek bir taktik.
//
// Kurulum: "Tamu > Ocak Odasını Kur" menüsü bunu otomatik yapar.
public class RisingLava : MonoBehaviour
{
    private PlayerStats coolStats;
    [Serializable]
    public struct Stage
    {
        [Tooltip("Begin()'den kaç saniye sonra yükselmeye başlar")] public float time;
        [Tooltip("Lavın yüzeyi bu yüksekliğe (dünya Y) çıkar")] public float surface;
    }

    public static RisingLava Instance { get; private set; }

    [Header("Seviyeler")]
    [SerializeField] private float restSurface = -0.3f;    // Başta zeminin hemen altında: görünmez
    [SerializeField] private Stage[] stages =
    {
        new Stage { time = 10f, surface = 0.4f },   // Zemin dolar
        new Stage { time = 25f, surface = 2.9f },   // 1. teras dolar
        new Stage { time = 45f, surface = 5.4f },   // 2. teras dolar: herkes zirvede
    };
    [SerializeField] private float duration = 60f;          // Bu kadar dayanınca oda temizlenir
    [SerializeField] private float riseSpeed = 0.7f;        // m/sn
    [SerializeField] private float recedeSpeed = 2.5f;

    [Header("Uyarı")]
    [SerializeField] private float warnTime = 4f;           // Yükselişten bu kadar önce uyar
    [SerializeField] private float dripInterval = 0.08f;
    [SerializeField] private float ceilingHeight = 16f;
    [SerializeField] private float arenaHalfSize = 22f;

    [Header("Düşmanlara hasar")]
    [SerializeField] private int enemyDamage = 20;
    [SerializeField] private float enemyTick = 0.5f;

    [Header("Işık")]
    [SerializeField] private Color lavaColor = new Color(1f, 0.38f, 0.08f);
    [SerializeField] private float glow = 3f;

    public float Duration => duration;
    public float SurfaceY { get; private set; }
    public bool Running => running;
    public bool Warning { get; private set; }   // Şu an bir yükseliş yaklaşıyor mu?
    public bool Rising { get; private set; }

    private bool running, receding;
    private float t;                 // Begin()'den beri geçen süre
    private int warnedStage = -1;    // Son uyarı verilen aşama (ses bir kez çalsın)
    private float dripTimer, enemyTimer;
    private Light[] lights;
    private Material dripMaterial;
    private CameraShake shake;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        Instance = this;
        SurfaceY = restSurface;
        Apply();

        // Yüzey parlasın (karanlık mağarada lav "yansın")
        Renderer r = GetComponent<Renderer>();
        if (r != null)
        {
            Material m = r.material;
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionColorId, lavaColor * glow);
        }

        // Yüzeyle birlikte yükselen birkaç turuncu ışık (RoomAtmosphere bu lava ışık eklemez)
        lights = new Light[5];
        Vector2[] spots = { Vector2.zero, new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) };
        for (int i = 0; i < lights.Length; i++)
        {
            GameObject go = new GameObject("RisingLavaLight");
            go.transform.SetParent(transform, true);
            lights[i] = go.AddComponent<Light>();
            lights[i].type = LightType.Point;
            lights[i].color = lavaColor;
            lights[i].range = 20f;
            lights[i].intensity = 0f;   // Lav yerin altındayken sönük
            lights[i].transform.position = new Vector3(spots[i].x * arenaHalfSize * 0.5f, SurfaceY + 1.5f, spots[i].y * arenaHalfSize * 0.5f);
        }

        dripMaterial = EnemyBase.GlowMaterial(new Color(1f, 0.45f, 0.1f));
        if (Camera.main != null) shake = Camera.main.GetComponent<CameraShake>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Begin()
    {
        running = true;
        receding = false;
        t = 0f;
    }

    public void Recede()
    {
        running = false;
        receding = true;
        Warning = false;
    }

    private void Update()
    {
        float target = restSurface;
        Warning = false;

        if (running)
        {
            t += Time.deltaTime;
            for (int i = 0; i < stages.Length; i++)
            {
                if (t >= stages[i].time) target = stages[i].surface;
                else if (stages[i].time - t <= warnTime)
                {
                    Warning = true;
                    if (warnedStage < i)
                    {
                        warnedStage = i;
                        GameAudio.Play("boss_slam", 0.6f, 0.7f);   // Derinden bir gümbürtü
                        if (shake != null) shake.AddTrauma(0.35f);
                    }
                }
            }
        }

        if (coolStats == null) coolStats = FindFirstObjectByType<PlayerStats>();
        float cool = coolStats != null ? Mathf.Pow(0.75f, coolStats.Extra(BuffDefinition.StatType.SerinKaynak)) : 1f;
        float speed = receding ? recedeSpeed : riseSpeed * cool;
        float before = SurfaceY;
        if (running || receding) SurfaceY = Mathf.MoveTowards(SurfaceY, target, speed * Time.deltaTime);
        Rising = SurfaceY > before + 0.0001f;
        if (receding && Mathf.Approximately(SurfaceY, restSurface)) receding = false;
        Apply();

        if (Warning || Rising) Drip();
        if (Rising && shake != null) shake.AddTrauma(0.6f * Time.deltaTime);
        BurnEnemies();
    }

    // Küpü, üst yüzeyi SurfaceY'de olacak şekilde yerleştir; ışıklar yüzeyin biraz üstünde
    private void Apply()
    {
        float half = transform.localScale.y * 0.5f;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, SurfaceY - half, p.z);

        if (lights == null) return;
        float visible = Mathf.Clamp01((SurfaceY - restSurface) / 0.5f);   // Zemine çıkınca yanar
        float flicker = 0.9f + 0.1f * Mathf.Sin(Time.time * 7f);
        foreach (Light l in lights)
        {
            if (l == null) continue;
            Vector3 lp = l.transform.position;
            l.transform.position = new Vector3(lp.x, SurfaceY + 1.5f, lp.z);
            l.intensity = 3.5f * visible * flicker;
        }
    }

    // Tavandan kor damlası: parlayan küçük bir küp düşer, lava ya da zemine değince söner
    private void Drip()
    {
        dripTimer -= Time.deltaTime;
        if (dripTimer > 0f) return;
        dripTimer = dripInterval;

        GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(d.GetComponent<Collider>());   // Kimseye çarpmasın, sadece görsel
        d.transform.position = new Vector3(UnityEngine.Random.Range(-arenaHalfSize, arenaHalfSize), ceilingHeight,
                                           UnityEngine.Random.Range(-arenaHalfSize, arenaHalfSize));
        d.transform.localScale = new Vector3(0.12f, 0.35f, 0.12f);
        d.GetComponent<Renderer>().sharedMaterial = dripMaterial;
        Rigidbody rb = d.AddComponent<Rigidbody>();
        rb.linearVelocity = Vector3.down * UnityEngine.Random.Range(6f, 10f);
        Destroy(d, 2.2f);
    }

    private void BurnEnemies()
    {
        enemyTimer -= Time.deltaTime;
        if (enemyTimer > 0f) return;
        enemyTimer = enemyTick;
        if (SurfaceY <= restSurface + 0.05f) return;

        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e == null || e.IsDead) continue;
            Collider c = e.GetComponent<Collider>();
            float feet = c != null ? c.bounds.min.y : e.transform.position.y - 1f;
            if (feet < SurfaceY - 0.15f) e.TakeHit(enemyDamage, e.transform.position, Vector3.up);
        }
    }

    private void OnGUI()
    {
        if (!Warning && !Rising) return;
        if (PauseMenu.IsPaused) return;
        float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 8f);
        GUIStyle s = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 34, alignment = TextAnchor.MiddleCenter };
        s.normal.textColor = new Color(1f, 0.45f, 0.1f, pulse);
        string text = Rising ? "LAV YÜKSELİYOR!" : "YER TİTRİYOR... YUKARI ÇIK!";
        GUI.Label(new Rect(0, Screen.height * 0.16f, Screen.width, 50), text, s);
    }
}
