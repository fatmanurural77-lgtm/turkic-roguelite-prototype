using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ObaKoyluYerlesim
{
    private const string NpcFolder = "Assets/_Projects/Prefabs/NPC";
    private const string PropFolder = "Assets/_Projects/Prefabs/Props";
    private const string KoyluRoot = "--- Köylüler ---";
    private const string DekorRoot = "--- Oba Dekor ---";
    private static readonly Vector3 Ocak = Vector3.zero;

    [MenuItem("Tamu/Oba Köylülerini Yerleştir")]
    public static void Yerlestir()
    {
        if (SceneManager.GetActiveScene().name != SceneFlow.Oba)
        {
            EditorUtility.DisplayDialog("Oba", $"Önce '{SceneFlow.Oba}' sahnesini aç.", "Tamam");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/OtagAcik.prefab") == null) ArenaPropSetup.SetupAll();
        HazirlaNpc("Yasli", "Koylu_Yasli", KoyluSetup.Yasli);
        HazirlaNpc("Kadin", "Koylu_Kadin", KoyluSetup.Kadin);
        HazirlaNpc("Nine", "Koylu_Nine", KoyluSetup.Nine);
        HazirlaNpc("Bars", "Bars", KoyluSetup.Bars);
        HazirlaNpc("Ezgi", "Ezgi", KoyluSetup.Ezgi);

        Undo.SetCurrentGroupName("Oba Köylüleri");
        GameObject dekor = YeniKok(DekorRoot);
        GameObject koylu = YeniKok(KoyluRoot);

        Vector3 otag1 = new Vector3(-18f, 0f, 3f);
        Vector3 otag2 = new Vector3(4f, 0f, -16f);
        Vector3 otag3 = new Vector3(19f, 0f, 0f);
        Koy(dekor, PropFolder, "Otag", otag1, Ocak, 0.85f);
        Koy(dekor, PropFolder, "OtagAcik", otag2, Ocak, 0.85f);
        Koy(dekor, PropFolder, "OtagAralik", otag3, Ocak, 0.85f);

        Vector3 kapi2 = KapiOnu(otag2, 4.2f);
        Koy(dekor, PropFolder, "AlcakMasa", kapi2 + new Vector3(2.2f, 0f, 0.3f), Ocak, 1f);
        Koy(dekor, PropFolder, "Kup", kapi2 + new Vector3(3.2f, 0f, -1.4f), Ocak, 1f);

        Vector3 kapi1 = KapiOnu(otag1, 4.2f);
        Koy(dekor, PropFolder, "Kup", kapi1 + new Vector3(-0.6f, 0f, -2f), Ocak, 0.9f);
        Koy(dekor, PropFolder, "Kup", kapi1 + new Vector3(-1.4f, 0f, -2.6f), Ocak, 0.75f);

        Koy(koylu, NpcFolder, "Ezgi", new Vector3(-3.2f, 0f, 1.4f), Ocak, 1f);
        Koy(koylu, NpcFolder, "Bars", new Vector3(18f, 0f, -7f), new Vector3(12f, 0f, -8f), 1f);
        Koy(koylu, NpcFolder, "Koylu_Nine", kapi2, Ocak, 1f);
        Koy(koylu, NpcFolder, "Koylu_Kadin", kapi1 + new Vector3(0.4f, 0f, -1.2f), kapi1 + new Vector3(-1.4f, 0f, -2.6f), 1f);
        Koy(koylu, NpcFolder, "Koylu_Yasli", new Vector3(17f, 0f, 9f), new Vector3(13f, 0f, 12f), 1f);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Oba köylüleri ve otağları yerleştirildi. Elle taşıdıkların bu menüyü tekrar çalıştırınca baştan kurulur.");
    }

    private static void HazirlaNpc(string model, string prefab, System.Action kur)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>($"{NpcFolder}/{prefab}.prefab") != null) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Projects/Models/{model}/{model}.fbx") == null) return;
        kur();
    }

    private static GameObject YeniKok(string name)
    {
        foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
            if (g.name == name) Undo.DestroyObjectImmediate(g);
        GameObject root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, name);
        return root;
    }

    private static Vector3 KapiOnu(Vector3 otag, float mesafe)
    {
        Vector3 d = Ocak - otag;
        d.y = 0f;
        return otag + d.normalized * mesafe;
    }

    private static void Koy(GameObject parent, string folder, string prefab, Vector3 pos, Vector3 bak, float scale)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{prefab}.prefab");
        if (asset == null)
        {
            Debug.LogWarning($"Oba: {folder}/{prefab}.prefab yok, atlandı.");
            return;
        }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.transform);
        Vector3 d = bak - pos;
        d.y = 0f;
        go.transform.SetPositionAndRotation(pos, d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity);
        go.transform.localScale = Vector3.one * scale;
        Undo.RegisterCreatedObjectUndo(go, prefab);
    }
}
