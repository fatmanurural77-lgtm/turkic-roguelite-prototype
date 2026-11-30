using UnityEditor;
using UnityEngine;

// Akbaş Kam modeline asasını takar (CharacterModelSetup çağırır).
// Asanın en uzun ekseni = boyu; çanların asılı olduğu uç (köşelerin yığıldığı taraf) = üst.
public static class KamStaffSetup
{
    private const float Length = 1.75f;   // Kam ~1.9 m: asa omzuna kadar

    public static void Attach(GameObject root, GameObject model, string folder)
    {
        Transform old = model.transform.Find("Asa");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        float k = model.transform.localScale.x;
        Transform holder = new GameObject("Asa").transform;
        holder.SetParent(model.transform, false);
        holder.localScale = Vector3.one / k;   // Gerçek metre

        GameObject mesh = PropSetup.Instantiate(folder + "/AkbasKam_Asa.fbx", folder + "/AkbasKam_Asa_Albedo.jpg",
            folder + "/AkbasKam_Asa_Normal.png", folder + "/M_AkbasKam_Asa.mat", holder, "AsaModeli");
        if (mesh != null && PropSetup.Measure(mesh.transform, out Vector3 size, out Vector3 center, out Vector3 mean))
        {
            int along = 0;
            for (int i = 1; i < 3; i++) if (size[i] > size[along]) along = i;
            int side = (along + 1) % 3;
            float sign = mean[along] >= center[along] ? 1f : -1f;   // Çanlar üstte
            float scale = Length / Mathf.Max(size[along], 0.0001f);
            Vector3 bottom = center - PropSetup.Axis(along, sign) * (size[along] * 0.5f);   // Pivot alt uçta
            PropSetup.Orient(mesh.transform, PropSetup.Axis(side), PropSetup.Axis(along, sign), bottom, scale);
        }

        StaffRig rig = model.GetComponent<StaffRig>();
        if (rig == null) rig = model.AddComponent<StaffRig>();
        SerializedObject so = new SerializedObject(rig);
        so.FindProperty("staff").objectReferenceValue = holder;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
