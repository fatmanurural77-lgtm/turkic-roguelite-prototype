using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editör aracı: ObaScene'i dünya belgesindeki tarife göre yeniden kurar.
// Menü: Tamu > Oba'yı Düzenle   (ObaScene açıkken)
//
// Ortada kutsal ocak, çevresinde keçe yurtlar (Kam, Bolat, Tolun-Ayaru) ve terk edilmiş bir yurdun iskeleti,
// kuzeyde Kam'ın taş halkası (Tamu kapısı), batıda Bolat'ın ocağı ve silahlıklar, doğuda çaputlu kutsal ağaç,
// güneydoğuda Ulukay'ın atış alanı. Etrafta karlı bozkır, alçak tepeler ve uzakta karlı dağlar; kış akşamı ışığı.
//
// Oynanış objelerine (NPC'ler, silahlıklar, Kut Sunağı, portal, oyuncu) dokunmaz, sadece yerlerini değiştirir.
// Eski "--- Environment ---" altındaki zemin ve çadırları siler. Ctrl+Z ile geri alınabilir.
public static class ObaBuilder
{
    private const string MatFolder = "Assets/_Projects/Materials/Oba";
    private static Dictionary<string, Material> mats;

    [MenuItem("Tamu/Oba'yı Düzenle")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != SceneFlow.Oba)
        {
            EditorUtility.DisplayDialog("Oba", $"Önce '{SceneFlow.Oba}' sahnesini aç.", "Tamam");
            return;
        }
        if (!EditorUtility.DisplayDialog("Oba'yı Düzenle",
            "Bu, Oba'nın zeminini, otağlarını, ocağını ve dağlarını sıfırdan kurar. Sonra ışık şovu ve zemin dokuları da otomatik yeniden kurulur.\n\nDevam edilsin mi?",
            "Evet, baştan kur", "Vazgeç")) return;
        Undo.SetCurrentGroupName("Oba'yı Düzenle");
        LoadMaterials();
        Random.InitState(1071);   // Her kurulumda aynı karlar, aynı tepeler (Malazgirt 🙂)

        // --- Eski çevre: önce oynanış objelerini yeni köke taşı, SONRA eskiyi sil ---
        // (Sıra önemli: araç ikinci kez çalışırsa bu objeler eski "Oba Environment"ın içinde durur.)
        GameObject rackSpear = Find("Rack_Spear"), rackBow = Find("Rack_Bow"), altar = Find("KutAltar"), fire = Find("Campfire");
        GameObject env = new GameObject("--- Oba Environment ---");
        Undo.RegisterCreatedObjectUndo(env, "env");
        foreach (GameObject keep in new[] { rackSpear, rackBow, altar, fire })
            if (keep != null) Undo.SetTransformParent(keep.transform, env.transform, "keep");
        foreach (GameObject old in scene.GetRootGameObjects())
            if (old != env && (old.name == "--- Environment ---" || old.name == "--- Oba Environment ---"))
                Undo.DestroyObjectImmediate(old);

        // --- Zemin, kar, tepeler, dağlar ---
        Box("Zemin", env, new Vector3(0, -0.5f, 0), new Vector3(240, 1, 240), "Toprak");
        for (int i = 0; i < 70; i++)   // Kar lekeleri: yerleşimin hemen dışından ufka kadar
        {
            Vector2 p = Random.insideUnitCircle.normalized * Random.Range(14f, 90f);
            float s = Random.Range(3f, 12f);
            Disc("Kar", env, new Vector3(p.x, 0.02f, p.y), new Vector3(s, 0.04f, s * Random.Range(0.5f, 1f)), Random.Range(0f, 180f), "Kar");
        }
        for (int i = 0; i < 18; i++)   // Alçak tepeler: Oba'yı çevreleyen bir çanak, dünyanın kenarı görünmesin
        {
            float a = i / 18f * Mathf.PI * 2f + Random.Range(-0.1f, 0.1f);
            float r = Random.Range(42f, 52f);
            Vector3 c = new Vector3(Mathf.Cos(a) * r, -2f, Mathf.Sin(a) * r);
            Sphere("Tepe", env, c, new Vector3(Random.Range(26f, 38f), Random.Range(9f, 14f), Random.Range(18f, 26f)), a * Mathf.Rad2Deg, "Tepe");
            Sphere("TepeKar", env, c + Vector3.up * 3.5f, new Vector3(14f, 4.5f, 10f), a * Mathf.Rad2Deg, "Kar");
        }
        for (int i = 0; i < 12; i++)   // Uzakta karlı Altay dağları: köşesi yukarı bakan dev küpler
        {
            float a = i / 12f * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            float r = Random.Range(105f, 120f);
            float size = Random.Range(45f, 70f);
            Vector3 c = new Vector3(Mathf.Cos(a) * r, size * 0.15f, Mathf.Sin(a) * r);
            Quaternion peak = Quaternion.Euler(0, Random.Range(0f, 90f), 0) * Quaternion.Euler(45f, 0, 35.264f);
            Box("Dag", env, c, Vector3.one * size, "Dag").transform.rotation = peak;
            Box("DagKar", env, c + Vector3.up * size * 0.6f, Vector3.one * size * 0.32f, "Kar").transform.rotation = peak;   // Zirveden biraz taşar
        }

        // --- Kutsal ocak: taş halka, odunlar, alev, oturma kütükleri, keçe kilimler ---
        if (fire != null)
        {
            Undo.RecordObject(fire.transform, "fire");
            fire.transform.position = new Vector3(0, 0.12f, 0);
            fire.transform.localScale = new Vector3(1.4f, 0.12f, 1.4f);
            Light fl = fire.GetComponentInChildren<Light>();
            if (fl != null) { Undo.RecordObject(fl, "light"); fl.color = new Color(1f, 0.55f, 0.2f); fl.intensity = 4f; fl.range = 16f; }
        }
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            Sphere("OcakTasi", env, new Vector3(Mathf.Cos(a) * 1.25f, 0.15f, Mathf.Sin(a) * 1.25f), new Vector3(0.55f, 0.35f, 0.5f), a * 60f, "Tas");
        }
        for (int i = 0; i < 3; i++)
            Box("Odun", env, new Vector3(0, 0.3f, 0), new Vector3(0.18f, 0.18f, 1.3f), "Odun").transform.rotation = Quaternion.Euler(-25f, i * 60f, 0);
        Sphere("Alev", env, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.9f, 0.6f), 0, "Alev");
        Sphere("Alev", env, new Vector3(0.15f, 0.45f, 0.1f), new Vector3(0.4f, 0.6f, 0.4f), 0, "Kor");
        for (int i = 0; i < 4; i++)
        {
            float a = (i / 4f + 0.125f) * Mathf.PI * 2f;
            GameObject log = Cyl("Kutuk", env, new Vector3(Mathf.Cos(a) * 3.6f, 0.25f, Mathf.Sin(a) * 3.6f), new Vector3(0.5f, 0.9f, 0.5f), "Odun");
            log.transform.rotation = Quaternion.Euler(90f, -a * Mathf.Rad2Deg, 0f);
        }
        Disc("Kilim", env, new Vector3(2.4f, 0.03f, 1.5f), new Vector3(2.2f, 0.03f, 1.4f), 30f, "KumasKirmizi");
        Disc("Kilim", env, new Vector3(-2.2f, 0.03f, -1.8f), new Vector3(2f, 0.03f, 1.3f), -20f, "KumasMavi");

        // --- Yurtlar: kapıları ocağa bakar ---
        Yurt("Yurt_Kam", env, new Vector3(-9f, 0, 8f), 5f);
        Yurt("Yurt_Bolat", env, new Vector3(-11.5f, 0, -3.5f), 5f);
        Yurt("Yurt_Tolun_Ayaru", env, new Vector3(10.5f, 0, 2.5f), 5.2f);
        RuinedYurt(env, new Vector3(7.5f, 0, 11f));   // Zamansız ölümlerle boşalan obanın izi

        // --- Kam'ın taş halkası: Tamu'ya açılan "yer kapısı" ---
        Vector3 ring = new Vector3(0, 0, 18f);
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * Mathf.PI * 2f;
            if (Mathf.Abs(Mathf.Sin(a) + 1f) < 0.25f) continue;   // Güney tarafı açık: içeri girilebilsin
            Vector3 p = ring + new Vector3(Mathf.Cos(a) * 4.5f, 0, Mathf.Sin(a) * 4.5f);
            float h = Random.Range(2.6f, 3.8f);
            GameObject st = Box("DikiliTas", env, p + Vector3.up * h * 0.45f, new Vector3(0.9f, h, 0.6f), "Tas");
            st.transform.rotation = Quaternion.Euler(Random.Range(-4f, 4f), -a * Mathf.Rad2Deg + 90f, Random.Range(-4f, 4f));
        }
        Disc("HalkaZemin", env, ring + Vector3.up * 0.025f, new Vector3(7f, 0.03f, 7f), 0, "Tas");
        Move("PortalTamu", ring + Vector3.up * 1.5f, Quaternion.identity);

        // --- Bolat'ın ocağı ve silahlıklar ---
        Vector3 forge = new Vector3(-7f, 0, -8f);
        Box("Demirci_Ocagi", env, forge + new Vector3(-1.2f, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.4f), "Tas");
        Sphere("Ocak_Kor", env, forge + new Vector3(-1.2f, 1.2f, 0), new Vector3(0.9f, 0.25f, 0.7f), 0, "Kor");
        Box("Ors", env, forge + new Vector3(0.8f, 0.45f, 0.2f), new Vector3(0.5f, 0.9f, 0.5f), "Odun");
        Box("Ors_Ust", env, forge + new Vector3(0.8f, 0.95f, 0.2f), new Vector3(0.9f, 0.25f, 0.4f), "Demir");
        AddLight(env, forge + new Vector3(-1.2f, 1.8f, 0), new Color(1f, 0.45f, 0.15f), 2.5f, 7f);
        Workbench(env, forge + new Vector3(2.6f, 0, -3.2f), rackBow, rackSpear);

        // --- Çaputlu kutsal ağaç (Hayat Ağacı'nın yeryüzündeki gölgesi) ---
        Vector3 tree = new Vector3(13f, 0, 12f);
        Cyl("Agac_Govde", env, tree + Vector3.up * 2.5f, new Vector3(0.7f, 2.5f, 0.7f), "Odun");
        for (int i = 0; i < 5; i++)
        {
            float a = i / 5f * 360f;
            GameObject br = Cyl("Agac_Dal", env, tree + Vector3.up * (4f + i * 0.3f), new Vector3(0.22f, 1.6f, 0.22f), "Odun");
            br.transform.rotation = Quaternion.Euler(0, a, 55f);
            br.transform.position += br.transform.up * 1.2f;
            string cloth = i % 3 == 0 ? "KumasKirmizi" : i % 3 == 1 ? "KumasMavi" : "Kumas";
            Box("Caput", env, br.transform.position + br.transform.up * 0.9f + Vector3.down * 0.35f, new Vector3(0.12f, 0.6f, 0.04f), cloth);
        }

        // --- Ulukay'ın atış alanı ---
        for (int i = 0; i < 3; i++)
        {
            Vector3 t = new Vector3(16f + i * 2.5f, 0, -12f - i * 1.5f);
            Cyl("Hedef_Saman", env, t + Vector3.up * 1.1f, new Vector3(1.3f, 0.3f, 1.3f), "Saman").transform.rotation = Quaternion.Euler(90f, -60f, 0);
            Box("Hedef_Ayak", env, t + Vector3.up * 0.5f, new Vector3(0.15f, 1f, 0.15f), "Odun");
        }
        for (int i = 0; i < 6; i++)   // Çit kazıkları: atış alanını çevirir
            Box("Kazik", env, new Vector3(12f + i * 2f, 0.6f, -16f), new Vector3(0.15f, 1.2f, 0.15f), "Odun");

        // --- Oynanış objeleri: belgedeki yerlerine ---
        Move(altar, new Vector3(-5.5f, 0.5f, 11.5f), Quaternion.identity);   // Kut Sunağı Kam'ın yanında
        MoveNpc("Akbaş Kam", new Vector3(-3.5f, 1f, 13f), ring);
        MoveNpc("Bolat Usta", forge + new Vector3(0.2f, 1f, 1.4f), Vector3.zero);
        MoveNpc("Ulukay", new Vector3(12f, 1f, -8f), Vector3.zero);
        MoveNpc("Kutlu", new Vector3(2.6f, 0.7f, -2.2f), Vector3.zero);
        Move("Player", new Vector3(0f, 1f, -9f), Quaternion.identity);   // Ocağa ve taş halkaya bakarak başla

        // --- Kış akşamı ışığı ---
        Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun != null)
        {
            Undo.RecordObject(sun.transform, "sun");
            Undo.RecordObject(sun, "sun");
            sun.transform.rotation = Quaternion.Euler(9f, -60f, 0f);   // Ufka yakın, batıdan: uzun gölgeler, turuncu gökyüzü
            sun.color = new Color(1f, 0.62f, 0.42f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.55f, 0.47f, 0.45f);
        RenderSettings.fogDensity = 0.011f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.42f, 0.5f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.3f, 0.3f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.09f);

        EditorSceneManager.MarkSceneDirty(scene);
        DokuGiydir.SadeceOba();
        ObaIsik.Kur();
    }

    // ------------------------------------------------------------------ yapı taşları

    // Keçe yurt: silindir duvar + basık kubbe çatı + tepede tündük halkası + ocağa bakan kapı
    private static void Yurt(string name, GameObject env, Vector3 pos, float diameter)
    {
        GameObject root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, name);
        root.transform.SetParent(env.transform, false);
        root.transform.position = pos;
        Vector3 toFire = -new Vector3(pos.x, 0, pos.z).normalized;
        root.transform.rotation = Quaternion.LookRotation(toFire);

        float h = 1.8f;
        Cyl("Duvar", root, pos + Vector3.up * h * 0.5f, new Vector3(diameter, h * 0.5f, diameter), "Kece");
        Sphere("Cati", root, pos + Vector3.up * h, new Vector3(diameter * 1.04f, 2.2f, diameter * 1.04f), 0, "Kece");
        Cyl("Tunduk", root, pos + Vector3.up * (h + 1.05f), new Vector3(0.9f, 0.08f, 0.9f), "Odun");
        Cyl("Kusak", root, pos + Vector3.up * (h * 0.75f), new Vector3(diameter * 1.01f, 0.06f, diameter * 1.01f), "KumasKirmizi");
        GameObject door = Box("Kapi", root, pos + toFire * (diameter * 0.5f) + Vector3.up * 0.8f, new Vector3(1f, 1.6f, 0.2f), "KumasKirmizi");
        door.transform.rotation = root.transform.rotation;
    }

    // Bolat'ın tezgâhı: silahlar masanın üstünde durur, oyuncu önüne gelip [E] ile seçer.
    // Eski sehpa küpleri görünmez yapılır ama tetikleyici kutuları (WeaponPickup) silahın önünde kalır.
    private static void Workbench(GameObject env, Vector3 c, GameObject rackBow, GameObject rackSpear)
    {
        const float top = 0.9f;
        GameObject root = new GameObject("Bolat_Tezgahi");
        Undo.RegisterCreatedObjectUndo(root, "tezgah");
        root.transform.SetParent(env.transform, false);
        root.transform.position = c;

        // Masa: kalın kalas üst + dört bacak
        Box("Tezgah_Ust", root, c + Vector3.up * (top - 0.06f), new Vector3(4f, 0.12f, 1.2f), "Odun");
        foreach (Vector2 l in new[] { new Vector2(-1.85f, -0.5f), new Vector2(1.85f, -0.5f), new Vector2(-1.85f, 0.5f), new Vector2(1.85f, 0.5f) })
            Box("Tezgah_Ayak", root, c + new Vector3(l.x, (top - 0.12f) * 0.5f, l.y), new Vector3(0.14f, top - 0.12f, 0.14f), "Odun");
        Disc("Tezgah_Ortu", root, c + new Vector3(-1f, top + 0.005f, 0f), new Vector3(1.6f, 0.01f, 0.9f), 0, "KumasKirmizi");

        // Arkada alet askısı: iki direk, bir mertek, asılı aletler
        Vector3 back = c + new Vector3(0, 0, -0.9f);
        Box("Aski_Direk", root, back + new Vector3(-1.8f, 1.1f, 0), new Vector3(0.14f, 2.2f, 0.14f), "Odun");
        Box("Aski_Direk", root, back + new Vector3(1.8f, 1.1f, 0), new Vector3(0.14f, 2.2f, 0.14f), "Odun");
        Box("Aski_Mertek", root, back + new Vector3(0, 2.1f, 0), new Vector3(3.9f, 0.14f, 0.14f), "Odun");
        for (int i = 0; i < 5; i++)
        {
            float x = -1.4f + i * 0.7f;
            Box("Aski_Ip", root, back + new Vector3(x, 1.85f, 0), new Vector3(0.02f, 0.4f, 0.02f), "Kumas");
            Box("Asili_Alet", root, back + new Vector3(x, 1.5f, 0), new Vector3(i % 2 == 0 ? 0.12f : 0.28f, 0.35f, 0.05f), "Demir");
        }

        // Yay: tezgâhın sol tarafında küçük bir sehpada dik durur (Türk kompozit yayı gibi uçları geriye kıvrık)
        Vector3 bow = c + new Vector3(-1f, top, 0.1f);
        Box("Yay_Sehpa", root, bow + Vector3.up * 0.06f, new Vector3(0.5f, 0.12f, 0.3f), "Odun");
        Vector3 grip = bow + Vector3.up * 0.8f;
        Cyl("Yay_Kabza", root, grip, new Vector3(0.06f, 0.1f, 0.06f), "KumasKirmizi");
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject limb = Cyl("Yay_Kol", root, grip + new Vector3(-0.07f, side * 0.34f, 0), new Vector3(0.045f, 0.26f, 0.045f), "Odun");
            limb.transform.rotation = Quaternion.Euler(0, 0, side * -14f);
            GameObject tip = Cyl("Yay_Ucu", root, grip + new Vector3(-0.08f, side * 0.66f, 0), new Vector3(0.035f, 0.09f, 0.035f), "Boynuz");
            tip.transform.rotation = Quaternion.Euler(0, 0, side * 28f);
        }
        Cyl("Yay_Kirisi", root, grip + new Vector3(-0.17f, 0, 0), new Vector3(0.01f, 0.68f, 0.01f), "Kumas");

        // Mızrak: tezgâhın sağ tarafında iki takozun üstünde yatar
        Vector3 spear = c + new Vector3(1f, top + 0.12f, 0.1f);
        Box("Mizrak_Takoz", root, spear + new Vector3(-0.7f, -0.07f, 0), new Vector3(0.14f, 0.12f, 0.3f), "Odun");
        Box("Mizrak_Takoz", root, spear + new Vector3(0.7f, -0.07f, 0), new Vector3(0.14f, 0.12f, 0.3f), "Odun");
        Cyl("Mizrak_Sap", root, spear, new Vector3(0.05f, 1.05f, 0.05f), "Odun").transform.rotation = Quaternion.Euler(0, 0, 90f);
        GameObject head = Sphere("Mizrak_Temren", root, spear + new Vector3(1.18f, 0, 0), new Vector3(0.28f, 0.08f, 0.03f), 0, "Demir");
        head.transform.rotation = Quaternion.identity;
        Box("Mizrak_Bag", root, spear + new Vector3(1.02f, 0, 0), new Vector3(0.08f, 0.07f, 0.07f), "KumasKirmizi");

        // Masadaki aletler: çekiç ve maşa
        Cyl("Cekic_Sap", root, c + new Vector3(-1.75f, top + 0.03f, -0.35f), new Vector3(0.03f, 0.22f, 0.03f), "Odun").transform.rotation = Quaternion.Euler(90f, 30f, 0);
        Box("Cekic_Bas", root, c + new Vector3(-1.62f, top + 0.05f, -0.13f), new Vector3(0.18f, 0.08f, 0.08f), "Demir").transform.rotation = Quaternion.Euler(0, 30f, 0);
        Box("Masa", root, c + new Vector3(0.1f, top + 0.02f, -0.4f), new Vector3(0.5f, 0.03f, 0.04f), "Demir").transform.rotation = Quaternion.Euler(0, -12f, 0);

        // Seçim kutuları: her silahın önünde (oyuncunun durduğu taraf), görünmez
        PlaceTrigger(rackBow, new Vector3(bow.x, 1f, c.z + 1.3f));
        PlaceTrigger(rackSpear, new Vector3(spear.x, 1f, c.z + 1.3f));
    }

    private static void PlaceTrigger(GameObject rack, Vector3 pos)
    {
        if (rack == null) return;
        Undo.RecordObject(rack.transform, "rack");
        rack.transform.SetPositionAndRotation(pos, Quaternion.identity);
        rack.transform.localScale = new Vector3(1.6f, 2f, 1.4f);
        Renderer r = rack.GetComponent<Renderer>();
        if (r != null) { Undo.RecordObject(r, "rack"); r.enabled = false; }   // Eski küp görünmesin, tetikleyici kalsın
    }

    private static void RuinedYurt(GameObject env, Vector3 pos)
    {
        for (int i = 0; i < 8; i++)   // Sadece çatı sırıkları kalmış
        {
            float a = i / 8f * Mathf.PI * 2f;
            Vector3 foot = pos + new Vector3(Mathf.Cos(a) * 2.4f, 0, Mathf.Sin(a) * 2.4f);
            GameObject pole = Box("Sirik", env, Vector3.zero, new Vector3(0.1f, 3f, 0.1f), "Odun");
            pole.transform.position = Vector3.Lerp(foot, pos + Vector3.up * 2.6f, 0.5f);
            pole.transform.up = (pos + Vector3.up * 2.6f - foot).normalized;
            if (i % 3 == 0) pole.transform.Rotate(Random.Range(-15f, 15f), 0, Random.Range(-15f, 15f));   // Bazıları eğilmiş
        }
        Disc("YirtikKece", env, pos + new Vector3(0.8f, 0.04f, -0.5f), new Vector3(2.5f, 0.05f, 1.6f), 40f, "Kece");
    }

    private static GameObject Box(string name, GameObject parent, Vector3 pos, Vector3 size, string mat) =>
        Prim(PrimitiveType.Cube, name, parent, pos, size, mat);

    private static GameObject Cyl(string name, GameObject parent, Vector3 pos, Vector3 size, string mat) =>
        Prim(PrimitiveType.Cylinder, name, parent, pos, size, mat);

    private static GameObject Sphere(string name, GameObject parent, Vector3 pos, Vector3 size, float yaw, string mat)
    {
        GameObject g = Prim(PrimitiveType.Sphere, name, parent, pos, size, mat);
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return g;
    }

    // Yassı silindir: kar lekesi, kilim, taş zemin. Collider yok (ayak takılmasın).
    private static GameObject Disc(string name, GameObject parent, Vector3 pos, Vector3 size, float yaw, string mat)
    {
        GameObject g = Prim(PrimitiveType.Cylinder, name, parent, pos, size, mat);
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    private static GameObject Prim(PrimitiveType type, string name, GameObject parent, Vector3 pos, Vector3 size, string mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Undo.RegisterCreatedObjectUndo(g, name);
        g.name = name;
        g.transform.SetParent(parent.transform, false);
        g.transform.position = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = mats[mat];
        g.isStatic = true;
        // Uzak tepe ve dağların gölgesi gereksiz maliyet
        if (name.StartsWith("Dag") || name.StartsWith("Tepe") || name == "Kar")
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    private static void AddLight(GameObject parent, Vector3 pos, Color c, float intensity, float range)
    {
        GameObject g = new GameObject("Isik");
        Undo.RegisterCreatedObjectUndo(g, "light");
        g.transform.SetParent(parent.transform, false);
        g.transform.position = pos;
        Light l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
    }

    private static GameObject Find(string name) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
              .Select(t => t.gameObject).FirstOrDefault(g => g.name == name && g.scene == SceneManager.GetActiveScene());

    private static void Move(string name, Vector3 pos, Quaternion rot) => Move(Find(name), pos, rot);

    private static void Move(GameObject go, Vector3 pos, Quaternion rot)
    {
        if (go == null) return;
        Undo.RecordObject(go.transform, "move");
        go.transform.SetPositionAndRotation(pos, rot);
    }

    // NPC'yi koy ve ocağa (ya da verilen noktaya) baksın
    private static void MoveNpc(string name, Vector3 pos, Vector3 lookAt)
    {
        GameObject go = Find(name);
        if (go == null) { Debug.LogWarning($"ObaBuilder: '{name}' bulunamadı."); return; }
        Vector3 d = lookAt - pos;
        d.y = 0f;
        Move(go, pos, d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : go.transform.rotation);
    }

    // Basit URP materyalleri: Assets/_Projects/Materials/Oba altında asset olarak saklanır (tekrar kurulumda yeniden kullanılır)
    private static void LoadMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Projects/Materials"))
            AssetDatabase.CreateFolder("Assets/_Projects", "Materials");
        if (!AssetDatabase.IsValidFolder(MatFolder))
            AssetDatabase.CreateFolder("Assets/_Projects/Materials", "Oba");

        mats = new Dictionary<string, Material>
        {
            ["Toprak"]       = Mat("M_Oba_Toprak", new Color(0.36f, 0.32f, 0.24f), 0.05f),
            ["Kar"]          = Mat("M_Oba_Kar", new Color(0.86f, 0.88f, 0.92f), 0.25f),
            ["Tepe"]         = Mat("M_Oba_Tepe", new Color(0.32f, 0.3f, 0.25f), 0.05f),
            ["Dag"]          = Mat("M_Oba_Dag", new Color(0.24f, 0.25f, 0.29f), 0.05f),
            ["Tas"]          = Mat("M_Oba_Tas", new Color(0.38f, 0.36f, 0.34f), 0.15f),
            ["Odun"]         = Mat("M_Oba_Odun", new Color(0.3f, 0.19f, 0.11f), 0.1f),
            ["Kece"]         = Mat("M_Oba_Kece", new Color(0.74f, 0.68f, 0.56f), 0.05f),
            ["Kumas"]        = Mat("M_Oba_Kumas", new Color(0.85f, 0.8f, 0.68f), 0.05f),
            ["KumasKirmizi"] = Mat("M_Oba_KumasKirmizi", new Color(0.55f, 0.1f, 0.07f), 0.05f),
            ["KumasMavi"]    = Mat("M_Oba_KumasMavi", new Color(0.15f, 0.25f, 0.5f), 0.05f),
            ["Saman"]        = Mat("M_Oba_Saman", new Color(0.72f, 0.6f, 0.32f), 0.05f),
            ["Demir"]        = Mat("M_Oba_Demir", new Color(0.18f, 0.18f, 0.2f), 0.6f, metallic: 0.8f),
            ["Boynuz"]       = Mat("M_Oba_Boynuz", new Color(0.12f, 0.1f, 0.08f), 0.4f),
            ["Alev"]         = Mat("M_Oba_Alev", new Color(1f, 0.6f, 0.2f), 0f, emission: new Color(1f, 0.55f, 0.15f) * 4f),
            ["Kor"]          = Mat("M_Oba_Kor", new Color(1f, 0.3f, 0.05f), 0f, emission: new Color(1f, 0.25f, 0.05f) * 3f),
        };
        AssetDatabase.SaveAssets();
    }

    private static Material Mat(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(m);
        return m;
    }
}
