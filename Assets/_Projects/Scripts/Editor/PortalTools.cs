using UnityEditor;
using UnityEngine;

// Editör aracı: birbirine bağlı iki ışınlanma portalı ekler.
// Menü: Tamu > Portal Çifti Ekle  -> Scene görünümünün baktığı yerin iki yanına iki portal koyar.
// Sonra Move aracıyla (W) istediğin yere taşı, döndür (E): mavi ok çıkış yönüdür.
public static class PortalTools
{
    [MenuItem("Tamu/Portal Çifti Ekle")]
    private static void AddPair()
    {
        Vector3 center = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        center.y = 0f;
        GameObject root = FindOrCreateRoot();
        var (a, b) = CreatePair(center + Vector3.left * 4f, Quaternion.identity,
                                center + Vector3.right * 4f, Quaternion.identity, root.transform);
        Selection.objects = new Object[] { a.gameObject, b.gameObject };
        Debug.Log("Portal çifti eklendi. Taşı (W), döndür (E): mavi ok çıkış yönü.");
    }

    public static GameObject FindOrCreateRoot()
    {
        GameObject root = GameObject.Find("--- Portallar ---");
        if (root == null)
        {
            root = new GameObject("--- Portallar ---");
            Undo.RegisterCreatedObjectUndo(root, "Portallar");
        }
        return root;
    }

    public static (TeleportPortal, TeleportPortal) CreatePair(Vector3 posA, Quaternion rotA, Vector3 posB, Quaternion rotB, Transform parent)
    {
        TeleportPortal a = Create("Portal_A", posA, rotA, parent);
        TeleportPortal b = Create("Portal_B", posB, rotB, parent);
        Link(a, b);
        Link(b, a);
        return (a, b);
    }

    private static TeleportPortal Create(string name, Vector3 pos, Quaternion rot, Transform parent)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.3f, 0f);
        box.size = new Vector3(1.6f, 2.6f, 0.8f);
        return go.AddComponent<TeleportPortal>();
    }

    // Seri hale getirilmiş alanı (partner) editörde düzgün kaydetmek için SerializedObject kullan
    private static void Link(TeleportPortal from, TeleportPortal to)
    {
        SerializedObject so = new SerializedObject(from);
        so.FindProperty("partner").objectReferenceValue = to;
        so.ApplyModifiedProperties();
    }
}
