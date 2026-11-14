using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Her arena sahnesinde bir tane. Bir ODAyı yönetir:
// Ara -> Doğurma -> Savaş  (x dalga sayısı)  -> Oda Temizlendi (kapı açılır)
// Boss odasıysa: -> Zafer -> Oba
public class WaveManager : MonoBehaviour
{
    public enum WaveState { Intermission, Spawning, Fighting, RoomCleared, Victory }

    [Header("Referanslar")]
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private Transform spawnPointsRoot;   // Child'ları doğma noktaları
    [SerializeField] private GameObject exitDoor;         // Oda temizlenince açılan kapı (PortalTrigger: NextRoom)

    [Header("Oda")]
    [SerializeField] private int wavesPerRoom = 2;        // Normal odada dalga sayısı
    [SerializeField] private int bossRoomWaves = 3;       // Boss odasında (şimdilik zor bir oda)
    [SerializeField] private float victoryReturnDelay = 3f;

    [Header("Zorluk")]
    [SerializeField] private int baseEnemyCount = 3;      // İlk odanın ilk dalgası
    [SerializeField] private int enemiesPerWave = 2;      // Oda içinde her dalgada eklenen
    [SerializeField] private int enemiesPerRoom = 2;      // Her derin odada eklenen
    [SerializeField] private float baseSpawnInterval = 1.2f;
    [SerializeField] private float minSpawnInterval = 0.3f;
    [SerializeField] private int maxAlive = 12;
    [SerializeField] private float healthPerRoom = 0.4f;  // Her derin odada düşman canı +%40
    [SerializeField] private float speedPerRoom = 0.12f;  // Her derin odada düşman hızı +%12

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
    private readonly List<Enemy> alive = new List<Enemy>();
    private int pendingSpawns;
    private float intermissionTimer;
    private float victoryTimer;
    private Transform player;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private void Start()
    {
        Run.EnsureActiveForTesting();   // Arena doğrudan Play'lendiyse test koşusu aç

        PlayerMotor p = FindFirstObjectByType<PlayerMotor>();
        if (p != null) player = p.transform;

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
            int count = baseEnemyCount + enemiesPerWave * (CurrentWave - 1) + enemiesPerRoom * depth;
            float interval = Mathf.Max(minSpawnInterval, baseSpawnInterval - 0.1f * (CurrentWave - 1 + depth));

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
            // --- 4a) ODA TEMİZLENDİ: kapıyı aç, gerisi oyuncuda ---
            State = WaveState.RoomCleared;
            if (exitDoor != null) exitDoor.SetActive(true);
            else Debug.LogWarning("WaveManager: Exit Door atanmamış, sonraki odaya geçilemez.", this);
            OnRoomCleared?.Invoke();
            yield break;
        }

        // --- 4b) BOSS TEMİZLENDİ: zafer, sonra Oba ---
        State = WaveState.Victory;
        OnRunCompleted?.Invoke();
        victoryTimer = victoryReturnDelay;
        while (victoryTimer > 0f)
        {
            victoryTimer -= Time.unscaledDeltaTime;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) break;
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

        Enemy e = Instantiate(enemyPrefab, pos + Vector3.up, Quaternion.identity);
        int depth = Run.RoomIndex;
        e.ApplyScaling(1f + healthPerRoom * depth, 1f + speedPerRoom * depth);
        alive.Add(e);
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

        string room = Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1} / {Run.TotalRooms}";
        GUI.Label(new Rect(0, 15, Screen.width, 30),
                  $"{room}   |   DALGA {CurrentWave} / {totalWaves}   |   Kalan: {AliveCount()}", small);

        switch (State)
        {
            case WaveState.Intermission:
                string title = CurrentWave == 1
                    ? (Run.IsBossRoom ? "BOSS ODASI" : $"ODA {Run.RoomIndex + 1}")
                    : $"DALGA {CurrentWave - 1} TEMİZLENDİ!";
                GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 60), title, big);
                GUI.Label(new Rect(0, Screen.height * 0.25f + 55, Screen.width, 60),
                          $"Dalga {CurrentWave}: {Mathf.CeilToInt(intermissionTimer)}", big);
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
