using UnityEngine;
using UnityEngine.SceneManagement;

// Sahne adları ve sahne geçişleri TEK bir yerde.
// Sahnenin adını değiştirirsen sadece buradaki sabiti güncellemen yeterli.
// (C++'taki bir namespace içinde constexpr sabitler + serbest fonksiyonlar gibi.)
public static class SceneFlow
{
    public const string MainMenu = "MainMenu";   // Build listesinde EN ÜSTTE olmalı: oyun bununla açılır
    public const string Oba = "ObaScene";
    public const string Arena = "ArenaScene";
    public const string ArenaB = "ArenaScene_B";   // Lav nehri: iki kıyı, üç köprü
    public const string ArenaLarge = "ArenaScene_Large";   // 2. kat: kuzeyde teras, ortada lav gölü
    public const string OcakRoom = "ArenaScene_Ocak";      // Ocak Odası: basamaklı tepe, lav yükselir

    // Ocak sahnesi Build listesinde mi? Değilse Ocak kapısı hiç çıkmaz.
    public static bool HasOcakRoom => Application.CanStreamedLevelBeLoaded(OcakRoom);

    // Normal odalar kata göre bu havuzlardan rastgele seçilir. Yeni arena sahnesi yapınca
    // ilgili kata ekle (ve File > Build Profiles > Scene List'e de ekle!).
    // 1. kat: küçük/orta arenalar. 2. kat: daha büyük, daha tehlikeli arenalar.
    public static readonly string[] Floor1Rooms = { Arena, ArenaB };
    public static readonly string[] Floor2Rooms = { ArenaLarge };   // Build listesinde yoksa eski arenaya düşer
    public static readonly string[] ArenaRooms = Floor1Rooms;   // Eski ad (başka script kullanıyorsa bozulmasın)

    // Sadece Build listesinde olan sahneleri döndür: biri eklenmeyi unutulmuşsa oyun takılmasın
    public static string[] RoomsForFloor(int floor)
    {
        string[] pool = floor <= 1 ? Floor1Rooms : Floor2Rooms;
        System.Collections.Generic.List<string> ok = new System.Collections.Generic.List<string>();
        foreach (string scene in pool)
        {
            if (Application.CanStreamedLevelBeLoaded(scene)) ok.Add(scene);
            else Debug.LogWarning($"'{scene}' Build Profiles > Scene List'te yok, havuzdan atlandı.");
        }
        return ok.Count > 0 ? ok.ToArray() : new[] { Arena };
    }
    // Boss odası (şimdilik aynı arena, daha zor ayarlarla)
    public const string BossRoom = Arena;

    public static void GoToOba()   => Load(Oba);
    public static void GoToMainMenu() => Load(MainMenu);
    public static void GoToArena() => Load(Arena);

    public static void Load(string sceneName)
    {
        // Sahne Build Profiles listesinde yoksa anlaşılır bir hata ver
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"'{sceneName}' yüklenemedi. File > Build Profiles > Scene List'e eklendiğinden " +
                           "ve adının birebir aynı olduğundan emin ol.");
            return;
        }

        // timeScale sahneler arası kalıcıdır: ağır çekimde ölüp dönersek Oba ağır çekimde açılmasın
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
