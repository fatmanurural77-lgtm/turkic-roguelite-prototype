using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class KapiKemerleri
{
    private const string Prefab = "Assets/_Projects/Prefabs/Props/KapiKemeri.prefab";
    private const string Kok = "--- Kapı Kemerleri ---";
    private const float KemerGenislik = 3.85f;
    private const float YaziYuksekligi = 4.6f;
    private static readonly string[] Sahneler = { "ArenaScene", "ArenaScene_B", "ArenaScene_Large", "ArenaScene_Ocak" };

    [MenuItem("Tamu/Kapılara Kemer Koy")]
    public static void Hepsi()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        GameObject kemer = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (kemer == null) { EditorUtility.DisplayDialog("Kemer", "Önce Tamu > Arena Parçalarını Kur.", "Tamam"); return; }
        string start = SceneManager.GetActiveScene().path;

        foreach (string ad in Sahneler)
        {
            string path = $"Assets/_Projects/Scenes/{ad}.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject g in s.GetRootGameObjects())
                if (g.name == Kok) Object.DestroyImmediate(g);
            GameObject root = new GameObject(Kok);

            DoorReward[] kapilar = Object.FindObjectsByType<DoorReward>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            List<Vector3> elle = new List<Vector3>();
            foreach (GameObject g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (PrefabUtility.GetCorrespondingObjectFromSource(g) == kemer) elle.Add(g.transform.position);

            int n = 0;
            foreach (DoorReward d in kapilar)
            {
                SerializedObject so = new SerializedObject(d);
                SerializedProperty yazi = so.FindProperty("labelHeight");
                if (yazi != null) { yazi.floatValue = YaziYuksekligi; so.ApplyModifiedProperties(); }

                Transform t = d.transform;
                Vector3 taban = t.position - Vector3.up * t.lossyScale.y * 0.5f;
                bool varmis = false;
                foreach (Vector3 e in elle)
                    if (Vector2.Distance(new Vector2(e.x, e.z), new Vector2(taban.x, taban.z)) < 2f) { varmis = true; break; }
                if (varmis) continue;

                float enYakin = 99f;
                foreach (DoorReward o in kapilar)
                    if (o != d) enYakin = Mathf.Min(enYakin, Vector3.Distance(o.transform.position, t.position));
                float olcek = Mathf.Clamp(enYakin / (KemerGenislik + 0.1f), 1.07f, 1.3f);

                GameObject k = (GameObject)PrefabUtility.InstantiatePrefab(kemer, root.transform);
                k.transform.SetPositionAndRotation(taban, Quaternion.Euler(0f, t.eulerAngles.y, 0f));
                k.transform.localScale = Vector3.one * olcek;
                n++;
            }

            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            Debug.Log($"Kemer ({ad}): {kapilar.Length} kapı, {n} yeni kemer.");
        }

        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
    }
}
