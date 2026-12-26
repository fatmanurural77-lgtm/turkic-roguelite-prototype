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
        [Tooltip("Boş değilse: son ölümün sebebi (lava, okcu, demir, temir, dusman; * = herhangi)")] public string deathCause;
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

        public Beat Cause(string cause)
        {
            deathCause = cause;
            return this;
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
            if (!string.IsNullOrEmpty(deathCause))
            {
                string last = SaveSystem.Data.lastDeathCause;
                if (string.IsNullOrEmpty(last)) return false;
                if (deathCause != "*" && deathCause != last) return false;
                if (SessionHeard.Contains(id)) return false;
            }
            return lines.Count > 0;
        }
    }

    public List<Beat> beats = new List<Beat>();

    public static readonly HashSet<string> SessionHeard = new HashSet<string>();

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
                ("Akbaş Kam", "Ayarıg'ın tüngürü daha çalıyor, avcı. Kut'u burada değil. Tamu'da, Erklig'in elinde."),
                ("Tolun", "O zaman ben inerim."),
                ("Akbaş Kam", "Bedeniyle Tamu'ya inen olmadı. Töreye aykırı bu."),
                ("Akbaş Kam", "...Ama kapıyı açacağım. Okunu ya da mızrağını seç, sonra taş halkaya git.")).When(maxRuns: 0),

            // --- İlk ölümden dönüş ---
            Make("first_death_return", Trigger.ReturnAfterDeath, 100, true,
                ("Akbaş Kam", "Ocaktan çıkan ilk adam sen değilsin. Ama çıplak çıkan ilk adam olabilirsin."),
                ("Tolun", "Tüngür. Tüngür beni geri getirdi."),
                ("Akbaş Kam", "Ayarıg'ın tüngürü. Gitmeden önce kut'unun bir ucunu buna bağlamış. Kendisi dönemedi... ama sen aynı kandansın."),
                ("Tolun", "O zaman çalmaya devam et."),
                ("Akbaş Kam", "Ellerim yaşlı, avcı. Sen ne kadar çabuk ölürsen, ben o kadar çabuk yorulurum.")).When(minDeaths: 1, maxDeaths: 1),

            // --- Sıradan ölüm dönüşleri (tekrar edebilir, rastgele) ---
            Make("death_ulukay", Trigger.ReturnAfterDeath, 1, false,
                ("Ulukay", "Yine mi? Sana ok atmayı ben öğrettim, kaçmayı değil. Belli oluyor.")),
            Make("death_kam_drum", Trigger.ReturnAfterDeath, 1, false,
                ("Akbaş Kam", "Tüngür çatladı mı diye bakıyorum, avcı. Şimdilik dayanıyor. Şimdilik.")),
            Make("death_kutlu", Trigger.ReturnAfterDeath, 1, false,
                ("Kutlu", "Tolun eçi! Tamu'da ne vardı? Erklig'i gördün mü? Büyük müydü?"),
                ("Tolun", "Büyüktü, Kutlu.")),

            // --- Temir Han'ı ilk yenişten dönüş ---
            Make("first_victory_return", Trigger.ReturnAfterVictory, 100, true,
                ("Temirçi Bolat", "(Temir Han'ın adını duyunca uzun bir sessizlik.) O demirciyi tanıyorum."),
                ("Tolun", "Nasıl?"),
                ("Temirçi Bolat", "Bir kere öldüm, Tolun. Gençken. Üç gün. Kimse sormadı nereye gittiğimi."),
                ("Temirçi Bolat", "Yarın gel. Yayını da getir.")).When(minVictories: 1, maxVictories: 1),
            Make("victory_kam", Trigger.ReturnAfterVictory, 1, false,
                ("Akbaş Kam", "Canlı döndün. Tüngür bile şaşırdı.")),

            // --- Tamu'da ölüm anı: Erlik konuşur (tek satır, ekran kararmadan) ---
            Make("erlik_first", Trigger.OnDeath, 100, true,
                ("Erklig Han", "Bedeniyle gelen bir canlı. Ne zamandır görmemiştim bunu. Ne arıyorsun burada, Ayarıg'ın kardeşi?")).When(minDeaths: 1, maxDeaths: 1),
            Make("erlik_ten", Trigger.OnDeath, 100, true,
                ("Erklig Han", "On. Ben saymayı bırakmam, avcı. Benim işim saymaktır.")).When(minDeaths: 10, maxDeaths: 10),
            Make("erlik_shadow", Trigger.OnDeath, 1, false,
                ("Erklig Han", "Yine mi sen, gölge?")),
            Make("erlik_patient", Trigger.OnDeath, 1, false,
                ("Erklig Han", "Tamu bekler, avcı. Ben daha uzun beklerim.")),
            Make("erlik_sister", Trigger.OnDeath, 1, false,
                ("Erklig Han", "Kardeşin seni bekliyor mu sanıyorsun?")),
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
        const string Kam = "Akbaş Kam", Bolat = "Temirçi Bolat", Ulukay = "Ulukay", Kutlu = "Kutlu", Bars = "Bars", Ezgi = "Ezgi";

        beats.AddRange(new List<Beat>
        {
            // --- Akbaş Kam ---
            TalkBeat("kam_first", Kam, 100, true,
                (Kam, "Tüngürün derisi Ayarıg'ın elinden. Her vuruşta onun kut'una bir ip uzatıyorum. Sen de o ipe tutunuyorsun."),
                ("Tolun", "Ya ip koparsa?"),
                (Kam, "O zaman ikinizi de kaybederim. Bu yüzden ölme, avcı. En azından çok sık ölme.")),
            TalkBeat("kam_altar", Kam, 90, true,
                (Kam, "Tamu'da düşürdüklerin boşa gitmez. Körmösler çaldıkları kut'u taşır."),
                (Kam, "Getirdiğini sunağa bırak. Ben de onu sana geri öreyim: daha sağlam, daha inatçı.")).When(minDeaths: 1),
            TalkBeat("kam_temir", Kam, 100, true,
                (Kam, "Temir Han'ın kapısını geçtin. Erklig bunu duymuştur."),
                (Kam, "Artık oğullarını sana sayarak gönderecek. Biri düştükçe öbürü daha öfkeli gelir.")).When(minVictories: 1),
            TalkBeat("kam_idle_1", Kam, 1, false, (Kam, "Tüngür daha ılık. İyiye yorarım.")),
            TalkBeat("kam_idle_2", Kam, 1, false, (Kam, "Ayarıg küçükken tüngürün sesinden korkardı. Sonra en iyi çalanımız o oldu.")),
            TalkBeat("kam_idle_3", Kam, 1, false, (Kam, "Tamu'ya uzun bakma, avcı. Tamu da sana bakar.")),

            // --- Bolat Usta ---
            TalkBeat("bolat_first", Bolat, 100, true,
                (Bolat, "Yayının kirişi gevşemiş. Ver şunu."),
                ("Tolun", "Bekleyemem, temirçi."),
                (Bolat, "Tamu'nun acelesi yok. Ölüler bekler. Sen de bekle, bir kımız içimi kadar.")),
            TalkBeat("bolat_anvil", Bolat, 100, true,
                (Bolat, "Dün gece tülümde örs sesi duydum. Benim örsüm değildi."),
                (Bolat, "Aşağıda biri demir dövüyor, Tolun. Hem de iyi dövüyor. Bunu sevmedim.")).When(minDeaths: 2),
            TalkBeat("bolat_demir", Bolat, 100, true,
                (Bolat, "Kalkanlı bir Körmös mü? Anlat bakayım."),
                ("Tolun", "Önünden hiçbir şey geçmiyor, temirçi. Ok da mızrak da sekiyor."),
                (Bolat, "Kenarı çekiçle kıvrılmış, ortası kalın, değil mi? Temir Han'ın işi. Elini tanırım."),
                (Bolat, "Ama her kalkanın bir kulpu var. Mızrağın son vuruşunu sonuna kadar sür, kulpu kopar."),
                (Bolat, "Okçuysan arkasına dolan. Ya da başına nişan al: kalkan oraya yetişmez.")).After("met_demir_kormos"),
            TalkBeat("bolat_idle_1", Bolat, 1, false, (Bolat, "Demir sabırlıdır. Ocağa girer, çıkar, yine girer. Sana benziyor.")),
            TalkBeat("bolat_idle_2", Bolat, 1, false, (Bolat, "Mızrağın ucu körelmiş. Kime saplıyorsun bunu, kayaya mı?")),

            // --- Ulukay ---
            TalkBeat("ulukay_first", Ulukay, 100, true,
                (Ulukay, "Oku bırakırken nefesini tutma, ver. Tamu'daki ölüler bile senden iyi tutturuyor."),
                ("Tolun", "Onlar zaten nefes almıyor."),
                (Ulukay, "İşte. O yüzden iyi tutturuyorlar.")),
            TalkBeat("ulukay_five", Ulukay, 100, true,
                (Ulukay, "Beş kez öldün. Ben senin yaşındayken... yok, ben hiç ölmedim."),
                (Ulukay, "Kıskanıyor muyum? Az buçuk. Ama söyleme kimseye.")).When(minDeaths: 5),
            TalkBeat("ulukay_idle_1", Ulukay, 1, false, (Ulukay, "Tam ger, sonra bırak. Yarım gerilen ok yarım iş görür.")),
            TalkBeat("ulukay_idle_2", Ulukay, 1, false, (Ulukay, "Atıldıktan hemen sonra yay elinde hafifler. Yel senden yana, kullan onu.")),

            // --- Kutlu ---
            TalkBeat("kutlu_first", Kutlu, 100, true,
                (Kutlu, "Tolun eçi! Ayarıg eke dönecek mi?"),
                ("Tolun", "Dönecek."),
                (Kutlu, "Söz mü?"),
                ("Tolun", "...Söz.")),
            TalkBeat("kutlu_victory", Kutlu, 100, true,
                (Kutlu, "Temir Han'ı yendin mi? Gerçekten mi? Bari bir boynuzunu getirseydin!"),
                ("Tolun", "Boynuzu yoktu, Kutlu."),
                (Kutlu, "Olsun. Bir dahakine.")).When(minVictories: 1),
            TalkBeat("kutlu_idle_1", Kutlu, 1, false, (Kutlu, "Ben de büyüyünce Tamu'ya ineceğim!")),
            TalkBeat("kutlu_idle_2", Kutlu, 1, false, (Kutlu, "Ulukay eçi bana da yay yapacakmış. Küçük bir tane. Kim bilir.")),

            TalkBeat("bars_first", Bars, 100, true,
                (Bars, "(Hedefe tek ok atar, tam ortadan.) Ulukay seni övüyor. Ben övülen okçuya inanmam. Vurduğu yere inanırım."),
                ("Tolun", "O zaman bak."),
                (Bars, "Bakacağım. Tamu'dan döndüğünde.")),
            TalkBeat("bars_idle_1", Bars, 1, false, (Bars, "Ayak izini kar örtmeden dön.")),
            TalkBeat("bars_idle_2", Bars, 1, false, (Bars, "Yayını sola yatırıyorsun. Ulukay söylemiştir. Sen dinlememişsindir.")),
            TalkBeat("bars_idle_3", Bars, 1, false, (Bars, "Konuşmayı sevmem. Sen de sevmezdin. Eskiden.")),
            TalkBeat("bars_idle_4", Bars, 1, false, (Bars, "Kutlu'ya küçük bir yay yapıyorum. Ulukay'ınki ona ağır gelir.")),
            TalkBeat("bars_idle_5", Bars, 1, false, (Bars, "Bir okçu yayını dinler. Sen kimi dinliyorsun, Tolun? Tüngürü mü?")),
            TalkBeat("bars_lava", Bars, 60, false, (Bars, "Yer seni yuttu, sonra geri verdi. Yer herkesi geri vermez.")).Cause("lava"),
            TalkBeat("bars_okcu", Bars, 60, false, (Bars, "Okçu okçuyu sırtından vurmaz. Demek önünde duruyordu ve sen görmedin.")).Cause("okcu"),
            TalkBeat("bars_demir", Bars, 60, false, (Bars, "Her kalkanın bir arkası vardır. Her kalkanın.")).Cause("demir"),
            TalkBeat("bars_temir", Bars, 60, false, (Bars, "Büyük olan yavaştır. Yavaşın çevresinde dolanılır. Sen karşısına dikildin.")).Cause("temir"),
            TalkBeat("bars_ten", Bars, 100, true, (Bars, "On kez gittin, on kez geldin. Kimse bu kadar dönmez, Tolun. Kimse.")).When(minDeaths: 10),
            TalkBeat("bars_victory", Bars, 100, true, (Bars, "Temir Han'ı mı? (Uzun sessizlik.) İyi. (Döner, sonra omzunun üstünden bakar.) Çok iyi.")).When(minVictories: 1),

            TalkBeat("ezgi_first", Ezgi, 100, true,
                (Ezgi, "Sen Tolun'sun! Tamu'ya inen! Dur, gitme. Aşağısı neye benziyor?"),
                ("Tolun", "Kızıl. Kara. Kül."),
                (Ezgi, "Kızıl, kara, kül... Üç sözlük bir ır olur bu. Dön de sonunu birlikte yazalım.")),
            TalkBeat("ezgi_idle_1", Ezgi, 1, false, (Ezgi, "Sırma Ana bana kopuzu üç yaşımda verdi. Telleri koparmayayım diye bir yıl elimi tuttu.")),
            TalkBeat("ezgi_idle_2", Ezgi, 1, false, (Ezgi, "Obada herkes bir ır bilir. Kış avının ırını kimse bilmiyor. Ya da bilen söylemiyor.")),
            TalkBeat("ezgi_idle_3", Ezgi, 1, false, (Ezgi, "Bars'a bir ır yazdım. Dinlemedi. Sonra gizlice dinledi. Gördüm.")),
            TalkBeat("ezgi_idle_4", Ezgi, 1, false, (Ezgi, "Kutlu benim ırımı öğrenmiş, sözlerini karıştırarak. Onunki daha güzel olmuş.")),
            TalkBeat("ezgi_idle_5", Ezgi, 1, false, (Ezgi, "Erklig gibi konuşmayı denedim. Akbaş Kam tüngür tokmağıyla başıma vurdu. Yavaşça.")),
            TalkBeat("ezgi_temir", Ezgi, 60, false, (Ezgi, "Örsü ne kadar büyüktü? Sakalı yanıyor muydu? ...Öldün, biliyorum, ama bu ır için çok önemli.")).Cause("temir"),
            TalkBeat("ezgi_lava", Ezgi, 60, false, (Ezgi, "Lava düşen yiğit ırı yoktur, Tolun. Ben de yazmayacağım. Sen de bir daha düşme.")).Cause("lava"),
            TalkBeat("ezgi_okcu", Ezgi, 60, false, (Ezgi, "Okçuyu okçu vurdu. Bu ırda bir ters dönüş olur. Kötü bir ters dönüş.")).Cause("okcu"),
            TalkBeat("ezgi_ten", Ezgi, 100, true, (Ezgi, "Onuncu kıta. Ir uzadı, Tolun. Artık sonu gelsin. Güzel bir son.")).When(minDeaths: 10),
            TalkBeat("ezgi_victory", Ezgi, 100, true, (Ezgi, "Temir Han yenildi! Bu akşam ocak başında herkes susacak, ben söyleyeceğim. Sen de dinleyeceksin. Kızarma.")).When(minVictories: 1),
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
