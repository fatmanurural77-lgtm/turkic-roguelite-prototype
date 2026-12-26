using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DonemUyumu
{
    private static readonly (string asset, string title)[] Kartlar =
    {
        ("Buff_Bozkir", "Bozkır Yeli"),
        ("Buff_GokKementi", "Gök Arkanı"),
        ("Buff_Ruzgar", "Yel Oku"),
        ("Buff_Umay", "Umay'ın Ülüşü"),
        ("Buff_UstaOkcu", "Mergen"),
    };

    private static readonly (string eski, string yeni)[] Npcler =
    {
        ("Bolat Usta", "Temirçi Bolat"),
    };

    [MenuItem("Tamu/Dönem Uyumunu Uygula")]
    public static void Uygula()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int kart = 0;
        foreach ((string asset, string title) in Kartlar)
        {
            BuffDefinition b = AssetDatabase.LoadAssetAtPath<BuffDefinition>($"Assets/_Projects/Buffs/{asset}.asset");
            if (b == null) { Debug.LogWarning($"Dönem uyumu: {asset} bulunamadı."); continue; }
            SerializedObject so = new SerializedObject(b);
            so.FindProperty("title").stringValue = title;
            so.ApplyModifiedPropertiesWithoutUndo();
            kart++;
        }

        int hikaye = 0;
        MethodInfo yukle = typeof(StoryDatabase).GetMethod("LoadDefaults", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (string guid in AssetDatabase.FindAssets("t:StoryDatabase"))
        {
            StoryDatabase db = AssetDatabase.LoadAssetAtPath<StoryDatabase>(AssetDatabase.GUIDToAssetPath(guid));
            if (db == null || yukle == null) continue;
            yukle.Invoke(db, null);
            EditorUtility.SetDirty(db);
            hikaye++;
        }
        AssetDatabase.SaveAssets();

        int npc = 0;
        string start = SceneManager.GetActiveScene().path;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Projects/Scenes" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool degisti = false;
            foreach (NpcTalk t in Object.FindObjectsByType<NpcTalk>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedObject so = new SerializedObject(t);
                SerializedProperty p = so.FindProperty("npcName");
                foreach ((string eski, string yeni) in Npcler)
                {
                    if (p.stringValue != eski) continue;
                    p.stringValue = yeni;
                    so.ApplyModifiedProperties();
                    degisti = true;
                    npc++;
                }
            }
            if (degisti)
            {
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
            }
        }
        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);

        Debug.Log($"Dönem uyumu: {kart} kart adı, {hikaye} hikâye veritabanı, {npc} NPC adı güncellendi.");
    }
}
