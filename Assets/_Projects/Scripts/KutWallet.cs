using UnityEngine;

// Player prefab'ının köküne takılır. Düşman öldükçe ve oda temizlendikçe kut kazandırır,
// sağ üstte toplam kutu gösterir. Kut ölünce KAYBOLMAZ: Oba'daki Kut Sunağı'nda harcanır.
public class KutWallet : MonoBehaviour
{
    [SerializeField] private int perKill = 1;
    [SerializeField] private int perRoomClear = 5;
    [SerializeField] private int perBoss = 25;

    private int lastGain;
    private float gainTimer;   // "+5" yazısının ekranda kalma süresi

    private void OnEnable()
    {
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.RoomCleared += OnRoomCleared;
    }

    private void OnDisable()
    {
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.RoomCleared -= OnRoomCleared;
        SaveSystem.Save();   // Sahne değişirken (ölüm, kapı, menü) son kazancı diske yaz
    }

    private void OnEnemyKilled(EnemyBase enemy, Vector3 at)
    {
        Add(enemy is BossGuardian ? perBoss : perKill);
    }

    private void OnRoomCleared()
    {
        Add(perRoomClear);
        SaveSystem.Save();
    }

    private void Add(int amount)
    {
        SaveSystem.Data.kut += amount;
        Run.KutEarned += amount;
        // Arka arkaya kazançları topla: "+1 +1 +1" yerine "+3"
        lastGain = gainTimer > 0f ? lastGain + amount : amount;
        gainTimer = 1.5f;
    }

    private void Update()
    {
        gainTimer -= Time.unscaledDeltaTime;
    }

    private void OnGUI()
    {
        if (PauseMenu.IsPaused) return;

        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperRight };
        style.normal.textColor = new Color(0.95f, 0.8f, 0.35f);
        GUI.Label(new Rect(Screen.width - 260, 12, 240, 30), $"Kut: {SaveSystem.Data.kut}", style);

        if (gainTimer > 0f)
        {
            GUIStyle gain = new GUIStyle(style) { fontSize = 18 };
            Color c = gain.normal.textColor;
            c.a = Mathf.Clamp01(gainTimer);   // Son saniyede solarak kaybolsun
            gain.normal.textColor = c;
            GUI.Label(new Rect(Screen.width - 260, 40, 240, 26), $"+{lastGain}", gain);
        }
    }
}
