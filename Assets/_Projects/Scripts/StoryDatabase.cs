using System;
using System.Collections.Generic;
using UnityEngine;

// Hikâye sahnelerinin (beat) veritabanı. Project > Create > Roguelite > Story Database
// Her sahne: ne zaman tetiklenir (trigger), hangi koşulda (ölüm/zafer sayısı), önceliği ve satırları.
// Oyun, koşulu sağlanan EN YÜKSEK öncelikli sahneyi seçer; eşitlerse rastgele.
[CreateAssetMenu(menuName = "Roguelite/Story Database", fileName = "StoryDatabase")]
public class StoryDatabase : ScriptableObject
{
    public enum Trigger
    {
        ArriveOba,          // Oyunu açıp Oba'ya ilk geliş (koşu bitmeden)
        ReturnAfterDeath,   // Ölüp Oba'ya dönüş
        ReturnAfterVictory, // Kazanıp Oba'ya dönüş
        OnDeath             // Tamu'da ölüm anı (Erlik konuşur)
    }

    [Serializable]
    public class Line
    {
        public string speaker;
        [TextArea(2, 4)] public string text;
    }

    [Serializable]
    public class Beat
    {
        public string id;                 // Benzersiz ad: "bir kez oynat" kaydı bununla tutulur
        public Trigger trigger;
        public int priority;              // Yüksek olan önce gelir (özel anlar 100, sıradan 1)
        public bool playOnce = true;
        [Tooltip("-1 = koşul yok")] public int minDeaths = -1;
        [Tooltip("-1 = koşul yok")] public int maxDeaths = -1;
        [Tooltip("-1 = koşul yok")] public int minVictories = -1;
        [Tooltip("-1 = koşul yok")] public int maxVictories = -1;
        [Tooltip("-1 = koşul yok")] public int maxRuns = -1;
        public List<Line> lines = new List<Line>();

        // Koşulları zincirle ekle: Make(...).When(minDeaths: 1, maxDeaths: 1)
        public Beat When(int minDeaths = -1, int maxDeaths = -1, int minVictories = -1,
                         int maxVictories = -1, int maxRuns = -1)
        {
            this.minDeaths = minDeaths; this.maxDeaths = maxDeaths;
            this.minVictories = minVictories; this.maxVictories = maxVictories;
            this.maxRuns = maxRuns;
            return this;   // Kendini döndür ki zincir devam edebilsin (C++'ta return *this)
        }

        public bool Matches(Trigger t, int deaths, int victories, int runs)
        {
            if (trigger != t) return false;
            if (playOnce && SaveSystem.HasSeen(id)) return false;
            if (minDeaths >= 0 && deaths < minDeaths) return false;
            if (maxDeaths >= 0 && deaths > maxDeaths) return false;
            if (minVictories >= 0 && victories < minVictories) return false;
            if (maxVictories >= 0 && victories > maxVictories) return false;
            if (maxRuns >= 0 && runs > maxRuns) return false;
            return lines.Count > 0;
        }
    }

    public List<Beat> beats = new List<Beat>();

    public Beat Pick(Trigger trigger, int deaths, int victories, int runs)
    {
        List<Beat> best = new List<Beat>();
        int bestPriority = int.MinValue;
        foreach (Beat b in beats)
        {
            if (b == null || !b.Matches(trigger, deaths, victories, runs)) continue;
            if (b.priority > bestPriority) { bestPriority = b.priority; best.Clear(); }
            if (b.priority == bestPriority) best.Add(b);
        }
        return best.Count == 0 ? null : best[UnityEngine.Random.Range(0, best.Count)];
    }

    // ------------------------------------------------------------------------
    // Başlangıç içeriği. Inspector'da bu component'in ⋮ menüsünden çalıştırılır.
    // Satırların bir kısmı World Bible'daki örnek diyaloglardan, bir kısmı aynı tonda yeni.
    [ContextMenu("Varsayılan satırları yükle")]
    private void LoadDefaults()
    {
        beats = new List<Beat>
        {
            // --- Oyunun ilk açılışı ---
            Make("intro", Trigger.ArriveOba, 100, true,
                ("Akbaş Kam", "Ayaru'nun davulu hâlâ çalıyor, avcı. Kut'u burada değil. Tamu'da, Erlik'in elinde."),
                ("Tolun", "O zaman ben inerim."),
                ("Akbaş Kam", "Bedeniyle Tamu'ya inen olmadı. Töreye aykırı bu."),
                ("Akbaş Kam", "...Ama kapıyı açacağım. Silahını seç, sonra taş halkaya git.")).When(maxRuns: 0),

            // --- İlk ölümden dönüş ---
            Make("first_death_return", Trigger.ReturnAfterDeath, 100, true,
                ("Akbaş Kam", "Ateşten çıkan ilk adam sen değilsin. Ama çıplak çıkan ilk adam olabilirsin."),
                ("Tolun", "Davul. Davul beni geri getirdi."),
                ("Akbaş Kam", "Ayaru'nun davulu. Gitmeden önce kut'unun bir ucunu buna bağlamış. Kendisi dönemedi... ama sen aynı kandansın."),
                ("Tolun", "O zaman çalmaya devam et."),
                ("Akbaş Kam", "Ellerim yaşlı, avcı. Sen ne kadar çabuk ölürsen, ben o kadar çabuk yorulurum.")).When(minDeaths: 1, maxDeaths: 1),

            // --- Sıradan ölüm dönüşleri (tekrar edebilir, rastgele) ---
            Make("death_ulukay", Trigger.ReturnAfterDeath, 1, false,
                ("Ulukay", "Yine mi? Sana ok atmayı ben öğrettim, kaçmayı değil. Belli oluyor.")),
            Make("death_kam_drum", Trigger.ReturnAfterDeath, 1, false,
                ("Akbaş Kam", "Davul çatladı mı diye bakıyorum, avcı. Şimdilik dayanıyor. Şimdilik.")),
            Make("death_kutlu", Trigger.ReturnAfterDeath, 1, false,
                ("Kutlu", "Tolun abi! Tamu'da ne vardı? Erlik'i gördün mü? Büyük müydü?"),
                ("Tolun", "Büyüktü, Kutlu.")),

            // --- Temir Han'ı ilk yenişten dönüş ---
            Make("first_victory_return", Trigger.ReturnAfterVictory, 100, true,
                ("Bolat Usta", "(Temir Han'ın adını duyunca uzun bir sessizlik.) O demirciyi tanıyorum."),
                ("Tolun", "Nasıl?"),
                ("Bolat Usta", "Bir kere öldüm, Tolun. Gençken. Üç gün. Kimse sormadı nereye gittiğimi."),
                ("Bolat Usta", "Yarın gel. Yayını da getir.")).When(minVictories: 1, maxVictories: 1),
            Make("victory_kam", Trigger.ReturnAfterVictory, 1, false,
                ("Akbaş Kam", "Canlı döndün. Davul bile şaşırdı.")),

            // --- Tamu'da ölüm anı: Erlik konuşur (tek satır, ekran kararmadan) ---
            Make("erlik_first", Trigger.OnDeath, 100, true,
                ("Erlik Han", "Bedeniyle gelen bir canlı. Ne zamandır görmemiştim bunu. Ne arıyorsun burada, Ayaru'nun kardeşi?")).When(minDeaths: 1, maxDeaths: 1),
            Make("erlik_ten", Trigger.OnDeath, 100, true,
                ("Erlik Han", "On. Ben saymayı bırakmam, avcı. Benim işim saymaktır.")).When(minDeaths: 10, maxDeaths: 10),
            Make("erlik_shadow", Trigger.OnDeath, 1, false,
                ("Erlik Han", "Yine mi sen, gölge?")),
            Make("erlik_patient", Trigger.OnDeath, 1, false,
                ("Erlik Han", "Tamu sabırlıdır, avcı. Ben daha da sabırlıyım.")),
            Make("erlik_sister", Trigger.OnDeath, 1, false,
                ("Erlik Han", "Kardeşin seni bekliyor mu sanıyorsun?")),
        };

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);   // Unity'ye "bu asset değişti, kaydet" de
#endif
        Debug.Log($"StoryDatabase: {beats.Count} sahne yüklendi.");
    }

    // Kod içinde sahne tanımlamayı kısaltan yardımcı. "params" = istediğin kadar satır ver.
    private static Beat Make(string id, Trigger t, int priority, bool once,
                             params (string speaker, string text)[] lines)
    {
        Beat b = new Beat { id = id, trigger = t, priority = priority, playOnce = once };
        foreach (var (speaker, text) in lines)   // Tuple'ı parçalara ayır (C++17 structured binding gibi)
            b.lines.Add(new Line { speaker = speaker, text = text });
        return b;
    }
}
