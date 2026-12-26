using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Oyunun kalıcı kaydı: oyunu kapatıp açsan da hatırlanan her şey.
// Diskte okunabilir bir JSON dosyası olarak durur:
//   Windows: C:\Users\<sen>\AppData\LocalLow\<Company>\<Product>\save.json
[Serializable]
public class SaveData
{
    public int version = 1;          // Kayıt formatı değişirse eski kayıtları tanımak için
    public int totalRuns;            // Biten koşu sayısı
    public int deaths;
    public int victories;
    public RunResult lastRunResult;  // Oba'ya dönerken "ne olmuştu?" (hikâye buna göre konuşur)
    public string lastDeathCause;
    public List<string> seenBeats = new List<string>();   // Bir kez oynatılan hikâye sahneleri

    public int kut;                                        // Harcanmamış kut (ölünce kaybolmaz)
    public List<UpgradeLevel> upgrades = new List<UpgradeLevel>();   // Sunaktan alınan kalıcı güçlendirmeler
}

// JsonUtility Dictionary kaydedemiyor, o yüzden (id, seviye) çiftlerinden bir liste tutuyoruz
[Serializable]
public class UpgradeLevel
{
    public string id;
    public int level;
}

public enum RunResult { None, Death, Victory }

public static class SaveSystem
{
    public static SaveData Data { get; private set; } = new SaveData();

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    // Oyun açılır açılmaz, ilk sahne yüklenmeden ÖNCE kaydı oku
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        try
        {
            Data = File.Exists(FilePath)
                ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData()
                : new SaveData();
        }
        catch (Exception e)   // Bozuk dosya oyunu çökertmesin: sıfırdan başla, uyar
        {
            Debug.LogWarning($"Kayıt okunamadı, yeni kayıt açılıyor: {e.Message}");
            Data = new SaveData();
        }
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));   // true = okunaklı (girintili) JSON
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Kayıt yazılamadı: {e.Message}");
        }
    }

    public static void RecordRunEnd(bool victory)
    {
        Data.totalRuns++;
        if (victory) Data.victories++;
        else Data.deaths++;
        Data.lastRunResult = victory ? RunResult.Victory : RunResult.Death;
        if (victory) Data.lastDeathCause = null;
        Save();
    }

    public static int GetUpgradeLevel(string id)
    {
        if (Data.upgrades == null) return 0;
        foreach (UpgradeLevel u in Data.upgrades) if (u.id == id) return u.level;
        return 0;
    }

    public static void SetUpgradeLevel(string id, int level)
    {
        if (Data.upgrades == null) Data.upgrades = new List<UpgradeLevel>();
        foreach (UpgradeLevel u in Data.upgrades)
            if (u.id == id) { u.level = level; return; }
        Data.upgrades.Add(new UpgradeLevel { id = id, level = level });
    }

    public static bool HasSeen(string id) => Data.seenBeats.Contains(id);

    // Kayıtta herhangi bir ilerleme var mı? (Koşu bitmemiş olsa bile: izlenen sahne, kut, güçlendirme)
    public static bool HasProgress =>
        Data.totalRuns > 0 || Data.kut > 0 ||
        (Data.seenBeats != null && Data.seenBeats.Count > 0) ||
        (Data.upgrades != null && Data.upgrades.Count > 0);

    public static void MarkSeen(string id)
    {
        if (!Data.seenBeats.Contains(id)) Data.seenBeats.Add(id);
        Save();
    }

    // Test için: kaydı tamamen sil (hikâyeyi baştan görmek istersen)
    public static void ResetAll()
    {
        Data = new SaveData();
        if (File.Exists(FilePath)) File.Delete(FilePath);
        Debug.Log("Kayıt sıfırlandı: " + FilePath);
    }
}
