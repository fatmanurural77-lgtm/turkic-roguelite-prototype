using UnityEngine;

// Bir odayı temizleyince ne kazanacağın. Kapının üstünde yazar, sen seçersin.
// Yeni tür eklerken hep SONA ekle (kayıtlı sahnelerde sayı olarak tutulur).
public enum RoomReward
{
    Boon,   // Tanrı Lütfu: 3 kart arasından bir buff
    Kut,    // Kut parçası: kalıcı para
    Heal,   // Kımız: can
    Ocak    // Ocak Odası: lav yükselir, 60 sn dayan; çifte kut + lütuf (kat başına en fazla 1)
}

public static class RoomRewards
{
    public static string Title(RoomReward r) => r switch
    {
        RoomReward.Boon => "Tanrı Lütfu",
        RoomReward.Kut  => "Kut",
        RoomReward.Heal => "Kımız",
        RoomReward.Ocak => "Ocak Odası",
        _ => "?"
    };

    public static string Hint(RoomReward r) => r switch
    {
        RoomReward.Boon => "bir lütuf seç",
        RoomReward.Kut  => "kalıcı güç için kut",
        RoomReward.Heal => "canını doldur",
        RoomReward.Ocak => "lav yükseliyor · çifte ödül",
        _ => ""
    };

    public static Color Tint(RoomReward r) => r switch
    {
        RoomReward.Boon => new Color(1f, 0.82f, 0.3f),    // Altın
        RoomReward.Kut  => new Color(0.75f, 0.5f, 1f),    // Mor (ruh rengi)
        RoomReward.Heal => new Color(0.45f, 1f, 0.5f),    // Yeşil
        RoomReward.Ocak => new Color(1f, 0.45f, 0.05f),   // Kor turuncusu
        _ => UnityEngine.Color.white
    };

    // Kut ödülü derine indikçe büyür
    public static int KutAmount(int roomIndex) => 12 + 2 * roomIndex;
    public const float HealPercent = 0.35f;

    // Ağırlıklı zar: lütuf sık, kut orta, kımız seyrek. Can doluysa kımız hiç çıkmaz.
    // "exclude": aynı ödül iki kapıda birden çıkmasın.
    // "allowOcak": bu katta Ocak Odası henüz çıkmadıysa ve sahnesi varsa true.
    public static RoomReward Roll(float healthFraction, RoomReward? exclude = null, bool allowOcak = false)
    {
        float boon = 55f, kut = 27f, heal = healthFraction >= 0.9f ? 0f : 18f;
        float ocak = allowOcak ? 22f : 0f;
        if (exclude == RoomReward.Boon) boon = 0f;
        if (exclude == RoomReward.Kut)  kut = 0f;
        if (exclude == RoomReward.Heal) heal = 0f;
        if (exclude == RoomReward.Ocak) ocak = 0f;

        float total = boon + kut + heal + ocak;
        if (total <= 0f) return RoomReward.Boon;
        float roll = Random.value * total;
        if (roll < boon) return RoomReward.Boon;
        if (roll < boon + kut) return RoomReward.Kut;
        if (roll < boon + kut + heal) return RoomReward.Heal;
        return RoomReward.Ocak;
    }
}
