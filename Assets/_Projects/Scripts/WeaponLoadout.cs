using UnityEngine;

// Player'ın köküne takılır. Tüm silahlar Player'ın içinde hazır bekler;
// bu script sadece SEÇİLİ olanı açar, diğerlerini kapatır (mantık + görsel).
// Silahları kendisi bulur: Inspector'da bir şey bağlamaya gerek yok.
public class WeaponLoadout : MonoBehaviour
{
    private PlayerBow bow;
    private PlayerSpear spear;
    private GameObject bowVisual;
    private GameObject spearVisual;

    public WeaponType Current { get; private set; }

    private void Awake()
    {
        // (true) = kapalı objelerin içinde de ara
        bow   = GetComponentInChildren<PlayerBow>(true);
        spear = GetComponentInChildren<PlayerSpear>(true);

        BowViewModel bowVm = GetComponentInChildren<BowViewModel>(true);
        SpearViewModel spearVm = GetComponentInChildren<SpearViewModel>(true);
        if (bowVm != null)   bowVisual   = bowVm.gameObject;
        if (spearVm != null) spearVisual = spearVm.gameObject;
    }

    private void Start()
    {
        Equip(Run.SelectedWeapon);
    }

    public void Equip(WeaponType type)
    {
        Current = type;
        SetActive(bow,   bowVisual,   type == WeaponType.Bow);
        SetActive(spear, spearVisual, type == WeaponType.Spear);
    }

    private static void SetActive(Behaviour logic, GameObject visual, bool on)
    {
        if (logic != null)  logic.enabled = on;    // Component'i aç/kapat (Update çalışsın/çalışmasın)
        if (visual != null) visual.SetActive(on);  // Görseli göster/gizle
    }
}
