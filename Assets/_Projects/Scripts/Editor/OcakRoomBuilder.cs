using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editör aracı: açık olan arena kopyasını Ocak Odası'na çevirir.
// Menü: Tamu > Ocak Odasını Kur
//
// Ne yapar?
//  1) Eski "--- Environment ---" objesini siler (materyallerini önce alır)
//  2) Ortada 3 basamaklı bir tepe (zigurat), rampalar, siperler ve duvarlar kurar
//  3) Yükselen lavı (RisingLava + HazardZone) ekler
//  4) Doğma noktalarını basamaklara, çıkış kapılarını tepeye, oyuncuyu güney kenarına taşır, bir portal çifti koyar
//  5) Sahneyi Build listesine ekler
// Sonra sen: NavMeshSurface > Bake.  (C++ benzetmesi: elle yerleştirmek yerine sahneyi üreten bir "script")
public static class OcakRoomBuilder
{
    private const float Half = 24f;       // Arena yarı genişliği (48 x 48 m)
    private const float WallHeight = 16f;

    [MenuItem("Tamu/Ocak Odasını Kur")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SceneFlow.OcakRoom)
        {
            EditorUtility.DisplayDialog("Ocak Odası",
                $"Bu araç sadece '{SceneFlow.OcakRoom}' sahnesinde çalışır.\n\n" +
                "Project penceresinde ArenaScene_B'yi seç, Ctrl+D ile kopyala, adını " +
                $"'{SceneFlow.OcakRoom}' yap, çift tıklayıp aç ve tekrar dene.", "Tamam");
            return;
        }
        if (Object.FindFirstObjectByType<RisingLava>() != null &&
            !EditorUtility.DisplayDialog("Ocak Odası", "Bu sahnede zaten bir Ocak Odası var. Baştan kurulsun mu?", "Evet", "Vazgeç"))
            return;

        Undo.SetCurrentGroupName("Ocak Odasını Kur");

        // --- 1) Eski çevrenin materyallerini al, sonra sil ---
        Material floorMat = FindMaterial("Ground"), wallMat = FindMaterial("Wall_N"),
                 stoneMat = FindMaterial("Platform"), coverMat = FindMaterial("Cover_E"),
                 lavaMat = AssetMaterial("M_Lava") ?? FindMaterial("Lava_1");
        stoneMat = stoneMat ? stoneMat : floorMat;
        coverMat = coverMat ? coverMat : stoneMat;
        wallMat = wallMat ? wallMat : stoneMat;

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "--- Environment ---" || root.name == "--- Ocak Environment ---" || root.name == "Ocak Lavı" ||
                root.name == "--- Portallar ---")
                Undo.DestroyObjectImmediate(root);

        // --- 2) Yeni çevre ---
        GameObject env = new GameObject("--- Ocak Environment ---");
        Undo.RegisterCreatedObjectUndo(env, "env");
        NavMeshSurface surface = env.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;   // Sadece bu objenin altındakiler: lav NavMesh'e girmez

        // Zemin ve duvarlar
        Box("Zemin", env, new Vector3(0, -0.5f, 0), new Vector3(Half * 2 + 2, 1, Half * 2 + 2), floorMat);
        Box("Duvar_K", env, new Vector3(0, WallHeight / 2, Half + 0.5f), new Vector3(Half * 2 + 2, WallHeight, 1), wallMat);
        Box("Duvar_G", env, new Vector3(0, WallHeight / 2, -Half - 0.5f), new Vector3(Half * 2 + 2, WallHeight, 1), wallMat);
        Box("Duvar_D", env, new Vector3(Half + 0.5f, WallHeight / 2, 0), new Vector3(1, WallHeight, Half * 2 + 2), wallMat);
        Box("Duvar_B", env, new Vector3(-Half - 0.5f, WallHeight / 2, 0), new Vector3(1, WallHeight, Half * 2 + 2), wallMat);

        // Basamaklı tepe: 2.5 m, 5 m, 7.5 m. Lav sırayla zemini, 1. ve 2. basamağı doldurur; zirve güvenli.
        Box("Basamak_1", env, new Vector3(0, 1.25f, 0), new Vector3(26, 2.5f, 26), stoneMat);
        Box("Basamak_2", env, new Vector3(0, 2.5f, 0), new Vector3(16, 5f, 16), stoneMat);
        Box("Zirve", env, new Vector3(0, 3.75f, 0), new Vector3(8, 7.5f, 8), stoneMat);

        // Rampalar: zeminden 1. basamağa kuzey/güney, 1'den 2'ye doğu/batı, 2'den zirveye kuzey/güney (sarmal tırmanış)
        Ramp("Rampa_G1", env, new Vector3(0, 0, -19.5f), new Vector3(0, 2.5f, -13), 3.2f, stoneMat);
        Ramp("Rampa_K1", env, new Vector3(0, 0, 19.5f), new Vector3(0, 2.5f, 13), 3.2f, stoneMat);
        Ramp("Rampa_D2", env, new Vector3(13, 2.5f, 0), new Vector3(8, 5f, 0), 3f, stoneMat);
        Ramp("Rampa_B2", env, new Vector3(-13, 2.5f, 0), new Vector3(-8, 5f, 0), 3f, stoneMat);
        Ramp("Rampa_G3", env, new Vector3(0, 5f, -8), new Vector3(0, 7.5f, -4), 2.8f, stoneMat);
        Ramp("Rampa_K3", env, new Vector3(0, 5f, 8), new Vector3(0, 7.5f, 4), 2.8f, stoneMat);

        // Siperler: zeminde okçulara karşı, 1. basamakta köşelerde
        foreach (Vector3 p in new[] { new Vector3(18, 0, 6), new Vector3(-18, 0, -6), new Vector3(6, 0, -18), new Vector3(-6, 0, 18),
                                       new Vector3(17, 0, -15), new Vector3(-17, 0, 15) })
            Box("Siper", env, p + Vector3.up * 0.7f, new Vector3(2.5f, 1.4f, 2.5f), coverMat);
        foreach (Vector3 p in new[] { new Vector3(10.5f, 2.5f, 10.5f), new Vector3(-10.5f, 2.5f, -10.5f) })
            Box("Siper", env, p + Vector3.up * 0.7f, new Vector3(1.8f, 1.4f, 1.8f), coverMat);

        // --- 3) Yükselen lav ---
        GameObject lava = Box("Ocak Lavı", null, new Vector3(0, -0.3f - 6f, 0), new Vector3(Half * 2, 12f, Half * 2), lavaMat);
        lava.GetComponent<Collider>().isTrigger = true;
        Rigidbody rb = lava.AddComponent<Rigidbody>();   // Hareket eden trigger için: oyuncuya değdiği anlaşılsın
        rb.isKinematic = true;
        rb.useGravity = false;
        lava.AddComponent<HazardZone>();
        lava.AddComponent<RisingLava>();

        // --- 4) Doğma noktaları, kapılar, oyuncu ---
        WaveManager wm = Object.FindFirstObjectByType<WaveManager>();
        SerializedObject so = wm != null ? new SerializedObject(wm) : null;

        Transform spRoot = so?.FindProperty("spawnPointsRoot").objectReferenceValue as Transform;
        if (spRoot != null)
        {
            for (int i = spRoot.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(spRoot.GetChild(i).gameObject);
            var points = new List<Vector3>();
            for (int i = 0; i < 8; i++)   // Zemin halkası
            {
                float a = i * Mathf.PI / 4f + 0.3f;
                points.Add(new Vector3(Mathf.Cos(a) * 19f, 0, Mathf.Sin(a) * 19f));
            }
            points.AddRange(new[] { new Vector3(10.5f, 2.5f, -6), new Vector3(-10.5f, 2.5f, 6),     // 1. basamak
                                    new Vector3(6, 2.5f, 10.5f), new Vector3(-6, 2.5f, -10.5f),
                                    new Vector3(6, 5f, 5), new Vector3(-6, 5f, -5) });              // 2. basamak
            int n = 1;
            foreach (Vector3 p in points)
            {
                GameObject sp = new GameObject($"SP_{n++}");
                Undo.RegisterCreatedObjectUndo(sp, "sp");
                sp.transform.SetParent(spRoot, false);
                sp.transform.position = p;
            }
        }
        else Debug.LogWarning("OcakRoomBuilder: WaveManager'ın Spawn Points Root'u bulunamadı.");

        // Kapılar zirvede: dayanınca tepeden çıkılır
        var doors = new List<GameObject>();
        if (so != null)
        {
            if (so.FindProperty("exitDoor").objectReferenceValue is GameObject d0) doors.Add(d0);
            SerializedProperty extra = so.FindProperty("extraExitDoors");
            for (int i = 0; i < extra.arraySize; i++)
                if (extra.GetArrayElementAtIndex(i).objectReferenceValue is GameObject d) doors.Add(d);
        }
        float[] doorX = { -2.2f, 2.2f, 0f };
        for (int i = 0; i < doors.Count && i < doorX.Length; i++)
        {
            Undo.RecordObject(doors[i].transform, "door");
            doors[i].transform.position = new Vector3(doorX[i], 7.5f + doors[i].transform.localScale.y * 0.5f, 1.8f);
            doors[i].transform.rotation = Quaternion.identity;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Player")
            {
                Undo.RecordObject(root.transform, "player");
                root.transform.SetPositionAndRotation(new Vector3(0, 1f, -21f), Quaternion.identity);
            }
            if (root.name == "BossSpawnPoint")
            {
                Undo.RecordObject(root.transform, "boss");
                root.transform.position = new Vector3(0, 7.5f, 0);
            }
        }

        // Işınlanma portalı: güneydoğu zemin köşesinden kuzeybatıdaki 1. basamağa kaçış yolu.
        // Lav zemini doldurmadan önce kullanışlı; 2. yükselişte (1. basamak dolunca) işe yaramaz olur.
        PortalTools.CreatePair(new Vector3(19f, 0f, -19f), Quaternion.LookRotation(new Vector3(-1f, 0f, 1f)),
                               new Vector3(-10.5f, 2.5f, 10.5f), Quaternion.LookRotation(new Vector3(1f, 0f, -1f)),
                               PortalTools.FindOrCreateRoot().transform);

        // --- 5) Build listesi ---
        AddToBuild(scene.path);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = env;
        EditorUtility.DisplayDialog("Ocak Odası kuruldu",
            "Şimdi:\n\n1) Hierarchy'de '--- Ocak Environment ---' seçili. Inspector'da NavMeshSurface > Bake'e bas.\n" +
            "2) Ctrl+S ile sahneyi kaydet.\n3) Play: 60 saniye dayan!", "Tamam");
    }

    // ------------------------------------------------------------------ yardımcılar

    private static GameObject Box(string name, GameObject parent, Vector3 center, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent.transform, false);
        go.transform.position = center;
        go.transform.localScale = size;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = parent != null;   // Lav hareket ediyor: static olmasın
        return go;
    }

    // İki noktayı (alt uç, üst uç) birleştiren eğik bir rampa. Üst yüzeyi tam bu iki noktadan geçer,
    // uçları biraz uzatılır ki zemine ve basamağa gömülsün (aradaki çıkıntıya takılmayasın).
    private static void Ramp(string name, GameObject parent, Vector3 low, Vector3 high, float width, Material mat)
    {
        const float thickness = 0.4f, overlap = 0.6f;
        Vector3 dir = (high - low).normalized;
        Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
        Vector3 up = rot * Vector3.up;
        float length = Vector3.Distance(low, high) + overlap * 2f;
        Vector3 center = (low + high) * 0.5f - up * (thickness * 0.5f);

        GameObject go = Box(name, parent, center, new Vector3(width, thickness, length), mat);
        go.transform.rotation = rot;
    }

    private static Material FindMaterial(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        Renderer r = go != null ? go.GetComponent<Renderer>() : null;
        return r != null ? r.sharedMaterial : null;
    }

    private static Material AssetMaterial(string assetName)
    {
        string guid = AssetDatabase.FindAssets($"{assetName} t:Material").FirstOrDefault();
        return guid == null ? null : AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
    }

    private static void AddToBuild(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log($"OcakRoomBuilder: {path} Build listesine eklendi.");
    }
}
