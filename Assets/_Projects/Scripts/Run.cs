using System.Collections.Generic;
using UnityEngine;

// Bir "koşu"nun (Oba'dan çıkıştan dönüşe kadar) durumu.
// Sahneler yüklenip silinse de static veri yaşamaya devam eder:
// C++'taki global/static değişkenler gibi, sahne nesnelerinden bağımsız.
public static class Run
{
    // --- Koşu ayarları (ileride ScriptableObject'e taşınacak) ---
    public const int RoomsBeforeBoss = 2;

    // --- Durum ---
    public static bool IsActive { get; private set; }
    public static int RoomIndex { get; private set; }        // 0'dan başlar
    public static int CarriedHealth { get; private set; } = -1; // -1 = tam can ile başla

    // Bu koşuda toplanan buff'lar. Dışarıya salt-okunur açılıyor (C++: const std::vector<T>&)
    private static readonly List<BuffDefinition> buffs = new List<BuffDefinition>();
    public static IReadOnlyList<BuffDefinition> Buffs => buffs;

    public static void AddBuff(BuffDefinition buff) => buffs.Add(buff);

    public static int CountOf(BuffDefinition buff)
    {
        int n = 0;
        foreach (BuffDefinition b in buffs) if (b == buff) n++;
        return n;
    }

    // Oba'daki sehpadan seçilen silah. Koşu bitince SIFIRLANMAZ: oyuncunun son seçimi hatırlanır.
    public static WeaponType SelectedWeapon { get; set; } = WeaponType.Bow;

    public static int TotalRooms => RoomsBeforeBoss + 1;      // + boss odası
    public static bool IsBossRoom => RoomIndex >= RoomsBeforeBoss;

    // Oba portalından çağrılır
    public static void Begin()
    {
        IsActive = true;
        RoomIndex = 0;
        CarriedHealth = -1;
        buffs.Clear();
        SceneFlow.Load(RoomSceneFor(RoomIndex));
    }

    // Oda temizlenip kapıdan geçilince çağrılır
    public static void AdvanceRoom(int currentHealth)
    {
        CarriedHealth = currentHealth;
        RoomIndex++;
        SceneFlow.Load(RoomSceneFor(RoomIndex));
    }

    // Koşunun sonucunu kalıcı kayda yaz (hikâye ve ileride kut ödülü buna bakar)
    public static void Victory() { SaveSystem.RecordRunEnd(true);  End(); }
    public static void Defeat()  { SaveSystem.RecordRunEnd(false); End(); }

    private static void End()
    {
        IsActive = false;
        CarriedHealth = -1;
        buffs.Clear();
        SceneFlow.GoToOba();
    }

    // Editörde arena sahnesini doğrudan Play'leyince koşu yoksa: sahte bir koşu başlat (sahne yüklemeden)
    public static void EnsureActiveForTesting()
    {
        if (IsActive) return;
        IsActive = true;
        RoomIndex = 0;
        CarriedHealth = -1;
        buffs.Clear();
        Debug.Log("Run: Test koşusu başlatıldı (arena doğrudan açıldı).");
    }

    private static string RoomSceneFor(int index)
    {
        if (index >= RoomsBeforeBoss) return SceneFlow.BossRoom;
        string[] pool = SceneFlow.ArenaRooms;
        return pool[Random.Range(0, pool.Length)];
    }

    // Play'e her basışta static'leri sıfırla. ("Domain Reload" kapalıysa static'ler
    // önceki Play oturumundan kalır; bu, o tuzağa karşı sigorta.)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsActive = false;
        RoomIndex = 0;
        CarriedHealth = -1;
        buffs.Clear();
        SelectedWeapon = WeaponType.Bow;
    }
}
