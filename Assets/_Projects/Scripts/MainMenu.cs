using UnityEngine;
using UnityEngine.InputSystem;

// MainMenu sahnesindeki boş bir objeye takılır. Oyunun açılış ekranı:
// başlık, yükselen kor parçacıkları, Başla / Ayarlar / Kaydı Sil / Çık.
// (Şimdilik OnGUI: ileride gerçek UI'ya geçerken bu script'in yerini Canvas alır.)
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string version = "v0.1 prototip";
    [SerializeField] private int emberCount = 70;
    [SerializeField] private float minSensitivity = 0.02f;
    [SerializeField] private float maxSensitivity = 0.4f;
    [SerializeField] private float defaultSensitivity = 0.1f;

    private enum Panel { Main, Settings, ConfirmReset }
    private Panel panel = Panel.Main;

    // Kor parçacıkları: ekran oranında (0..1) konum, hız, boyut
    private Vector2[] emberPos;
    private float[] emberSpeed, emberSize, emberPhase;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;   // Menüde fare serbest
        Cursor.visible = true;

        emberPos = new Vector2[emberCount];
        emberSpeed = new float[emberCount];
        emberSize = new float[emberCount];
        emberPhase = new float[emberCount];
        for (int i = 0; i < emberCount; i++) ResetEmber(i, true);
    }

    private void ResetEmber(int i, bool anywhere)
    {
        emberPos[i] = new Vector2(Random.value, anywhere ? Random.value : 1.05f);
        emberSpeed[i] = Random.Range(0.03f, 0.12f);
        emberSize[i] = Random.Range(2f, 5f);
        emberPhase[i] = Random.Range(0f, 10f);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < emberCount; i++)
        {
            emberPos[i].y -= emberSpeed[i] * dt;   // Yukarı doğru (GUI'de y aşağı artar)
            emberPos[i].x += Mathf.Sin(Time.time + emberPhase[i]) * 0.01f * dt;
            if (emberPos[i].y < -0.05f) ResetEmber(i, false);
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (panel == Panel.Main && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) StartGame();
        if (panel != Panel.Main && kb.escapeKey.wasPressedThisFrame) panel = Panel.Main;
    }

    private void StartGame()
    {
        PlayerPrefs.Save();
        SceneFlow.GoToOba();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnGUI()
    {
        Texture2D tex = Texture2D.whiteTexture;
        Color old = GUI.color;

        // --- Arka plan: koyu kızıl, aşağısı daha sıcak (yer altı ateşi) ---
        const int bands = 24;
        for (int b = 0; b < bands; b++)
        {
            float t = b / (float)(bands - 1);
            GUI.color = Color.Lerp(new Color(0.03f, 0.01f, 0.01f), new Color(0.22f, 0.05f, 0.02f), t * t);
            GUI.DrawTexture(new Rect(0, Screen.height * b / (float)bands, Screen.width, Screen.height / (float)bands + 1), tex);
        }

        // --- Korlar ---
        for (int i = 0; i < emberCount; i++)
        {
            float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f + emberPhase[i]);
            GUI.color = new Color(1f, 0.45f + 0.3f * flicker, 0.1f, 0.35f + 0.5f * flicker);
            float s = emberSize[i];
            GUI.DrawTexture(new Rect(emberPos[i].x * Screen.width, emberPos[i].y * Screen.height, s, s), tex);
        }
        GUI.color = old;

        // --- Başlık ---
        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 104, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = new Color(0.95f, 0.55f, 0.2f);
        GUIStyle sub = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
        sub.normal.textColor = new Color(0.85f, 0.75f, 0.6f);

        GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, 110), "TAMU", title);
        GUI.Label(new Rect(0, Screen.height * 0.12f + 128, Screen.width, 30),
                  "Kardeşin Ayaru yer altında kayboldu. Davul hâlâ çalıyor.", sub);

        // --- İstatistik (oynanmışsa) ---
        SaveData d = SaveSystem.Data;
        if (d.totalRuns > 0)
        {
            GUIStyle stats = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            stats.normal.textColor = new Color(0.7f, 0.65f, 0.6f);
            GUI.Label(new Rect(0, Screen.height * 0.12f + 162, Screen.width, 24),
                      $"Koşu: {d.totalRuns}    Ölüm: {d.deaths}    Zafer: {d.victories}    Kut: {d.kut}", stats);
        }

        // --- Panel ---
        const float w = 340f;
        float x = (Screen.width - w) * 0.5f, y = Screen.height * 0.48f;
        GUIStyle btn = new GUIStyle(GUI.skin.button) { font = GameFonts.Heading, fontSize = 22, fixedHeight = 48 };
        GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        label.normal.textColor = new Color(0.9f, 0.85f, 0.75f);

        GUILayout.BeginArea(new Rect(x, y, w, Screen.height - y - 40));
        switch (panel)
        {
            case Panel.Main:
                if (GUILayout.Button(d.totalRuns > 0 ? "Devam et" : "Başla", btn)) StartGame();
                GUILayout.Space(8);
                if (GUILayout.Button("Ayarlar", btn)) panel = Panel.Settings;
                GUILayout.Space(8);
                if (d.totalRuns > 0 && GUILayout.Button("Kaydı sil", btn)) panel = Panel.ConfirmReset;
                if (d.totalRuns > 0) GUILayout.Space(8);
                if (GUILayout.Button("Çık", btn)) QuitGame();
                break;

            case Panel.Settings:
                float sens = PlayerPrefs.GetFloat(PlayerLook.SensitivityKey, defaultSensitivity);
                GUILayout.Label($"Fare hassasiyeti: {sens:F2}", label);
                float ns = GUILayout.HorizontalSlider(sens, minSensitivity, maxSensitivity);
                if (!Mathf.Approximately(ns, sens)) PlayerPrefs.SetFloat(PlayerLook.SensitivityKey, ns);
                GUILayout.Space(16);
                GUILayout.Label($"Ses: %{Mathf.RoundToInt(GameAudio.Volume * 100)}", label);
                float nv = GUILayout.HorizontalSlider(GameAudio.Volume, 0f, 1f);
                if (!Mathf.Approximately(nv, GameAudio.Volume)) GameAudio.Volume = nv;
                GUILayout.Space(16);
                GUILayout.Label($"Müzik: %{Mathf.RoundToInt(MusicPlayer.Volume * 100)}", label);
                float nm = GUILayout.HorizontalSlider(MusicPlayer.Volume, 0f, 1f);
                if (!Mathf.Approximately(nm, MusicPlayer.Volume)) MusicPlayer.Volume = nm;
                GUILayout.Space(24);
                if (GUILayout.Button("Geri", btn)) { PlayerPrefs.Save(); panel = Panel.Main; }
                break;

            case Panel.ConfirmReset:
                GUILayout.Label("Bütün ilerleme silinsin mi?\nKut, güçlendirmeler ve hikâye baştan başlar.", label);
                GUILayout.Space(12);
                if (GUILayout.Button("Evet, sil", btn)) { SaveSystem.ResetAll(); panel = Panel.Main; }
                GUILayout.Space(8);
                if (GUILayout.Button("Vazgeç", btn)) panel = Panel.Main;
                break;
        }
        GUILayout.EndArea();

        // --- Sürüm ---
        GUIStyle ver = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.LowerRight };
        ver.normal.textColor = new Color(0.5f, 0.45f, 0.4f);
        GUI.Label(new Rect(0, 0, Screen.width - 12, Screen.height - 8), version, ver);
    }
}
