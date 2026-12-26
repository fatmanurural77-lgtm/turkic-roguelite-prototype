using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class KapiKemerleri
{
    private const string Prefab = "Assets/_Projects/Prefabs/Props/KapiKemeri.prefab";
    private const string Kok = "--- Kapı Kemerleri ---";
    private const string GecitMat = "Assets/_Projects/Materials/Yuzey/M_Gecit.mat";
    private const string KivilcimMat = "Assets/_Projects/Materials/Yuzey/M_Gecit_Kivilcim.mat";
    private const float KemerGenislik = 3.85f;
    private const float YaziYuksekligi = 4.6f;
    private static readonly string[] Sahneler = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    [MenuItem("Tamu/Kapılara Kemer ve Geçit Koy")]
    public static void Hepsi()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        GameObject kemer = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (kemer == null) { EditorUtility.DisplayDialog("Kemer", "Önce Tamu > Arena Parçalarını Kur.", "Tamam"); return; }
        string start = SceneManager.GetActiveScene().path;

        foreach (string ad in Sahneler)
        {
            string path = $"Assets/_Projects/Scenes/{ad}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject g in s.GetRootGameObjects())
                if (g.name == Kok) Object.DestroyImmediate(g);
            GameObject root = new GameObject(Kok);

            DoorReward[] kapilar = Object.FindObjectsByType<DoorReward>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            List<Vector3> elle = new List<Vector3>();
            foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (PrefabUtility.GetCorrespondingObjectFromSource(g) == kemer) elle.Add(g.transform.position);

            int n = 0;
            foreach (DoorReward d in kapilar)
            {
                SerializedObject so = new SerializedObject(d);
                SerializedProperty yazi = so.FindProperty("labelHeight");
                if (yazi != null) { yazi.floatValue = YaziYuksekligi; so.ApplyModifiedProperties(); }

                Gecit(d);

                Transform t = d.transform;
                Vector3 taban = t.position - Vector3.up * t.lossyScale.y * 0.5f;
                bool varmis = false;
                foreach (Vector3 e in elle)
                    if (Vector2.Distance(new Vector2(e.x, e.z), new Vector2(taban.x, taban.z)) < 2f) { varmis = true; break; }
                if (varmis) continue;

                float enYakin = 99f;
                foreach (DoorReward o in kapilar)
                    if (o != d) enYakin = Mathf.Min(enYakin, Vector3.Distance(o.transform.position, t.position));
                float olcek = Mathf.Clamp(enYakin / (KemerGenislik + 0.1f), 1.07f, 1.3f);

                GameObject k = (GameObject)PrefabUtility.InstantiatePrefab(kemer, root.transform);
                k.transform.SetPositionAndRotation(taban, Quaternion.Euler(0f, t.eulerAngles.y, 0f));
                k.transform.localScale = Vector3.one * olcek;
                n++;
            }

            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"Kemer ({ad}): {kapilar.Length} kapı, {n} yeni kemer.");
        }

        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
    }

    private static void Gecit(DoorReward d)
    {
        MeshRenderer mr = d.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = Malzeme(GecitMat, "Tamu/Gecit", null);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        Transform eski = d.transform.Find("GecitKivilcim");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        GameObject go = new GameObject("GecitKivilcim");
        go.transform.SetParent(d.transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.maxParticles = 60;
        main.gravityModifier = -0.06f;
        var em = ps.emission;
        em.rateOverTime = 14f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(1f, 1f, 0.3f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.9f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = Malzeme(KivilcimMat, "Universal Render Pipeline/Particles/Unlit", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        pr.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static Material Malzeme(string yol, string shader, Texture2D tex)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/_Projects/Materials/Yuzey")) AssetDatabase.CreateFolder("Assets/_Projects/Materials", "Yuzey");
        m = new Material(Shader.Find(shader));
        if (tex != null)
        {
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(1f, 0.8f, 0.4f) * 2f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }
}
