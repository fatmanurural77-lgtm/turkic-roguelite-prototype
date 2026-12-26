using System.Collections.Generic;
using UnityEngine;

// Bir "koşu"nun (Oba'dan çıkıştan dönüşe kadar) durumu.
// Sahneler yüklenip silinse de static veri yaşamaya devam eder:
// C++'taki global/static değişkenler gibi, sahne nesnelerinden bağımsız.
public static class Run
{
    // --- Koşu ayarları (ileride ScriptableObject'e taşınacak) ---
    public const int RoomsBeforeBoss = 8;      // 8 oda + boss odası = 9 oda
    public const int RoomsPerFloor = 4;        // Her 4 odada bir yeni kat (Kül Bozkırı = 1. ve 2. kat)
    public const string RegionTitle = "KÜL BOZKIRI";

    // --- Durum ---
    public static bool IsActive { get; private set; }
    public static int RoomIndex { get; private set; }        // 0'dan başlar
    public static int CarriedHealth { get; private set; } = -1; // -1 = tam can ile başla
    public static int RevivesUsed { get; set; }   // Davulun Yankısı bu koşuda kaç kez kullanıldı
    public static int KutEarned { get; set; }     // Bu koşuda kazanılan kut (Oba'da da gösterilir)
    public static int RerollsLeft { get; set; }
    public static bool KoruyanElUsed { get; set; }
    public static readonly Dictionary<BuffDefinition, int> BuffMisses = new Dictionary<BuffDefinition, int>();
    public static RoomReward CurrentReward { get; private set; } = RoomReward.Boon;   // Bu odayı temizleyince ne gelecek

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
    // 0 = ilk oda, 1 = boss odası. Atmosfer (ışık, sis) bununla koyulaşır.
    public static float Depth01 => TotalRooms <= 1 ? 1f : Mathf.Clamp01(RoomIndex / (float)(TotalRooms - 1));

    // Oda 1-4 -> 1. kat, oda 5-9 -> 2. kat (boss da 2. katta)
    public static int Floor => Mathf.Min(RoomIndex / RoomsPerFloor, 1) + 1;
    // Yeni bir kata (ya da boss'a) ilk adım: burada küçük bir iyileşme verilir
    public static bool IsFloorStart => RoomIndex > 0 && RoomIndex % RoomsPerFloor == 0;

    private static string lastRoomScene;   // Aynı arena arka arkaya gelmesin

    // Ocak Odası her katta en fazla bir kez çıksın: hangi katlarda kullanıldı?
    private static readonly HashSet<int> ocakFloors = new HashSet<int>();

    private static int FloorOf(int roomIndex) => Mathf.Min(roomIndex / RoomsPerFloor, 1) + 1;

    // Bir sonraki oda için Ocak kapısı sunulabilir mi?
    public static bool CanOfferOcak
    {
        get
        {
            int next = RoomIndex + 1;
            return next < RoomsBeforeBoss && !ocakFloors.Contains(FloorOf(next)) && SceneFlow.HasOcakRoom;
        }
    }

    // Oba portalından çağrılır
    public static void Begin()
    {
        IsActive = true;
        RoomIndex = 0;
        CarriedHealth = -1;
        RevivesUsed = 0;
        KutEarned = 0;
        RerollsLeft = 1 + MetaUpgrades.LevelOf(MetaUpgradeType.Reroll);
        BuffMisses.Clear();
        KoruyanElUsed = false;
        SaveSystem.Data.lastDeathCause = null;
        CurrentReward = RoomReward.Boon;   // İlk oda hep lütuf: koşu bir buff ile başlasın
        buffs.Clear();
        ocakFloors.Clear();
        SceneFlow.Load(RoomSceneFor(RoomIndex));
    }

    // Oda temizlenip kapıdan geçilince çağrılır
    public static void AdvanceRoom(int currentHealth) => AdvanceRoom(currentHealth, RoomReward.Boon);

    // Seçilen kapının ödülüyle sonraki odaya geç
    public static void AdvanceRoom(int currentHealth, RoomReward nextReward)
    {
        CarriedHealth = currentHealth;
        CurrentReward = nextReward;
        RoomIndex++;
        if (nextReward == RoomReward.Ocak) ocakFloors.Add(FloorOf(RoomIndex));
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
        RevivesUsed = 0;
        KutEarned = 0;
        RerollsLeft = 1 + MetaUpgrades.LevelOf(MetaUpgradeType.Reroll);
        BuffMisses.Clear();
        KoruyanElUsed = false;
        CurrentReward = RoomReward.Boon;
        buffs.Clear();
        Debug.Log("Run: Test koşusu başlatıldı (arena doğrudan açıldı).");
    }

    private static string RoomSceneFor(int index)
    {
        if (index >= RoomsBeforeBoss) return SceneFlow.BossRoom;
        if (CurrentReward == RoomReward.Ocak && SceneFlow.HasOcakRoom)
        {
            lastRoomScene = SceneFlow.OcakRoom;
            return SceneFlow.OcakRoom;
        }
        int floor = FloorOf(index);
        string[] pool = SceneFlow.RoomsForFloor(floor);

        string pick = pool[Random.Range(0, pool.Length)];
        // Havuzda birden fazla arena varsa bir öncekini tekrar seçme
        for (int i = 0; i < 5 && pool.Length > 1 && pick == lastRoomScene; i++)
            pick = pool[Random.Range(0, pool.Length)];
        lastRoomScene = pick;
        return pick;
    }

    // Play'e her basışta static'leri sıfırla. ("Domain Reload" kapalıysa static'ler
    // önceki Play oturumundan kalır; bu, o tuzağa karşı sigorta.)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsActive = false;
        RoomIndex = 0;
        CarriedHealth = -1;
        RevivesUsed = 0;
        KutEarned = 0;
        RerollsLeft = 0;
        BuffMisses.Clear();
        KoruyanElUsed = false;
        CurrentReward = RoomReward.Boon;
        buffs.Clear();
        ocakFloors.Clear();
        SelectedWeapon = WeaponType.Bow;
    }
}
