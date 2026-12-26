using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class MesaleSetup
{
    private const string PrefabYolu = "Assets/_Projects/Prefabs/Props/Mesale.prefab";
    private const string Kok = "--- Meşaleler ---";
    private const float DuvarDerinligi = 0.27f;
    private const float Yukseklik = 1.45f;
    private static readonly string[] Arenalar = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    [MenuItem("Tamu/Arenalara Meşale Koy")]
    public static void Kur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!ArenaPropSetup.SetupOne("Mesale")) { Debug.LogError("Meşale modeli kurulamadı (Models/Props/Mesale)."); return; }
        Alevlendir();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabYolu);

        string start = SceneManager.GetActiveScene().path;
        foreach (string a in Arenalar) Diz(a, prefab);
        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
    }

    private static void Alevlendir()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabYolu);
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != root.transform && (t.name == "Mesale_Alev" || t.name == "Mesale_Kivilcim")) Object.DestroyImmediate(t.gameObject);

        Bounds b = new Bounds(root.transform.position, Vector3.zero);
        bool ilk = true;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds);
        }
        Vector3 kafes = new Vector3(0f, b.max.y - b.size.y * 0.09f, 0f);

        Alev(root, kafes);
        Kivilcim(root, kafes + Vector3.up * 0.1f);

        Light l = root.GetComponentInChildren<Light>(true);
        if (l != null)
        {
            l.transform.localPosition = kafes + Vector3.up * 0.25f + Vector3.forward * 0.15f;
            l.color = new Color(1f, 0.55f, 0.22f);
            l.intensity = 2.6f;
            l.range = 9f;
            l.shadows = LightShadows.None;
        }

        PrefabUtility.SaveAsPrefabAsset(root, PrefabYolu);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static Material Mat(string yol, Color renk)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, yol);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        mat.SetColor("_BaseColor", renk);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static ParticleSystem Sistem(GameObject kok, string ad, Vector3 yerel, Material mat)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(kok.transform, false);
        go.transform.localPosition = yerel;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    private static void Alev(GameObject kok, Vector3 yer)
    {
        ParticleSystem ps = Sistem(kok, "Mesale_Alev", yer, Mat("Assets/_Projects/Materials/M_Mesale_Alev.mat", new Color(1f, 0.55f, 0.2f) * 2.2f));
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        var em = ps.emission;
        em.rateOverTime = 30f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 6f;
        sh.radius = 0.07f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.2f;
        noise.frequency = 2f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.9f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.12f), 0.4f), new GradientColorKey(new Color(0.8f, 0.15f, 0.03f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
    }

    private static void Kivilcim(GameObject kok, Vector3 yer)
    {
        ParticleSystem ps = Sistem(kok, "Mesale_Kivilcim", yer, Mat("Assets/_Projects/Materials/M_Mesale_Kivilcim.mat", new Color(1f, 0.6f, 0.25f) * 3f));
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.4f, 0.1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 30;
        main.gravityModifier = -0.04f;
        var em = ps.emission;
        em.rateOverTime = 5f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 15f;
        sh.radius = 0.08f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.9f;
    }

    private static void Diz(string sahne, GameObject prefab)
    {
        string path = $"Assets/_Projects/Scenes/{sahne}.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return;
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (GameObject g in s.GetRootGameObjects())
            if (g.name == Kok) Object.DestroyImmediate(g);
        GameObject kok = new GameObject(Kok);

        List<Vector3> yasak = new List<Vector3>();
        List<Renderer> duvarlar = new List<Renderer>();
        foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr.gameObject.scene != s) continue;
            string n = tr.name;
            if (n.StartsWith("SP_") || n.StartsWith("ExitDoor") || n.StartsWith("Portal_") || n == "BossSpawnPoint" || n == "Player")
                yasak.Add(tr.position);
            if ((n.StartsWith("Wall_") || n.StartsWith("Duvar_")) && tr.GetComponent<Renderer>() != null)
                duvarlar.Add(tr.GetComponent<Renderer>());
        }
        foreach (DoorReward d in Object.FindObjectsByType<DoorReward>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            yasak.Add(d.transform.position);

        if (duvarlar.Count == 0) { Debug.LogWarning($"Meşale ({sahne}): duvar bulunamadı."); Object.DestroyImmediate(kok); return; }

        Vector3 merkez = Vector3.zero;
        foreach (Renderer r in duvarlar) merkez += r.bounds.center;
        merkez /= duvarlar.Count;

        float toplamUzunluk = 0f;
        foreach (Renderer r in duvarlar) toplamUzunluk += Mathf.Max(r.bounds.size.x, r.bounds.size.z);
        float aralik = Mathf.Max(8f, toplamUzunluk / 14f);

        int konan = 0;
        foreach (Renderer r in duvarlar)
        {
            Bounds b = r.bounds;
            if (b.size.y < 2.5f) continue;
            bool xUzun = b.size.x >= b.size.z;
            float uzunluk = xUzun ? b.size.x : b.size.z;
            if (uzunluk < 4f) continue;

            Vector3 ic = xUzun ? new Vector3(0f, 0f, Mathf.Sign(merkez.z - b.center.z)) : new Vector3(Mathf.Sign(merkez.x - b.center.x), 0f, 0f);
            float kalinlik = xUzun ? b.extents.z : b.extents.x;
            Vector3 eksen = xUzun ? Vector3.right : Vector3.forward;

            int adet = Mathf.Max(1, Mathf.FloorToInt((uzunluk - 2f) / aralik));
            for (int i = 0; i < adet; i++)
            {
                float t = (i + 0.5f) / adet - 0.5f;
                Vector3 yuz = b.center + eksen * (t * uzunluk) + ic * kalinlik;

                Vector3 ornek = yuz + ic * 1.2f;
                ornek.y = b.max.y + 1f;
                if (!Physics.Raycast(ornek, Vector3.down, out RaycastHit zemin, b.size.y + 6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (zemin.point.y > b.max.y - 1.8f) continue;

                Vector3 pos = new Vector3(yuz.x, zemin.point.y + Yukseklik, yuz.z) + ic * DuvarDerinligi;
                bool cakisiyor = false;
                foreach (Vector3 y in yasak)
                {
                    Vector2 d = new Vector2(y.x - pos.x, y.z - pos.z);
                    if (d.magnitude < 3f && Mathf.Abs(y.y - pos.y) < 4f) { cakisiyor = true; break; }
                }
                if (cakisiyor) continue;

                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, kok.transform);
                m.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(ic));
                konan++;
            }
        }

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log($"Meşale ({sahne}): {konan} meşale kondu.");
    }
}
