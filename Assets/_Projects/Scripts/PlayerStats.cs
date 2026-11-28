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
            }
        }
    }
}
