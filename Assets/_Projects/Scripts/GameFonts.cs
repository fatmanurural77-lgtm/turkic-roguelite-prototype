using UnityEngine;

// Oyunun yazı tipleri tek yerde. Dosyalar: Assets/_Projects/Resources/Fonts/
//   Tamu_Title   (Cinzel Decorative) -> büyük başlıklar: TAMU, ÖLDÜN, boss adı, oda başlığı
//   Tamu_Heading (Cinzel)            -> ara başlıklar, butonlar, konuşan adı
//   Tamu_Body    (Alegreya)          -> geri kalan her yazı (varsayılan)
// Lisans: SIL Open Font License (aynı klasörde). Oyunla birlikte ücretsiz dağıtılabilir.
public static class GameFonts
{
    private static Font title, heading, body;
    private static bool loaded;

    public static Font Title   { get { Load(); return title; } }
    public static Font Heading { get { Load(); return heading; } }
    public static Font Body    { get { Load(); return body; } }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        title   = Resources.Load<Font>("Fonts/Tamu_Title");
        heading = Resources.Load<Font>("Fonts/Tamu_Heading");
        body    = Resources.Load<Font>("Fonts/Tamu_Body");
        if (body == null) Debug.LogWarning("GameFonts: Resources/Fonts içinde fontlar bulunamadı, varsayılan yazı kullanılıyor.");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { loaded = false; }

    // Oyun açılınca görünmez bir obje oluştur: her karede varsayılan yazıyı Alegreya yapar.
    // (GUI.skin sadece OnGUI içinden değiştirilebiliyor, o yüzden bir MonoBehaviour gerekiyor.)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateApplier()
    {
        GameObject go = new GameObject("GameFonts");
        Object.DontDestroyOnLoad(go);   // Sahne değişince silinmesin
        go.AddComponent<GameFontApplier>();
    }
}
