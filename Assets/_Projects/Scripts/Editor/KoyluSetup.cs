using UnityEditor;
using UnityEngine;

public static class KoyluSetup
{
    private const string PrefabFolder = "Assets/_Projects/Prefabs/NPC";

    [MenuItem("Tamu/Model Kur/Köylü: Yaşlı Çoban")]
    public static void Yasli() => Kur("Yasli", "Koylu_Yasli", 1.7f);

    [MenuItem("Tamu/Model Kur/Köylü: Kadın")]
    public static void Kadin() => Kur("Kadin", "Koylu_Kadin", 1.65f);

    [MenuItem("Tamu/Model Kur/Köylü: Nine")]
    public static void Nine() => Kur("Nine", "Koylu_Nine", 1.55f);

    [MenuItem("Tamu/Model Kur/Ezgi")]
    public static void Ezgi() => Kur("Ezgi", "Ezgi", 1.65f);

    [MenuItem("Tamu/Model Kur/Bars")]
    public static void Bars() => Kur("Bars", "Bars", 1.7f);

    private static void Kur(string model, string prefabName, float height)
    {
        string prefab = $"{PrefabFolder}/{prefabName}.prefab";
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/_Projects/Prefabs", "NPC");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null)
        {
            GameObject root = new GameObject(prefabName);
            root.AddComponent<CapsuleCollider>();
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            Object.DestroyImmediate(root);
        }

        CharacterModelSetup.Setup(new CharacterModelSetup.Config
        {
            name = model,
            prefab = prefab,
            height = height,
            clips = new[]
            {
                new CharacterModelSetup.Clip("Idle", "Idle", true, locomotion: 0f),
                new CharacterModelSetup.Clip("Talk", "Talk", true, exitTime: -1f),
            },
            afterAttach = (root, m, folder) =>
            {
                m.transform.localPosition += Vector3.up * height * 0.5f;
                CapsuleCollider cap = root.GetComponent<CapsuleCollider>();
                if (cap == null) cap = root.AddComponent<CapsuleCollider>();
                cap.height = height;
                cap.radius = 0.3f;
                cap.center = new Vector3(0f, height * 0.5f, 0f);
            },
        });
    }
}
