using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class ObaIsik
{
    private const string PropFolder = "Assets/_Projects/Prefabs/Props";
    private const string IsikKok = "--- Oba Işık ---";
    private const string AgacKok = "--- Oba Ağaçlar ---";
    private const string OtagKok = "--- Oba Otağlar ---";
    private const string ProfilYolu = "Assets/_Projects/Settings/ObaVolume.asset";
    private const string GokYolu = "Assets/_Projects/Materials/Oba/M_Oba_Gokyuzu.mat";
    private const string KivilcimYolu = "Assets/_Projects/Materials/Oba/M_Oba_Kivilcim.mat";

    private static readonly Color Ates = new Color(1f, 0.55f, 0.25f);

    [MenuItem("Tamu/Oba Işık Şovu")]
    public static void Kur()
    {
        if (SceneManager.GetActiveScene().name != SceneFlow.Oba)
        {
            EditorUtility.DisplayDialog("Oba", $"Önce '{SceneFlow.Oba}' sahnesini aç.", "Tamam");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/Cam.prefab") == null) ArenaPropSetup.SetupAll();

        Scene s = SceneManager.GetActiveScene();
        foreach (GameObject g in s.GetRootGameObjects())
            if (g.name == IsikKok || g.name == AgacKok || g.name == OtagKok) Object.DestroyImmediate(g);
        GameObject isiklar = new GameObject(IsikKok);
        GameObject agaclar = new GameObject(AgacKok);
        GameObject otaglar = new GameObject(OtagKok);

        Gunes();
        Ortam();
        EskiOtaglar(otaglar);
        Ocak(isiklar);
        Otaglar(isiklar);
        Ozel(isiklar);
        Npcler();
        Agaclar(agaclar, isiklar);
        PostIsleme(isiklar);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log("Oba ışık şovu kuruldu. Tekrar çalıştırırsan ışıklar ve ağaçlar baştan kurulur.");
    }

    private static void Gunes()
    {
        Light gunes = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { gunes = l; break; }
        if (gunes == null)
        {
            gunes = new GameObject("Directional Light").AddComponent<Light>();
            gunes.type = LightType.Directional;
        }
        gunes.transform.rotation = Quaternion.Euler(6f, 72f, 0f);
        gunes.color = new Color(1f, 0.58f, 0.36f);
        gunes.intensity = 0.55f;
        gunes.shadows = LightShadows.Soft;
        gunes.shadowStrength = 0.85f;
        RenderSettings.sun = gunes;
    }

    private static void Ortam()
    {
        Material gok = AssetDatabase.LoadAssetAtPath<Material>(GokYolu);
        if (gok == null)
        {
            gok = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(gok, GokYolu);
        }
        gok.SetFloat("_SunDisk", 2f);
        gok.SetFloat("_SunSize", 0.035f);
        gok.SetFloat("_SunSizeConvergence", 6f);
        gok.SetFloat("_AtmosphereThickness", 1.35f);
        gok.SetColor("_SkyTint", new Color(0.3f, 0.36f, 0.62f));
        gok.SetColor("_GroundColor", new Color(0.17f, 0.17f, 0.2f));
        gok.SetFloat("_Exposure", 0.5f);
        EditorUtility.SetDirty(gok);
        RenderSettings.skybox = gok;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.08f, 0.1f, 0.2f);
        RenderSettings.ambientEquatorColor = new Color(0.08f, 0.075f, 0.11f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.025f, 0.03f);
        RenderSettings.ambientIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.16f, 0.15f, 0.22f);
        RenderSettings.fogDensity = 0.0085f;
        DynamicGI.UpdateEnvironment();
    }

    private static void Ocak(GameObject kok)
    {
        GameObject ates = Bul("Campfire");
        Vector3 merkez = ates != null ? ates.transform.position : Vector3.zero;
        Light ocak = ates != null ? ates.GetComponentInChildren<Light>(true) : null;
        if (ocak == null) ocak = Isik(kok, "Ocak_Isik", merkez + Vector3.up * 0.6f, Ates, 5f, 14f, false);
        ocak.color = Ates;
        ocak.intensity = 5f;
        ocak.range = 14f;
        ocak.shadows = LightShadows.Soft;
        ocak.shadowStrength = 0.7f;
        ocak.transform.position = merkez + Vector3.up * 0.8f;
        Titret(ocak.gameObject, 0.25f, 6f);

        Isik(kok, "Ocak_Kor_Isik", merkez + Vector3.up * 0.25f, new Color(1f, 0.32f, 0.1f), 2.5f, 5f, true);
        OcakModeli(kok, ates, merkez);
        Kivilcim(kok, merkez + Vector3.up * 0.5f);
        Alev(kok, merkez + Vector3.up * 0.3f);
        Duman(kok, merkez + Vector3.up * 1.4f);

        GameObject env = Bul("--- Oba Environment ---");
        Transform demirci = env != null ? env.transform.Find("Isik") : null;
        if (demirci != null && demirci.GetComponent<Light>() != null) Titret(demirci.gameObject, 0.3f, 7f);
    }

    private static void OcakModeli(GameObject kok, GameObject ates, Vector3 merkez)
    {
        if (ates != null)
            foreach (Renderer r in ates.GetComponents<Renderer>()) r.enabled = false;
        GameObject env = Bul("--- Oba Environment ---");
        if (env != null)
            foreach (Transform t in env.transform)
            {
                if (t.name != "OcakTasi" && t.name != "Odun" && t.name != "Alev") continue;
                if (Vector3.Distance(new Vector3(t.position.x, 0f, t.position.z), new Vector3(merkez.x, 0f, merkez.z)) > 2f) continue;
                t.gameObject.SetActive(false);
            }
        GameObject cukur = Koy(kok, "AtesCukuru", new Vector3(merkez.x, 0f, merkez.z), 20f, 1.15f);
        if (cukur != null)
        {
            Transform i = cukur.transform.Find("Isik");
            if (i != null) i.gameObject.SetActive(false);
        }
    }

    private static Material ParcacikMat(string yol, Color renk, bool toplamali)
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
        mat.SetFloat("_Blend", toplamali ? 2f : 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", toplamali ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static ParticleSystem Parcacik(GameObject kok, string ad, Vector3 pos, Material mat)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(kok.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    private static void Alev(GameObject kok, Vector3 pos)
    {
        Material mat = ParcacikMat("Assets/_Projects/Materials/Oba/M_Oba_AlevParcacik.mat", new Color(1f, 0.55f, 0.2f) * 2.2f, true);
        ParticleSystem ps = Parcacik(kok, "Ocak_Alev", pos, mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        var em = ps.emission;
        em.rateOverTime = 38f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = 0.32f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 1.6f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.9f, 0.55f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.12f), 0.4f), new GradientColorKey(new Color(0.8f, 0.15f, 0.03f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
    }

    private static void Duman(GameObject kok, Vector3 pos)
    {
        Material mat = ParcacikMat("Assets/_Projects/Materials/Oba/M_Oba_Duman.mat", new Color(0.25f, 0.24f, 0.26f, 0.35f), false);
        ParticleSystem ps = Parcacik(kok, "Ocak_Duman", pos, mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var em = ps.emission;
        em.rateOverTime = 5f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = 0.3f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.5f));
    }

    private static void Otaglar(GameObject kok)
    {
        var otaglar = new List<(Vector3 pos, float r, bool acik)>
        {
            (new Vector3(-9f, 0f, 8f), 2.5f, false),
            (new Vector3(-11.5f, 0f, -3.5f), 2.5f, false),
            (new Vector3(10.5f, 0f, 2.5f), 2.6f, true),
            (new Vector3(-18f, 0f, 3f), 3f, false),
            (new Vector3(4f, 0f, -16f), 3f, true),
            (new Vector3(19f, 0f, 0f), 3f, false),
        };
        int i = 0;
        foreach (var o in otaglar)
        {
            Vector3 d = -o.pos;
            d.y = 0f;
            d.Normalize();
            Vector3 kapi = o.pos + d * (o.r + 0.5f);
            Isik(kok, $"Otag_Kandil_{i}", kapi + Vector3.up * 2.1f, new Color(1f, 0.62f, 0.32f), 1.3f, 5.5f, true);
            if (o.acik) Isik(kok, $"Otag_Ic_{i}", o.pos + d * (o.r - 1.2f) + Vector3.up * 1.4f, new Color(1f, 0.55f, 0.28f), 3f, 7f, true);
            i++;
        }
    }

    private static void EskiOtaglar(GameObject kok)
    {
        GameObject env = Bul("--- Oba Environment ---");
        if (env == null) return;
        var liste = new (string eski, string model)[]
        {
            ("Yurt_Kam", "OtagAralik"),
            ("Yurt_Bolat", "Otag"),
            ("Yurt_Tolun_Ayaru", "OtagAcik"),
        };
        foreach (var o in liste)
        {
            Transform eski = env.transform.Find(o.eski);
            if (eski == null) continue;
            Vector3 pos = eski.position;
            Vector3 d = -new Vector3(pos.x, 0f, pos.z);
            eski.gameObject.SetActive(false);
            Koy(kok, o.model, new Vector3(pos.x, 0f, pos.z), Quaternion.LookRotation(d.normalized).eulerAngles.y, 0.75f);
        }
    }

    private static void Npcler()
    {
        GameObject player = Bul("Player");
        int n = 0;
        foreach (Animator an in Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (an.transform.parent != null && an.transform.parent.GetComponentInParent<Animator>() != null) continue;
            Transform kok = an.transform;
            while (kok.parent != null && kok.parent.GetComponent<Animator>() == null && !kok.parent.name.StartsWith("---")) kok = kok.parent;
            if (player != null && kok.IsChildOf(player.transform)) continue;
            if (kok.Find("NPC_Yuz_Isik") != null) Object.DestroyImmediate(kok.Find("NPC_Yuz_Isik").gameObject);
            if (kok.Find("NPC_Kenar_Isik") != null) Object.DestroyImmediate(kok.Find("NPC_Kenar_Isik").gameObject);

            Bounds b = new Bounds(kok.position, Vector3.zero);
            bool bulundu = false;
            foreach (Renderer r in kok.GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer)) continue;
                if (!bulundu) { b = r.bounds; bulundu = true; } else b.Encapsulate(r.bounds);
            }
            if (!bulundu) continue;

            Vector3 ileri = kok.forward; ileri.y = 0f; ileri.Normalize();
            Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            float bas = b.max.y - 0.2f;
            Vector3 merkez = new Vector3(b.center.x, 0f, b.center.z);

            Light yuz = Isik(kok.gameObject, "NPC_Yuz_Isik", merkez + ileri * 0.9f + sag * 0.45f + Vector3.up * bas, new Color(1f, 0.68f, 0.45f), 1.1f, 2.6f, true);
            Titret(yuz.gameObject, 0.1f, 3f);
            Isik(kok.gameObject, "NPC_Kenar_Isik", merkez - ileri * 0.8f - sag * 0.3f + Vector3.up * (bas + 0.2f), new Color(0.55f, 0.65f, 1f), 0.7f, 2.4f, false);
            n++;
        }
        Debug.Log($"Oba: {n} NPC'ye yüz ve kenar ışığı eklendi.");
    }

    private static void Ozel(GameObject kok)
    {
        Isik(kok, "Portal_Isik", new Vector3(0f, 2f, 18f), new Color(0.75f, 0.3f, 1f), 2.5f, 11f, false);
        Isik(kok, "Sunak_Isik", new Vector3(-5.5f, 1.4f, 11.5f), new Color(1f, 0.8f, 0.4f), 1.2f, 4f, false);
        Koy(kok, "Mangal", new Vector3(-2.4f, 0f, 7.5f), 0f, 1f);
        Koy(kok, "Mangal", new Vector3(2.4f, 0f, 7.5f), 0f, 1f);
    }

    private static void Agaclar(GameObject kok, GameObject isiklar)
    {
        Vector3 kutsal = new Vector3(13f, 0f, 12f);
        GameObject env = Bul("--- Oba Environment ---");
        if (env != null)
            foreach (Transform t in env.transform)
                if (t.name.StartsWith("Agac_") || t.name == "Caput") t.gameObject.SetActive(false);
        Koy(kok, "KutsalAgac", kutsal, -130f, 1f);
        Isik(isiklar, "KutsalAgac_Isik", kutsal + new Vector3(0f, 0.6f, -1.5f), new Color(0.55f, 0.7f, 1f), 1.6f, 9f, false);

        List<Vector3> bos = new List<Vector3>
        {
            Vector3.zero, new Vector3(0f, 0f, 18f), kutsal, new Vector3(18f, 0f, -13f), new Vector3(16f, 0f, -16f),
            new Vector3(-18f, 0f, 3f), new Vector3(4f, 0f, -16f), new Vector3(19f, 0f, 0f), new Vector3(0f, 0f, -9f),
        };
        Random.State eski = Random.state;
        Random.InitState(1453);
        int kondu = 0;
        for (int deneme = 0; deneme < 600 && kondu < 16; deneme++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(24f, 31f);
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            bool uygun = true;
            foreach (Vector3 b in bos) if (Vector3.Distance(p, b) < 7f) { uygun = false; break; }
            if (!uygun) continue;
            bos.Add(p);
            string tur = Random.value < 0.62f ? "Cam" : "Hus";
            Koy(kok, tur, p, Random.Range(0f, 360f), Random.Range(0.8f, 1.25f));
            kondu++;
        }
        Random.state = eski;
    }

    private static void PostIsleme(GameObject kok)
    {
        VolumeProfile profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilYolu);
        if (profil == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Projects/Settings")) AssetDatabase.CreateFolder("Assets/_Projects", "Settings");
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, ProfilYolu);
        }
        Bloom bloom = Ekle<Bloom>(profil);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.72f);
        Tonemapping ton = Ekle<Tonemapping>(profil);
        ton.mode.Override(TonemappingMode.ACES);
        ColorAdjustments renk = Ekle<ColorAdjustments>(profil);
        renk.postExposure.Override(0f);
        renk.contrast.Override(12f);
        renk.saturation.Override(8f);
        Vignette vin = Ekle<Vignette>(profil);
        vin.intensity.Override(0.34f);
        vin.smoothness.Override(0.5f);
        EditorUtility.SetDirty(profil);
        AssetDatabase.SaveAssets();

        GameObject go = new GameObject("Oba_Volume");
        go.transform.SetParent(kok.transform, false);
        Volume v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10f;
        v.sharedProfile = profil;

        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            UniversalAdditionalCameraData data = c.GetUniversalAdditionalCameraData();
            if (data == null) continue;
            Undo.RecordObject(data, "post");
            data.renderPostProcessing = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(data);
        }
    }

    private static T Ekle<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T mevcut)) return mevcut;
        T c = p.Add<T>(true);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    private static void Kivilcim(GameObject kok, Vector3 pos)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(KivilcimYolu);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, KivilcimYolu);
        }
        mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        mat.SetColor("_BaseColor", new Color(1f, 0.6f, 0.25f) * 3f);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);

        GameObject go = new GameObject("Ocak_Kivilcim");
        go.transform.SetParent(kok.transform, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.4f, 0.1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        main.gravityModifier = -0.05f;
        var em = ps.emission;
        em.rateOverTime = 14f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 12f;
        sh.radius = 0.45f;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 0.8f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.8f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static Light Isik(GameObject kok, string ad, Vector3 pos, Color c, float siddet, float menzil, bool titrek)
    {
        GameObject go = new GameObject(ad);
        go.transform.SetParent(kok.transform, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = siddet;
        l.range = menzil;
        l.shadows = LightShadows.None;
        if (titrek) Titret(go, 0.18f, 4f);
        return l;
    }

    private static void Titret(GameObject go, float siddet, float hiz)
    {
        AlevTitremesi t = go.GetComponent<AlevTitremesi>();
        if (t == null) t = go.AddComponent<AlevTitremesi>();
        SerializedObject so = new SerializedObject(t);
        so.FindProperty("siddet").floatValue = siddet;
        so.FindProperty("hiz").floatValue = hiz;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Koy(GameObject kok, string prefab, Vector3 pos, float yaw, float scale)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/{prefab}.prefab");
        if (asset == null) { Debug.LogWarning($"Oba: {prefab} prefabı yok."); return null; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, kok.transform);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    private static GameObject Bul(string ad)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == ad && t.gameObject.scene == SceneManager.GetActiveScene()) return t.gameObject;
        return null;
    }
}
