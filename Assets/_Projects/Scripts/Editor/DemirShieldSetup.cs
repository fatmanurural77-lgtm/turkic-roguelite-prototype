using UnityEditor;
using UnityEngine;

// Demir Körmös modeline rünlü kalkanı takar (CharacterModelSetup çağırır).
// Eski küp kalkan görünmez olur ama çarpışma kutusu kalır: engelleme kodu onu kullanıyor.
public static class DemirShieldSetup
{
    private const float Diameter = 0.95f;

    public static void Attach(GameObject root, GameObject model, string folder)
    {
        // Eski küp kalkanın görüntüsünü kapat (collider kalsın)
        Transform cube = root.transform.Find("Kalkan");
        if (cube != null)
            foreach (Renderer r in cube.GetComponentsInChildren<Renderer>()) r.enabled = false;

        Transform old = model.transform.Find("KalkanGoruntu");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        float k = model.transform.localScale.x;
        Transform holder = new GameObject("KalkanGoruntu").transform;
        holder.SetParent(model.transform, false);
        holder.localScale = Vector3.one / k;   // Gerçek metre

        GameObject mesh = PropSetup.Instantiate(folder + "/DemirKormos_Kalkan.fbx", folder + "/DemirKormos_Kalkan_Albedo.jpg",
            folder + "/DemirKormos_Kalkan_Normal.png", folder + "/M_DemirKormos_Kalkan.mat", holder, "KalkanModeli");
        if (mesh != null && PropSetup.Measure(mesh.transform, out Vector3 size, out Vector3 center, out Vector3 mean))
        {
            // En ince eksen = kalkanın yüzünün baktığı yön; işareti göbeğin (kabartmanın) çıktığı taraf
            int thin = 0;
            for (int i = 1; i < 3; i++) if (size[i] < size[thin]) thin = i;
            int up = (thin + 1) % 3, other = (thin + 2) % 3;
            if (size[other] > size[up]) { int t = up; up = other; other = t; }
            float sign = mean[thin] >= center[thin] ? 1f : -1f;
            float scale = Diameter / Mathf.Max(size[up], size[other], 0.0001f);
            PropSetup.Orient(mesh.transform, PropSetup.Axis(thin, sign), PropSetup.Axis(up), center, scale);
            Debug.Log($"Kalkan ölçüldü: yüz {(sign > 0 ? "+" : "-")}{"XYZ"[thin]}, x{scale:0.###}");
        }

        ShieldRig rig = model.GetComponent<ShieldRig>();
        if (rig == null) rig = model.AddComponent<ShieldRig>();
        SerializedObject so = new SerializedObject(rig);
        so.FindProperty("shield").objectReferenceValue = holder;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
