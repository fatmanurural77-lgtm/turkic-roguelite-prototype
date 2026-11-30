using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Menü: Tamu > Körmös Modelini Kur
// Models/Kormos klasöründeki Mixamo dosyalarını oyuna bağlar:
//  1) FBX içe aktarma ayarları: Humanoid iskelet, animasyonlar ana modelin iskeletini kullanır,
//     yürüme/koşma/bekleme döngüde, kök hareketi kilitli (düşmanı NavMesh yürütür, animasyon değil)
//  2) M_Kormos materyali: doku + normal haritası + kor çatlaklarının ışıması (bloom'da parlar)
//  3) Kormos.controller (Animator): Speed'e göre Bekle/Yürü/Koş, + Saldırı, Darbe, Ölüm
//  4) Enemy.prefab'a "Model" child'ı olarak takar, kapsülü gizler (çarpışma kapsülde kalır)
// Tekrar çalıştırmak güvenli: hepsini baştan ayarlar.
public static class KormosModelSetup
{
    private const string Folder = "Assets/_Projects/Models/Kormos";
    private const string BaseModel = Folder + "/Kormos.fbx";
    private const string EnemyPrefab = "Assets/_Projects/Prefabs/Enemy.prefab";
    private const float TargetHeight = 2f;   // Kapsülün boyu: model tam bu boya getirilir

    // dosya adı eki, Animator'daki durum adı, döngü mü
    private static readonly (string file, string state, bool loop)[] Clips =
    {
        ("Idle", "Idle", true), ("Walk", "Walk", true), ("Run", "Run", true),
        ("Attack", "Attack", false), ("Hit", "Hit", false), ("Death", "Death", false),
    };

    [MenuItem("Tamu/Körmös Modelini Kur")]
    private static void Setup()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BaseModel) == null)
        {
            EditorUtility.DisplayDialog("Körmös", BaseModel + " bulunamadı.", "Tamam");
            return;
        }

        // --- 1) Ana model: kendi iskeletinden Humanoid avatar üret ---
        ModelImporter baseImp = (ModelImporter)AssetImporter.GetAtPath(BaseModel);
        baseImp.globalScale = 1f;   // Boyu prefab'a takarken ölçüp ayarlıyoruz (aşağıda)
        baseImp.animationType = ModelImporterAnimationType.Human;
        baseImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        baseImp.importAnimation = false;
        baseImp.materialImportMode = ModelImporterMaterialImportMode.None;   // Materyali biz veriyoruz

        // Eski kemik eşleştirmesini unut: model dosyası değişince eski liste ("Armature bulunamadı") avatarı bozar.
        // Liste boş olunca Unity kemikleri (mixamorig:Hips, ...) kendisi yeniden eşleştirir.
        HumanDescription hd = baseImp.humanDescription;
        hd.human = new HumanBone[0];
        hd.skeleton = new SkeletonBone[0];
        baseImp.humanDescription = hd;
        baseImp.SaveAndReimport();

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(BaseModel).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isHuman)
        {
            EditorUtility.DisplayDialog("Körmös", "Humanoid avatar oluşmadı. Kormos.fbx'i seçip Inspector > Rig sekmesine bak.", "Tamam");
            return;
        }

        // --- Animasyon dosyaları: ana modelin avatarını kullan ---
        foreach (var c in Clips)
        {
            string path = $"{Folder}/Kormos@{c.file}.fbx";
            ModelImporter imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { Debug.LogWarning("Eksik animasyon: " + path); continue; }

            imp.globalScale = 1f;
            imp.animationType = ModelImporterAnimationType.Human;
            // Her animasyon dosyası kendi iskeletinden avatar kursun: Humanoid klipler "kas" verisi olarak
            // saklanır, bu yüzden herhangi bir Humanoid modelde oynar (dosyaların kök adı farklı olsa da)
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            HumanDescription ahd = imp.humanDescription;
            ahd.human = new HumanBone[0];
            ahd.skeleton = new SkeletonBone[0];
            imp.humanDescription = ahd;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;

            ModelImporterClipAnimation[] defaults = imp.defaultClipAnimations;
            if (defaults.Length == 0) { imp.SaveAndReimport(); defaults = imp.defaultClipAnimations; }
            if (defaults.Length == 0) { Debug.LogWarning("Animasyon bulunamadı: " + path); continue; }

            ModelImporterClipAnimation clip = defaults[0];
            clip.name = c.state;
            clip.loopTime = c.loop;
            clip.loopPose = c.loop;
            // Kök hareketini pozun içine "pişir": model yerinde oynar, kaymaz, dönmez
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            imp.clipAnimations = new[] { clip };
            imp.SaveAndReimport();
        }

        // --- Dokular: normal haritasını "Normal map" olarak işaretle ---
        TextureImporter nrm = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Kormos_Normal.png");
        if (nrm != null && nrm.textureType != TextureImporterType.NormalMap)
        {
            nrm.textureType = TextureImporterType.NormalMap;
            nrm.SaveAndReimport();
        }

        // --- 2) Materyal ---
        Material mat = BuildMaterial();

        // --- 3) Animator ---
        AnimatorController controller = BuildController();

        // --- 4) Prefab ---
        AttachToPrefab(mat, controller);

        AssetDatabase.SaveAssets();
        Debug.Log("Körmös modeli kuruldu: Enemy.prefab artık 3D model ve animasyonlarla oynuyor.");
    }

    private static Material BuildMaterial()
    {
        string path = Folder + "/M_Kormos.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Kormos_Albedo.jpg");
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Kormos_Normal.png");
        Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Kormos_Emission.png");

        m.SetTexture("_BaseMap", albedo);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.25f);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        if (glow != null)
        {
            m.SetTexture("_EmissionMap", glow);
            m.SetColor("_EmissionColor", Color.white * 4f);   // Kor çatlakları ve gözler: karanlıkta yansın, bloom'da parlasın
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static AnimationClip Clip(string state)
    {
        string file = Clips.First(c => c.state == state).file;
        return AssetDatabase.LoadAllAssetsAtPath($"{Folder}/Kormos@{file}.fbx")
            .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    private static AnimatorController BuildController()
    {
        string path = Folder + "/Kormos.controller";
        AssetDatabase.DeleteAsset(path);   // Baştan kur (tekrar çalıştırmak güvenli)
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;

        // Hareket: hıza göre bekle -> yürü -> koş arasında yumuşak geçiş (1D blend tree)
        AnimatorState loco = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Idle"), 0f);
        tree.AddChild(Clip("Walk"), 1.5f);
        tree.AddChild(Clip("Run"), 4.5f);   // Körmös'ün hızı 4.5: kovalarken koşar
        sm.defaultState = loco;

        AnimatorState attack = sm.AddState("Attack");
        attack.motion = Clip("Attack");
        attack.speed = 2f;   // Mixamo saldırısı yavaş; oyunun saldırı uyarısıyla (0.35 sn) eşleşsin
        Back(attack, loco, 0.9f, 0.15f);

        AnimatorState hit = sm.AddState("Hit");
        hit.motion = Clip("Hit");
        hit.speed = 2f;
        Back(hit, loco, 0.5f, 0.2f);   // Darbenin sadece ilk yarısı: hemen toparlansın

        AnimatorState death = sm.AddState("Death");
        death.motion = Clip("Death");
        death.speed = 1.3f;            // Ölüm: geri dönüş yok

        EditorUtility.SetDirty(ac);
        return ac;
    }

    // Durum bitince hareket ağacına dön
    private static void Back(AnimatorState from, AnimatorState to, float exitTime, float blend)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.duration = blend;
    }

    // Modelin bütün gövde parçalarını kapsayan kutu, prefab kökünün koordinatlarında
    private static Bounds MeasureInRootSpace(GameObject model, Transform root)
    {
        bool any = false;
        Bounds total = new Bounds();
        foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null) continue;
            Bounds mb = smr.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = root.InverseTransformPoint(smr.transform.TransformPoint(corner));
                if (!any) { total = new Bounds(p, Vector3.zero); any = true; }
                else total.Encapsulate(p);
            }
        }
        return total;
    }

    private static void AttachToPrefab(Material mat, AnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefab);
        try
        {
            Transform old = root.transform.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BaseModel);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Boyu ÖLÇ ve kapsüle uydur: dosyanın birimi ne olursa olsun (cm, m...) model 2 m olur,
            // ayakları da kapsülün tabanına (pivotun 1 m altı) oturur.
            Bounds b = MeasureInRootSpace(model, root.transform);
            float k = TargetHeight / Mathf.Max(b.size.y, 0.0001f);
            model.transform.localScale = Vector3.one * k;
            model.transform.localPosition = new Vector3(0f, -1f - b.min.y * k, 0f);
            Debug.Log($"Körmös modeli ölçüldü: {b.size.y:0.####} birim -> x{k:0.###} ile {TargetHeight} m yapıldı");

            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(BaseModel).OfType<Avatar>().FirstOrDefault();
            animator.applyRootMotion = false;   // Hareketi NavMeshAgent yapar

            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                smr.sharedMaterial = mat;
                smr.updateWhenOffscreen = false;
            }
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            // Kapsül görünmesin (collider ve NavMeshAgent kalır: vuruşlar ve yürüme aynı)
            MeshRenderer capsule = root.GetComponent<MeshRenderer>();
            if (capsule != null) capsule.enabled = false;

            // Modelin kendi kızıl gözleri var: kod ile eklenen küre gözlere gerek yok
            EnemyBase enemy = root.GetComponent<EnemyBase>();
            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("glowingEyes").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
