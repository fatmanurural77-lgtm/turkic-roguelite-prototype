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
        OnDeath,            // Tamu'da ölüm anı (Erlik konuşur)
        Talk                // Oba'da bir NPC ile konuşma (hangi NPC olduğu Beat.npc'de). Yeni değerleri hep SONA ekle!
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
        [Tooltip("Sadece Talk için: konuşan NPC'nin adı (NpcTalk'taki adla birebir aynı)")]
        public string npc;
        public int priority;              // Yüksek olan önce gelir (özel anlar 100, sıradan 1)
        public bool playOnce = true;
        [Tooltip("-1 = koşul yok")] public int minDeaths = -1;
        [Tooltip("-1 = koşul yok")] public int maxDeaths = -1;
        [Tooltip("-1 = koşul yok")] public int minVictories = -1;
        [Tooltip("-1 = koşul yok")] public int maxVictories = -1;
        [Tooltip("-1 = koşul yok")] public int maxRuns = -1;
        [Tooltip("Boş değilse: bu olay yaşanmış olmalı (ör. met_demir_kormos)")] public string requireSeen;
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

        // Ancak oyuncu bir şeyi yaşadıktan sonra: Make(...).After("met_demir_kormos")
        public Beat After(string seenId)
        {
            requireSeen = seenId;
            return this;
        }

        public bool Matches(Trigger t, int deaths, int victories, int runs, string npcName = null)
        {
            if (trigger != t) return false;
            if (t == Trigger.Talk && npc != npcName) return false;
            if (playOnce && SaveSystem.HasSeen(id)) return false;
            if (minDeaths >= 0 && deaths < minDeaths) return false;
            if (maxDeaths >= 0 && deaths > maxDeaths) return false;
            if (minVictories >= 0 && victories < minVictories) return false;
            if (maxVictories >= 0 && victories > maxVictories) return false;
            if (maxRuns >= 0 && runs > maxRuns) return false;
            if (!string.IsNullOrEmpty(requireSeen) && !SaveSystem.HasSeen(requireSeen)) return false;
            return lines.Count > 0;
        }
    }

    public List<Beat> beats = new List<Beat>();

    // Bu NPC'nin henüz duyulmamış, "bir kez" oynayan bir hikâye satırı var mı? (başındaki "!" için)
    public bool HasNew(string npcName, int deaths, int victories, int runs)
    {
        foreach (Beat b in beats)
            if (b != null && b.playOnce && b.Matches(Trigger.Talk, deaths, victories, runs, npcName)) return true;
        return false;
    }

    public Beat Pick(Trigger trigger, int deaths, int victories, int runs, string npcName = null)
    {
        List<Beat> best = new List<Beat>();
        int bestPriority = int.MinValue;
        foreach (Beat b in beats)
        {
            if (b == null || !b.Matches(trigger, deaths, victories, runs, npcName)) continue;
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

        AddTalkDefaults();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);   // Unity'ye "bu asset değişti, kaydet" de
#endif
        Debug.Log($"StoryDatabase: {beats.Count} sahne yüklendi.");
    }

    // --- Oba'daki NPC konuşmaları ---
    // Öncelik 100: hikâye ilerleten, bir kez söylenen satırlar (başlarında "!" çıkar).
    // Öncelik 1: tekrar edebilen gündelik laflar (hikâye satırı kalmayınca rastgele gelir).
    private void AddTalkDefaults()
    {
        const string Kam = "Akbaş Kam", Bolat = "Bolat Usta", Ulukay = "Ulukay", Kutlu = "Kutlu";

        beats.AddRange(new List<Beat>
        {
            // --- Akbaş Kam ---
            TalkBeat("kam_first", Kam, 100, true,
                (Kam, "Davulun derisi Ayaru'nun elinden. Her vuruşta onun kut'una bir ip uzatıyorum. Sen de o ipe tutunuyorsun."),
                ("Tolun", "Ya ip koparsa?"),
                (Kam, "O zaman ikinizi de kaybederim. Bu yüzden ölme, avcı. En azından çok sık ölme.")),
            TalkBeat("kam_altar", Kam, 90, true,
                (Kam, "Tamu'da düşürdüklerin boşa gitmez. Körmösler çaldıkları kut'u taşır."),
                (Kam, "Getirdiğini sunağa bırak. Ben de onu sana geri öreyim: daha sağlam, daha inatçı.")).When(minDeaths: 1),
            TalkBeat("kam_temir", Kam, 100, true,
                (Kam, "Temir Han'ın kapısını geçtin. Erlik bunu duymuştur."),
                (Kam, "Artık oğullarını sana sayarak gönderecek. Biri düştükçe öbürü daha öfkeli gelir.")).When(minVictories: 1),
            TalkBeat("kam_idle_1", Kam, 1, false, (Kam, "Davul hâlâ ılık. İyiye işaret.")),
            TalkBeat("kam_idle_2", Kam, 1, false, (Kam, "Ayaru küçükken davulun sesinden korkardı. Sonra en iyi çalanımız o oldu.")),
            TalkBeat("kam_idle_3", Kam, 1, false, (Kam, "Tamu'ya uzun bakma, avcı. Tamu da sana bakar.")),

            // --- Bolat Usta ---
            TalkBeat("bolat_first", Bolat, 100, true,
                (Bolat, "Yayının kirişi gevşemiş. Ver şunu."),
                ("Tolun", "Acelem var, usta."),
                (Bolat, "Tamu'nun acelesi yok. Ölüler bekler. Sen de bekle, iki dakika.")),
            TalkBeat("bolat_anvil", Bolat, 100, true,
                (Bolat, "Dün gece rüyamda örs sesi duydum. Benim örsüm değildi."),
                (Bolat, "Aşağıda biri demir dövüyor, Tolun. Hem de iyi dövüyor. Bu hoşuma gitmedi.")).When(minDeaths: 2),
            TalkBeat("bolat_demir", Bolat, 100, true,
                (Bolat, "Kalkanlı bir Körmös mü? Anlat bakayım."),
                ("Tolun", "Önünden hiçbir şey geçmiyor, usta. Ok da mızrak da sekiyor."),
                (Bolat, "Kenarı çekiçle kıvrılmış, ortası kalın, değil mi? Temir Han'ın işi. Elini tanırım."),
                (Bolat, "Ama her kalkanın bir kulpu var. Mızrağın son vuruşunu sonuna kadar sür, kulpu kopar."),
                (Bolat, "Okçuysan arkasına dolan. Ya da başına nişan al: kalkan oraya yetişmez.")).After("met_demir_kormos"),
            TalkBeat("bolat_idle_1", Bolat, 1, false, (Bolat, "Demir sabırlıdır. Ateşe girer, çıkar, yine girer. Sana benziyor.")),
            TalkBeat("bolat_idle_2", Bolat, 1, false, (Bolat, "Mızrağın ucu körelmiş. Kime saplıyorsun bunu, kayaya mı?")),

            // --- Ulukay ---
            TalkBeat("ulukay_first", Ulukay, 100, true,
                (Ulukay, "Oku bırakırken nefesini tutma, ver. Tamu'daki ölüler bile senden iyi nişan alıyor."),
                ("Tolun", "Onlar zaten nefes almıyor."),
                (Ulukay, "İşte. O yüzden iyi nişan alıyorlar.")),
            TalkBeat("ulukay_five", Ulukay, 100, true,
                (Ulukay, "Beş kez öldün. Ben senin yaşındayken... yok, ben hiç ölmedim."),
                (Ulukay, "Kıskanıyor muyum? Belki biraz. Ama söyleme kimseye.")).When(minDeaths: 5),
            TalkBeat("ulukay_idle_1", Ulukay, 1, false, (Ulukay, "Tam ger, sonra bırak. Yarım gerilen ok yarım iş görür.")),
            TalkBeat("ulukay_idle_2", Ulukay, 1, false, (Ulukay, "Atıldıktan hemen sonra yay elinde hafifler. Rüzgâr senden yana, kullan onu.")),

            // --- Kutlu ---
            TalkBeat("kutlu_first", Kutlu, 100, true,
                (Kutlu, "Tolun abi! Ayaru abla dönecek mi?"),
                ("Tolun", "Dönecek."),
                (Kutlu, "Söz mü?"),
                ("Tolun", "...Söz.")),
            TalkBeat("kutlu_victory", Kutlu, 100, true,
                (Kutlu, "Temir Han'ı yendin mi? Gerçekten mi? Bari bir boynuzunu getirseydin!"),
                ("Tolun", "Boynuzu yoktu, Kutlu."),
                (Kutlu, "Olsun. Bir dahakine.")).When(minVictories: 1),
            TalkBeat("kutlu_idle_1", Kutlu, 1, false, (Kutlu, "Ben de büyüyünce Tamu'ya ineceğim!")),
            TalkBeat("kutlu_idle_2", Kutlu, 1, false, (Kutlu, "Ulukay ağabey bana da yay yapacakmış. Küçük bir tane. Belki.")),
        });
    }

    private static Beat TalkBeat(string id, string npc, int priority, bool once,
                                 params (string speaker, string text)[] lines)
    {
        Beat b = Make(id, Trigger.Talk, priority, once, lines);
        b.npc = npc;
        return b;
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
