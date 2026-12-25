using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArenaSusleme
{
    private const string PropFolder = "Assets/_Projects/Prefabs/Props";
    private const string ScenePath = "Assets/_Projects/Scenes/";
    private const string Kok = "--- Tamu Süsleme ---";

    private struct P
    {
        public string ad;
        public Vector3 pos;
        public float yaw;
        public float scale;
        public P(string ad, float x, float y, float z, float yaw = 0f, float scale = 1f)
        { this.ad = ad; pos = new Vector3(x, y, z); this.yaw = yaw; this.scale = scale; }
    }

    [MenuItem("Tamu/Arenaları Süsle")]
    public static void Hepsi()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string start = SceneManager.GetActiveScene().path;
        if (AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/KurtKorkuluk.prefab") == null) ArenaPropSetup.SetupAll();

        Kur("ArenaScene_B", NehirArenasi());
        Kur("ArenaScene_Large", GenisArena());
        Kur("ArenaScene_Ocak", OcakArenasi());

        if (!string.IsNullOrEmpty(start)) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
    }

    private static List<P> NehirArenasi() => new List<P>
    {
        new P("KurtKorkuluk", -6.5f, 0f, 3.4f, 180f),
        new P("KurtKorkuluk", 6.5f, 0f, 3.4f, 180f),
        new P("KurtKorkuluk", 16.5f, 0f, 3.4f, 180f),
        new P("KurtKorkuluk", -17.7f, 0f, -3.4f),
        new P("KurtKorkuluk", -6.5f, 0f, -3.4f),
        new P("KurtKorkuluk", 6.5f, 0f, -3.4f),
        new P("KurtKorkuluk", 16.5f, 0f, -3.4f),
        new P("Mangal", -3.9f, 0f, -4.4f),
        new P("Mangal", 3.9f, 0f, -4.4f),
        new P("Balbal", -2.6f, 0f, 16.4f, 180f),
        new P("Balbal", 2.6f, 0f, 16.4f, 180f),
        new P("Kristal", 19.2f, 0f, 4.6f, 30f),
        new P("KayaSutun", 19.4f, 0f, 12.2f, 40f),
        new P("KayaAlcak", 18.3f, 0f, 13.9f, 110f, 1.1f),
        new P("KemikYigini", -9f, 0f, -11f, 70f),
        new P("KulYigini", 10f, 0f, -10.5f, 200f),
        new P("Kancalar", -19.3f, 0f, 1.2f, 90f),
        new P("Tug", -12.2f, 0f, -16.5f),
        new P("Tug", 12.2f, 0f, -16.5f),
    };

    private static List<P> GenisArena()
    {
        const float g = 0.1f, t = 2.55f;
        return new List<P>
        {
            new P("KurtKorkuluk", -13.5f, t, 14.2f, 180f),
            new P("KurtKorkuluk", -3.5f, t, 14.2f, 180f),
            new P("KurtKorkuluk", 3f, t, 14.2f, 180f),
            new P("KurtKorkuluk", 13.5f, t, 14.2f, 180f),
            new P("Tug", -3.2f, t, 20.6f),
            new P("Tug", 3.2f, t, 20.6f),
            new P("Mangal", -13f, t, 20.5f),
            new P("Mangal", 13f, t, 20.5f),
            new P("Balbal", -6.8f, t, 20.9f, 180f),
            new P("Balbal", 6.8f, t, 20.9f, 180f),
            new P("Sandik", 19f, t, 20.8f, 200f),
            new P("KaburgaKemeri", -2.3f, g, -0.3f),
            new P("Kristal", -9.8f, g, -6.6f, 15f),
            new P("Kristal", 9.2f, g, 5.6f, 200f),
            new P("KapiKemeri", 0f, g, -21.2f, 0f, 1.3f),
            new P("Mangal", -4f, g, -20.6f),
            new P("Mangal", 4f, g, -20.6f),
            new P("KayaSutun", -20f, g, -19.8f, 20f),
            new P("KayaAlcak", -17.8f, g, -20.5f, 160f),
            new P("KemikYigini", -19.5f, g, -17.2f, 80f),
            new P("KuruAgac", -17.5f, g, -18f, 200f),
            new P("Totem", 20.2f, g, -15.8f, -90f),
            new P("KulYigini", 19.8f, g, -13.6f, 30f),
            new P("Kazan", -19.8f, g, -1f),
            new P("Balbal", -20.3f, g, 2.6f, 90f),
        };
    }

    private static List<P> OcakArenasi() => new List<P>
    {
        new P("Ors", 20f, 0f, 19.5f, -135f),
        new P("Kazan", 17.2f, 0f, 21.3f),
        new P("Mangal", 21.6f, 0f, 16.4f),
        new P("Kancalar", 21.8f, 0f, 21.8f, -135f),
        new P("Balbal", -21f, 0f, 21f, 135f),
        new P("Tug", -18f, 0f, 22f),
        new P("KayaSutun", -21.8f, 0f, 17.3f, 60f),
        new P("KemikYigini", -20f, 0f, -20f, 30f),
        new P("KuruAgac", -21.5f, 0f, -18f, 120f),
        new P("Totem", -18f, 0f, -21.5f, 45f),
        new P("Kristal", 21.8f, 0f, -14.5f, -60f),
        new P("Balbal", -3.4f, 0f, 21.3f, 180f),
        new P("Balbal", 3.4f, 0f, 21.3f, 180f),
        new P("Balbal", -3.4f, 0f, -21.3f),
        new P("Balbal", 3.4f, 0f, -21.3f),
        new P("Mangal", 12f, 2.5f, -12f),
        new P("Tug", 7f, 5f, -7f),
        new P("Tug", -7f, 5f, 7f),
        new P("Mangal", -3.2f, 7.5f, -3.2f),
        new P("Mangal", 3.2f, 7.5f, -3.2f),
    };

    private static void Kur(string sahne, List<P> liste)
    {
        string path = ScenePath + sahne + ".unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) { Debug.LogWarning($"Süsleme: {path} yok."); return; }
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        foreach (GameObject g in s.GetRootGameObjects())
            if (g.name == Kok) Object.DestroyImmediate(g);
        GameObject root = new GameObject(Kok);

        List<Vector3> yasak = new List<Vector3>();
        foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr.gameObject.scene != s) continue;
            string n = tr.name;
            if (n.StartsWith("SP_") || n.StartsWith("ExitDoor") || n.StartsWith("Portal_") || n == "BossSpawnPoint" || n == "Player")
                yasak.Add(tr.position);
        }

        int konan = 0, atlanan = 0;
        foreach (P p in liste)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropFolder}/{p.ad}.prefab");
            if (asset == null) { Debug.LogWarning($"Süsleme: {p.ad} prefabı yok."); atlanan++; continue; }
            bool kati = asset.GetComponent<Collider>() != null || asset.GetComponentInChildren<Collider>() != null;
            float sinir = kati ? 2f : 1.2f;
            bool cakisiyor = false;
            foreach (Vector3 y in yasak)
            {
                Vector2 d = new Vector2(y.x - p.pos.x, y.z - p.pos.z);
                if (d.magnitude < sinir && Mathf.Abs(y.y - p.pos.y) < 2.5f) { cakisiyor = true; break; }
            }
            if (cakisiyor) { Debug.LogWarning($"Süsleme ({sahne}): {p.ad} {p.pos} bir doğma noktasına/kapıya çok yakın, atlandı."); atlanan++; continue; }

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
            go.transform.SetPositionAndRotation(p.pos, Quaternion.Euler(0f, p.yaw, 0f));
            go.transform.localScale = Vector3.one * p.scale;
            konan++;
        }

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log($"Süsleme ({sahne}): {konan} parça kondu, {atlanan} atlandı.");
    }
}
