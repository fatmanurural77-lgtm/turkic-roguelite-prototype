using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Meshy'den gelen arena parçalarını (kaya, run taşı, örs, kemik...) tek tıkla oyuna hazırlar.
// Menü: Tamu > Arena Parçalarını Kur
//
// Her parça için:
//  1) FBX ayarı (materyal yok, ölçek 1), dokular (normal haritası, metalik/pürüzsüzlük doğrusal)
//  2) URP Lit materyal: renk + normal + metal/pürüzsüzlük + kor parıltısı (Emission)
//  3) Prefabs/Props/<Ad>.prefab: model + çarpışma kutusu + NavMeshObstacle (düşmanlar etrafından dolanır)
//
// NavMesh'i yeniden pişirmen GEREKMEZ: katı parçalar NavMeshObstacle ile NavMesh'i kendileri oyar.
// Süs parçaları (kemik, kül, zincir) çarpışmasız: içlerinden geçilir, NavMesh'e karışmaz.
//
// Yeni parça eklemek: Models/Props/<Ad>/ klasörüne dosyaları koy, aşağıdaki listeye bir satır ekle.
public static class ArenaPropSetup
{
    private enum Solid { None, Box, Trunk, Arch }   // Çarpışma: yok / kutu / sadece gövde (ağaç)

    private class Prop
    {
        public string name;
        public Solid solid;
        public float shrink;   // Kutuyu biraz küçült (0.85 = %85): kenarlara takılmak sinir bozucu olmasın
        public bool light;
        public Color glow = GlowColor;
        public Color lightColor = new Color(1f, 0.5f, 0.2f);
        public Prop(string name, Solid solid, float shrink = 0.85f, bool light = false)
        { this.name = name; this.solid = solid; this.shrink = shrink; this.light = light; }
    }

    // ================= Parçalar =================
    private static readonly Prop[] Props =
    {
        new Prop("KayaSutun",   Solid.Box),          // 3 m kor çatlaklı kaya sütunları: siper
        new Prop("KayaAlcak",   Solid.Box),          // Alçak kaya kümesi: üstünden zıplanır
        new Prop("RunTasi",     Solid.Box, 0.9f),    // 3.2 m Göktürk yazılı dikili taş
        new Prop("Ors",         Solid.Box, 0.9f),    // Kırık örs: alçak siper
        new Prop("KazikCit",    Solid.Box),          // Demir kazık çiti
        new Prop("KuruAgac",    Solid.Trunk),        // Kurumuş ağaç: sadece gövdesi çarpar
        new Prop("KemikYigini", Solid.None),         // Süs
        new Prop("KulYigini",   Solid.None),         // Süs
        new Prop("Zincir",      Solid.None),         // Süs: iki sütun arasına as
        new Prop("KapiKemeri",  Solid.Arch),
        new Prop("Mangal",      Solid.Box, 0.6f, light: true),
        new Prop("Balbal",      Solid.Box, 0.9f),
        new Prop("Kazan",       Solid.Box, 0.85f, light: true),
        new Prop("Totem",       Solid.Trunk),
        new Prop("Kafes",       Solid.None),
        new Prop("KaburgaKemeri", Solid.Arch),
        new Prop("Tug",         Solid.Trunk),
        new Prop("Taht",        Solid.Box, 0.85f),
        new Prop("Sandik",      Solid.Box, 0.9f),
        new Prop("Kristal",     Solid.Box, 0.7f, light: true),
        new Prop("KamDavulu",   Solid.None),
        new Prop("AtesCukuru",  Solid.Box, 0.85f, light: true),
        new Prop("Sadak",       Solid.None),
        new Prop("Eyer",        Solid.Box, 0.85f),
        new Prop("OdunYigini",  Solid.Box, 0.9f),
        new Prop("Otag",        Solid.Box, 0.85f),
        new Prop("OtagAcik",    Solid.Box, 0.85f),
        new Prop("OtagAralik",  Solid.Box, 0.85f),
        new Prop("OdulKaidesi", Solid.Box, 0.9f),
        new Prop("KimizTulumu", Solid.None),
        new Prop("KutKristali", Solid.None, light: true) { glow = new Color(1f, 0.75f, 0.3f) * 1.5f, lightColor = new Color(1f, 0.8f, 0.35f) },
        new Prop("Muska",       Solid.None),
        new Prop("KamAynasi",   Solid.None),
        new Prop("Karakus",     Solid.None),
        new Prop("Kostebek",    Solid.None),
        new Prop("AlcakMasa",   Solid.Box, 0.9f),
        new Prop("Kup",         Solid.Box, 0.85f),
        new Prop("RunPortali",  Solid.Arch),
        new Prop("KurtKorkuluk", Solid.Box, 0.95f),
        new Prop("Kancalar",    Solid.None),
        new Prop("Cam",         Solid.Trunk),
        new Prop("Hus",         Solid.Trunk),
        new Prop("KutsalAgac",  Solid.Trunk),
        new Prop("Mesale",      Solid.None, light: true),
    };

    public static bool SetupOne(string name)
    {
        if (!AssetDatabase.IsValidFolder(PrefabRoot)) AssetDatabase.CreateFolder("Assets/_Projects/Prefabs", "Props");
        foreach (Prop p in Props)
        {
            if (p.name != name) continue;
            bool ok = Setup(p);
            AssetDatabase.SaveAssets();
            return ok;
        }
        return false;
    }

    private const string ModelRoot = "Assets/_Projects/Models/Props";
    private const string PrefabRoot = "Assets/_Projects/Prefabs/Props";
    private static Color GlowColor => new Color(1f, 0.45f, 0.15f) * 4f;   // Kor turuncusu, HDR

    [MenuItem("Tamu/Arena Parçalarını Kur")]
    public static void SetupAll()
    {
        if (!AssetDatabase.IsValidFolder(PrefabRoot)) AssetDatabase.CreateFolder("Assets/_Projects/Prefabs", "Props");
        List<string> done = new List<string>();
        foreach (Prop p in Props)
            if (Setup(p)) done.Add(p.name);
        AssetDatabase.SaveAssets();
        Debug.Log($"Arena parçaları hazır ({done.Count}): {string.Join(", ", done)}. Prefabs/Props klasöründen sahneye sürükle.");
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(PrefabRoot);
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    private static bool Setup(Prop p)
    {
        string f = $"{ModelRoot}/{p.name}";
        string fbx = $"{f}/{p.name}.fbx";
        ModelImporter imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null) { Debug.LogWarning($"{fbx} bulunamadı, atlandı."); return false; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;   // Materyali biz veriyoruz
        imp.globalScale = 1f;                                            // Blender'da metre olarak ölçeklendi
        imp.SaveAndReimport();

        // --- Dokular ---
        CharacterModelSetup.MarkNormalMap($"{f}/{p.name}_Normal.png");
        TextureImporter ms = AssetImporter.GetAtPath($"{f}/{p.name}_MetalSmooth.png") as TextureImporter;
        if (ms != null && ms.sRGBTexture)   // Renk değil veri: doğrusal okunmalı
        {
            ms.sRGBTexture = false;
            ms.SaveAndReimport();
        }

        // --- Materyal ---
        Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{p.name}_Emission.png");
        Material mat = CharacterModelSetup.MakeLitMaterial($"{f}/M_{p.name}.mat",
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{p.name}_Albedo.jpg"),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{p.name}_Normal.png"),
            glow, p.glow);
        Texture2D msTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{p.name}_MetalSmooth.png");
        if (msTex != null)
        {
            mat.SetTexture("_MetallicGlossMap", msTex);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 0.8f);   // Haritadaki pürüzsüzlüğün çarpanı
        }
        EditorUtility.SetDirty(mat);

        // --- Prefab ---
        GameObject root = new GameObject(p.name);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
        model.name = "Model";
        foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        Bounds b = Measure(root);
        if (p.solid == Solid.Arch) AddArch(root, b);
        else if (p.solid != Solid.None) AddCollision(root, b, p);
        if (p.light) AddLight(root, b, p.lightColor);

        // NavMesh'i yeniden pişirirken bu parçayı yok say: katıysa Obstacle zaten oyuyor, süsse hiç karışmasın
        NavMeshModifier mod = root.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;

        GameObjectUtility.SetStaticEditorFlags(root,
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/{p.name}.prefab");
        Object.DestroyImmediate(root);
        return true;
    }

    private static void AddCollision(GameObject root, Bounds b, Prop p)
    {
        Vector3 size, center = b.center;
        if (p.solid == Solid.Trunk && (p.name == "Totem" || p.name == "Tug"))
        {
            size = new Vector3(0.4f, b.size.y, 0.4f);
            center = new Vector3(b.center.x, b.center.y, b.center.z);
        }
        else if (p.solid == Solid.Trunk)
        {
            // Ağaç: dalları değil sadece alt gövdeyi say. Gövde modelin ortasında, yerden 2 m.
            float w = p.name == "KutsalAgac" ? 1.4f : 0.7f;
            size = new Vector3(w, 2f, w);
            center = new Vector3(b.center.x, 1f, b.center.z);
        }
        else size = new Vector3(b.size.x * p.shrink, b.size.y, b.size.z * p.shrink);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;

        // Düşmanlar etrafından dolansın: NavMesh'i yerinde oyar (yeniden pişirmeye gerek yok)
        NavMeshObstacle obs = root.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Box;
        obs.center = center;
        obs.size = size;
        obs.carving = true;
        obs.carveOnlyStationary = true;
    }

    private static void AddArch(GameObject root, Bounds b)
    {
        float pillar = b.size.x * 0.25f;
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject leg = new GameObject(side < 0 ? "Sutun_Sol" : "Sutun_Sag");
            leg.transform.SetParent(root.transform, false);
            Vector3 center = new Vector3(b.center.x + side * (b.extents.x - pillar * 0.5f), b.center.y, b.center.z);
            Vector3 size = new Vector3(pillar, b.size.y, b.size.z * 0.85f);
            BoxCollider box = leg.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            NavMeshObstacle obs = leg.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = center;
            obs.size = size;
            obs.carving = true;
            obs.carveOnlyStationary = true;
        }
    }

    private static void AddLight(GameObject root, Bounds b, Color color)
    {
        GameObject go = new GameObject("Isik");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector3(b.center.x, b.max.y + 0.3f, b.center.z);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = 3f;
        l.range = 7f;
        l.shadows = LightShadows.None;
        go.AddComponent<AlevTitremesi>();
    }

    // Bütün mesh'leri kapsayan kutu, kökün koordinatlarında
    private static Bounds Measure(GameObject root)
    {
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;   // Kök (0,0,0)'da olduğu için dünya = kök koordinatı
    }

    // ================= Yerleştirme yardımcısı =================
    // Sahnede birkaç parça seç: her birini rastgele döndür ve %85-%115 arası boyla.
    // Aynı kaya 5 kez kopyalanınca kopya gibi görünmesin.
    [MenuItem("Tamu/Seçili Parçaları Karıştır %#r")]   // Kısayol: Ctrl+Shift+R
    public static void Scatter()
    {
        foreach (GameObject go in Selection.gameObjects)
        {
            Undo.RecordObject(go.transform, "Parçaları karıştır");
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
        }
    }

    [MenuItem("Tamu/Seçili Parçaları Karıştır %#r", true)]
    private static bool ScatterValid() => Selection.gameObjects.Length > 0;
}
