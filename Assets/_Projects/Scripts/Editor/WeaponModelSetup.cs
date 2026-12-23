using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WeaponModelSetup
{
    private const string Root = "Assets/_Projects/Models/Weapons";
    private const string PrefabRoot = "Assets/_Projects/Prefabs";

    private static readonly Vector3 BowTipTop = new Vector3(0.0011f, 0.475f, -0.0403f);
    private static readonly Vector3 BowTipBottom = new Vector3(0.0003f, -0.475f, -0.0428f);
    private const float ArrowLength = 0.8f;
    private const float ArrowSide = 0.035f;

    [MenuItem("Tamu/Silah Modellerini Kur")]
    public static void SetupAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        GameObject bow = Prepare("Yay"), arrow = Prepare("Ok"), spear = Prepare("Mizrak");
        if (bow == null || arrow == null || spear == null) return;

        EditPrefab($"{PrefabRoot}/Player.prefab", root => SetupPlayer(root, bow, arrow, spear));
        EditPrefab($"{PrefabRoot}/Arrow.prefab", root => ReplaceVisual(root, arrow, Vector3.zero, keep: "Visual"));
        EditPrefab($"{PrefabRoot}/ThrownSpear.prefab", root => ReplaceVisual(root, spear, new Vector3(0, 0, 0.11f)));

        SetupObaWorkbench(bow, spear);

        AssetDatabase.SaveAssets();
        Debug.Log("Silah modelleri takıldı: Player (yay, ok, mızrak), Arrow, ThrownSpear ve Oba tezgâhı.");
    }

    private static GameObject Prepare(string name)
    {
        string f = $"{Root}/{name}", fbx = $"{f}/{name}.fbx";
        ModelImporter imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null)
        {
            EditorUtility.DisplayDialog("Silah Modelleri", fbx + " bulunamadı.", "Tamam");
            return null;
        }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.globalScale = 1f;
        imp.SaveAndReimport();

        CharacterModelSetup.MarkNormalMap($"{f}/{name}_Normal.png");
        TextureImporter ms = AssetImporter.GetAtPath($"{f}/{name}_MetalSmooth.png") as TextureImporter;
        if (ms != null && ms.sRGBTexture) { ms.sRGBTexture = false; ms.SaveAndReimport(); }

        Material mat = CharacterModelSetup.MakeLitMaterial($"{f}/M_{name}.mat",
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{name}_Albedo.jpg"),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{name}_Normal.png"),
            null, Color.black, 0.5f);
        Texture2D msTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{name}_MetalSmooth.png");
        if (msTex != null)
        {
            mat.SetTexture("_MetallicGlossMap", msTex);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 0.8f);
        }
        EditorUtility.SetDirty(mat);
        materials[name] = mat;
        return AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
    }

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    private static GameObject Place(GameObject model, Transform parent, string name, Vector3 localPos,
                                    Quaternion localRot, float scale = 1f, bool castShadows = true)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = localPos;
        holder.transform.localRotation = localRot;
        holder.transform.localScale = Vector3.one * scale;
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(model, holder.transform);
        Material mat = materials[model.name];
        foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On
                                              : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return holder;
    }

    private static void SetupPlayer(GameObject root, GameObject bow, GameObject arrow, GameObject spear)
    {
        Transform bowModel = FindDeep(root.transform, "BowModel");
        if (bowModel != null)
        {
            DestroyChild(bowModel, "BowMesh");
            Place(bow, bowModel, "BowMesh", Vector3.zero, Quaternion.identity, castShadows: false);

            Transform tipTop = bowModel.Find("TipTop"), tipBottom = bowModel.Find("TipBottom");
            if (tipTop != null) { tipTop.localPosition = BowTipTop; tipTop.localRotation = Quaternion.identity; }
            if (tipBottom != null) { tipBottom.localPosition = BowTipBottom; tipBottom.localRotation = Quaternion.identity; }

            Transform nocked = bowModel.Find("NockedArrow");
            if (nocked != null)
            {
                for (int i = nocked.childCount - 1; i >= 0; i--) Object.DestroyImmediate(nocked.GetChild(i).gameObject);
                Vector3 nock = (BowTipTop + BowTipBottom) * 0.5f;
                nocked.localPosition = new Vector3(ArrowSide, nock.y, nock.z + ArrowLength * 0.5f - 0.01f);
                nocked.localRotation = Quaternion.identity;
                Place(arrow, nocked, "Arrow", Vector3.zero, Quaternion.identity, castShadows: false);
            }
        }
        else Debug.LogWarning("WeaponModelSetup: Player'da BowModel bulunamadı.");

        Transform spearModel = FindDeep(root.transform, "SpearModel");
        if (spearModel != null)
        {
            DestroyChild(spearModel, "Tip");
            DestroyChild(spearModel, "Shaft");
            DestroyChild(spearModel, "SpearMesh");
            Place(spear, spearModel, "SpearMesh", new Vector3(0, 0, 0.57f), Quaternion.identity, castShadows: false);
        }
        else Debug.LogWarning("WeaponModelSetup: Player'da SpearModel bulunamadı.");
    }

    private static void ReplaceVisual(GameObject root, GameObject model, Vector3 localPos, string keep = null)
    {
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = root.transform.GetChild(i).gameObject;
            if (child.name != keep) Object.DestroyImmediate(child);
        }
        Place(model, root.transform, "Model", localPos, Quaternion.identity);
    }

    private static void SetupObaWorkbench(GameObject bow, GameObject spear)
    {
        string startScene = EditorSceneManager.GetActiveScene().path;
        string obaPath = null;
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.path.EndsWith($"/{SceneFlow.Oba}.unity")) obaPath = s.path;
        if (obaPath == null) { Debug.LogWarning("WeaponModelSetup: ObaScene Build listesinde yok, tezgâh atlandı."); return; }

        var scene = EditorSceneManager.OpenScene(obaPath, OpenSceneMode.Single);
        GameObject bench = GameObject.Find("Bolat_Tezgahi");
        if (bench == null)
        {
            Debug.LogWarning("WeaponModelSetup: Oba'da Bolat_Tezgahi yok (önce Tamu > Oba'yı Düzenle).");
        }
        else
        {
            Transform grip = bench.transform.Find("Yay_Kabza");
            Transform shaft = bench.transform.Find("Mizrak_Sap");
            Vector3 gripPos = grip != null ? grip.position : bench.transform.position;
            Vector3 spearPos = shaft != null ? shaft.position : bench.transform.position;

            foreach (Transform t in bench.transform)
            {
                bool oldBow = t.name.StartsWith("Yay_") && t.name != "Yay_Sehpa";
                bool oldSpear = t.name.StartsWith("Mizrak_") && t.name != "Mizrak_Takoz";
                if (oldBow || oldSpear) t.gameObject.SetActive(false);
            }
            DestroyChild(bench.transform, "Yay_Model");
            DestroyChild(bench.transform, "Mizrak_Model");

            GameObject b = Place(bow, bench.transform, "Yay_Model", Vector3.zero, Quaternion.identity, 1.3f);
            b.transform.SetPositionAndRotation(gripPos, Quaternion.LookRotation(Vector3.right, Vector3.up));
            GameObject sp = Place(spear, bench.transform, "Mizrak_Model", Vector3.zero, Quaternion.identity, 1.3f);
            sp.transform.SetPositionAndRotation(spearPos + Vector3.right * 0.13f, Quaternion.LookRotation(Vector3.right, Vector3.forward));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!string.IsNullOrEmpty(startScene) && startScene != obaPath)
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
    }

    private static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null) { Debug.LogWarning($"WeaponModelSetup: {path} açılamadı."); return; }
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            Transform r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    private static void DestroyChild(Transform parent, string name)
    {
        Transform c = parent.Find(name);
        while (c != null)
        {
            Object.DestroyImmediate(c.gameObject);
            c = parent.Find(name);
        }
    }
}
