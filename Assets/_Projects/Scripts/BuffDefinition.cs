using UnityEngine;

// Bir buff'ın VERİSİ. Kod değil, Project panelinde bir dosya (asset) olarak yaşar:
// Project > sağ tık > Create > Roguelite > Buff
// C++ benzetmesi: davranışı olmayan, sadece veri taşıyan bir struct'ın diske kaydedilmiş hali.
[CreateAssetMenu(menuName = "Roguelite/Buff", fileName = "Buff_")]
public class BuffDefinition : ScriptableObject
{
    public enum StatType
    {
        MoveSpeed,      // value: oran (0.15 = +%15)
        DrawSpeed,      // value: oran (0.2 = germe süresi -%20)
        ArrowDamage,    // value: tam sayı (+1 hasar)
        ExtraArrows,    // value: tam sayı (tam gerilimde +1 ok)
        Pierce,         // value: tam sayı (1 düşmanı deler)
        MaxHealth,      // value: tam sayı (+25 maks. can, aynı miktar iyileşir)
        DashCooldown,   // value: oran (0.25 = bekleme -%25)
        Heal,           // value: tam sayı (anında can; kalıcı değil)
        // --- Davranış buff'ları (SONA eklendi: enum'lar dosyada sayı olarak saklanır,
        //     araya eklersek mevcut buff dosyalarının türü kayar!) ---
        BoruRicochet,   // value: kaç düşmana seksin (1)
        TengriLightning,// value: yıldırım hasarı (3)
        WindArrow,      // value: 1 (açık/kapalı)
        UmayBlessing,   // value: oda sonu iyileşme (15)
        // --- Mızrak buff'ları ---
        SpearShockwave, // Börü Dişi: 3. vuruş şok dalgası. value: hasar çarpanı (1 = mızrak hasarı kadar)
        SpearPull,      // Gök Kementi: dönen mızrak düşmanı çeker. value: metre (4)
        SpearLightning, // Tengri'nin Şimşeği: saplandığı yere yıldırım. value: hasar (6)
        SpearWallSlam,  // Kara Toprak: daha güçlü itme + duvara çarpma. value: itme bonusu (0.5 = +%50)
        SpearLifesteal, // Kan Kokusu: öldürünce can. value: can (2)
        SuruUlumasi,
        Pusu,
        OcakYuregi,
        KanatliOk,
        UmayKanadi,
        AnaSutu,
        TasDeri,
        SerinKaynak,
        BoruPencesi,
        KozTemren,
        KizginDemir,
        YelGirdabi,
        YerSilkinmesi,
        UlkerSacilimi,
        KoruyanEl,
        GokHukmu,
        GokYarigi,
        BozkirYangini,
        DisiKurt,
        GokGurultusu,
        OcakBasi
    }

    public enum God { None, KokBoru, OdAna, YelAna, Umay, Ulgen, Tengri, YerSub }

    [Header("Kart")]
    public string title = "Yeni Buff";
    [TextArea(2, 4)] public string description = "Açıklama";
    public Color color = new Color(0.85f, 0.65f, 0.2f);

    [Header("Etki")]
    public StatType stat;
    public float value = 1f;
    public int maxStacks = 3;   // Bir koşuda en fazla kaç kez alınabilir

    [Header("Tanrı")]
    public God god = God.None;
    public God duoGod = God.None;
    [Range(0.05f, 2f)] public float weight = 1f;
    public BuffDefinition requiresBuff;

    public enum WeaponRequirement { Any, Bow, Spear }

    [Tooltip("Bu buff hangi silahla çıkabilir? (ör. 'İkiz Ok' sadece yayla anlamlı)")]
    public WeaponRequirement requiredWeapon = WeaponRequirement.Any;

    // C# switch ifadesi: C++'taki switch'in değer döndüren kısa hali
    public bool AllowedFor(WeaponType weapon) => requiredWeapon switch
    {
        WeaponRequirement.Bow   => weapon == WeaponType.Bow,
        WeaponRequirement.Spear => weapon == WeaponType.Spear,
        _                       => true
    };

    public bool Unlocked
    {
        get
        {
            if (requiresBuff != null && Run.CountOf(requiresBuff) == 0) return false;
            if (duoGod == God.None) return true;
            return OwnsGod(god) && OwnsGod(duoGod);
        }
    }

    public static bool OwnsGod(God g)
    {
        foreach (BuffDefinition b in Run.Buffs)
            if (b != null && b.duoGod == God.None && b.god == g) return true;
        return false;
    }

    public string GodLabel => duoGod != God.None ? $"{GodName(god)} + {GodName(duoGod)}" : GodName(god);

    public static string GodName(God g) => g switch
    {
        God.KokBoru => "Kök Börü",
        God.OdAna   => "Od Ana",
        God.YelAna  => "Yel Ana",
        God.Umay    => "Umay",
        God.Ulgen   => "Ülgen",
        God.Tengri  => "Tengri",
        God.YerSub  => "Yer-Sub",
        _           => ""
    };

    public static Color GodColor(God g) => g switch
    {
        God.KokBoru => new Color(0.78f, 0.8f, 0.84f),
        God.OdAna   => new Color(1f, 0.42f, 0.15f),
        God.YelAna  => new Color(0.6f, 1f, 0.62f),
        God.Umay    => new Color(1f, 0.97f, 0.9f),
        God.Ulgen   => new Color(1f, 0.82f, 0.3f),
        God.Tengri  => new Color(0.45f, 0.72f, 1f),
        God.YerSub  => new Color(0.62f, 0.5f, 0.32f),
        _           => new Color(0.85f, 0.65f, 0.2f)
    };
}
