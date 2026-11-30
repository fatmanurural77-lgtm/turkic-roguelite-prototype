using UnityEditor;
using UnityEngine;

// Temir Han modeline çekicini takar (CharacterModelSetup çağırır).
// Çekiç modelinin en uzun ekseni = sap; başın olduğu uç = köşelerin yığıldığı taraf.
public static class TemirHanHammerSetup
{
    public static void Attach(GameObject root, GameObject model, string folder)
    {
        Transform old = model.transform.Find("Cekic");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Transform holder = new GameObject("Cekic").transform;
        holder.SetParent(model.transform, false);
        holder.localScale = Vector3.one;   // Model ölçeğinde: dev boss'la birlikte büyür

        GameObject mesh = PropSetup.Instantiate(folder + "/TemirHan_Cekic.fbx", folder + "/TemirHan_Cekic_Albedo.jpg",
            folder + "/TemirHan_Cekic_Normal.png", folder + "/M_TemirHan_Cekic.mat", holder, "CekicModeli");
        if (mesh != null && PropSetup.Measure(mesh.transform, out Vector3 size, out Vector3 center, out Vector3 mean))
        {
            int handle = 0;
            for (int i = 1; i < 3; i++) if (size[i] > size[handle]) handle = i;
            int face = (handle + 1) % 3, other = (handle + 2) % 3;
            if (size[other] > size[face]) face = other;            // Başın uzun yanı = vuran yüzlerin ekseni
            float sign = mean[handle] >= center[handle] ? 1f : -1f; // Baş (ağır uç) bu tarafta

            // Model ölçeğinde: karakter ~2 birim boyunda; çekiç boyunun yarısı kadar
            float scale = 1.05f / Mathf.Max(size[handle], 0.0001f);
            // Tutuş noktası: sapın alt ucundan %30 yukarısı (sağ el), sol el onun altında
            Vector3 grip = center - PropSetup.Axis(handle, sign) * (size[handle] * 0.2f);
            PropSetup.Orient(mesh.transform, PropSetup.Axis(face), PropSetup.Axis(handle, sign), grip, scale);
            Debug.Log($"Çekiç ölçüldü: sap {"XYZ"[handle]} ({(sign > 0 ? "+" : "-")}), x{scale:0.###}");
        }

        HammerRig rig = model.GetComponent<HammerRig>();
        if (rig == null) rig = model.AddComponent<HammerRig>();
        SerializedObject so = new SerializedObject(rig);
        so.FindProperty("hammer").objectReferenceValue = holder;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
