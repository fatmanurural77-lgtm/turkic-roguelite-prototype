using System.Linq;
using UnityEditor;
using UnityEngine;

// Meshy'den gelen tek parça eşyaları (yay, kalkan, çekiç) modele takmak için ortak yardımcılar.
public static class PropSetup
{
    // Eşya modelini içe aktar, materyalini ver, verilen kökün altına koy.
    public static GameObject Instantiate(string fbxPath, string albedo, string normal, string matPath, Transform parent, string name)
    {
        ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (imp == null) return null;
        if (imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.globalScale != 1f)
        {
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.globalScale = 1f;
            imp.SaveAndReimport();
        }
        CharacterModelSetup.MarkNormalMap(normal);
        Material mat = CharacterModelSetup.MakeLitMaterial(matPath,
            AssetDatabase.LoadAssetAtPath<Texture2D>(albedo), AssetDatabase.LoadAssetAtPath<Texture2D>(normal), null, Color.black, 0.4f);

        GameObject mesh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath), parent);
        mesh.name = name;
        foreach (MeshRenderer r in mesh.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
        foreach (Collider c in mesh.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return mesh;
    }

    // Modelin köşelerini kökün uzayında ölç: boy, merkez, ortalama
    public static bool Measure(Transform mesh, out Vector3 size, out Vector3 center, out Vector3 mean)
    {
        Vector3[] pts = mesh.GetComponentsInChildren<MeshFilter>()
            .Where(f => f.sharedMesh != null)
            .SelectMany(f => f.sharedMesh.vertices.Select(v => mesh.InverseTransformPoint(f.transform.TransformPoint(v))))
            .ToArray();
        size = center = mean = Vector3.zero;
        if (pts.Length == 0) return false;
        Vector3 min = pts[0], max = pts[0], sum = Vector3.zero;
        foreach (Vector3 p in pts) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); sum += p; }
        size = max - min; center = (min + max) * 0.5f; mean = sum / pts.Length;
        return true;
    }

    // Eşyayı, kökün +Z'si "fwdAxis" yönüne, +Y'si "upAxis" yönüne bakacak şekilde döndür, ortala, boyla
    public static void Orient(Transform mesh, Vector3 fwdAxis, Vector3 upAxis, Vector3 center, float scale)
    {
        Quaternion r = Quaternion.Inverse(Quaternion.LookRotation(fwdAxis, upAxis));
        mesh.localRotation = r;
        mesh.localScale = Vector3.one * scale;
        mesh.localPosition = -(r * center) * scale;
    }

    public static Vector3 Axis(int i, float sign = 1f) { Vector3 v = Vector3.zero; v[i] = sign; return v; }
}
