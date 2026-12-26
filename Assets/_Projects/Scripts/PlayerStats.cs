using System.Collections.Generic;
using UnityEngine;

// Player'ın köküne takılır. Koşuda toplanan buff'lardan oyuncunun güncel değerlerini hesaplar.
// Diğer script'ler (Motor, Bow, Health) değerleri buradan OKUR; buff'ları kendileri bilmez.
//
// DefaultExecutionOrder(-100): Bu script'in Awake'i, aynı sahnedeki diğer script'lerden ÖNCE çalışsın.
// Böylece PlayerHealth Awake'te maks. canı sorduğunda değerler hazır olur.
[DefaultExecutionOrder(-100)]
public class PlayerStats : MonoBehaviour
{
    public float MoveSpeedMultiplier    { get; private set; } = 1f;
    public float DrawTimeMultiplier     { get; private set; } = 1f;
    public float DashCooldownMultiplier { get; private set; } = 1f;
    public int BonusArrowDamage { get; private set; }
    public int ExtraArrows      { get; private set; }
    public int Pierce           { get; private set; }
    public int MaxHealthBonus   { get; private set; }
    public int RicochetTargets  { get; private set; }
    public int LightningDamage  { get; private set; }
    public int WindArrow        { get; private set; }
    public int RoomClearHeal    { get; private set; }
    public int Revives          { get; private set; }   // Koşu başına kaç kez ölümden dönebilir

    // Mızrak buff'ları
    public float SpearShockwave   { get; private set; }   // 3. vuruş şok dalgası hasar çarpanı (0 = yok)
    public float SpearPull        { get; private set; }   // Dönen mızrağın çekme mesafesi (m)
    public int SpearLightningDamage { get; private set; } // Saplanınca yıldırım hasarı
    public float SpearShoveBonus  { get; private set; }   // İtme mesafesi bonusu (0.5 = +%50); >0 ise duvara çarpma açık
    public int KillHeal           { get; private set; }   // Her öldürmede iyileşme

    private readonly Dictionary<BuffDefinition.StatType, float> extra = new Dictionary<BuffDefinition.StatType, float>();

    public float Extra(BuffDefinition.StatType t) => extra.TryGetValue(t, out float v) ? v : 0f;
    public bool Has(BuffDefinition.StatType t) => Extra(t) > 0f;

    private void Awake()
    {
        Rebuild();
    }

    // Sıfırdan hesapla: önce varsayılanlar, sonra tüm buff'ları sırayla uygula.
    // (Değerleri "üzerine ekleyerek" tutmak yerine her seferinde baştan hesaplamak hataya daha az açık.)
    public void Rebuild()
    {
        MoveSpeedMultiplier = 1f;
        DrawTimeMultiplier = 1f;
        DashCooldownMultiplier = 1f;
        BonusArrowDamage = 0;
        ExtraArrows = 0;
        Pierce = 0;
        MaxHealthBonus = 0;
        RicochetTargets = 0;
        LightningDamage = 0;
        WindArrow = 0;
        RoomClearHeal = 0;
        Revives = 0;
        SpearShockwave = 0f;
        SpearPull = 0f;
        SpearLightningDamage = 0;
        SpearShoveBonus = 0f;
        KillHeal = 0;
        extra.Clear();

        // Önce kalıcı (kut) güçlendirmeler: her koşuda baştan gelir
        MaxHealthBonus += 10 * MetaUpgrades.LevelOf(MetaUpgradeType.MaxHealth);
        BonusArrowDamage += MetaUpgrades.LevelOf(MetaUpgradeType.Damage);
        DashCooldownMultiplier *= Mathf.Pow(0.9f, MetaUpgrades.LevelOf(MetaUpgradeType.DashCooldown));
        RoomClearHeal += 5 * MetaUpgrades.LevelOf(MetaUpgradeType.RoomHeal);
        Revives += MetaUpgrades.LevelOf(MetaUpgradeType.Revive);

        // Sonra bu koşunun buff'ları
        foreach (BuffDefinition b in Run.Buffs)
        {
            if (b == null) continue;
            int n = Mathf.RoundToInt(b.value);
            switch (b.stat)
            {
                case BuffDefinition.StatType.MoveSpeed:    MoveSpeedMultiplier += b.value; break;
                case BuffDefinition.StatType.DrawSpeed:    DrawTimeMultiplier *= 1f - b.value; break;
                case BuffDefinition.StatType.DashCooldown: DashCooldownMultiplier *= 1f - b.value; break;
                case BuffDefinition.StatType.ArrowDamage:  BonusArrowDamage += n; break;
                case BuffDefinition.StatType.ExtraArrows:  ExtraArrows += n; break;
                case BuffDefinition.StatType.Pierce:       Pierce += n; break;
                case BuffDefinition.StatType.MaxHealth:    MaxHealthBonus += n; break;
                case BuffDefinition.StatType.Heal:         break;   // Anlık etki, kalıcı değil
                case BuffDefinition.StatType.BoruRicochet:    RicochetTargets += n; break;
                case BuffDefinition.StatType.TengriLightning: LightningDamage += n; break;
                case BuffDefinition.StatType.WindArrow:       WindArrow += n; break;
                case BuffDefinition.StatType.UmayBlessing:    RoomClearHeal += n; break;
                case BuffDefinition.StatType.SpearShockwave:  SpearShockwave += b.value; break;
                case BuffDefinition.StatType.SpearPull:       SpearPull += b.value; break;
                case BuffDefinition.StatType.SpearLightning:  SpearLightningDamage += n; break;
                case BuffDefinition.StatType.SpearWallSlam:   SpearShoveBonus += b.value; break;
                case BuffDefinition.StatType.SpearLifesteal:  KillHeal += n; break;
                default: extra[b.stat] = Extra(b.stat) + b.value; break;
            }
        }
    }
}
