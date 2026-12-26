using UnityEngine;

public static class EkranAyarlari
{
    private const string QualityKey = "Quality";

    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set => Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    public static int Quality
    {
        get => QualitySettings.GetQualityLevel();
        set
        {
            int q = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(q, true);
            PlayerPrefs.SetInt(QualityKey, q);
        }
    }

    public static string QualityName => QualitySettings.names[Quality];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        if (PlayerPrefs.HasKey(QualityKey))
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt(QualityKey), 0, QualitySettings.names.Length - 1), true);
    }

    public static void Draw(GUIStyle label, GUIStyle button)
    {
        GUILayout.Label("Görüntü", label);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Fullscreen ? "Tam ekran: Açık" : "Tam ekran: Kapalı", button)) Fullscreen = !Fullscreen;
        if (GUILayout.Button($"Kalite: {QualityName}", button)) Quality = (Quality + 1) % QualitySettings.names.Length;
        GUILayout.EndHorizontal();
    }
}