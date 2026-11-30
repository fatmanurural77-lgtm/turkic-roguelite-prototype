using System.Linq;
using UnityEditor;
using UnityEngine;

// Yek Okçu modeline yayı ve eldeki oku takar (CharacterModelSetup çağırır).
// Yay modelinin hangi ekseninin "kol", hangisinin "ok yönü" olduğunu kendisi ÖLÇER:
//  - en uzun eksen = yayın kolları (yukarı)
//  - ikinci uzun eksen = ok yönü; işareti, köşelerin (gövdenin) yığıldığı taraf: ip tarafında köşe az
public static class ArcherBowSetup
{
    private const float BowLength = 1.35f;   // Okçunun boyu 2 m: yay omuzdan bel altına
    private const float ArrowLength = 0.8f;

    public static void Attach(GameObject root, GameObject model, string folder)
    {
        float k = model.transform.localScale.x;   // Model ölçeği: çocuklar gerçek metre olsun diye 1/k
        foreach (string n in new[] { "Yay", "ElOku" })
        {
            Transform old = model.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // --- Yay ---
        string bowPath = folder + "/YekOkcu_Yay.fbx";
        ModelImporter imp = AssetImporter.GetAtPath(bowPath) as ModelImporter;
        GameObject bowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(bowPath);
        Transform bow = null;
        if (imp != null && bowAsset != null)
        {
            if (imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.globalScale != 1f)
            {
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.globalScale = 1f;
                imp.SaveAndReimport();
                bowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(bowPath);
            }
            CharacterModelSetup.MarkNormalMap(folder + "/YekOkcu_Yay_Normal.png");
            Material bowMat = CharacterModelSetup.MakeLitMaterial(folder + "/M_YekOkcu_Yay.mat",
                AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/YekOkcu_Yay_Albedo.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/YekOkcu_Yay_Normal.png"), null, Color.black, 0.35f);

            bow = new GameObject("Yay").transform;
            bow.SetParent(model.transform, false);
            bow.localScale = Vector3.one / k;

            GameObject mesh = (GameObject)PrefabUtility.InstantiatePrefab(bowAsset, bow);
            mesh.name = "YayModeli";
            foreach (MeshRenderer r in mesh.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = bowMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            foreach (Collider c in mesh.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            OrientBow(mesh.transform);
        }

        // --- Eldeki ok: ince gövde + parlayan uç (Yek'in gözleriyle aynı soluk yeşil) ---
        Transform arrow = new GameObject("ElOku").transform;
        arrow.SetParent(model.transform, false);
        arrow.localScale = Vector3.one / k;
        Material wood = CharacterModelSetup.MakeLitMaterial(folder + "/M_YekOkcu_OkGovde.mat", null, null, null, Color.black, 0.2f);
        wood.SetColor("_BaseColor", new Color(0.75f, 0.7f, 0.6f));   // Kemik rengi
        Material tip = CharacterModelSetup.MakeLitMaterial(folder + "/M_YekOkcu_OkUcu.mat", null, null, null, Color.black, 0.5f);
        tip.SetColor("_BaseColor", new Color(0.55f, 1f, 0.45f));
        tip.SetColor("_EmissionColor", new Color(0.55f, 1f, 0.45f) * 3f);   // Soluk yeşil, parlayan uç

        GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shaft.name = "Govde";
        Object.DestroyImmediate(shaft.GetComponent<Collider>());
        shaft.transform.SetParent(arrow, false);
        shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);       // Silindirin ekseni Y: Z'ye çevir
        shaft.transform.localPosition = new Vector3(0f, 0f, ArrowLength * 0.5f);
        shaft.transform.localScale = new Vector3(0.018f, ArrowLength * 0.5f, 0.018f);
        shaft.GetComponent<MeshRenderer>().sharedMaterial = wood;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Uc";
        Object.DestroyImmediate(head.GetComponent<Collider>());
        head.transform.SetParent(arrow, false);
        head.transform.localPosition = new Vector3(0f, 0f, ArrowLength);
        head.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        head.transform.localScale = new Vector3(0.04f, 0.04f, 0.09f);
        head.GetComponent<MeshRenderer>().sharedMaterial = tip;

        // --- Kemiklere bağlayan bileşen ---
        ArcherBowRig rig = model.GetComponent<ArcherBowRig>();
        if (rig == null) rig = model.AddComponent<ArcherBowRig>();
        SerializedObject so = new SerializedObject(rig);
        so.FindProperty("bow").objectReferenceValue = bow;
        so.FindProperty("handArrow").objectReferenceValue = arrow;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Yay modelini, kökün +Z'si ok yönü ve +Y'si kollar olacak şekilde döndür, ortala ve boyla
    private static void OrientBow(Transform mesh)
    {
        Vector3[] pts = mesh.GetComponentsInChildren<MeshFilter>()
            .Where(f => f.sharedMesh != null)
            .SelectMany(f => f.sharedMesh.vertices.Select(v => mesh.InverseTransformPoint(f.transform.TransformPoint(v))))
            .ToArray();
        if (pts.Length == 0) return;

        Vector3 min = pts[0], max = pts[0], sum = Vector3.zero;
        foreach (Vector3 p in pts) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); sum += p; }
        Vector3 size = max - min, center = (min + max) * 0.5f, mean = sum / pts.Length;

        int[] order = Enumerable.Range(0, 3).OrderByDescending(i => size[i]).ToArray();
        int limb = order[0], depth = order[1];
        Vector3 up = Vector3.zero; up[limb] = 1f;
        Vector3 fwd = Vector3.zero; fwd[depth] = mean[depth] >= center[depth] ? 1f : -1f;   // Gövdenin yığıldığı taraf

        Quaternion r = Quaternion.Inverse(Quaternion.LookRotation(fwd, up));
        float s = BowLength / Mathf.Max(size[limb], 0.0001f);
        mesh.localRotation = r;
        mesh.localScale = Vector3.one * s;
        mesh.localPosition = -(r * center) * s;   // Tutuş noktası (yayın ortası) kökte olsun
        Debug.Log($"Yay ölçüldü: kollar {"XYZ"[limb]} ekseninde ({size[limb]:0.##}), ok yönü {(fwd[depth] > 0 ? "+" : "-")}{"XYZ"[depth]}, x{s:0.###}");
    }
}
