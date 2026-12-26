using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class DokuKucult
{
    private static readonly HashSet<string> Buyukler = new HashSet<string>
    {
        "Otag", "OtagAcik", "OtagAralik", "KaburgaKemeri", "KapiKemeri", "RunPortali",
        "Cam", "Hus", "KutsalAgac", "KayaSutun", "Taht",
    };

    [MenuItem("Tamu/Doku Boyutlarını Küçült (Build Öncesi)")]
    public static void Kucult()
    {
        int degisen = 0;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Projects/Models", "Assets/_Projects/Textures" });
        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EditorUtility.DisplayProgressBar("Dokular", path, (float)i / guids.Length);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                int hedef = Hedef(path);
                bool yardimci = path.Contains("_MetalSmooth") || path.Contains("_Emission");
                if (yardimci) hedef = Mathf.Min(hedef, 512);

                bool degisti = false;
                if (ti.maxTextureSize != hedef) { ti.maxTextureSize = hedef; degisti = true; }
                if (ti.textureCompression != TextureImporterCompression.Compressed) { ti.textureCompression = TextureImporterCompression.Compressed; degisti = true; }
                if (!ti.crunchedCompression) { ti.crunchedCompression = true; ti.compressionQuality = 60; degisti = true; }
                if (degisti) { ti.SaveAndReimport(); degisen++; }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
        Debug.Log($"Doku küçültme: {guids.Length} dokudan {degisen} tanesi güncellendi.");
    }

    private static int Hedef(string path)
    {
        string[] p = path.Split('/');
        int i = System.Array.IndexOf(p, "Models");
        if (i < 0) return 1024;
        string grup = p.Length > i + 1 ? p[i + 1] : "";
        if (grup == "Props")
        {
            string ad = p.Length > i + 2 ? p[i + 2] : "";
            return Buyukler.Contains(ad) ? 2048 : 1024;
        }
        if (grup == "Weapons") return 2048;
        bool normal = path.Contains("_Normal");
        return normal ? 1024 : 2048;
    }
}
