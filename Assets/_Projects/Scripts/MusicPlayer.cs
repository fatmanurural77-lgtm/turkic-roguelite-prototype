using UnityEngine;
using UnityEngine.SceneManagement;

// Arka plan müziği. Kendiliğinden oluşur, sahneler arası yaşar.
// Parçalar: Assets/_Projects/Resources/Music/ içinde şu adlarla:
//   music_menu (ana menü), music_oba (Oba), music_tamu (odalar), music_boss (Temir Han)
// Olmayan parça = o yerde müzik yok (sessizce kısılır). Boss parçası yoksa Tamu parçası devam eder.
// Aynı parça zaten çalıyorsa baştan başlamaz: odadan odaya geçerken müzik kesintisiz akar.
public class MusicPlayer : MonoBehaviour
{
    public const string VolumeKey = "MusicVolume";
    [SerializeField] private float fadeTime = 1.5f;

    private static MusicPlayer instance;
    private AudioSource[] sources;   // İki kaynak: biri kısılırken diğeri açılır (crossfade)
    private int active;
    private float[] targetVolume = new float[2];

    // --- Müzik ses seviyesi (Ayarlar'dan). Ana ses (GameAudio.Volume) bunun üstüne çarpılır.
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.6f);
        set => PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("MusicPlayer");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MusicPlayer>();
        instance.PlayFor(SceneManager.GetActiveScene());   // İlk sahne için hemen başla
    }

    private void Awake()
    {
        sources = new AudioSource[2];
        for (int i = 0; i < 2; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;   // 2D: her yerden aynı duyulur
            s.volume = 0f;
            sources[i] = s;
        }
    }

    private void OnEnable()  { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayFor(scene);

    private void PlayFor(Scene scene)
    {
        string name = scene.name;
        AudioClip clip;
        if (name == SceneFlow.MainMenu) clip = Load("music_menu");
        else if (name == SceneFlow.Oba) clip = Load("music_oba");
        else clip = (Run.IsBossRoom ? Load("music_boss") : null) ?? Load("music_tamu");
        CrossfadeTo(clip);
    }

    private static AudioClip Load(string track) => Resources.Load<AudioClip>("Music/" + track);

    private void CrossfadeTo(AudioClip clip)
    {
        AudioSource cur = sources[active];
        if (clip != null && cur.clip == clip && cur.isPlaying) { targetVolume[active] = 1f; return; }   // Aynı parça: devam

        // Eskiyi kıs, yeniyi diğer kaynakta başlat
        targetVolume[active] = 0f;
        active = 1 - active;
        AudioSource next = sources[active];
        if (clip == null) { targetVolume[active] = 0f; return; }
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        targetVolume[active] = 1f;
    }

    private void Update()
    {
        float step = Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime);   // Duraklatma ve ağır çekimden etkilenmesin
        for (int i = 0; i < 2; i++)
        {
            AudioSource s = sources[i];
            float goal = targetVolume[i] * Volume;
            s.volume = Mathf.MoveTowards(s.volume, goal, step);
            if (targetVolume[i] == 0f && s.volume <= 0f && s.isPlaying) s.Stop();
        }
    }
}
