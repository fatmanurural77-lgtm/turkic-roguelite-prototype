using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Player prefab'ının köküne takılır (her sahnede vardır). Hikâye sahnelerini seçer ve
// ekranın altında altyazı gibi gösterir: Oba'ya varışta, ölüp dönünce, kazanıp dönünce
// ve Tamu'da ölüm anında (Erlik). Satır yazıldıktan sonra oyuncu [F]'ye basana kadar ekranda kalır:
// herkes kendi hızında okusun. (Çok uzun beklenirse yine de kendiliğinden geçer, takılı kalmasın.)
public class NarrativeDirector : MonoBehaviour
{
    [SerializeField] private StoryDatabase database;
    [SerializeField] private float startDelay = 0.8f;      // Sahne açılınca biraz bekle
    // Not: alan adları değişti (eski "charsPerSecond / extraReadTime" prefab'da hızlı değerlerle kayıtlıydı).
    // Yeni ad = prefab bu değerleri sıfırdan, buradaki varsayılanlarla alır.
    [SerializeField] private float typeSpeed = 30f;            // Daktilo hızı (harf/sn)
    [SerializeField] private float autoAdvanceAfter = 25f;     // [F]'ye hiç basılmazsa bu kadar sn sonra geç

    private readonly Queue<StoryDatabase.Line> queue = new Queue<StoryDatabase.Line>();
    private StoryDatabase.Line current;
    private string pendingSeenId;   // Sahne SONUNA KADAR oynayınca "görüldü" sayılır (yarıda kesilirse tekrar oynar)
    private float revealed;     // Kaç harf göründü (daktilo efekti)
    private float lineTimer;

    // Her konuşanın kısa "sesi": replik başında bir kez çalar (Hades / Darkest Dungeon tarzı).
    // SoundBank'teki id'ler; listede olmayan (ör. Ayaru) sessiz kalır.
    private static readonly Dictionary<string, string> SpeakerVoices = new Dictionary<string, string>
    {
        { "Akbaş Kam",  "voice_kam" },
        { "Temirçi Bolat", "voice_bolat" },
        { "Ulukay",     "voice_ulukay" },
        { "Kutlu",      "voice_kutlu" },
        { "Tolun",      "voice_tolun" },
        { "Erklig Han",  "voice_erlik" },
    };

    public static void PlayVoice(string speaker)
    {
        if (speaker != null && SpeakerVoices.TryGetValue(speaker, out string id)) GameAudio.Play(id);
    }

    private static readonly Dictionary<string, Color> SpeakerColors = new Dictionary<string, Color>
    {
        { "Akbaş Kam",  new Color(0.85f, 0.75f, 0.55f) },
        { "Tolun",      new Color(0.55f, 0.8f, 1f) },
        { "Erklig Han",  new Color(0.9f, 0.2f, 0.2f) },
        { "Ulukay",     new Color(0.6f, 0.9f, 0.5f) },
        { "Kutlu",      new Color(1f, 0.85f, 0.4f) },
        { "Temirçi Bolat", new Color(1f, 0.55f, 0.25f) },
        { "Bars",       new Color(0.72f, 0.82f, 0.88f) },
        { "Ezgi",       new Color(1f, 0.72f, 0.85f) },
    };

    private static readonly Dictionary<string, string> SpeakerPortraits = new Dictionary<string, string>
    {
        { "Akbaş Kam",  "AkbasKam" },
        { "Temirçi Bolat", "BolatUsta" },
        { "Ulukay",     "Ulukay" },
        { "Kutlu",      "Kutlu" },
        { "Ezgi",       "Ezgi" },
        { "Bars",       "Bars" },
    };

    private readonly Dictionary<string, Texture2D> portraitCache = new Dictionary<string, Texture2D>();

    private Texture2D PortraitFor(string speaker)
    {
        if (speaker == null || !SpeakerPortraits.TryGetValue(speaker, out string file)) return null;
        if (!portraitCache.TryGetValue(file, out Texture2D tex))
        {
            tex = Resources.Load<Texture2D>("Portreler/" + file);
            portraitCache[file] = tex;
        }
        return tex;
    }

    private void OnEnable()  { GameEvents.PlayerDied += OnPlayerDied; }
    private void OnDisable() { GameEvents.PlayerDied -= OnPlayerDied; }

    private void Start()
    {
        if (database != null && SceneManager.GetActiveScene().name == SceneFlow.Oba)
            StartCoroutine(PlayObaArrival());
    }

    private IEnumerator PlayObaArrival()
    {
        StoryDatabase.SessionHeard.Clear();
        yield return new WaitForSecondsRealtime(startDelay);   // timeScale'den bağımsız bekle

        SaveData d = SaveSystem.Data;
        StoryDatabase.Trigger t = d.lastRunResult switch
        {
            RunResult.Death   => StoryDatabase.Trigger.ReturnAfterDeath,
            RunResult.Victory => StoryDatabase.Trigger.ReturnAfterVictory,
            _                 => StoryDatabase.Trigger.ArriveOba
        };
        Play(t, d.deaths, d.victories, d.totalRuns);

        d.lastRunResult = RunResult.None;   // Bu dönüşün hikâyesi anlatıldı
        SaveSystem.Save();
    }

    private void OnPlayerDied()
    {
        if (database == null) return;
        SaveData d = SaveSystem.Data;
        // Ölüm sayısı henüz kayda işlenmedi (Oba'ya dönerken işlenecek): bu ölümü de say
        Play(StoryDatabase.Trigger.OnDeath, d.deaths + 1, d.victories, d.totalRuns + 1);
    }

    // --- NPC'ler (NpcTalk) bunları kullanır ---
    public bool IsPlaying => current != null;

    public bool HasNewTalk(string npc)
    {
        if (database == null) return false;
        SaveData d = SaveSystem.Data;
        return database.HasNew(npc, d.deaths, d.victories, d.totalRuns);
    }

    public bool Talk(string npc)
    {
        if (database == null || IsPlaying) return false;
        SaveData d = SaveSystem.Data;
        return Play(StoryDatabase.Trigger.Talk, d.deaths, d.victories, d.totalRuns, npc);
    }

    private bool Play(StoryDatabase.Trigger trigger, int deaths, int victories, int runs, string npc = null)
    {
        StoryDatabase.Beat beat = database.Pick(trigger, deaths, victories, runs, npc);
        if (beat == null) return false;
        pendingSeenId = beat.playOnce ? beat.id : null;
        if (!string.IsNullOrEmpty(beat.deathCause)) StoryDatabase.SessionHeard.Add(beat.id);

        queue.Clear();
        foreach (StoryDatabase.Line l in beat.lines) queue.Enqueue(l);
        NextLine();
        return true;
    }

    public bool PlayLines(List<StoryDatabase.Line> lines)
    {
        if (IsPlaying || lines == null || lines.Count == 0) return false;
        pendingSeenId = null;
        queue.Clear();
        foreach (StoryDatabase.Line l in lines) queue.Enqueue(l);
        NextLine();
        return true;
    }

    private void NextLine()
    {
        if (queue.Count == 0)
        {
            current = null;
            if (pendingSeenId != null) { SaveSystem.MarkSeen(pendingSeenId); pendingSeenId = null; }
            return;
        }
        current = queue.Dequeue();
        PlayVoice(current.speaker);
        revealed = 0f;
        lineTimer = current.text.Length / 15f + autoAdvanceAfter;
    }

    private void Update()
    {
        if (current == null || PauseMenu.IsPaused) return;

        float dt = Time.unscaledDeltaTime;   // Ölüm ağır çekiminde de normal hızda akar
        revealed += typeSpeed * dt;
        lineTimer -= dt;

        

        if (lineTimer <= 0f) NextLine();
    }

    private void OnGUI()
    {
        if (current == null || PauseMenu.IsPaused) return;

        float w = Mathf.Min(900f, Screen.width - 80f), h = 104f;
        Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 70f, w, h);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;

        Texture2D portrait = PortraitFor(current.speaker);
        float pad = 0f;
        if (portrait != null)
        {
            float size = 150f;
            GUI.DrawTexture(new Rect(box.x + 6, box.yMax - size, size, size), portrait, ScaleMode.ScaleToFit, true);
            pad = size;
        }

        Color speakerColor = SpeakerColors.TryGetValue(current.speaker, out Color c) ? c : Color.white;
        GUIStyle name = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 19, fontStyle = FontStyle.Bold };
        name.normal.textColor = speakerColor;
        GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };

        int count = Mathf.Min(current.text.Length, Mathf.FloorToInt(revealed));
        GUI.Label(new Rect(box.x + 16 + pad, box.y + 8, w - 32 - pad, 26), current.speaker, name);
        GUI.Label(new Rect(box.x + 16 + pad, box.y + 36, w - 32 - pad, h - 44), current.text.Substring(0, count), text);
        // Satır bitince "devam" ipucu yanıp söner: oyuncu sıranın kendisinde olduğunu anlasın
    }

    // Test için: Inspector'da component'in ⋮ menüsünden çalıştır
    [ContextMenu("Kayıt dosyasını sıfırla (hikâyeyi baştan göster)")]
    private void ResetSave()
    {
        SaveSystem.ResetAll();
    }
}
