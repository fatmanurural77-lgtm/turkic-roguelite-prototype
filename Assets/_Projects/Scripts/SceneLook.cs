using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Oyunun "görüntü ayarı": her sahne açıldığında kendiliğinden kurulur, sahneye bir şey eklemen gerekmez.
//  - Post-processing (URP Volume): parlama (bloom), renk ayarı, vinyet, film greni, ton eşleme
//  - Tamu'da havada süzülen kül ve yükselen korlar (kameranın etrafında, nereye gidersen gelir)
// Sahneye göre iki "ön ayar" var: Oba (gündüz, yumuşak) ve Tamu (kızıl, sert, filmsi).
// C++ benzetmesi: oyun açılışında kendi kendini kaydeden global bir "render ayarları" singleton'ı.
public class SceneLook : MonoBehaviour
{
    private static SceneLook instance;

    private Volume volume;
    private VolumeProfile profile;
    private Bloom bloom;
    private ColorAdjustments color;
    private Vignette vignette;
    private FilmGrain grain;
    private Tonemapping tonemap;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SceneLook");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneLook>();
        instance.Apply(SceneManager.GetActiveScene());
    }

    private void Awake()
    {
        // Global Volume: sahnedeki varsayılan profilin ÜSTÜNE yazar (priority yüksek)
        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 50f;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.profile = profile;

        bloom    = profile.Add<Bloom>(true);
        color    = profile.Add<ColorAdjustments>(true);
        vignette = profile.Add<Vignette>(true);
        grain    = profile.Add<FilmGrain>(true);
        tonemap  = profile.Add<Tonemapping>(true);
    }

    private void OnDestroy()
    {
        if (profile != null) Destroy(profile);
    }

    private void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(scene);

    private void Apply(Scene scene)
    {
        // Kamera post-processing'i açık değilse Volume hiçbir şey göstermez
        Camera cam = Camera.main;
        if (cam != null)
        {
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }

        if (scene.name == SceneFlow.MainMenu)
        {
            volume.weight = 0f;   // Menü OnGUI ile çiziliyor: efekte gerek yok
            return;
        }
        volume.weight = 1f;

        if (scene.name == SceneFlow.Oba) ObaLook();
        else
        {
            TamuLook();
            if (cam != null) AddAmbientParticles(cam.transform);
        }
    }

    // Oba: gündüz bozkırı. Hafif sıcak, yumuşak; intro resimlerindeki toprak tonlarına yakın.
    private void ObaLook()
    {
        tonemap.mode.Override(TonemappingMode.Neutral);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.5f);
        bloom.scatter.Override(0.6f);
        color.postExposure.Override(0f);
        color.contrast.Override(8f);
        color.saturation.Override(-12f);
        color.colorFilter.Override(new Color(1f, 0.95f, 0.88f));   // Sıcak, kurumuş bozkır
        vignette.intensity.Override(0.25f);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(Color.black);
        grain.intensity.Override(0.1f);
        grain.type.Override(FilmGrainLookup.Thin1);
    }

    // Tamu: kızıl, karanlık, filmsi. Lav, gözler ve portallar gerçekten parlasın.
    private void TamuLook()
    {
        tonemap.mode.Override(TonemappingMode.ACES);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.7f);
        bloom.tint.Override(new Color(1f, 0.6f, 0.35f));            // Parlama közün renginde
        color.postExposure.Override(0.7f);                            // ACES karartır: telafi (oyuncular karanlık buldu)
        color.contrast.Override(12f);
        color.saturation.Override(-8f);
        color.colorFilter.Override(new Color(1f, 0.9f, 0.82f));
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.5f);
        vignette.color.Override(new Color(0.08f, 0f, 0f));            // Kenarlar kana çalan siyah
        grain.intensity.Override(0.18f);
        grain.type.Override(FilmGrainLookup.Medium2);
    }

    // Kameraya takılı iki parçacık bulutu: aşağı süzülen gri kül, yukarı yükselen turuncu kor.
    // Kamerayla birlikte hareket eder ama parçacıklar dünyada kalır (simulationSpace = World).
    private static void AddAmbientParticles(Transform cam)
    {
        if (cam.Find("AmbientAsh") != null) return;

        Material ashMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ashMat.SetColor("_BaseColor", new Color(0.25f, 0.23f, 0.22f));
        CreateCloud(cam, "AmbientAsh", ashMat, rate: 60f, size: 0.05f, speed: new Vector2(-0.4f, -0.15f), life: 9f);

        Material emberMat = EnemyBase.GlowMaterial(new Color(1f, 0.45f, 0.1f));
        CreateCloud(cam, "AmbientEmbers", emberMat, rate: 14f, size: 0.04f, speed: new Vector2(0.3f, 0.9f), life: 6f);
    }

    private static void CreateCloud(Transform cam, string name, Material mat, float rate, float size, Vector2 speed, float life)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(cam, false);
        go.transform.localPosition = Vector3.zero;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = life;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.5f);
        main.maxParticles = 600;
        main.prewarm = true;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 10f, 24f);   // Oyuncunun etrafındaki 24 x 10 x 24 m'lik kutu

        // Yavaş, dalgalı hareket: hafif rüzgâr + sabit bir düşüş/yükseliş
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        vel.y = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.3f;

        var sizeOverLife = ps.sizeOverLifetime;   // Doğarken ve ölürken küçülsün: aniden belirmesin
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));

        // Kare parçacık yerine minik küp mesh: URP'de varsayılan parçacık materyali yok, bizimkini kullanıyoruz
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        ps.Play();
    }
}
