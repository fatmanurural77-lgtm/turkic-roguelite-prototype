using UnityEngine;
using UnityEngine.SceneManagement;

// Sahne adları ve sahne geçişleri TEK bir yerde.
// Sahnenin adını değiştirirsen sadece buradaki sabiti güncellemen yeterli.
// (C++'taki bir namespace içinde constexpr sabitler + serbest fonksiyonlar gibi.)
public static class SceneFlow
{
    public const string Oba = "ObaScene";
    public const string Arena = "ArenaScene";

    // Normal odalar bu havuzdan rastgele seçilir. Yeni arena sahnesi yapınca buraya ekle.
    public static readonly string[] ArenaRooms = { Arena };
    // Boss odası (şimdilik aynı arena, daha zor ayarlarla)
    public const string BossRoom = Arena;

    public static void GoToOba()   => Load(Oba);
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
