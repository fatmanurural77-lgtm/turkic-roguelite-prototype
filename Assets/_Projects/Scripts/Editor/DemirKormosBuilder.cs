using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menü: Tamu > Demir Körmös Prefabını Oluştur
//  1) Prefabs/Enemy.prefab'ı kopyalar, Enemy script'ini DemirKormos ile değiştirir,
//     önüne kalkan takar, demir renkli materyaller verir -> Prefabs/DemirKormos.prefab
//  2) Bütün arena sahnelerindeki WaveManager'ın "Shield Prefab" alanına bu prefab'ı atar.
// Tekrar çalıştırırsan prefab'ı baştan kurar (güvenli).
public static class DemirKormosBuilder
{
    private const string SourcePrefab = "Assets/_Projects/Prefabs/Enemy.prefab";
    private const string TargetPrefab = "Assets/_Projects/Prefabs/DemirKormos.prefab";
    private const string MatFolder = "Assets/_Projects/Materials";

    [MenuItem("Tamu/Demir Körmös Prefabını Oluştur")]
    private static void Build()
    {
        // Açık sahnede kaydedilmemiş değişiklik varsa önce sor (sahneler arasında gezeceğiz)
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab);
        if (source == null)
        {
            EditorUtility.DisplayDialog("Demir Körmös", SourcePrefab + " bulunamadı.", "Tamam");
            return;
        }

        Material body  = MakeMaterial("M_DemirKormos_Govde",  new Color(0.20f, 0.20f, 0.23f), 0.6f, 0.35f, Color.black);
        Material iron  = MakeMaterial("M_DemirKormos_Kalkan", new Color(0.36f, 0.34f, 0.33f), 0.85f, 0.5f, Color.black);
        Material rivet = MakeMaterial("M_DemirKormos_Percin", new Color(0.55f, 0.50f, 0.45f), 0.9f, 0.6f, Color.black);
        Material ember = MakeMaterial("M_DemirKormos_Kor",    new Color(1f, 0.4f, 0.05f), 0f, 0.3f, new Color(1f, 0.35f, 0.05f) * 3f);

        // --- Prefab'ı kur ---
        GameObject go = Object.Instantiate(source);
        go.name = "DemirKormos";
        go.transform.position = Vector3.zero;
        Object.DestroyImmediate(go.GetComponent<Enemy>());
        DemirKormos dk = go.AddComponent<DemirKormos>();

        // Körmös'ün 3D modeli varsa onu çıkar: Demir Körmös kendi modeli gelene kadar kapsül kalır
        Transform kormosModel = go.transform.Find("Model");
        if (kormosModel != null) Object.DestroyImmediate(kormosModel.gameObject);
        go.GetComponent<MeshRenderer>().enabled = true;
        go.GetComponent<MeshRenderer>().sharedMaterial = body;
        go.transform.localScale = new Vector3(1.1f, 1f, 1.1f);   // Biraz daha iri (boyu aynı: NavMesh uyumlu)

        UnityEngine.AI.NavMeshAgent agent = go.GetComponent<UnityEngine.AI.NavMeshAgent>();
        agent.speed = 2.6f;          // Körmös 4.5: ağır yürür
        agent.acceleration = 6f;
        agent.radius = 0.65f;

        // Kalkan: gövdenin önünde dikdörtgen demir levha. Üst kenarı göz hizasının altında (kafa açık).
        Transform shield = Part(go.transform, "Kalkan", PrimitiveType.Cube, new Vector3(0f, -0.2f, 0.62f),
                                new Vector3(1.05f, 1.25f, 0.14f), iron, keepCollider: true);
        // Kenar bantları ve perçinler (Temir Han'ın işi: kenarlar kıvrık, ortası kalın)
        Part(shield, "UstBant", PrimitiveType.Cube, new Vector3(0f, 0.47f, 0.6f), new Vector3(1.04f, 0.07f, 0.6f), rivet);
        Part(shield, "AltBant", PrimitiveType.Cube, new Vector3(0f, -0.47f, 0.6f), new Vector3(1.04f, 0.07f, 0.6f), rivet);
        Part(shield, "Gobek", PrimitiveType.Sphere, new Vector3(0f, 0.05f, 0.55f), new Vector3(0.28f, 0.24f, 1.6f), rivet);
        // Ocağın izi: kalkanın ortasında dikey kızıl bir yarık (karanlıkta parlar)
        Part(shield, "KorIzi", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.6f), new Vector3(0.05f, 0.35f, 0.3f), ember);

        SerializedObject so = new SerializedObject(dk);
        so.FindProperty("shield").objectReferenceValue = shield;
        so.FindProperty("maxHealth").intValue = 9;    // Körmös 5
        so.FindProperty("gibCount").intValue = 10;
        so.FindProperty("glowingEyes").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, TargetPrefab);
        Object.DestroyImmediate(go);

        // --- Arena sahnelerine ata ---
        string startScene = EditorSceneManager.GetActiveScene().path;
        List<string> done = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (!s.path.Contains("ArenaScene")) continue;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            WaveManager wm = Object.FindFirstObjectByType<WaveManager>();
            if (wm == null) continue;

            SerializedObject wso = new SerializedObject(wm);
            wso.FindProperty("shieldPrefab").objectReferenceValue = prefab.GetComponent<DemirKormos>();
            wso.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            done.Add(scene.name);
        }
        if (!string.IsNullOrEmpty(startScene)) EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log($"Demir Körmös hazır: {TargetPrefab}. WaveManager'a atandı: {string.Join(", ", done)}");
    }

    // Collider'sız (isteğe bağlı collider'lı) basit bir parça
    private static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 localPos,
                                  Vector3 localScale, Material mat, bool keepCollider = false)
    {
        GameObject p = GameObject.CreatePrimitive(type);
        p.name = name;
        if (!keepCollider) Object.DestroyImmediate(p.GetComponent<Collider>());
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = localScale;
        p.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return p.transform;
    }

    private static Material MakeMaterial(string name, Color color, float metallic, float smoothness, Color emission)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }
}
