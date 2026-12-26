using UnityEngine;

// Her arena sahnesinde bir tane (boş bir GameObject'e takılır).
// Mağara modu: gökyüzünü kaldırır, ortamı karartır; ışık lavlardan ve oyuncunun
// yanındaki hafif ışıktan gelir. Koşuda derinleştikçe her şey daha da kızıllaşır ve kararır:
// 1. oda "kül yağan yer altı", 9. oda "Temir Han'ın ocağı".
public class RoomAtmosphere : MonoBehaviour
{
    [Header("Mağara")]
    [SerializeField] private bool caveMode = true;   // Gökyüzü yok: kamera arka planı karanlık
    [SerializeField] private Color shallowVoid = new Color(0.07f, 0.035f, 0.03f);   // Uzaklar / tavan rengi (ilk oda)
    [SerializeField] private Color deepVoid = new Color(0.035f, 0.005f, 0.0f);      // En derinde

    [Header("Güneş (Directional Light)")]
    [SerializeField] private Light sun;                                          // Boşsa sahnedeki bulunur
    [SerializeField] private Color deepLightColor = new Color(1f, 0.32f, 0.18f);
    [SerializeField, Range(0f, 1f)] private float shallowIntensityFactor = 0.3f;
    [SerializeField, Range(0f, 1f)] private float deepIntensityFactor = 0.1f;

    // Genel aydınlık ayarı (oyuncular "Tamu çok karanlık" dedi). Kodda sabit: sahnelerdeki eski
    // Inspector değerleri ne olursa olsun hepsine aynı oranda uygulanır.
    private const float AmbientBoost = 1.1f;   // Ortam ışığı (gölgeli yerler)
    private const float SunBoost = 1.05f;      // Güneş
    private const float FogThin = 0.96f;       // Sis biraz daha ince: uzaklar görünsün
    private const float PlayerLightBoost = 1.05f;
    private const float DarkCap = 0.6f;

    [Header("Ortam Işığı")]
    [SerializeField] private Color shallowAmbient = new Color(0.16f, 0.12f, 0.11f);
    [SerializeField] private Color deepAmbient = new Color(0.06f, 0.02f, 0.015f);

    [Header("Sis (rengi mağara boşluğuyla aynı)")]
    [SerializeField] private float shallowFogDensity = 0.03f;
    [SerializeField] private float deepFogDensity = 0.055f;

    [Header("Lav Işığı")]
    [SerializeField] private bool lightUpLava = true;       // Her HazardZone'a turuncu ışık + parlama ekle
    [SerializeField] private Color lavaColor = new Color(1f, 0.38f, 0.08f);
    [SerializeField] private float lavaLightIntensity = 3f;
    [SerializeField] private float lavaGlow = 2.5f;          // Lav yüzeyinin kendi parlaklığı (emission)

    [Header("Oyuncu Işığı")]
    [SerializeField] private bool playerLight = true;        // Kameraya takılı hafif sıcak ışık: düşmanlar görünsün
    [SerializeField] private float playerLightRange = 14f;
    [SerializeField] private float playerLightIntensity = 1.5f;

    [Header("Test")]
    [Tooltip("-1 = koşudaki gerçek derinlik. 0..1 arası bir değer verirsen onu önizler")]
    [SerializeField, Range(-1f, 1f)] private float previewDepth = -1f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Start()
    {
        if (sun == null)
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
        }

        float t = previewDepth >= 0f ? previewDepth : Run.Depth01;
        float k = t * t;   // İlk odalarda yavaş, sona doğru hızlı koyulaşsın
        float dark = k * DarkCap;

        Color voidColor = Color.Lerp(shallowVoid, deepVoid, k);

        if (sun != null)
        {
            sun.color = Color.Lerp(sun.color, deepLightColor, k);
            sun.intensity *= Mathf.Lerp(shallowIntensityFactor, deepIntensityFactor, dark) * SunBoost;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(shallowAmbient, deepAmbient, dark) * AmbientBoost;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = voidColor;
        RenderSettings.fogDensity = Mathf.Lerp(shallowFogDensity, deepFogDensity, dark) * FogThin;

        if (caveMode) ApplyCave(voidColor);
        if (lightUpLava) LightLava(k);
        if (playerLight) AddPlayerLight(k);
        HarlaAtesler(k);
    }

    private void HarlaAtesler(float k)
    {
        foreach (AlevTitremesi a in FindObjectsByType<AlevTitremesi>(FindObjectsSortMode.None))
            a.Guclendir(Mathf.Lerp(1f, 1.8f, k), Mathf.Lerp(1f, 1.6f, k));
    }

    private void ApplyCave(Color voidColor)
    {
        // Mavi gökyüzü yerine düz karanlık: sisle aynı renk olunca uzaklar boşluğa karışır
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0.1f;   // Parlak yüzeyler artık gökyüzünü yansıtmasın
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = voidColor;
        }
    }

    private void LightLava(float k)
    {
        foreach (HazardZone lava in FindObjectsByType<HazardZone>(FindObjectsSortMode.None))
        {
            if (lava.GetComponent<RisingLava>() != null) continue;   // Yükselen lav kendi ışığını yönetir

            Renderer r = lava.GetComponentInChildren<Renderer>();
            Bounds b = r != null ? r.bounds : new Bounds(lava.transform.position, Vector3.one * 3f);

            // Lavın üstünde turuncu bir nokta ışık: zemini ve duvarları boyar
            GameObject go = new GameObject("LavaLight");
            go.transform.SetParent(lava.transform, true);
            go.transform.position = b.center + Vector3.up * 1.2f;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lavaColor;
            l.range = Mathf.Max(b.extents.x, b.extents.z) * 2f + 5f;
            l.intensity = lavaLightIntensity * Mathf.Lerp(1f, 1.5f, k);   // Derinde lav daha öfkeli

            // Lav yüzeyinin kendisi parlasın (karanlıkta "yanıyor" görünsün)
            if (r != null)
            {
                Material m = r.material;   // Kopya materyal: diğer objeler etkilenmez
                m.EnableKeyword("_EMISSION");
                m.SetColor(EmissionColorId, lavaColor * lavaGlow);
                // Lav dursun değil, nefes alsın: parlaklık ve ışık yavaşça dalgalanır
                lava.gameObject.AddComponent<LavaFlicker>().Init(m, l, lavaColor * lavaGlow);
            }
        }
    }

    private void AddPlayerLight(float k)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        GameObject go = new GameObject("PlayerLight");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.3f, -0.5f);   // Biraz yukarıda ve arkada: silahta parlama olmasın
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.82f, 0.65f);
        l.range = playerLightRange * Mathf.Lerp(1f, 1.25f, k);
        l.intensity = playerLightIntensity * PlayerLightBoost * Mathf.Lerp(1f, 1.5f, k);
    }
}
