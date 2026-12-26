using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OdulBaglayici
{
    private const string PropFolder = "Assets/_Projects/Prefabs/Props";
    private static readonly string[] Sahneler = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    [MenuItem("Tamu/Ödül Modellerini Kapılara Bağla")]
    public static void Bagla()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string start = SceneManager.GetActiveScene().path;

        foreach (string ad in Sahneler)
        {
            string path = $"Assets/_Projects/Scenes/{ad}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int n = 0;
            foreach (DoorReward d in Object.FindObjectsByType<DoorReward>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedObject so = new SerializedObject(d);
                bool ok = Ata(so, "boonModel", "KamAynasi") & Ata(so, "kutModel", "KutKristali")
                        & Ata(so, "healModel", "KimizTulumu") & Ata(so, "ocakModel", "Mangal");
                so.ApplyModifiedProperties();
                if (ok) n++;
            }
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"Ödüller ({ad}): {n} kapıya bağlandı.");
        }

        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
    }

    private static bool Ata(SerializedObject so, string alan, string prefab)
    {
        SerializedProperty p = so.FindProperty(alan);
        if (p == null)
        {
            Debug.LogWarning($"DoorReward'da '{alan}' diye bir alan yok. Adını kontrol et.");
            return false;
        }
        p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/{prefab}.prefab");
        return p.objectReferenceValue != null;
    }
}
