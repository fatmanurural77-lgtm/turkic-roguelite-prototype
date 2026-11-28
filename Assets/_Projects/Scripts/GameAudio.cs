using UnityEngine;
using UnityEngine.SceneManagement;

// Oyunun bütün sesleri. Kendiliğinden oluşur (sahneye eklemen gerekmez), sahneler arası yaşar.
// Hangi olayda hangi ses çalacağı Resources/SoundBank asset'inde (Inspector'dan seçilir).
//
// Kullanım:  GameAudio.Play("bow_release");               // 2D (kulağının dibinde)
//            GameAudio.PlayAt("arrow_hit", nokta);          // 3D (dünyada bir yerden gelir)
public class GameAudio : MonoBehaviour
{
    public const string VolumeKey = "MasterVolume";
    private const int PoolSize = 24;

    private static GameAudio instance;
    private static SoundBank bank;
    private static bool bankLoaded;

    private AudioSource[] pool;
    private int next;

    // Ayak sesleri için oyuncuyu izliyoruz (PlayerMotor'a dokunmadan)
    private CharacterController player;
    private float findTimer;
    private float stepDistance;
    private bool wasGrounded = true;
    private float lastVerticalSpeed;

    // --- Ses seviyesi (Ayarlar'dan) ---
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, v);
            AudioListener.volume = v;   // Ana ses düğmesi: bütün sesleri birlikte kısar
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; bank = null; bankLoaded = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        GameObject go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        AudioListener.volume = Volume;

        // Ses kaynağı havuzu: her ses için yeni obje yaratmak yerine sırayla bunları kullan
        // (C++'taki object pool / ring buffer)
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            GameObject child = new GameObject("Voice" + i);
            child.transform.SetParent(transform, false);
            AudioSource s = child.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.minDistance = 3f;      // Bu mesafeye kadar tam ses
            s.maxDistance = 40f;     // Bundan uzakta duyulmaz
            s.rolloffMode = AudioRolloffMode.Linear;
            pool[i] = s;
        }
    }

    private static SoundBank Bank
    {
        get
        {
            if (!bankLoaded)
            {
                bankLoaded = true;
                bank = Resources.Load<SoundBank>("SoundBank");
                if (bank == null) Debug.Log("GameAudio: Resources/SoundBank yok, oyun sessiz çalışıyor.");
            }
            return bank;
        }
    }

    public static void Play(string id, float volume = 1f, float pitch = 1f) => PlayInternal(id, null, volume, pitch);
    public static void PlayAt(string id, Vector3 position, float volume = 1f, float pitch = 1f) => PlayInternal(id, position, volume, pitch);

    private static void PlayInternal(string id, Vector3? position, float volume, float pitch)
    {
        if (instance == null || Bank == null) return;
        SoundBank.Entry e = Bank.Find(id);
        if (e == null || e.clips == null || e.clips.Length == 0) return;   // Slot boş: ses yok

        AudioClip clip = e.clips[Random.Range(0, e.clips.Length)];
        if (clip == null) return;

        AudioSource src = instance.pool[instance.next];
        instance.next = (instance.next + 1) % PoolSize;

        src.transform.position = position ?? Vector3.zero;
        src.spatialBlend = position.HasValue ? 1f : 0f;   // 1 = 3D, 0 = 2D
        src.clip = clip;
        src.volume = e.volume * volume;
        src.pitch = pitch * (1f + Random.Range(-e.pitchVariation, e.pitchVariation));
        src.Play();
    }

    // --- Olaylardan gelen sesler (kaynağı bilmeden dinliyoruz) ---
    private void OnEnable()
    {
        GameEvents.ArrowHit += OnArrowHit;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.PlayerDashed += OnDashed;
        GameEvents.PlayerDamaged += OnDamaged;
        GameEvents.PlayerDied += OnDied;
        GameEvents.RoomCleared += OnRoomCleared;
    }

    private void OnDisable()
    {
        GameEvents.ArrowHit -= OnArrowHit;
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.PlayerDashed -= OnDashed;
        GameEvents.PlayerDamaged -= OnDamaged;
        GameEvents.PlayerDied -= OnDied;
        GameEvents.RoomCleared -= OnRoomCleared;
    }

    private void OnArrowHit(ArrowHitInfo info)
    {
        PlayAt("arrow_hit", info.Point);
        if (info.IsHeadshot) Play("headshot");
    }

    private void OnEnemyKilled(EnemyBase enemy, Vector3 at)
    {
        if (enemy is BossGuardian) Play("boss_death");
        else PlayAt("enemy_death", at);
    }

    private void OnDashed() => Play("dash");
    private void OnDamaged(int amount) => Play("player_hurt");
    private void OnDied() => Play("player_death");
    private void OnRoomCleared() => Play("door_open");

    // --- Ayak sesleri ve yere iniş ---
    private void Update()
    {
        if (player == null)
        {
            findTimer -= Time.unscaledDeltaTime;
            if (findTimer > 0f) return;
            findTimer = 1f;   // Her kare aramak pahalı: saniyede bir bak
            PlayerMotor m = FindFirstObjectByType<PlayerMotor>();
            if (m == null) return;
            player = m.GetComponent<CharacterController>();
            wasGrounded = true;
        }
        if (player == null || PauseMenu.IsPaused) return;

        bool grounded = player.isGrounded;
        Vector3 v = player.velocity;
        float flat = new Vector2(v.x, v.z).magnitude;

        if (grounded && !wasGrounded && lastVerticalSpeed < -6f) Play("land");   // Sert iniş

        if (grounded && flat > 1.5f && flat < 12f)   // Dash sırasında (çok hızlı) adım sesi yok
        {
            stepDistance -= flat * Time.deltaTime;
            if (stepDistance <= 0f)
            {
                bool inOba = SceneManager.GetActiveScene().name == SceneFlow.Oba;
                Play(inOba ? "step_grass" : "step_stone");
                stepDistance = 2.2f;   // Her ~2.2 metrede bir adım
            }
        }

        wasGrounded = grounded;
        lastVerticalSpeed = v.y;
    }
}
