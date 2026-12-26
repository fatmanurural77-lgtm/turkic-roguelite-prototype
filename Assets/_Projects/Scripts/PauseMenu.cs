using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Player prefab'ının köküne takılır (böylece her sahnede vardır).
// Esc: oyunu durdur / devam et. Kontroller, fare hassasiyeti, koşuyu bırakma ve oyundan çıkış.
public class PauseMenu : MonoBehaviour
{
    // Diğer script'ler girdi okumadan önce buna bakar: "menü açık mı?"
    public static bool IsPaused { get; private set; }

    [SerializeField] private float minSensitivity = 0.02f;
    [SerializeField] private float maxSensitivity = 0.4f;

    private float timeScaleBeforePause = 1f;
    private PlayerLook look;

    private void Awake()
    {
        IsPaused = false;   // Sahne yeniden yüklendiğinde eski durum kalmasın (static!)
    }

    private void OnDestroy()
    {
        if (IsPaused) Resume();   // Menü açıkken sahne değişirse zamanı ve imleci geri ver
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    private void Pause()
    {
        IsPaused = true;
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;                       // Oyun dünyası durur (deltaTime = 0)
        Cursor.lockState = CursorLockMode.None;    // Fareyle menüye tıklanabilsin
        Cursor.visible = true;
        look = FindFirstObjectByType<PlayerLook>();
    }

    private void Resume()
    {
        IsPaused = false;
        // Durdurulmadan önce hit stop (0) varsa normal hıza dön; ölüm ağır çekimi (0.25) ise koru
        Time.timeScale = timeScaleBeforePause > 0f ? timeScaleBeforePause : 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        PlayerPrefs.Save();                        // Hassasiyet ayarını diske yaz
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Editörde Play modunu kapat
#else
        Application.Quit();                                  // Build'de oyunu kapat
#endif
    }

    private void OnGUI()
    {
        if (!IsPaused) return;
        GUI.depth = -100;   // Diğer arayüzlerin ÜSTÜNDE çizilsin (küçük derinlik = önde)

        // Ekranı karart
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;

        const float w = 460f, h = 790f;
        GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h), GUI.skin.box);

        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 34, alignment = TextAnchor.MiddleCenter };
        GUIStyle head  = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 18, fontStyle = FontStyle.Bold };
        GUIStyle body  = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        GUIStyle btn   = new GUIStyle(GUI.skin.button) { font = GameFonts.Heading, fontSize = 18, fixedHeight = 40 };

        GUILayout.Space(10);
        GUILayout.Label("DURAKLATILDI", title);
        GUILayout.Space(12);

        // --- Kontroller ---
        GUILayout.Label("Kontroller", head);
        GUILayout.Label("W A S D — Hareket          Fare — Bakış", body);
        GUILayout.Label("Space — Zıpla          Shift (dokun) — Dash", body);
        GUILayout.Label("Shift (basılı, ileri) — Koş", body);
        GUILayout.Label("Yay: Sol tık basılı tut — ger, bırak — at", body);
        GUILayout.Label("Mızrak: Sol tık — dürt (3'lü kombo)", body);
        GUILayout.Label("Mızrak: Sağ tık basılı/bırak — fırlat, tekrar — geri çağır", body);
        GUILayout.Label("1 / 2 / 3 — Güç kartı seç          E — Etkileşim", body);
        GUILayout.Space(14);

        // --- Fare hassasiyeti ---
        if (look != null)
        {
            GUILayout.Label($"Fare hassasiyeti: {look.Sensitivity:F2}", head);
            float s = GUILayout.HorizontalSlider(look.Sensitivity, minSensitivity, maxSensitivity);
            if (!Mathf.Approximately(s, look.Sensitivity))
            {
                look.Sensitivity = s;
                PlayerPrefs.SetFloat(PlayerLook.SensitivityKey, s);
            }
            GUILayout.Space(10);
        }

        GUILayout.Label($"Ses: %{Mathf.RoundToInt(GameAudio.Volume * 100)}", head);
        float v = GUILayout.HorizontalSlider(GameAudio.Volume, 0f, 1f);
        if (!Mathf.Approximately(v, GameAudio.Volume)) GameAudio.Volume = v;
        GUILayout.Space(6);
        GUILayout.Label($"Müzik: %{Mathf.RoundToInt(MusicPlayer.Volume * 100)}", head);
        float mv = GUILayout.HorizontalSlider(MusicPlayer.Volume, 0f, 1f);
        if (!Mathf.Approximately(mv, MusicPlayer.Volume)) MusicPlayer.Volume = mv;
        GUILayout.Space(18);
        GUILayout.Space(10);
        EkranAyarlari.Draw(head, btn);

        // --- Butonlar ---
        if (GUILayout.Button("Devam et  (Esc)", btn)) Resume();

        bool inTamu = Run.IsActive && SceneManager.GetActiveScene().name != SceneFlow.Oba;
        if (inTamu && GUILayout.Button("Koşuyu bırak (Oba'ya dön)", btn))
        {
            Resume();
            Run.Defeat();
        }

        // Ana menüye dönüş sadece Oba'dayken: Tamu'daysan önce koşuyu bırakmalısın
        if (!inTamu && GUILayout.Button("Ana menüye dön", btn))
        {
            Resume();
            SceneFlow.GoToMainMenu();
        }

        if (GUILayout.Button("Oyundan çık", btn)) QuitGame();

        GUILayout.EndArea();
    }
}
