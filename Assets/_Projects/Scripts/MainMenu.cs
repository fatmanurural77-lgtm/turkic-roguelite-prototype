using System.Collections.Generic;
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
    [SerializeField] private float drumInterval = 1.6f;   // Başlığın "nabız" aralığı (sn)

    private enum Panel { Main, Settings, ConfirmReset }
    private Panel panel = Panel.Main;

    // Kor parçacıkları: ekran oranında (0..1) konum, hız, boyut
    private Vector2[] emberPos;
    private float[] emberSpeed, emberSize, emberPhase;

    // Yumuşak ışık lekesi (ortası parlak, kenarı saydam): alttaki ateş parıltısı, başlık hâlesi, buton bandı
    private Texture2D glowTex;

    // Her butonun "üstünde mi" değeri 0..1 arası yumuşakça değişir (anında değil, süzülerek parlasın)
    private readonly Dictionary<string, float> hover = new Dictionary<string, float>();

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

        glowTex = MakeGlowTexture(128);
    }

    private void OnDestroy()
    {
        if (glowTex != null) Destroy(glowTex);
    }

    // Radyal gradyan doku: C++/SFML'de bir sf::Image'ı piksel piksel doldurup sf::Texture yapmak gibi
    private static Texture2D MakeGlowTexture(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Vector2 c = new Vector2(size - 1, size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));   // Karesi: kenara doğru daha yumuşak sönsün
            }
        t.Apply();
        return t;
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
        if (kb == null || IntroCutscene.IsPlaying) return;
        if (panel == Panel.Main && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) StartGame();
        if (panel != Panel.Main && kb.escapeKey.wasPressedThisFrame) panel = Panel.Main;
    }

    private void StartGame()
    {
        if (IntroCutscene.IsPlaying) return;
        PlayerPrefs.Save();
        if (IntroCutscene.ShouldPlay)
        {
            // İlk kez: önce açılış sineması, bitince Oba
            Cursor.visible = false;
            IntroCutscene.Begin(SceneFlow.GoToOba);
        }
        else SceneFlow.GoToOba();
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Davul vuruşu gibi bir nabız: vuruş anında 1'e fırlar, sonra hızla söner (0..1)
    private float DrumPulse()
    {
        float t = (Time.unscaledTime % drumInterval) / drumInterval;
        return Mathf.Exp(-t * 6f);
    }

    private void OnGUI()
    {
        if (IntroCutscene.IsPlaying) return;   // Sinema oynarken menü çizilmesin, tıklanmasın
        Texture2D tex = Texture2D.whiteTexture;
        Color old = GUI.color;
        float sw = Screen.width, sh = Screen.height;
        float pulse = DrumPulse();

        // --- Arka plan: koyu kızıl, aşağısı daha sıcak (yer altı ateşi) ---
        const int bands = 24;
        for (int b = 0; b < bands; b++)
        {
            float t = b / (float)(bands - 1);
            GUI.color = Color.Lerp(new Color(0.03f, 0.01f, 0.01f), new Color(0.22f, 0.05f, 0.02f), t * t);
            GUI.DrawTexture(new Rect(0, sh * b / (float)bands, sw, sh / (float)bands + 1), tex);
        }

        // --- Alttan yükselen ateş parıltısı (davulla hafifçe nefes alır) ---
        GUI.color = new Color(1f, 0.35f, 0.08f, 0.22f + 0.06f * pulse);
        GUI.DrawTexture(new Rect(sw * 0.1f, sh * 0.62f, sw * 0.8f, sh * 0.9f), glowTex);

        // --- Korlar ---
        for (int i = 0; i < emberCount; i++)
        {
            float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f + emberPhase[i]);
            GUI.color = new Color(1f, 0.45f + 0.3f * flicker, 0.1f, 0.35f + 0.5f * flicker);
            float s = emberSize[i];
            GUI.DrawTexture(new Rect(emberPos[i].x * sw, emberPos[i].y * sh, s, s), tex);
        }

        // --- Kenar karartması (vinyet): gözü ortaya toplar ---
        float vw = sw * 0.18f;
        for (int i = 0; i < 8; i++)
        {
            float k = 1f - i / 8f;
            GUI.color = new Color(0f, 0f, 0f, 0.07f);
            GUI.DrawTexture(new Rect(0, 0, vw * k, sh), tex);
            GUI.DrawTexture(new Rect(sw - vw * k, 0, vw * k, sh), tex);
        }
        GUI.color = old;

        // --- Başlık bloğu ---
        float titleY = sh * 0.2f;

        // Başlığın arkasındaki hâle (davulla atar)
        GUI.color = new Color(1f, 0.4f, 0.1f, 0.10f + 0.12f * pulse);
        GUI.DrawTexture(new Rect(sw * 0.5f - 360, titleY - 90, 720, 300), glowTex);
        GUI.color = old;

        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 112, alignment = TextAnchor.MiddleCenter };
        Rect titleRect = new Rect(0, titleY, sw, 130);
        // Gölge: başlığın birkaç piksel altında koyu kopya (yazı arka plandan kopsun)
        title.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
        GUI.Label(new Rect(titleRect.x + 3, titleRect.y + 5, titleRect.width, titleRect.height), "TAMU", title);
        title.normal.textColor = Color.Lerp(new Color(0.92f, 0.45f, 0.15f), new Color(1f, 0.7f, 0.35f), pulse * 0.6f);
        GUI.Label(titleRect, "TAMU", title);

        // Süs çizgisi: ── ◆ ──
        float lineY = titleY + 142;
        DrawOrnament(sw * 0.5f, lineY, 150f, new Color(0.85f, 0.5f, 0.2f, 0.7f));

        GUIStyle sub = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
        sub.normal.textColor = new Color(0.85f, 0.75f, 0.6f, 0.9f);
        GUI.Label(new Rect(0, lineY + 14, sw, 30), "Kardeşin Ayarıg yer altında kayboldu. Davul hâlâ çalıyor.", sub);

        // --- İstatistik (oynanmışsa) ---
        SaveData d = SaveSystem.Data;
        float panelY = lineY + 90;
        if (d.totalRuns > 0)
        {
            GUIStyle stats = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 15, alignment = TextAnchor.MiddleCenter };
            stats.normal.textColor = new Color(0.7f, 0.6f, 0.5f);
            GUI.Label(new Rect(0, lineY + 48, sw, 24),
                      $"Koşu {d.totalRuns}   ·   Ölüm {d.deaths}   ·   Zafer {d.victories}   ·   Kut {d.kut}", stats);
            panelY += 20;
        }

        // --- Panel ---
        const float w = 360f;
        float x = (sw - w) * 0.5f;
        GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        label.normal.textColor = new Color(0.9f, 0.85f, 0.75f);

        GUILayout.BeginArea(new Rect(x, panelY, w, sh - panelY - 40));
        switch (panel)
        {
            case Panel.Main:
                bool progress = SaveSystem.HasProgress;
                if (MenuButton(progress ? "Devam et" : "Başla", true)) StartGame();
                if (MenuButton("Ayarlar")) panel = Panel.Settings;
                if (progress && MenuButton("Kaydı sil")) panel = Panel.ConfirmReset;
                if (MenuButton("Çık")) QuitGame();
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
                GUILayout.Space(16);
                EkranAyarlari.Draw(label, GUI.skin.button);
                GUILayout.Space(20);
                if (MenuButton("Geri")) { PlayerPrefs.Save(); panel = Panel.Main; }
                break;

            case Panel.ConfirmReset:
                GUILayout.Label("Bütün ilerleme silinsin mi?\nKut, güçlendirmeler ve hikâye baştan başlar.", label);
                GUILayout.Space(12);
                if (MenuButton("Evet, sil")) { SaveSystem.ResetAll(); panel = Panel.Main; }
                if (MenuButton("Vazgeç")) panel = Panel.Main;
                break;
        }
        GUILayout.EndArea();

        // --- Sürüm ---
        GUIStyle ver = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.LowerRight };
        ver.normal.textColor = new Color(0.5f, 0.45f, 0.4f);
        GUI.Label(new Rect(0, 0, sw - 12, sh - 8), version, ver);
        GUI.color = old;
    }

    // Gri kutu yerine: sadece yazı. Fare gelince yazı közleşir, arkasında sıcak bir bant
    // belirir, iki yanında ◆ çıkar. (C++'taki Dear ImGui butonu gibi: çiz + "tıklandı mı"
    // döndür, hepsi tek fonksiyonda.)
    private bool MenuButton(string text, bool primary = false)
    {
        Rect r = GUILayoutUtility.GetRect(360f, 52f, GUILayout.ExpandWidth(true));
        bool over = r.Contains(Event.current.mousePosition);

        hover.TryGetValue(text, out float h);
        if (Event.current.type == EventType.Repaint)
        {
            h = Mathf.MoveTowards(h, over ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            hover[text] = h;
        }

        Color old = GUI.color;
        Texture2D tex = Texture2D.whiteTexture;

        // Arka bant: ortası dolu, kenarlara doğru sönen ışık + ince üst/alt çizgiler
        if (h > 0.001f)
        {
            GUI.color = new Color(0.55f, 0.12f, 0.03f, 0.55f * h);
            GUI.DrawTexture(new Rect(r.x - 40, r.y - 6, r.width + 80, r.height + 12), glowTex);
            GUI.color = new Color(1f, 0.55f, 0.2f, 0.5f * h);
            float lw = r.width * 0.6f * h;
            GUI.DrawTexture(new Rect(r.center.x - lw * 0.5f, r.y + 2, lw, 1), tex);
            GUI.DrawTexture(new Rect(r.center.x - lw * 0.5f, r.yMax - 3, lw, 1), tex);
        }

        // Yazı
        GUIStyle s = new GUIStyle(GUI.skin.label)
        {
            font = GameFonts.Heading,
            fontSize = primary ? 28 : 24,
            alignment = TextAnchor.MiddleCenter
        };
        Color idle = primary ? new Color(0.95f, 0.78f, 0.55f) : new Color(0.78f, 0.68f, 0.56f);
        Color hot = new Color(1f, 0.62f, 0.25f);
        s.normal.textColor = Color.Lerp(idle, hot, h);
        GUI.color = old;
        GUI.Label(r, text, s);

        // Yandaki ◆ işaretleri: yazının genişliğine göre konumlanır, fare gelince içeri kayar
        if (h > 0.01f)
        {
            float tw = s.CalcSize(new GUIContent(text)).x;
            float gap = 22f + 10f * (1f - h);
            Color dc = new Color(1f, 0.6f, 0.25f, h);
            DrawDiamond(r.center.x - tw * 0.5f - gap, r.center.y, 5f, dc);
            DrawDiamond(r.center.x + tw * 0.5f + gap, r.center.y, 5f, dc);
        }

        GUI.color = old;
        GUILayout.Space(4);

        // Tıklama: görünmez bir buton aynı alanı kaplar
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // 45° döndürülmüş küçük kare = ◆ (fontta bu karakter olmayabilir, o yüzden çiziyoruz)
    private static void DrawDiamond(float cx, float cy, float half, Color c)
    {
        Matrix4x4 m = GUI.matrix;
        Color old = GUI.color;
        GUIUtility.RotateAroundPivot(45f, new Vector2(cx, cy));
        GUI.color = c;
        GUI.DrawTexture(new Rect(cx - half, cy - half, half * 2f, half * 2f), Texture2D.whiteTexture);
        GUI.matrix = m;
        GUI.color = old;
    }

    // ──── ◆ ──── süsü: iki yana sönen ince çizgi + ortada elmas
    private static void DrawOrnament(float cx, float cy, float halfWidth, Color c)
    {
        Color old = GUI.color;
        const int steps = 12;
        float seg = halfWidth / steps;
        for (int i = 0; i < steps; i++)
        {
            GUI.color = new Color(c.r, c.g, c.b, c.a * (1f - i / (float)steps));
            GUI.DrawTexture(new Rect(cx + 12 + seg * i, cy, seg + 1, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 12 - seg * (i + 1), cy, seg + 1, 1), Texture2D.whiteTexture);
        }
        GUI.color = old;
        DrawDiamond(cx, cy + 0.5f, 4f, c);
    }
}
