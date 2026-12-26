using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class YeniDusmanSetup
{
    private const string PropFolder = "Assets/_Projects/Prefabs/Props";
    private const string PrefabFolder = "Assets/_Projects/Prefabs";
    private const string MatFolder = "Assets/_Projects/Materials";
    private static readonly string[] Arenas = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    [MenuItem("Tamu/Model Kur/Karakuş ve Köstebek Düşmanları")]
    public static void Kur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/Karakus.prefab") == null) ArenaPropSetup.SetupAll();

        GameObject karakus = Karakus();
        GameObject kostebek = Kostebek();
        if (karakus == null || kostebek == null) return;

        string start = SceneManager.GetActiveScene().path;
        foreach (string a in Arenas) Bagla(a, karakus, kostebek);
        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
        Debug.Log("Karakuş ve Köstebek kuruldu ve arenalara bağlandı.");
    }

    private static GameObject Govde(string prop, Transform parent, float hedef, bool genislik)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/{prop}.prefab");
        if (asset == null) { Debug.LogError($"{prop} prop prefabı yok."); return null; }

        GameObject body = new GameObject("Body");
        body.transform.SetParent(parent, false);
        GameObject holder = new GameObject("Model");
        holder.transform.SetParent(body.transform, false);

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (NavMeshObstacle o in model.GetComponentsInChildren<NavMeshObstacle>(true)) Object.DestroyImmediate(o);
        foreach (Unity.AI.Navigation.NavMeshModifier m in model.GetComponentsInChildren<Unity.AI.Navigation.NavMeshModifier>(true)) Object.DestroyImmediate(m);
        foreach (Light l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        model.transform.localPosition = Vector3.zero;

        Bounds b = Olc(holder);
        float olcu = genislik ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
        float k = olcu > 0.001f ? hedef / olcu : 1f;
        holder.transform.localScale = Vector3.one * k;
        b = Olc(holder);
        holder.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        return body;
    }

    private static Bounds Olc(GameObject root)
    {
        Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(root.transform.position, Vector3.zero);
        bool ilk = true;
        foreach (Renderer r in rs)
        {
            if (ilk) { b = r.bounds; ilk = false; }
            else b.Encapsulate(r.bounds);
        }
        Vector3 min = root.transform.parent.InverseTransformPoint(b.min);
        Vector3 max = root.transform.parent.InverseTransformPoint(b.max);
        Bounds l = new Bounds((min + max) * 0.5f, Vector3.zero);
        l.Encapsulate(min);
        l.Encapsulate(max);
        return l;
    }

    private static NavMeshAgent Ajan(GameObject root, float hiz, float yaricap)
    {
        NavMeshAgent a = root.AddComponent<NavMeshAgent>();
        a.speed = hiz;
        a.acceleration = 12f;
        a.angularSpeed = 360f;
        a.radius = yaricap;
        a.height = 1.2f;
        a.baseOffset = 0f;
        a.stoppingDistance = 0.2f;
        return a;
    }

    private static void Ortak(SerializedObject so, int can)
    {
        so.FindProperty("maxHealth").intValue = can;
        so.FindProperty("glowingEyes").boolValue = false;
        so.FindProperty("flashColor").colorValue = new Color(3f, 3f, 3f, 1f);
        so.FindProperty("gibCount").intValue = 5;
    }

    private static GameObject Karakus()
    {
        GameObject root = new GameObject("Karakus");
        GameObject body = Govde("Karakus", root.transform, 1.9f, true);
        if (body == null) { Object.DestroyImmediate(root); return null; }

        Bounds b = Olc(body.transform.GetChild(0).gameObject);
        SphereCollider col = body.AddComponent<SphereCollider>();
        col.center = b.center;
        col.radius = 0.6f;

        Ajan(root, 5.5f, 0.4f).obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        EnemyKarakus e = root.AddComponent<EnemyKarakus>();
        SerializedObject so = new SerializedObject(e);
        Ortak(so, 3);
        so.FindProperty("body").objectReferenceValue = body.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        return Kaydet(root, "Karakus");
    }

    private static GameObject Kostebek()
    {
        GameObject root = new GameObject("Kostebek");
        GameObject body = Govde("Kostebek", root.transform, 1.15f, false);
        if (body == null) { Object.DestroyImmediate(root); return null; }

        Bounds b = Olc(body.transform.GetChild(0).gameObject);
        CapsuleCollider col = body.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, b.size.y * 0.5f, 0f);
        col.height = b.size.y;
        col.radius = Mathf.Min(b.extents.x, b.extents.z) * 0.6f;

        GameObject mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mound.name = "Tumsek";
        Object.DestroyImmediate(mound.GetComponent<Collider>());
        mound.transform.SetParent(root.transform, false);
        mound.transform.localScale = new Vector3(0.9f, 0.22f, 0.9f);
        mound.GetComponent<Renderer>().sharedMaterial = Materyal("M_Tumsek", "Universal Render Pipeline/Lit", new Color(0.16f, 0.11f, 0.08f));

        GameObject ps = new GameObject("Toprak");
        ps.transform.SetParent(root.transform, false);
        ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem p = ps.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = p.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.22f, 0.15f, 0.1f), new Color(0.35f, 0.24f, 0.15f));
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        ParticleSystem.EmissionModule em = p.emission;
        em.rateOverTime = 18f;
        ParticleSystem.ShapeModule sh = p.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 35f;
        sh.radius = 0.3f;
        ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = Materyal("M_Toprak", "Universal Render Pipeline/Particles/Unlit", Color.white);

        Ajan(root, 4.2f, 0.45f);
        EnemyKostebek e = root.AddComponent<EnemyKostebek>();
        SerializedObject so = new SerializedObject(e);
        Ortak(so, 6);
        so.FindProperty("body").objectReferenceValue = body.transform;
        so.FindProperty("hitbox").objectReferenceValue = col;
        so.FindProperty("mound").objectReferenceValue = mound;
        so.FindProperty("dirt").objectReferenceValue = p;
        so.ApplyModifiedPropertiesWithoutUndo();

        return Kaydet(root, "Kostebek");
    }

    private static Material Materyal(string ad, string shader, Color renk)
    {
        string path = $"{MatFolder}/{ad}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", renk);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static GameObject Kaydet(GameObject root, string ad)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{ad}.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void Bagla(string sahne, GameObject karakus, GameObject kostebek)
    {
        string path = $"Assets/_Projects/Scenes/{sahne}.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return;
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool degisti = false;
        foreach (WaveManager w in Object.FindObjectsByType<WaveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(w);
            so.FindProperty("karakusPrefab").objectReferenceValue = karakus.GetComponent<EnemyKarakus>();
            so.FindProperty("kostebekPrefab").objectReferenceValue = kostebek.GetComponent<EnemyKostebek>();
            so.ApplyModifiedProperties();
            degisti = true;
        }
        if (!degisti) return;
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
    }
}
