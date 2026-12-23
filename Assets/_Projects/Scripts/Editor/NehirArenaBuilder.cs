using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editör aracı: ArenaScene_B'yi "Lav Nehri" arenasına çevirir.
// Menü: Tamu > Lav Nehri Arenasını Kur   (sadece ArenaScene_B açıkken çalışır)
//
// Düzen (40 x 40 m, kuzey = +Z):
//   Güney kıyı  : oyuncu buradan başlar; iki köşede rampayla çıkılan kule (okçu mevzisi)
//   Lav nehri   : arenayı doğu-batı yönünde ikiye böler (6 m)
//   3 köprü     : batı (dar), orta (geniş), doğu (dar). Düşmanlar SADECE köprülerden geçer.
//   Kuzey kıyı  : ortada yükseltilmiş bir set (okçular sever), çıkış kapıları kuzey duvarında
//   Portal çifti: güneybatı <-> kuzeydoğu köşe (nehri atlamanın gizli yolu)
//
// Ne yapar?
//  1) Eski "--- Environment ---" ve portalları siler (zemin/duvar/lav materyallerini önce alır)
//  2) Kıyıları, nehri, köprüleri, seti, duvarları kurar
//  3) Doğma noktalarını, kapıları, oyuncuyu, portalı yerleştirir
// Sonra sen: "--- Nehir Environment ---" seç > NavMeshSurface > Bake, Ctrl+S, Play.
//
// NavMesh hilesi: Lav ve nehir yatağı NavMeshSurface objesinin ALTINDA DEĞİL. Surface sadece kendi
// çocuklarını topladığı için (CollectObjects.Children) nehrin üstünde NavMesh oluşmaz:
// düşmanlar nehre giremez, karşıya geçmek için köprüye yönelmek zorunda kalır.
public static class NehirArenaBuilder
{
    private const float Half = 20f;        // Arena yarı genişliği (40 x 40 m)
    private const float WallHeight = 8f;
    private const float RiverHalf = 3f;    // Nehir: z = -3 .. +3

    // Güney kuleleri (oyuncunun tarafı). Değiştirip menüye tekrar basabilirsin.
    private const float TowerHeight = 3.5f;   // Tepe yüksekliği (m)
    private const float TowerSize = 4f;       // Tepenin eni-boyu (m)
    private const float RailHeight = 0.8f;    // Tepedeki korkuluk: ok atarken siper

    [MenuItem("Tamu/Lav Nehri Arenasını Kur")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SceneFlow.ArenaB)
        {
            EditorUtility.DisplayDialog("Lav Nehri", $"Bu araç sadece '{SceneFlow.ArenaB}' sahnesinde çalışır. Önce o sahneyi aç.", "Tamam");
            return;
        }
        if (GameObject.Find("--- Nehir Environment ---") != null &&
            !EditorUtility.DisplayDialog("Lav Nehri", "Bu sahnede zaten bir nehir arenası var. Baştan kurulsun mu?\n" +
                                         "(Kendi yerleştirdiğin süs parçaları silinmez.)", "Evet", "Vazgeç"))
            return;

        Undo.SetCurrentGroupName("Lav Nehri Arenasını Kur");

        // --- 1) Eski çevrenin materyallerini al, sonra sil ---
        Material floorMat = FindMaterial("Ground") ?? FindMaterial("Kiyi_Guney"),
                 wallMat = FindMaterial("Wall_N") ?? FindMaterial("Duvar_K"),
                 stoneMat = FindMaterial("Platform") ?? FindMaterial("Set"),
                 lavaMat = AssetMaterial("M_Lava") ?? FindMaterial("Lava_1") ?? FindMaterial("Nehir Lavı");
        stoneMat = stoneMat ? stoneMat : floorMat;
        wallMat = wallMat ? wallMat : stoneMat;

        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "--- Environment ---" || root.name == "--- Nehir Environment ---" ||
                root.name == "Nehir Lavı" || root.name == "--- Portallar ---")
                Undo.DestroyObjectImmediate(root);

        // --- 2) Yeni çevre ---
        GameObject env = new GameObject("--- Nehir Environment ---");
        Undo.RegisterCreatedObjectUndo(env, "env");
        NavMeshSurface surface = env.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;

        float edge = Half + 1f;                           // Zemin duvarların altına kadar uzansın
        float bankDepth = edge - RiverHalf;               // Bir kıyının kuzey-güney uzunluğu
        float bankCenter = RiverHalf + bankDepth / 2f;
        Box("Kiyi_Guney", env, new Vector3(0, -0.5f, -bankCenter), new Vector3(edge * 2, 1, bankDepth), floorMat);
        Box("Kiyi_Kuzey", env, new Vector3(0, -0.5f, bankCenter), new Vector3(edge * 2, 1, bankDepth), floorMat);

        Box("Duvar_K", env, new Vector3(0, WallHeight / 2, Half + 0.5f), new Vector3(Half * 2 + 2, WallHeight, 1), wallMat);
        Box("Duvar_G", env, new Vector3(0, WallHeight / 2, -Half - 0.5f), new Vector3(Half * 2 + 2, WallHeight, 1), wallMat);
        Box("Duvar_D", env, new Vector3(Half + 0.5f, WallHeight / 2, 0), new Vector3(1, WallHeight, Half * 2 + 2), wallMat);
        Box("Duvar_B", env, new Vector3(-Half - 0.5f, WallHeight / 2, 0), new Vector3(1, WallHeight, Half * 2 + 2), wallMat);

        // Köprüler: üst yüzü kıyıdan 0.2 m yüksek (basamak gibi çıkılır), iki kıyıya 1 m gömülü
        float bridgeLen = RiverHalf * 2 + 2f;
        Box("Kopru_Bati", env, new Vector3(-12, 0.05f, 0), new Vector3(3f, 0.3f, bridgeLen), stoneMat);
        Box("Kopru_Orta", env, new Vector3(0, 0.05f, 0), new Vector3(5f, 0.3f, bridgeLen), stoneMat);
        Box("Kopru_Dogu", env, new Vector3(12, 0.05f, 0), new Vector3(3f, 0.3f, bridgeLen), stoneMat);

        // Kuzey set: 1.2 m yüksek, doğu ve batıdan rampa. Okçular buradan nehri görür.
        Box("Set", env, new Vector3(0, 0.6f, 11.5f), new Vector3(12, 1.2f, 5), stoneMat);
        Ramp("Rampa_Set_D", env, new Vector3(9.5f, 0, 11.5f), new Vector3(6f, 1.2f, 11.5f), 3f, stoneMat);
        Ramp("Rampa_Set_B", env, new Vector3(-9.5f, 0, 11.5f), new Vector3(-6f, 1.2f, 11.5f), 3f, stoneMat);

        // Güney köşe kuleleri: nehri ve köprüleri gören okçu mevzileri
        Tower("Kule_Bati", env, -1f, stoneMat);
        Tower("Kule_Dogu", env, 1f, stoneMat);

        // --- Lav nehri (NavMeshSurface'in DIŞINDA) ---
        GameObject river = new GameObject("Nehir Lavı");
        Undo.RegisterCreatedObjectUndo(river, "river");
        // Yatak: üstünde yürünebilir ama yanarsın. Lavın 5 cm altında.
        Box("Nehir_Yatagi", river, new Vector3(0, -0.6f, 0), new Vector3(edge * 2, 1f, RiverHalf * 2 + 0.2f), floorMat);
        // Lav: üst yüzü kıyıdan 5 cm aşağıda; içinde duran yanar, köprüdeki yanmaz (HazardZone.safeHeight)
        GameObject lava = Box("Lav", river, new Vector3(0, -0.3f, 0), new Vector3(edge * 2, 0.5f, RiverHalf * 2), lavaMat);
        // Hasar kutusu görünen lavdan çok daha yüksek: karakter kontrolcüsü yerden ~8 cm havada durur
        // (skin width), ince bir kutuya hiç değmezdi. Köprüde yanmamayı HazardZone sağlar: kutuya değil,
        // görünen yüzeye bakarak "ayaklar yüzeyin üstünde mi" diye kontrol eder.
        BoxCollider lavaTrigger = lava.GetComponent<BoxCollider>();
        lavaTrigger.isTrigger = true;
        lavaTrigger.center = new Vector3(0f, 1.5f, 0f);   // Yerel: -0.5 .. 3.5  ->  dünya: lav tabanı .. 1.5 m yukarı
        lavaTrigger.size = new Vector3(1f, 4f, 1f);
        lava.AddComponent<HazardZone>();

        // --- 3) Doğma noktaları, kapılar, oyuncu ---
        WaveManager wm = Object.FindFirstObjectByType<WaveManager>();
        SerializedObject so = wm != null ? new SerializedObject(wm) : null;

        Transform spRoot = so?.FindProperty("spawnPointsRoot").objectReferenceValue as Transform;
        if (spRoot != null)
        {
            for (int i = spRoot.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(spRoot.GetChild(i).gameObject);
            // Çoğu kuzeyde (karşı kıyı): düşman köprüye yürüyerek gelsin. İkisi güney kanatlarda: arkanı kollamak gerek.
            Vector3[] points =
            {
                new Vector3(-15, 0, 9), new Vector3(15, 0, 9), new Vector3(-8, 0, 17), new Vector3(8, 0, 17),
                new Vector3(0, 1.2f, 11.5f), new Vector3(-4, 0, 6), new Vector3(4, 0, 6),
                new Vector3(-17, 0, -6), new Vector3(17, 0, -6),
            };
            int n = 1;
            foreach (Vector3 p in points)
            {
                GameObject sp = new GameObject($"SP_{n++}");
                Undo.RegisterCreatedObjectUndo(sp, "sp");
                sp.transform.SetParent(spRoot, false);
                sp.transform.position = p;
            }
        }
        else Debug.LogWarning("NehirArenaBuilder: WaveManager'ın Spawn Points Root'u bulunamadı.");

        // Kapılar kuzey duvarında: oda bitince nehri geçip çıkacaksın
        var doors = new List<GameObject>();
        if (so != null)
        {
            if (so.FindProperty("exitDoor").objectReferenceValue is GameObject d0) doors.Add(d0);
            SerializedProperty extra = so.FindProperty("extraExitDoors");
            for (int i = 0; extra != null && i < extra.arraySize; i++)
                if (extra.GetArrayElementAtIndex(i).objectReferenceValue is GameObject d) doors.Add(d);
        }
        float[] doorX = { -6f, 6f, 0f };
        for (int i = 0; i < doors.Count && i < doorX.Length; i++)
        {
            Undo.RecordObject(doors[i].transform, "door");
            doors[i].transform.position = new Vector3(doorX[i], doors[i].transform.localScale.y * 0.5f, Half - 0.3f);
            doors[i].transform.rotation = Quaternion.identity;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Player")
            {
                Undo.RecordObject(root.transform, "player");
                root.transform.SetPositionAndRotation(new Vector3(0, 1f, -16f), Quaternion.identity);
            }
            if (root.name == "BossSpawnPoint")
            {
                Undo.RecordObject(root.transform, "boss");
                root.transform.position = new Vector3(0, 1.2f, 11.5f);
            }
        }

        // Portal: güneybatıdan kuzeydoğu köşeye. Köprüyü tutan düşmanları atlatmanın yolu.
        PortalTools.CreatePair(new Vector3(-8f, 0f, -18f), Quaternion.LookRotation(new Vector3(1f, 0f, 1f)),
                               new Vector3(17f, 0f, 17f), Quaternion.LookRotation(new Vector3(-1f, 0f, -1f)),
                               PortalTools.FindOrCreateRoot().transform);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = env;
        EditorUtility.DisplayDialog("Lav Nehri kuruldu",
            "Şimdi:\n\n1) Hierarchy'de '--- Nehir Environment ---' seçili. Inspector'da NavMeshSurface > Bake'e bas.\n" +
            "2) Ctrl+S ile sahneyi kaydet.\n3) Play ve test et: düşmanlar köprülerden geçiyor mu?\n" +
            "4) Sonra süs parçalarıyla giydir.", "Tamam");
    }

    // Kule: köşede bir taş blok ve ona iki kollu bir rampa.
    //   side = -1 batı kulesi, +1 doğu kulesi (doğudaki batının aynadaki görüntüsü).
    //   Yol: merkezden kuleye doğru kuzey yüzü boyunca 1. rampa -> köşede sahanlık ->
    //        dış yüz boyunca güneye 2. rampa -> tepe. Karakter merdiven çıkamadığı için rampa.
    //
    //   Yukarıdan (batı kulesi):        duvar |
    //                                         | [sahanlık][==== 1. rampa ====>  (merkeze)
    //                                         | [  2.  ][      KULE      ]
    //                                         | [rampa ][      TEPESİ    ]
    //                                         | [  v   ][                ]
    private static void Tower(string name, GameObject parent, float side, Material mat)
    {
        float s = TowerSize, h = TowerHeight, mid = h / 2f;
        const float lane = 2f;                         // Rampa genişliği
        float cx = side * 15f, cz = -13f;              // Kule merkezi
        float outer = cx + side * (s / 2f + lane / 2f);  // Dış yüzdeki rampanın ekseni (duvar tarafı)
        float north = cz + s / 2f + lane / 2f;         // Kuzey yüzdeki rampanın ekseni (nehir tarafı)

        GameObject root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, name);
        root.transform.SetParent(parent.transform, false);

        Box("Govde", root, new Vector3(cx, h / 2f, cz), new Vector3(s, h, s), mat);

        // 1. rampa: merkez tarafından köşeye, yarı yüksekliğe
        Ramp("Rampa_1", root, new Vector3(cx - side * (s / 2f + 4.5f), 0, north),
                              new Vector3(cx + side * (s / 2f), mid, north), lane, mat);
        // Sahanlık: köşede yarı yükseklikte, dış yüz boyunca uzanıyor. 2. rampa bunun üstüne oturur,
        // böylece rampanın altında oyuncunun ya da düşmanın sıkışacağı bir boşluk kalmaz.
        float landSouth = cz - s / 2f, landNorth = north + lane / 2f;
        Box("Sahanlik", root, new Vector3(outer, mid / 2f, (landSouth + landNorth) / 2f),
                              new Vector3(lane, mid, landNorth - landSouth), mat);
        // 2. rampa: dış yüz boyunca güneye, tepeye
        Ramp("Rampa_2", root, new Vector3(outer, mid, north - lane / 2f),
                              new Vector3(outer, h, cz - s / 2f), lane, mat);

        // Korkuluk: tepenin kuzey (nehir) ve iç (merkez) kenarında
        float rail = 0.3f, ry = h + RailHeight / 2f;
        Box("Korkuluk_K", root, new Vector3(cx, ry, cz + s / 2f - rail / 2f), new Vector3(s, RailHeight, rail), mat);
        Box("Korkuluk_Ic", root, new Vector3(cx - side * (s / 2f - rail / 2f), ry, cz - rail / 2f),
                                 new Vector3(rail, RailHeight, s - rail), mat);
    }

    // ------------------------------------------------------------------ yardımcılar
    // (OcakRoomBuilder'dakilerin aynısı. İki araç da kendi kopyasını taşıyor ki biri değişince öbürü bozulmasın.)

    private static GameObject Box(string name, GameObject parent, Vector3 center, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent.transform, false);
        go.transform.position = center;
        go.transform.localScale = size;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        go.isStatic = true;
        return go;
    }

    // İki noktayı birleştiren eğik rampa: üst yüzü tam bu noktalardan geçer, uçları biraz gömülür.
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
}
