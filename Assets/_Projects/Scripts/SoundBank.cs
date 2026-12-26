using System;
using System.Collections.Generic;
using UnityEngine;

// Oyunun ses bankası: hangi olayda hangi ses çalsın, burada SEN seçersin.
// Oluşturma: Assets/_Projects/Resources içinde sağ tık > Create > Roguelite > Sound Bank, adı "SoundBank".
// Sonra ⋮ menüsünden "Slotları oluştur" de: her olay için boş bir satır gelir.
// Bir satıra birden fazla ses koyarsan her seferinde rastgele biri çalar (tekrar eden ses sıkıcı olmasın).
// Boş satır = o olayda ses yok.
[CreateAssetMenu(menuName = "Roguelite/Sound Bank", fileName = "SoundBank")]
public class SoundBank : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string id;                         // Koddaki ad (değiştirme)
        [TextArea(1, 2)] public string note;      // Ne zaman çaldığı (sadece bilgi)
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 0.3f)] public float pitchVariation = 0.06f;   // Her çalışta perde ± bu kadar oynar
    }

    public List<Entry> entries = new List<Entry>();

    private Dictionary<string, Entry> lookup;

    public Entry Find(string id)
    {
        if (lookup == null)
        {
            lookup = new Dictionary<string, Entry>();
            foreach (Entry e in entries) if (e != null && !string.IsNullOrEmpty(e.id)) lookup[e.id] = e;
        }
        return lookup.TryGetValue(id, out Entry found) ? found : null;
    }

    private void OnValidate() { lookup = null; }   // Inspector'da değişince tabloyu yenile

    // Koddaki bütün ses olayları. Yeni olay eklersen buraya da yaz.
    private static readonly (string id, string note)[] Slots =
    {
        ("bow_release",    "Ok bırakılınca (gerdikçe daha yüksek)"),
        ("arrow_hit",      "Ok düşmana saplanınca (3D)"),
        ("arrow_wall",     "Ok duvara/zemine saplanınca (3D)"),
        ("headshot",       "Kafadan vuruş: kısa, tatmin edici bir 'tıng'"),
        ("spear_swing",    "Mızrak dürtme savuruşu (finisher'da perde düşer)"),
        ("spear_hit",      "Mızrak isabeti"),
        ("spear_finisher", "Üçüncü vuruş (finisher) isabeti: daha ağır"),
        ("spear_throw",    "Mızrak fırlatma"),
        ("spear_catch",    "Mızrak ele geri dönünce"),
        ("dash",           "Dash (hızlı atılma)"),
        ("land",           "Yüksekten sert iniş"),
        ("step_grass",     "Oba'da ayak sesi (çimen)"),
        ("step_stone",     "Tamu'da ayak sesi (taş)"),
        ("player_hurt",    "Oyuncu hasar alınca"),
        ("player_death",   "Oyuncu ölünce"),
        ("enemy_death",    "Düşman ölünce (3D)"),
        ("archer_shot",    "Yek Okçu ateş edince (3D, uyarı)"),
        ("charger_windup", "Kara Buka hücuma hazırlanırken (3D, uyarı)"),
        ("boss_slam",      "Temir Han çekici yere vurunca (3D)"),
        ("bellows_hit",    "Temir Han'ın körüğüne vuruş (3D)"),
        ("boss_death",     "Temir Han ölünce"),
        ("door_open",      "Oda temizlenip kapılar açılınca"),
        ("door_enter",     "Kapıdan / portaldan geçince"),
        ("coins",          "Kut kazanınca / sunaktan bir şey alınca"),
        ("altar_fail",     "Sunakta kut yetmeyince"),
        ("voice_kam",      "Akbaş Kam konuşmaya başlayınca: kısa 'hmm'"),
        ("voice_bolat",    "Temirçi Bolat konuşmaya başlayınca: kısa homurtu"),
        ("voice_ulukay",   "Ulukay konuşmaya başlayınca: alaycı 'heh'"),
        ("voice_kutlu",    "Kutlu konuşmaya başlayınca: meraklı 'hm?'"),
        ("voice_tolun",    "Tolun (oyuncu) konuşunca: kısa nefes"),
        ("voice_erlik",    "Erklig Han konuşunca: derin hırıltı"),
    };

    [ContextMenu("Slotları oluştur (eksikleri ekle)")]
    private void CreateSlots()
    {
        foreach (var (id, note) in Slots)
        {
            Entry existing = entries.Find(e => e != null && e.id == id);
            if (existing != null) { existing.note = note; continue; }   // Seçtiğin sesler korunur
            entries.Add(new Entry { id = id, note = note, clips = new AudioClip[0] });
        }
        lookup = null;
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log($"SoundBank: {entries.Count} slot hazır.");
    }
}
