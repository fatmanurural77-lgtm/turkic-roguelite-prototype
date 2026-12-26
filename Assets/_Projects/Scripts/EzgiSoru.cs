using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EzgiSoru : MonoBehaviour
{
    private const string AskedKey = "ezgi_soru";
    private const string ForgetHintKey = "ezgi_soru_unut";

    private struct Cevap
    {
        public string etiket;
        public string tolun;
        public string ezgi;
        public string sayac;
    }

    private static readonly Cevap[] Cevaplar =
    {
        new Cevap { etiket = "Korkunç", sayac = "ezgi_kita_korkunc",
                    tolun = "Bir körmös yüzüme eğildi. Nefesi sıcaktı.",
                    ezgi = "...Bunu ıra koymuyorum." },
        new Cevap { etiket = "Güzel", sayac = "ezgi_kita_guzel",
                    tolun = "Lavın üstünde kül uçuşuyordu. Kar gibi.",
                    ezgi = "Kar gibi... Bu kıta Oba'ya yakışır." },
        new Cevap { etiket = "Bilmiyorum", sayac = "ezgi_kita_unut",
                    tolun = "Son anım aklımda kalmıyor. Hiç kalmıyor.",
                    ezgi = "(Durur.) Herkes son anını unutur mu? Geçen kışı da mı unuttun?" },
    };

    private NarrativeDirector director;
    private bool open;

    public bool IsOpen => open;

    private void Start()
    {
        director = FindFirstObjectByType<NarrativeDirector>();
    }

    public bool TryOpen()
    {
        if (open || director == null || director.IsPlaying) return false;
        SaveData d = SaveSystem.Data;
        if (d.deaths <= 0 || string.IsNullOrEmpty(d.lastDeathCause)) return false;
        if (SaveSystem.GetUpgradeLevel(AskedKey) >= d.deaths) return false;
        open = true;
        NarrativeDirector.PlayVoice("Ezgi");
        return true;
    }

    private void Update()
    {
        if (!open || PauseMenu.IsPaused || Keyboard.current == null) return;
        Keyboard kb = Keyboard.current;
        if (kb.digit1Key.wasPressedThisFrame) Sec(0);
        else if (kb.digit2Key.wasPressedThisFrame) Sec(1);
        else if (kb.digit3Key.wasPressedThisFrame) Sec(2);
    }

    private void Sec(int i)
    {
        open = false;
        Cevap c = Cevaplar[i];
        SaveSystem.SetUpgradeLevel(AskedKey, SaveSystem.Data.deaths);
        SaveSystem.SetUpgradeLevel(c.sayac, SaveSystem.GetUpgradeLevel(c.sayac) + 1);

        string reply = c.ezgi;
        if (i == 2)
        {
            if (SaveSystem.HasSeen(ForgetHintKey)) reply = "Unutmak da bir kıta olur, Tolun. Ama kısa bir kıta.";
            else SaveSystem.MarkSeen(ForgetHintKey);
        }
        SaveSystem.Save();

        director.PlayLines(new List<StoryDatabase.Line>
        {
            new StoryDatabase.Line { speaker = "Tolun", text = c.tolun },
            new StoryDatabase.Line { speaker = "Ezgi", text = reply },
        });
    }

    private void OnGUI()
    {
        if (!open || PauseMenu.IsPaused) return;

        float w = Mathf.Min(900f, Screen.width - 80f), h = 150f;
        Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 70f, w, h);
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;

        GUIStyle name = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 19, fontStyle = FontStyle.Bold };
        name.normal.textColor = new Color(1f, 0.72f, 0.85f);
        GUIStyle text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        GUIStyle option = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, richText = true };
        option.normal.textColor = new Color(0.95f, 0.88f, 0.7f);

        GUI.Label(new Rect(box.x + 16, box.y + 8, w - 32, 26), "Ezgi", name);
        GUI.Label(new Rect(box.x + 16, box.y + 34, w - 32, 26), "Bu sefer ne gördün?", text);
        float colW = (w - 32) / 3f;
        for (int i = 0; i < Cevaplar.Length; i++)
            GUI.Label(new Rect(box.x + 16 + i * colW, box.y + 72, colW - 10, 70),
                      $"[{i + 1}] {Cevaplar[i].etiket}\n<size=14>{Cevaplar[i].tolun}</size>", option);
    }
}
