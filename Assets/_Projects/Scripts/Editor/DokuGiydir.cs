using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DokuGiydir
{
    private const string TexFolder = "Assets/_Projects/Textures/Yuzey";
    private const string MatFolder = "Assets/_Projects/Materials/Yuzey";
    private const string ScenePath = "Assets/_Projects/Scenes/";

    private static readonly string[] Arenalar = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    private class Doku
    {
        public string ad;
        public float tile;
        public float smooth;
        public bool emis;
        public float normal;
        public Doku(string ad, float tile, float smooth, bool emis = false, float normal = 1f)
        { this.ad = ad; this.tile = tile; this.smooth = smooth; this.emis = emis; this.normal = normal; }
    }

    private static readonly Doku ObaZemin = new Doku("ObaZemin", 5f, 0.1f);
    private static readonly Doku ObaYol = new Doku("ObaYol", 3f, 0.1f);
    private static readonly Doku ArenaZemin = new Doku("ArenaZemin", 5f, 0.15f, true);
    private static readonly Doku ArenaDuvar = new Doku("ArenaDuvar", 4f, 0.15f);
    private static readonly Doku TasZemin = new Doku("TasZemin", 3f, 0.2f);
    private static readonly Doku KuleDuvar = new Doku("KuleDuvar", 3f, 0.25f);
    private static readonly Doku Lav = new Doku("Lav", 4f, 0.5f, true);

    [MenuItem("Tamu/Zemin ve Duvar Dokularını Giydir")]
    public static void Hepsi()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string start = SceneManager.GetActiveScene().path;

        AyarlaDokular();

        Sahne(SceneFlow.Oba, ObaSahnesi);
        foreach (string a in Arenalar) Sahne(a, ArenaSahnesi);

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
        Debug.Log("Zemin, duvar ve lav dokuları giydirildi. Bir arena kurucusunu tekrar çalıştırırsan bu menüye de tekrar bas.");
    }

    public static void SadeceOba()
    {
        Scene s = SceneManager.GetActiveScene();
        if (s.name != SceneFlow.Oba) return;
        AyarlaDokular();
        ObaSahnesi(s);
        EditorSceneManager.MarkSceneDirty(s);
    }

    private static void Sahne(string ad, System.Action<Scene> islem)
    {
        string path = ScenePath + ad + ".unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Debug.LogWarning($"Doku: {path} yok."); return; }
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        islem(s);
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
    }

    private static void ObaSahnesi(Scene s)
    {
        foreach (GameObject root in s.GetRootGameObjects())
        {
            if (root.name != "--- Oba Environment ---") continue;
            Transform zemin = root.transform.Find("Zemin");
            if (zemin != null) Giydir(zemin.gameObject, ObaZemin);
        }

        foreach (GameObject root in s.GetRootGameObjects())
            if (root.name == "--- Oba Yollar ---") Object.DestroyImmediate(root);
        GameObject yollar = new GameObject("--- Oba Yollar ---");
        SceneManager.MoveGameObjectToScene(yollar, s);

        Yol(yollar, "Ocak_Toprak", new Vector3(0f, 0f, 0f), new Vector3(13f, 13f, 0f), true);
        Yol(yollar, "Yol_Portal", new Vector3(0f, 0f, 10.25f), new Vector3(3f, 7.5f, 0f), false);
        Yol(yollar, "Yol_Baslangic", new Vector3(0f, 0f, -8.5f), new Vector3(3f, 4f, 0f), false);
        Yol(yollar, "Yol_Demirci", new Vector3(-4.95f, 0f, -5.66f), new Vector3(2.5f, 5f, 0f), false, 41.2f);
        Yol(yollar, "Yol_Okculuk", new Vector3(7.9f, 0f, -5.3f), new Vector3(2.5f, 7f, 0f), false, 123.7f);
    }

    private static void Yol(GameObject parent, string ad, Vector3 pos, Vector3 size, bool yuvarlak, float yaw = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(yuvarlak ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        go.name = ad;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos + Vector3.up * 0.008f;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = yuvarlak ? new Vector3(size.x, 0.005f, size.y) : new Vector3(size.x, 0.01f, size.y);
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
        Giydir(go, ObaYol);
    }

    private static void ArenaSahnesi(Scene s)
    {
        foreach (GameObject root in s.GetRootGameObjects())
        {
            bool env = root.name.StartsWith("---") && root.name.Contains("Environment");
            bool lav = root.name.Contains("Lav");
            if (!env && !lav) continue;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                GameObject go = r.gameObject;
                if (PrefabUtility.IsPartOfPrefabInstance(go)) continue;
                MeshFilter mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Doku d = Sec(go);
                if (d != null) Giydir(go, d);
            }
        }
    }

    private static Doku Sec(GameObject go)
    {
        string n = go.name;
        string p = go.transform.parent != null ? go.transform.parent.name : "";
        if (n.Contains("Lav") || n.StartsWith("Lava")) return Lav;
        if (n.StartsWith("Wall_") || n.StartsWith("Duvar_")) return ArenaDuvar;
        if (n == "Ground" || n == "Zemin" || n.StartsWith("Kiyi_") || n == "Nehir_Yatagi") return ArenaZemin;
        if (p.StartsWith("Kule_") && (n == "Govde" || n == "Sahanlik" || n.StartsWith("Korkuluk"))) return KuleDuvar;
        if (go.GetComponent<Collider>() == null) return null;
        Bounds b = go.GetComponent<Renderer>().bounds;
        if (b.size.y > 2.5f && Mathf.Min(b.size.x, b.size.z) < 1.5f) return ArenaDuvar;
        return TasZemin;
    }

    private static void Giydir(GameObject go, Doku d)
    {
        MeshFilter mf = go.GetComponent<MeshFilter>();
        Renderer r = go.GetComponent<Renderer>();
        Undo.RecordObject(mf, "doku");
        Undo.RecordObject(r, "doku");
        mf.sharedMesh = DunyaUV(mf, d.tile);
        r.sharedMaterial = d == Lav ? LavMateryali() : Materyal(d);
    }

    private static Mesh DunyaUV(MeshFilter mf, float tile)
    {
        Mesh src = mf.sharedMesh;
        Mesh m = Object.Instantiate(src);
        m.name = src.name.Replace(" (Doku)", "").Replace("(Clone)", "") + " (Doku)";
        Vector3[] v = src.vertices;
        Vector3[] n = src.normals;
        Vector2[] uv = new Vector2[v.Length];
        Matrix4x4 l2w = mf.transform.localToWorldMatrix;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = l2w.MultiplyPoint3x4(v[i]);
            Vector3 nn = l2w.MultiplyVector(n.Length > i ? n[i] : Vector3.up).normalized;
            Vector3 a = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z));
            Vector2 w;
            if (a.y >= a.x && a.y >= a.z) w = new Vector2(p.x, p.z);
            else if (a.x >= a.z) w = new Vector2(p.z * Mathf.Sign(nn.x), p.y);
            else w = new Vector2(-p.x * Mathf.Sign(nn.z), p.y);
            uv[i] = w / tile;
        }
        m.uv = uv;
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    private static Material Materyal(Doku d)
    {
        if (cache.TryGetValue(d.ad, out Material c) && c != null) return c;
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/_Projects/Materials", "Yuzey");
        string path = $"{MatFolder}/M_{d.ad}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        Doldur(m, d);
        cache[d.ad] = m;
        return m;
    }

    private static Material LavMateryali()
    {
        if (cache.TryGetValue("Lav", out Material c) && c != null) return c;
        string guid = AssetDatabase.FindAssets("M_Lava t:Material").FirstOrDefault();
        Material m = guid != null ? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)) : null;
        if (m == null) return Materyal(Lav);
        Doldur(m, Lav);
        cache["Lav"] = m;
        return m;
    }

    private static void Doldur(Material m, Doku d)
    {
        Texture2D alb = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{d.ad}_Albedo.jpg");
        Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{d.ad}_Normal.png");
        m.SetTexture("_BaseMap", alb);
        m.SetColor("_BaseColor", Color.white);
        m.SetTextureScale("_BaseMap", Vector2.one);
        if (nor != null)
        {
            m.SetTexture("_BumpMap", nor);
            m.SetFloat("_BumpScale", d.normal);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Smoothness", d.smooth);
        m.SetFloat("_Metallic", 0f);
        if (d.emis)
        {
            Texture2D e = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{d.ad}_Emission.png");
            m.SetTexture("_EmissionMap", e);
            if (d != Lav) m.SetColor("_EmissionColor", new Color(1f, 0.6f, 0.3f) * 2f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
    }

    private static void AyarlaDokular()
    {
        foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool dirty = false;
            if (p.EndsWith("_Normal.png") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (ti.anisoLevel < 4) { ti.anisoLevel = 8; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
    }
}
