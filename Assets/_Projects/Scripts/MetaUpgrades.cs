using UnityEngine;

// Kut ile alınan KALICI güçlendirmeler (buff'lar koşu bitince gider, bunlar hep kalır).
// Seviyeler SaveSystem'de, tanımlar burada, kodda duran küçük bir tabloda.
// (Sayı artarsa buff'lar gibi ScriptableObject'e taşırız.)
public enum MetaUpgradeType { MaxHealth, Damage, DashCooldown, RoomHeal, Revive, Reroll }

public class MetaUpgrade
{
    public string Id;           // Kayıtta bu adla tutulur: sonradan DEĞİŞTİRME
    public MetaUpgradeType Type;
    public string Name;
    public string Description;  // Seviye başına ne verdiği
    public int[] Costs;         // Her seviyenin fiyatı; dizinin uzunluğu = maks. seviye

    public int MaxLevel => Costs.Length;
}

public static class MetaUpgrades
{
    public static readonly MetaUpgrade[] All =
    {
        new MetaUpgrade { Id = "ata_ruhu", Type = MetaUpgradeType.MaxHealth, Name = "Ata Ruhu",
                          Description = "+10 maks. can", Costs = new[] { 30, 60, 100, 150, 220 } },
        new MetaUpgrade { Id = "demirci_ocagi", Type = MetaUpgradeType.Damage, Name = "Demirci Ocağı",
                          Description = "+1 hasar (yay ve mızrak)", Costs = new[] { 80, 160, 280 } },
        new MetaUpgrade { Id = "tulpar_nali", Type = MetaUpgradeType.DashCooldown, Name = "Tulpar Yelesi",
                          Description = "Dash bekleme süresi -%10", Costs = new[] { 40, 80, 130 } },
        new MetaUpgrade { Id = "umay_kucagi", Type = MetaUpgradeType.RoomHeal, Name = "Umay'ın Kucağı",
                          Description = "Oda temizleyince +5 can", Costs = new[] { 50, 100, 160 } },
        new MetaUpgrade { Id = "davulun_yankisi", Type = MetaUpgradeType.Revive, Name = "Davulun Yankısı",
                          Description = "Koşu başına bir kez ölümden dön (%40 can)", Costs = new[] { 150 } },
        new MetaUpgrade { Id = "irk_taslari", Type = MetaUpgradeType.Reroll, Name = "Irk Taşları",
                          Description = "+1 kart yenileme hakkı (koşu başına)", Costs = new[] { 60, 140 } },
    };

    public static int Level(MetaUpgrade u) => Mathf.Min(SaveSystem.GetUpgradeLevel(u.Id), u.MaxLevel);

    public static int LevelOf(MetaUpgradeType type)
    {
        foreach (MetaUpgrade u in All) if (u.Type == type) return Level(u);
        return 0;
    }

    public static bool IsMaxed(MetaUpgrade u) => Level(u) >= u.MaxLevel;

    // Bir sonraki seviyenin fiyatı (maks.'taysa -1)
    public static int NextCost(MetaUpgrade u) => IsMaxed(u) ? -1 : u.Costs[Level(u)];

    public static bool TryBuy(MetaUpgrade u)
    {
        int cost = NextCost(u);
        if (cost < 0 || SaveSystem.Data.kut < cost) return false;

        SaveSystem.Data.kut -= cost;
        SaveSystem.SetUpgradeLevel(u.Id, Level(u) + 1);
        SaveSystem.Save();
        return true;
    }
}
