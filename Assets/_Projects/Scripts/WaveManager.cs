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
    public enum WaveState { Intermission, Spawning, Fighting, ChoosingBuff, RoomCleared, Victory, Boss }

    [Header("Referanslar")]
    [SerializeField] private EnemyBase enemyPrefab;        // Yakın dövüşçü (kovalayan)
    [SerializeField] private EnemyBase archerPrefab;       // Uzaktan saldıran (boş bırakılabilir)

    [Header("Düşman Karışımı")]
    [SerializeField] private int archerFromRoom = 1;       // Okçular kaçıncı odadan itibaren çıksın (0 = ilk oda)
    [SerializeField, Range(0f, 1f)] private float archerChance = 0.35f;
    [SerializeField] private EnemyBase chargerPrefab;      // Hücumcu (boş bırakılabilir)
    [SerializeField] private int chargerFromRoom = 1;
    [SerializeField, Range(0f, 1f)] private float chargerChance = 0.25f;
    [SerializeField] private Transform spawnPointsRoot;   // Child'ları doğma noktaları
    [SerializeField] private GameObject exitDoor;         // Oda temizlenince açılan kapı (PortalTrigger: NextRoom)

    [Header("Oda")]
    [SerializeField] private int wavesPerRoom = 2;        // Normal odada dalga sayısı
    [SerializeField] private int bossRoomWaves = 3;       // Boss odasında (şimdilik zor bir oda)
    [SerializeField] private float victoryReturnDelay = 3f;

    [Header("Boss")]
    [SerializeField] private EnemyBase bossPrefab;        // Boş bırakılırsa boss odası eskisi gibi zor dalgalar olur
    [SerializeField] private Transform bossSpawnPoint;    // Boş bırakılırsa arenanın merkezi
    [SerializeField] private float bossIntroTime = 3f;

    [Header("Zorluk")]
    [SerializeField] private int baseEnemyCount = 3;      // İlk odanın ilk dalgası
    [SerializeField] private int enemiesPerWave = 2;      // Oda içinde her dalgada eklenen
    [SerializeField] private int enemiesPerDepth = 1;     // Her derin odada eklenen (9 odalık koşuya göre)
    [SerializeField] private float baseSpawnInterval = 1.2f;
    [SerializeField] private float minSpawnInterval = 0.3f;
    [SerializeField] private int maxAlive = 12;
    [SerializeField] private float healthPerDepth = 0.15f; // Her derin odada düşman canı +%15 (9. odada ~2.2x)
    [SerializeField] private float speedPerDepth = 0.04f;  // Her derin odada düşman hızı +%4  (9. odada ~1.3x)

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

        // Yeni kata (ya da boss'a) inişte Kam'ın davulu duyulur: biraz can
        if (Run.IsFloorStart && p != null)
        {
            PlayerHealth ph = p.GetComponent<PlayerHealth>();
            if (ph != null) ph.Heal(Mathf.RoundToInt(ph.MaxHealth * floorHealPercent));
            floorBannerUntil = Time.unscaledTime + 4f;
        }

        if (exitDoor != null) exitDoor.SetActive(false);   // Kapı başta kapalı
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
            // --- 4a) ODA TEMİZLENDİ: önce buff seç, sonra kapı açılır ---
            BuffSelection selection = GetComponent<BuffSelection>();
            if (selection != null)
            {
                State = WaveState.ChoosingBuff;
                bool chosen = false;
                selection.Show(() => chosen = true);    // Seçilince lambda bayrağı kaldırır
                while (!chosen) yield return null;      // O ana kadar bekle
            }

            State = WaveState.RoomCleared;
            if (exitDoor != null) exitDoor.SetActive(true);
            else Debug.LogWarning("WaveManager: Exit Door atanmamış, sonraki odaya geçilemez.", this);
            OnRoomCleared?.Invoke();
            GameEvents.RaiseRoomCleared();
            yield break;
        }

        // --- 4b) BOSS ODASI (dalga modu) TEMİZLENDİ ---
        yield return VictorySequence();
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
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas)) pos = hit.position;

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
        victoryTimer = victoryReturnDelay;
        while (victoryTimer > 0f)
        {
            victoryTimer -= Time.unscaledDeltaTime;
            if (!PauseMenu.IsPaused && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) break;
            yield return null;
        }
        Run.Victory();
    }

    private IEnumerator SpawnWithTelegraph()
    {
        if (!TryGetSpawnPosition(out Vector3 pos)) yield break;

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
    //   [0 .. okçu) -> okçu,  [okçu .. okçu+hücumcu) -> hücumcu,  geri kalanı -> yakın dövüşçü
    // Henüz açılmamış türlerin olasılığı 0 sayılır.
    private EnemyBase PickEnemyPrefab(int depth)
    {
        float archerP  = archerPrefab  != null && depth >= archerFromRoom  ? archerChance  : 0f;
        float chargerP = chargerPrefab != null && depth >= chargerFromRoom ? chargerChance : 0f;

        float roll = UnityEngine.Random.value;
        if (roll < archerP) return archerPrefab;
        if (roll < archerP + chargerP) return chargerPrefab;
        return enemyPrefab;
    }

    private bool TryGetSpawnPosition(out Vector3 result)
    {
        result = Vector3.zero;
        if (spawnPointsRoot == null || spawnPointsRoot.childCount == 0) return false;

        for (int attempt = 0; attempt < 10; attempt++)
        {
            Transform sp = spawnPointsRoot.GetChild(UnityEngine.Random.Range(0, spawnPointsRoot.childCount));
            Vector3 candidate = sp.position + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, UnityEngine.Random.Range(-1.5f, 1.5f));

            if (player != null && Vector3.Distance(candidate, player.position) < minSpawnDistance) continue;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }
        return false;
    }

    private void OnGUI()
    {
        GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.UpperCenter };
        GUIStyle big = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter };

        string room = $"{Run.RegionTitle}  ·  {Run.Floor}. KAT  ·  " +
                      (Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1} / {Run.TotalRooms}");
        if (isBossFight)
            GUI.Label(new Rect(0, 15, Screen.width, 30), room, small);
        else
            GUI.Label(new Rect(0, 15, Screen.width, 30),
                      $"{room}   |   DALGA {CurrentWave} / {totalWaves}   |   Kalan: {AliveCount()}", small);

        if (Time.unscaledTime < floorBannerUntil)   // OnGUI frame'de birkaç kez çağrılır: sayaç değil zaman damgası
        {
            GUIStyle floor = new GUIStyle(small) { fontSize = 22 };
            floor.normal.textColor = new Color(0.85f, 0.75f, 0.55f);
            string text = Run.IsBossRoom ? "Kapının ardında demir sesi... Davul sana güç veriyor."
                                         : $"{Run.Floor}. kata indin. Davulun sesi buraya kadar geliyor.";
            GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, 30), text, floor);
        }

        switch (State)
        {
            case WaveState.Intermission:
                string title = CurrentWave == 1
                    ? (Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1}")
                    : $"DALGA {CurrentWave - 1} TEMİZLENDİ!";
                GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 60), title, big);
                string sub = isBossFight
                    ? $"{BossDisplayName} uyanıyor... {Mathf.CeilToInt(intermissionTimer)}"
                    : $"Dalga {CurrentWave}: {Mathf.CeilToInt(intermissionTimer)}";
                GUI.Label(new Rect(0, Screen.height * 0.25f + 55, Screen.width, 60), sub, big);
                break;

            case WaveState.ChoosingBuff:
                GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 60), "ODA TEMİZLENDİ!", big);
                break;

            case WaveState.RoomCleared:
                GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, 60), "ODA TEMİZLENDİ!", big);
                GUI.Label(new Rect(0, Screen.height * 0.22f + 50, Screen.width, 40), "Kapıya git", small);
                break;

            case WaveState.Victory:
                GUIStyle win = new GUIStyle(GUI.skin.label) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 70), "TAMU TEMİZLENDİ!", win);
                GUI.Label(new Rect(0, Screen.height * 0.3f + 65, Screen.width, 40),
                          $"Oba'ya dönülüyor... {Mathf.CeilToInt(victoryTimer)}   [E]", small);
                break;
        }
    }
}
