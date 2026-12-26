using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class EkranAyarlari
{
    private const string QualityKey = "Kalite";

    private static readonly string[] Names = { "Düşük", "Orta", "Yüksek" };
    private static readonly float[] Scales = { 0.7f, 0.85f, 1f };
    private static readonly float[] ShadowFactor = { 0.35f, 0.6f, 1f };

    private static int level = 2;
    private static bool captured;
    private static float baseScale, baseShadow;
    private static int baseMsaa;

    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set => Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    public static int Quality
    {
        get => level;
        set
        {
            level = Mathf.Clamp(value, 0, Names.Length - 1);
            Apply();
            PlayerPrefs.SetInt(QualityKey, level);
        }
    }

    public static string QualityName => Names[level];

    private static UniversalRenderPipelineAsset Urp => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

    private static void Apply()
    {
        UniversalRenderPipelineAsset urp = Urp;
        if (urp == null) return;
        if (!captured)
        {
            captured = true;
            baseScale = urp.renderScale;
            baseShadow = urp.shadowDistance;
            baseMsaa = urp.msaaSampleCount;
        }
        urp.renderScale = baseScale * Scales[level];
        urp.shadowDistance = baseShadow * ShadowFactor[level];
        urp.msaaSampleCount = level == Names.Length - 1 ? baseMsaa : 1;
    }

    private static void Restore()
    {
        UniversalRenderPipelineAsset urp = Urp;
        if (!captured || urp == null) return;
        urp.renderScale = baseScale;
        urp.shadowDistance = baseShadow;
        urp.msaaSampleCount = baseMsaa;
        captured = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        level = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, Names.Length - 1), 0, Names.Length - 1);
        Apply();
        Application.quitting -= Restore;
        Application.quitting += Restore;
    }

    public static void Draw(GUIStyle label, GUIStyle button)
    {
        GUILayout.Label("Görüntü", label);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Fullscreen ? "Tam ekran: Açık" : "Tam ekran: Kapalı", button)) Fullscreen = !Fullscreen;
        if (GUILayout.Button($"Kalite: {QualityName}", button)) Quality = (Quality + 1) % Names.Length;
        GUILayout.EndHorizontal();
    }
}
