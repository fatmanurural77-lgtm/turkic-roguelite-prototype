using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Her arena sahnesinde bir tane. Bir ODAyı yönetir:
// Ara -> Doğurma -> Savaş  (x dalga sayısı)  -> Oda Temizlendi (kapı açılır)
// Boss odasıysa (ve Boss Prefab atanmışsa): -> Boss dövüşü -> Zafer -> Oba
public class WaveManager : MonoBehaviour
{
    public enum WaveState { Intermission, Spawning, Fighting, ChoosingBuff, RoomCleared, Victory, Boss, Survival }

    [Header("Referanslar")]
    [SerializeField] private EnemyBase enemyPrefab;        // Yakın dövüşçü (kovalayan)
    [SerializeField] private EnemyBase archerPrefab;       // Uzaktan saldıran (boş bırakılabilir)

    [Header("Düşman Karışımı")]
    [SerializeField] private int archerFromRoom = 1;       // Okçular kaçıncı odadan itibaren çıksın (0 = ilk oda)
    [SerializeField, Range(0f, 1f)] private float archerChance = 0.35f;
    [SerializeField] private int maxArchersAlive = 3;      // Aynı anda en fazla bu kadar okçu (fazlası kovalayan olur)
    [SerializeField] private EnemyBase chargerPrefab;      // Hücumcu (boş bırakılabilir)
    [SerializeField] private int chargerFromRoom = 1;
    [SerializeField, Range(0f, 1f)] private float chargerChance = 0.25f;
    [SerializeField] private EnemyBase shieldPrefab;       // Demir Körmös, kalkanlı (boş bırakılabilir)
    [SerializeField] private int shieldFromRoom = 2;
    [SerializeField, Range(0f, 1f)] private float shieldChance = 0.2f;
    [SerializeField] private int maxShieldsAlive = 2;      // Aynı anda en fazla bu kadar kalkanlı
    [SerializeField] private EnemyBase karakusPrefab;
    [SerializeField] private int karakusFromRoom = 2;
    [SerializeField, Range(0f, 1f)] private float karakusChance = 0.15f;
    [SerializeField] private int maxKarakusAlive = 2;
    [SerializeField] private EnemyBase kostebekPrefab;
    [SerializeField] private int kostebekFromRoom = 3;
    [SerializeField, Range(0f, 1f)] private float kostebekChance = 0.15f;
    [SerializeField] private int maxKostebekAlive = 2;
    [SerializeField] private Transform spawnPointsRoot;   // Child'ları doğma noktaları
    [SerializeField] private GameObject exitDoor;         // Oda temizlenince açılan kapı (PortalTrigger: NextRoom)
    [SerializeField] private GameObject[] extraExitDoors; // Ek kapılar: her kapı farklı ödül gösterir (DoorReward)

    [Header("Oda")]
    [SerializeField] private int wavesPerRoom = 2;        // Normal odada dalga sayısı
    [SerializeField] private int bossRoomWaves = 3;       // Boss odasında (şimdilik zor bir oda)
    [SerializeField] private float victoryReturnDelay = 3f;

    [SerializeField] private bool demoBuild = true;
    [SerializeField] private string demoFollowText = "Takip et: itch.io/tamu";

    [Header("Boss")]
    [SerializeField] private EnemyBase bossPrefab;        // Boş bırakılırsa boss odası eskisi gibi zor dalgalar olur
    [SerializeField] private Transform bossSpawnPoint;    // Boş bırakılırsa arenanın merkezi
    [SerializeField] private float bossIntroTime = 3f;
    [SerializeField] private float bossHealthMultiplier = 2.5f;   // 9 odalık koşuda 8 buff ile geliyorsun: boss buna göre dayanıklı

    [Header("Zorluk")]
    [SerializeField] private int baseEnemyCount = 3;      // İlk odanın ilk dalgası
    [SerializeField] private int enemiesPerWave = 2;      // Oda içinde her dalgada eklenen
    [SerializeField] private int enemiesPerDepth = 1;     // Her derin odada eklenen (9 odalık koşuya göre)
    [SerializeField] private float baseSpawnInterval = 1.2f;
    [SerializeField] private float minSpawnInterval = 0.3f;
    [SerializeField] private int maxAlive = 12;
    [SerializeField] private float healthPerDepth = 0.15f; // Her derin odada düşman canı +%15 (9. odada ~2.2x)
    [SerializeField] private float speedPerDepth = 0.04f;  // Her derin odada düşman hızı +%4  (9. odada ~1.3x)

    [Header("Ocak Odası (sahnede RisingLava varsa)")]
    [SerializeField] private int survivalBaseAlive = 4;         // Aynı anda kaç düşman olsun (ilk odalarda)
    [SerializeField] private float survivalAlivePerDepth = 0.5f; // Derine indikçe kalabalıklaşır
    [SerializeField] private float survivalSpawnInterval = 1.8f; // Biri ölünce yenisi bu kadar sonra gelir
    [SerializeField] private int ocakKutMultiplier = 2;          // Kut ödülü normal odanın kaç katı

    [Header("Kat Geçişi")]
    [SerializeField, Range(0f, 1f)] private float floorHealPercent = 0.3f;   // Yeni kata inince maks. canın %30'u

    [Header("Zamanlama")]
    [SerializeField] private float intermissionTime = 3f;
    [SerializeField] private float spawnTelegraph = 0.6f;
    [SerializeField] private float minSpawnDistance = 8f;

    // Olaylar (observer): ileride buff ekranı, ödül sistemi vb. abone olacak
    public event Action<int> OnWaveCleared;
    public event Action OnRoomCleared;
    public event Action OnRunCompleted;

    public int CurrentWave { get; private set; }
    public WaveState State { get; private set; }

    private int totalWaves;
    private readonly List<EnemyBase> alive = new List<EnemyBase>();
    private int pendingSpawns;
    private float intermissionTimer;
    private float victoryTimer;
    private bool isBossFight;
    private float floorBannerUntil;   // Kat yazısı bu zamana kadar görünür
    private string rewardMessage;     // "+18 kut" gibi, oda temizlenince gösterilir
    private RisingLava risingLava;    // Varsa bu oda bir Ocak Odası: dalga yok, hayatta kalma var
    private bool isSurvival;
    private float survivalTimer;

    // Boss'un adı prefab'ından okunur: her boss kendi adını taşır, burada sabit yazı yok.
    // "is" + değişken: C++'taki dynamic_cast<BossGuardian*>(bossPrefab) gibi.
    private string BossDisplayName => bossPrefab is BossGuardian guardian ? guardian.BossName : "Boss";
    private Transform player;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private void Start()
    {
        Run.EnsureActiveForTesting();   // Arena doğrudan Play'lendiyse test koşusu aç

        PlayerMotor p = FindFirstObjectByType<PlayerMotor>();
        if (p != null) player = p.transform;
        risingLava = FindFirstObjectByType<RisingLava>();

        // Yeni kata (ya da boss'a) inişte Kam'ın davulu duyulur: biraz can
        if (Run.IsFloorStart && p != null)
        {
            PlayerHealth ph = p.GetComponent<PlayerHealth>();
            if (ph != null) ph.Heal(Mathf.RoundToInt(ph.MaxHealth * floorHealPercent));
            floorBannerUntil = Time.unscaledTime + 4f;
        }

        foreach (GameObject d in AllDoors()) d.SetActive(false);   // Kapılar başta kapalı
        totalWaves = Run.IsBossRoom ? bossRoomWaves : wavesPerRoom;

        StartCoroutine(RunRoom());
    }

    private int AliveCount()
    {
        alive.RemoveAll(e => e == null);   // Unity "sahte null": Destroy edilenler == null
        return alive.Count + pendingSpawns;
    }

    private IEnumerator RunRoom()
    {
        // --- BOSS ODASI: dalgalar yerine tek bir büyük düşman ---
        if (Run.IsBossRoom && bossPrefab != null)
        {
            yield return BossFight();         // Coroutine içinden başka bir coroutine'i bekle
            yield return VictorySequence();
            yield break;
        }

        // --- OCAK ODASI: dalgaları temizlemek yerine lav yükselirken hayatta kal ---
        if (risingLava != null && !Run.IsBossRoom)
        {
            yield return SurvivalRoom();
            yield break;
        }

        while (CurrentWave < totalWaves)
        {
            CurrentWave++;

            // --- 1) ARA ---
            State = WaveState.Intermission;
            intermissionTimer = intermissionTime;
            while (intermissionTimer > 0f)
            {
                intermissionTimer -= Time.deltaTime;
                yield return null;
            }

            // --- 2) DOĞURMA ---
            State = WaveState.Spawning;
            int depth = Run.RoomIndex;   // Ne kadar derindeyiz (0, 1, 2...)
            int count = baseEnemyCount + enemiesPerWave * (CurrentWave - 1) + enemiesPerDepth * depth;
            float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval - 0.1f * (CurrentWave - 1) - 0.05f * depth);

            for (int i = 0; i < count; i++)
            {
                while (AliveCount() >= maxAlive) yield return null;
                StartCoroutine(SpawnWithTelegraph());
                yield return new WaitForSeconds(interval);
            }

            // --- 3) SAVAŞ ---
            State = WaveState.Fighting;
            while (AliveCount() > 0) yield return null;

            OnWaveCleared?.Invoke(CurrentWave);
        }

        if (!Run.IsBossRoom)
        {
            // --- 4a) ODA TEMİZLENDİ: önce bu odanın ödülü, sonra kapılar açılır ---
            yield return GiveRoomReward();

            State = WaveState.RoomCleared;
            OpenDoors();
            OnRoomCleared?.Invoke();
            GameEvents.RaiseRoomCleared();
            yield break;
        }

        // --- 4b) BOSS ODASI (dalga modu) TEMİZLENDİ ---
        yield return VictorySequence();
    }

    private IEnumerator SurvivalRoom()
    {
        isSurvival = true;
        CurrentWave = 1;
        totalWaves = 1;

        // Kısa bir nefes: oyuncu odaya ve tepeye bir göz atsın
        State = WaveState.Intermission;
        intermissionTimer = intermissionTime + 2f;
        while (intermissionTimer > 0f)
        {
            intermissionTimer -= Time.deltaTime;
            yield return null;
        }

        State = WaveState.Survival;
        risingLava.Begin();
        survivalTimer = risingLava.Duration;

        int depth = Run.RoomIndex;
        int target = Mathf.Min(maxAlive, survivalBaseAlive + Mathf.FloorToInt(survivalAlivePerDepth * depth));
        float spawnTimer = 0f;

        while (survivalTimer > 0f)
        {
            survivalTimer -= Time.deltaTime;
            spawnTimer -= Time.deltaTime;
            // Ölen düşmanın yerine yenisi gelir: oda hep kalabalık kalsın
            if (spawnTimer <= 0f && AliveCount() < target)
            {
                // Lav her yeri kapladıysa doğacak yer kalmaz: hata vermeden bekle
                if (TryGetSpawnPosition(out _)) StartCoroutine(SpawnWithTelegraph());
                spawnTimer = survivalSpawnInterval;
            }
            yield return null;
        }

        // Dayandın: kalan düşmanlar kora dönüşür, lav çekilir
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (e != null && !e.IsDead) e.TakeHit(9999, e.transform.position, Vector3.up);
        alive.Clear();
        risingLava.Recede();

        // Ödül: çifte kut + bir lütuf
        int amount = RoomRewards.KutAmount(Run.RoomIndex) * ocakKutMultiplier;
        SaveSystem.Data.kut += amount;
        Run.KutEarned += amount;
        SaveSystem.Save();
        rewardMessage = $"Ocaktan sağ çıktın: +{amount} kut";
        GameAudio.Play("coins");

        BuffSelection selection = GetComponent<BuffSelection>();
        if (selection != null)
        {
            State = WaveState.ChoosingBuff;
            bool chosen = false;
            selection.Show(() => chosen = true);
            while (!chosen) yield return null;
        }

        State = WaveState.RoomCleared;
        OpenDoors();
        OnRoomCleared?.Invoke();
        GameEvents.RaiseRoomCleared();
    }

    // Odaya girerken seçilen kapının ödülü (Run.CurrentReward)
    private IEnumerator GiveRoomReward()
    {
        switch (Run.CurrentReward)
        {
            case RoomReward.Boon:
                BuffSelection selection = GetComponent<BuffSelection>();
                if (selection != null)
                {
                    State = WaveState.ChoosingBuff;
                    bool chosen = false;
                    selection.Show(() => chosen = true);    // Seçilince lambda bayrağı kaldırır
                    while (!chosen) yield return null;      // O ana kadar bekle
                }
                break;

            case RoomReward.Kut:
                int amount = RoomRewards.KutAmount(Run.RoomIndex);
                SaveSystem.Data.kut += amount;
                Run.KutEarned += amount;
                SaveSystem.Save();
                rewardMessage = $"+{amount} kut";
                GameAudio.Play("coins");
                break;

            case RoomReward.Heal:
                PlayerHealth ph = player != null ? player.GetComponent<PlayerHealth>() : null;
                if (ph != null)
                {
                    PlayerStats ps = ph.GetComponent<PlayerStats>();
                    float milk = ps != null ? 1f + 0.5f * ps.Extra(BuffDefinition.StatType.AnaSutu) : 1f;
                    int heal = Mathf.RoundToInt(ph.MaxHealth * RoomRewards.HealPercent * milk);
                    ph.Heal(heal);
                    rewardMessage = $"Kımız içtin: +{heal} can";
                }
                break;
        }
    }

    private List<GameObject> AllDoors()
    {
        List<GameObject> doors = new List<GameObject>();
        if (exitDoor != null) doors.Add(exitDoor);
        if (extraExitDoors != null)
            foreach (GameObject d in extraExitDoors) if (d != null) doors.Add(d);
        return doors;
    }

    private void OpenDoors()
    {
        List<GameObject> doors = AllDoors();
        if (doors.Count == 0)
        {
            Debug.LogWarning("WaveManager: Exit Door atanmamış, sonraki odaya geçilemez.", this);
            return;
        }

        bool nextIsBoss = Run.RoomIndex + 1 >= Run.RoomsBeforeBoss;
        PlayerHealth ph = player != null ? player.GetComponent<PlayerHealth>() : null;
        float hp = ph != null ? (float)ph.Health / ph.MaxHealth : 1f;

        RoomReward? first = null;
        foreach (GameObject d in doors)
        {
            d.SetActive(true);
            DoorReward dr = d.GetComponent<DoorReward>();
            if (dr == null) continue;

            if (nextIsBoss) { dr.SetBoss(); continue; }
            // İkinci kapı birinciyle aynı olmasın. Ocak Odası katta bir kez çıkabilir.
            RoomReward r = RoomRewards.Roll(hp, first, Run.CanOfferOcak);
            if (first == null) first = r;
            dr.SetReward(r);
        }
    }

    private IEnumerator BossFight()
    {
        isBossFight = true;
        CurrentWave = 1;
        totalWaves = 1;

        // Giriş: kısa bir gerilim anı
        State = WaveState.Intermission;
        intermissionTimer = bossIntroTime;
        while (intermissionTimer > 0f)
        {
            intermissionTimer -= Time.deltaTime;
            yield return null;
        }

        // Doğma noktası (NavMesh'e yapıştır)
        Vector3 pos = bossSpawnPoint != null ? bossSpawnPoint.position : Vector3.zero;
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, SpawnAreaMask)) pos = hit.position;

        // Büyük bir doğma işareti
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(marker.GetComponent<Collider>());
        marker.transform.position = pos + Vector3.up * 0.02f;
        marker.transform.localScale = new Vector3(4f, 0.01f, 4f);
        marker.GetComponent<Renderer>().material.SetColor(BaseColorId, new Color(0.9f, 0.1f, 0.1f));
        yield return new WaitForSeconds(1.2f);
        Destroy(marker);

        State = WaveState.Boss;
        EnemyBase boss = Instantiate(bossPrefab, pos + Vector3.up, Quaternion.identity);
        boss.ApplyScaling(bossHealthMultiplier, 1f);   // Hız aynı kalsın: sadece daha dayanıklı

        while (boss != null) yield return null;   // Boss ölene kadar bekle (Destroy edilince "sahte null")

        // Boss ölünce çağırdığı yardımcılar da ölsün
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (e != null && !e.IsDead) e.TakeHit(9999, e.transform.position, Vector3.up);
        alive.Clear();
    }

    private IEnumerator VictorySequence()
    {
        State = WaveState.Victory;
        OnRunCompleted?.Invoke();
        victoryTimer = demoBuild ? 2f : victoryReturnDelay;
        while (true)
        {
            victoryTimer -= Time.unscaledDeltaTime;
            bool pressed = !PauseMenu.IsPaused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (demoBuild ? (victoryTimer <= 0f && pressed) : (victoryTimer <= 0f || pressed)) break;
            yield return null;
        }
        Run.Victory();
    }

    [ContextMenu("Test: Demo sonu ekranı")]
    private void TestDemoEnd()
    {
        StopAllCoroutines();
        StartCoroutine(VictorySequence());
    }

    private IEnumerator SpawnWithTelegraph()
    {
        if (!TryGetSpawnPosition(out Vector3 pos))
        {
            // Sessizce geçme: düşman doğmazsa oda "boş" temizlenir ve sebebi anlaşılmaz
            Debug.LogError("WaveManager: Düşman doğacak yer bulunamadı! Bu sahnenin NavMesh'i bake edilmiş mi? " +
                           "(NavMeshSurface > Bake) Spawn noktaları NavMesh'in üstünde mi?", this);
            yield break;
        }

        pendingSpawns++;

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(marker.GetComponent<Collider>());
        marker.transform.position = pos + Vector3.up * 0.02f;
        marker.transform.localScale = new Vector3(1.2f, 0.01f, 1.2f);
        marker.GetComponent<Renderer>().material.SetColor(BaseColorId, new Color(0.9f, 0.1f, 0.1f));

        yield return new WaitForSeconds(spawnTelegraph);

        Destroy(marker);
        pendingSpawns--;

        int depth = Run.RoomIndex;
        EnemyBase prefab = PickEnemyPrefab(depth);

        EnemyBase e = Instantiate(prefab, pos + Vector3.up, Quaternion.identity);
        e.ApplyScaling(1f + healthPerDepth * depth, 1f + speedPerDepth * depth);
        alive.Add(e);
    }

    // Tek bir zar at, olasılık aralıklarına bak:
    //   [0 .. okçu) -> okçu,  [okçu .. okçu+hücumcu) -> hücumcu,  sonra kalkanlı, geri kalanı -> yakın dövüşçü
    // Henüz açılmamış türlerin olasılığı 0 sayılır.
    private EnemyBase PickEnemyPrefab(int depth)
    {
        float archerP  = archerPrefab  != null && depth >= archerFromRoom  ? archerChance  : 0f;
        float chargerP = chargerPrefab != null && depth >= chargerFromRoom ? chargerChance : 0f;
        float shieldP  = shieldPrefab  != null && depth >= shieldFromRoom  ? shieldChance  : 0f;
        if (shieldP > 0f && CountAlive(shieldPrefab) >= maxShieldsAlive) shieldP = 0f;

        // Okçu sınırı doluysa yeni okçu çıkmasın: aynı anda her yönden ateş haksız hissettirir
        if (archerP > 0f && CountAlive(archerPrefab) >= maxArchersAlive) archerP = 0f;
        float karakusP  = karakusPrefab  != null && depth >= karakusFromRoom  && CountAlive(karakusPrefab)  < maxKarakusAlive  ? karakusChance  : 0f;
        float kostebekP = kostebekPrefab != null && depth >= kostebekFromRoom && CountAlive(kostebekPrefab) < maxKostebekAlive ? kostebekChance : 0f;

        float roll = UnityEngine.Random.value;
        if (roll < archerP) return archerPrefab;
        if (roll < archerP + chargerP) return chargerPrefab;
        if (roll < archerP + chargerP + shieldP) return shieldPrefab;
        if (roll < archerP + chargerP + shieldP + karakusP) return karakusPrefab;
        if (roll < archerP + chargerP + shieldP + karakusP + kostebekP) return kostebekPrefab;
        return enemyPrefab;
    }

    // Düşmanlar lavın içinden yürüyebilir (Navigation > Areas: "Lava", maliyeti yüksek) ama
    // lavın içinde DOĞMASINLAR: doğma noktası ararken Lava alanını maskeden çıkar.
    // (Bit maskesi: her alan bir bit. ~ ile Lava bitini kapatıp gerisini açık bırakıyoruz.)
    private static int SpawnAreaMask
    {
        get
        {
            int lava = NavMesh.GetAreaFromName("Lava");   // Alan tanımlı değilse -1 döner
            return lava >= 0 ? NavMesh.AllAreas & ~(1 << lava) : NavMesh.AllAreas;
        }
    }

    // Sahnede bu türden kaç düşman yaşıyor (prefab'ın script türüne göre sayar)
    private int CountAlive(EnemyBase prefab)
    {
        if (prefab == null) return 0;
        System.Type type = prefab.GetType();
        int n = 0;
        foreach (EnemyBase e in alive)
            if (e != null && !e.IsDead && e.GetType() == type) n++;
        return n;
    }

    private bool TryGetSpawnPosition(out Vector3 result)
    {
        result = Vector3.zero;
        if (spawnPointsRoot == null || spawnPointsRoot.childCount == 0) return false;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Transform sp = spawnPointsRoot.GetChild(UnityEngine.Random.Range(0, spawnPointsRoot.childCount));
            Vector3 candidate = sp.position + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, UnityEngine.Random.Range(-1.5f, 1.5f));

            if (player != null && Vector3.Distance(candidate, player.position) < minSpawnDistance) continue;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, SpawnAreaMask))
            {
                // Ocak Odası: lavın altında kalan yerlerde doğma (doğar doğmaz yanmasın)
                if (risingLava != null && hit.position.y < risingLava.SurfaceY + 0.5f) continue;
                result = hit.position;
                return true;
            }
        }
        return false;
    }

    private void OnGUI()
    {
        GUIStyle small = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 20, alignment = TextAnchor.UpperCenter };
        GUIStyle big = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 40, alignment = TextAnchor.MiddleCenter };

        string room = $"{Run.RegionTitle}  ·  {Run.Floor}. KAT  ·  " +
                      (Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1} / {Run.TotalRooms}  ·  Ödül: {RoomRewards.Title(Run.CurrentReward)}");
        if (isSurvival)
            room = $"{Run.RegionTitle}  ·  {Run.Floor}. KAT  ·  OCAK ODASI  ·  ODA {Run.RoomIndex + 1} / {Run.TotalRooms}";
        if (isBossFight || isSurvival)
            GUI.Label(new Rect(0, 15, Screen.width, 30), room, small);
        else
            GUI.Label(new Rect(0, 15, Screen.width, 30),
                      $"{room}   |   DALGA {CurrentWave} / {totalWaves}   |   Kalan: {AliveCount()}", small);

        if (Time.unscaledTime < floorBannerUntil)   // OnGUI frame'de birkaç kez çağrılır: sayaç değil zaman damgası
        {
            GUIStyle floor = new GUIStyle(small) { fontSize = 22 };
            floor.normal.textColor = new Color(0.85f, 0.75f, 0.55f);
            string text = Run.IsBossRoom ? "Kapının ardında demir sesi... Tüngür sana güç veriyor."
                                         : $"{Run.Floor}. kata indin. Tüngürün sesi buraya kadar geliyor.";
            GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, 30), text, floor);
        }

        switch (State)
        {
            case WaveState.Intermission:
                string title = isSurvival ? "OCAK ODASI"
                    : CurrentWave == 1
                    ? (Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1}")
                    : $"DALGA {CurrentWave - 1} TEMİZLENDİ!";
                GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 60), title, big);
                string sub = isBossFight
                    ? $"{BossDisplayName} uyanıyor... {Mathf.CeilToInt(intermissionTimer)}"
                    : isSurvival
                    ? $"Lav yükselecek. Yukarı çık, {Mathf.CeilToInt(risingLava.Duration)} saniye dayan: {Mathf.CeilToInt(intermissionTimer)}"
                    : $"Dalga {CurrentWave}: {Mathf.CeilToInt(intermissionTimer)}";
                GUI.Label(new Rect(0, Screen.height * 0.25f + 55, Screen.width, 60), sub, big);
                break;

            case WaveState.Survival:
                GUIStyle timer = new GUIStyle(big) { fontSize = 46 };
                timer.normal.textColor = survivalTimer <= 10f ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.55f, 0.2f);
                GUI.Label(new Rect(0, 48, Screen.width, 60), Mathf.CeilToInt(survivalTimer).ToString(), timer);
                GUI.Label(new Rect(0, 100, Screen.width, 30), "dayan", small);
                break;

            case WaveState.ChoosingBuff:
                GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 60), "ODA TEMİZLENDİ!", big);
                break;

            case WaveState.RoomCleared:
                // Ekranın üst kısmında: kapıların üstündeki ödül yazılarıyla çakışmasın
                GUI.Label(new Rect(0, Screen.height * 0.08f, Screen.width, 60), "ODA TEMİZLENDİ!", big);
                if (!string.IsNullOrEmpty(rewardMessage))
                {
                    GUIStyle reward = new GUIStyle(small) { fontSize = 26 };
                    reward.normal.textColor = RoomRewards.Tint(Run.CurrentReward);
                    GUI.Label(new Rect(0, Screen.height * 0.08f + 52, Screen.width, 40), rewardMessage, reward);
                }
                GUI.Label(new Rect(0, Screen.height * 0.08f + 88, Screen.width, 40), "Bir kapı seç", small);
                break;

            case WaveState.Victory:
                if (demoBuild) { DrawDemoEnd(small); break; }
                GUIStyle win = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 52, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 70), "TAMU TEMİZLENDİ!", win);
                GUI.Label(new Rect(0, Screen.height * 0.3f + 65, Screen.width, 40),
                          $"Oba'ya dönülüyor... {Mathf.CeilToInt(victoryTimer)}   [E]", small);
                break;
        }
    }
    private void DrawDemoEnd(GUIStyle small)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.82f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;

        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 56, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = new Color(1f, 0.6f, 0.25f);
        GUIStyle body = new GUIStyle(small) { fontSize = 22, wordWrap = true };
        GUIStyle dim = new GUIStyle(small) { fontSize = 18 };
        dim.normal.textColor = new Color(1f, 1f, 1f, 0.6f);

        float y = Screen.height * 0.22f;
        float w = Mathf.Min(760f, Screen.width - 80f), x = (Screen.width - w) * 0.5f;
        GUI.Label(new Rect(0, y, Screen.width, 70), "TEMİR HAN YENİLDİ", title);
        GUI.Label(new Rect(x, y + 90, w, 90), "Demo burada bitiyor. Tamu'nun derin katları ve Erklig Han tam sürümde seni bekliyor.", body);
        GUI.Label(new Rect(0, y + 190, Screen.width, 30), $"Bu koşuda kazanılan kut: {Run.KutEarned}", small);
        GUI.Label(new Rect(0, y + 240, Screen.width, 30), demoFollowText, small);
        GUI.Label(new Rect(0, y + 300, Screen.width, 30), "Oynadığın için teşekkürler!", body);
        if (victoryTimer <= 0f) GUI.Label(new Rect(0, Screen.height - 90, Screen.width, 30), "[E] Oba'ya dön", dim);
    }
}
