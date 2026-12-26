using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

// Mixamo karakterlerini oyuna bağlayan ortak araç (Körmös, Yek Okçu, ileride Kara Buğa...).
// Her karakter için menüde bir satır var (bu dosyanın sonunda). Her biri şunu yapar:
//  1) FBX içe aktarma: Humanoid iskelet, kök hareketi kilitli (düşmanı NavMesh yürütür), döngüler
//  2) Materyal: doku + normal haritası (+ varsa ışıma dokusu)
//  3) Animator: hıza göre bekle/yürü/koş + karaktere özel durumlar (Attack, Draw, Shoot, Hit, Death...)
//  4) Prefab'a "Model" child'ı olarak takar, boyunu ölçüp kapsüle uydurur, kapsülü gizler
// Klasör düzeni: Models/<Ad>/<Ad>.fbx, <Ad>@<Klip>.fbx, <Ad>_Albedo.jpg, <Ad>_Normal.png, (<Ad>_Emission.png)
// Tekrar çalıştırmak güvenli: hepsini baştan ayarlar. Eksik animasyon dosyası olursa o durumu atlar.
public static class CharacterModelSetup
{
    public class Clip
    {
        public string file;            // <Ad>@<file>.fbx
        public string state;           // Animator'daki adı (kod PlayAnim("...") ile bunu çağırır)
        public bool loop;
        public float speed = 1f;
        public float locomotion = -1f; // >= 0 ise hareket ağacına girer, bu hızda oynar (m/sn)
        public float exitTime = 0.9f;  // Bitince harekete dön (0-1). < 0: geri dönme (ölüm)
        public bool travel = true;     // false: klipteki ileri gidişi at (sıçrama gibi; ilerlemeyi kod yapıyor)

        public Clip(string file, string state, bool loop, float speed = 1f, float locomotion = -1f, float exitTime = 0.9f, bool travel = true)
        {
            this.file = file; this.state = state; this.loop = loop;
            this.speed = speed; this.locomotion = locomotion; this.exitTime = exitTime; this.travel = travel;
        }
    }

    public class Config
    {
        public string name;                 // Kormos, YekOkcu...
        public string prefab;               // Takılacağı prefab
        public string scene;                // ...ya da sahnedeki bir NPC (prefab yerine): sahne yolu
        public string npcName;              // NpcTalk'taki adı (ör. "Bolat Usta")
        public float height = 2f;           // Kapsülün boyu
        public Clip[] clips;
        public Color emission = Color.black; // Işıma dokusu varsa rengi/gücü
        public Action<GameObject, GameObject, string> afterAttach;   // (prefab kökü, model, klasör): ek parçalar (yay...)

        public string Folder => "Assets/_Projects/Models/" + name;
        public string BaseModel => $"{Folder}/{name}.fbx";
    }

    public static bool Setup(Config cfg)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(cfg.BaseModel) == null)
        {
            EditorUtility.DisplayDialog(cfg.name, cfg.BaseModel + " bulunamadı.", "Tamam");
            return false;
        }

        // --- 1) Ana model: kendi iskeletinden Humanoid avatar ---
        ModelImporter baseImp = (ModelImporter)AssetImporter.GetAtPath(cfg.BaseModel);
        ResetHumanoid(baseImp);
        baseImp.importAnimation = false;
        baseImp.SaveAndReimport();

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(cfg.BaseModel).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isHuman)
        {
            EditorUtility.DisplayDialog(cfg.name, $"Humanoid avatar oluşmadı. {cfg.name}.fbx'i seçip Inspector > Rig sekmesine bak.", "Tamam");
            return false;
        }

        // --- Animasyon dosyaları ---
        List<Clip> present = new List<Clip>();
        HashSet<string> done = new HashSet<string>();
        foreach (Clip c in cfg.clips)
        {
            string path = $"{cfg.Folder}/{cfg.name}@{c.file}.fbx";
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { Debug.LogWarning($"{cfg.name}: '{c.file}' animasyonu yok, atlanıyor ({path})"); continue; }
            if (!done.Add(c.file)) { present.Add(c); continue; }   // Aynı klibi iki durum paylaşıyor (Kara Buğa'nın sıçraması)

            // Her animasyon dosyası kendi avatarını kursun: Humanoid klipler "kas" verisi olarak saklanır,
            // bu yüzden herhangi bir Humanoid modelde oynar (dosyaların kök adı farklı olsa da)
            ResetHumanoid(imp);
            imp.importAnimation = true;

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
            clip.lockRootPositionXZ = c.travel;   // false: ileri gidiş kök hareketine gider, o da kapalı = yerinde
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            imp.clipAnimations = new[] { clip };
            imp.SaveAndReimport();
            present.Add(c);
        }

        MarkNormalMap($"{cfg.Folder}/{cfg.name}_Normal.png");
        Material mat = BuildMaterial(cfg);
        AnimatorController controller = BuildController(cfg, present);
        if (!string.IsNullOrEmpty(cfg.scene)) { if (!AttachToSceneNpc(cfg, mat, controller)) return false; }
        else AttachToPrefab(cfg, mat, controller);

        AssetDatabase.SaveAssets();
        Debug.Log($"{cfg.name} modeli kuruldu: {(string.IsNullOrEmpty(cfg.scene) ? cfg.prefab : cfg.npcName)} artık 3D model ve animasyonlarla oynuyor.");
        return true;
    }

    private static void ResetHumanoid(ModelImporter imp)
    {
        imp.globalScale = 1f;   // Boyu prefab'a takarken ölçüp ayarlıyoruz
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;   // Materyali biz veriyoruz
        // Eski kemik eşleştirmesini unut: liste boşsa Unity kemikleri (mixamorig:Hips...) kendisi eşleştirir
        HumanDescription hd = imp.humanDescription;
        hd.human = new HumanBone[0];
        hd.skeleton = new SkeletonBone[0];
        imp.humanDescription = hd;
    }

    public static void MarkNormalMap(string path)
    {
        TextureImporter nrm = AssetImporter.GetAtPath(path) as TextureImporter;
        if (nrm != null && nrm.textureType != TextureImporterType.NormalMap)
        {
            nrm.textureType = TextureImporterType.NormalMap;
            nrm.SaveAndReimport();
        }
    }

    // URP Lit materyal: doku + normal + ışıma. Işıma anahtarı hep açık: vurulma parlaması onunla çalışır.
    public static Material MakeLitMaterial(string path, Texture2D albedo, Texture2D normal, Texture2D glow, Color emission, float smoothness = 0.25f)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", albedo);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smoothness);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetTexture("_EmissionMap", glow);
        m.SetColor("_EmissionColor", glow != null ? emission : Color.black);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material BuildMaterial(Config cfg)
    {
        string f = cfg.Folder, n = cfg.name;
        return MakeLitMaterial($"{f}/M_{n}.mat",
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{n}_Albedo.jpg"),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{n}_Normal.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{f}/{n}_Emission.png"),
            cfg.emission);
    }

    private static AnimationClip LoadClip(Config cfg, Clip c)
    {
        return AssetDatabase.LoadAllAssetsAtPath($"{cfg.Folder}/{cfg.name}@{c.file}.fbx")
            .OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__preview__"));
    }

    private static AnimatorController BuildController(Config cfg, List<Clip> clips)
    {
        string path = $"{cfg.Folder}/{cfg.name}.controller";
        AssetDatabase.DeleteAsset(path);   // Baştan kur
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;

        // Hareket: hıza göre bekle -> yürü -> koş arasında yumuşak geçiş (1D blend tree)
        AnimatorState loco = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        foreach (Clip c in clips.Where(c => c.locomotion >= 0f).OrderBy(c => c.locomotion))
            tree.AddChild(LoadClip(cfg, c), c.locomotion);
        sm.defaultState = loco;

        foreach (Clip c in clips.Where(c => c.locomotion < 0f))
        {
            AnimatorState s = sm.AddState(c.state);
            s.motion = LoadClip(cfg, c);
            s.speed = c.speed;
            if (c.exitTime >= 0f)
            {
                AnimatorStateTransition t = s.AddTransition(loco);
                t.hasExitTime = true;
                t.exitTime = c.exitTime;
                t.duration = 0.15f;
            }
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    private static void AttachToPrefab(Config cfg, Material mat, AnimatorController controller)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(cfg.prefab);
        try
        {
            AttachModel(cfg, root, mat, controller);
            PrefabUtility.SaveAsPrefabAsset(root, cfg.prefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // NPC'ler prefab değil, Oba sahnesindeki objeler: sahneyi aç, NpcTalk adından bul, modeli tak, kaydet
    private static bool AttachToSceneNpc(Config cfg, Material mat, AnimatorController controller)
    {
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cfg.scene, UnityEditor.SceneManagement.OpenSceneMode.Single);
        NpcTalk npc = Object.FindObjectsByType<NpcTalk>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(n => new SerializedObject(n).FindProperty("npcName").stringValue == cfg.npcName);
        if (npc == null)
        {
            EditorUtility.DisplayDialog(cfg.name, $"{cfg.scene} içinde '{cfg.npcName}' adlı NPC bulunamadı.", "Tamam");
            return false;
        }
        AttachModel(cfg, npc.gameObject, mat, controller);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = npc.gameObject;
        return true;
    }

    private static void AttachModel(Config cfg, GameObject root, Material mat, AnimatorController controller)
    {
        {
            Transform old = root.transform.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(cfg.BaseModel);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Boyu ÖLÇ ve kapsüle uydur: dosyanın birimi ne olursa olsun model kapsül boyunda olur,
            // ayakları da kapsülün tabanına (pivotun boy/2 altı) oturur.
            Bounds b = MeasureInRootSpace(model, root.transform);
            float k = cfg.height / Mathf.Max(b.size.y, 0.0001f);
            model.transform.localScale = Vector3.one * k;
            model.transform.localPosition = new Vector3(0f, -cfg.height * 0.5f - b.min.y * k, 0f);
            Debug.Log($"{cfg.name} modeli ölçüldü: {b.size.y:0.####} birim -> x{k:0.###} ile {cfg.height} m yapıldı");

            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(cfg.BaseModel).OfType<Avatar>().FirstOrDefault();
            animator.applyRootMotion = false;   // Hareketi NavMeshAgent yapar

            foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                smr.sharedMaterial = mat;
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            // Kapsül görünmesin (collider ve NavMeshAgent kalır: vuruşlar ve yürüme aynı)
            MeshRenderer capsule = root.GetComponent<MeshRenderer>();
            if (capsule != null) capsule.enabled = false;

            // Modelin kendi gözleri var: kod ile eklenen küre gözlere gerek yok
            EnemyBase enemy = root.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                SerializedObject so = new SerializedObject(enemy);
                SerializedProperty eyes = so.FindProperty("glowingEyes");
                if (eyes != null) eyes.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            cfg.afterAttach?.Invoke(root, model, cfg.Folder);
        }
    }

    // Modelin bütün gövde parçalarını kapsayan kutu, prefab kökünün koordinatlarında
    public static Bounds MeasureInRootSpace(GameObject model, Transform root)
    {
        bool any = false;
        Bounds total = new Bounds();
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) continue;
            Bounds mb = mesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = root.InverseTransformPoint(r.transform.TransformPoint(corner));
                if (!any) { total = new Bounds(p, Vector3.zero); any = true; }
                else total.Encapsulate(p);
            }
        }
        return total;
    }

    // ================= Karakterler =================

    [MenuItem("Tamu/Model Kur/Körmös")]
    public static void Kormos()
    {
        Setup(new Config
        {
            name = "Kormos",
            prefab = "Assets/_Projects/Prefabs/Enemy.prefab",
            emission = Color.white * 4f,   // Kor çatlakları ve gözler yansın
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Walk", "Walk", true, locomotion: 1.5f),
                new Clip("Run", "Run", true, locomotion: 4.5f),
                new Clip("Attack", "Attack", false, speed: 2f),           // Saldırı uyarısıyla (0.35 sn) eşleşsin
                new Clip("Hit", "Hit", false, speed: 2f, exitTime: 0.5f),  // Darbenin ilk yarısı yeter
                new Clip("Death", "Death", false, speed: 1.3f, exitTime: -1f),
            },
        });
    }

    [MenuItem("Tamu/Model Kur/Yek Okçu")]
    public static void YekOkcu()
    {
        Setup(new Config
        {
            name = "YekOkcu",
            prefab = "Assets/_Projects/Prefabs/Enemy Archer.prefab",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Walk", "Walk", true, locomotion: 2.5f),
                new Clip("Draw", "Draw", false, speed: 1.45f, exitTime: 1f),   // Ok çekip germe: 1 sn'lik klip, uyarı 0.7 sn
                new Clip("Shoot", "Shoot", false, speed: 1f, exitTime: 0.9f),  // Oku bırakma
                new Clip("Hit", "Hit", false, speed: 1.2f, exitTime: 0.8f),
                new Clip("Death", "Death", false, speed: 1.2f, exitTime: -1f),
            },
            afterAttach = ArcherBowSetup.Attach,
        });
    }

    [MenuItem("Tamu/Model Kur/Kara Buğa")]
    public static void KaraBuga()
    {
        Setup(new Config
        {
            name = "KaraBuga",
            prefab = "Assets/_Projects/Prefabs/EnemyCharger.prefab",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Walk", "Walk", true, locomotion: 1.5f),
                new Clip("Run", "Run", true, locomotion: 4f),
                // Sıçrama saldırısı iki parça: çömelme (0.7 sn'lik kırmızı uyarı) + sıçrayış ve iniş (hücum + yorgunluk)
                new Clip("JumpAttack", "Windup", false, speed: 0.62f, exitTime: -1f, travel: false),
                new Clip("JumpAttack", "Charge", false, speed: 2f, exitTime: 1f, travel: false),
                new Clip("Hit", "Hit", false, speed: 1.5f, exitTime: 0.6f),
                new Clip("Death", "Death", false, speed: 1.2f, exitTime: -1f),
            },
        });
    }

    [MenuItem("Tamu/Model Kur/Demir Körmös")]
    public static void DemirKormos()
    {
        Setup(new Config
        {
            name = "DemirKormos",
            prefab = "Assets/_Projects/Prefabs/DemirKormos.prefab",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Walk", "Walk", true, locomotion: 1.5f),
                new Clip("Attack", "Attack", false, speed: 0.9f, exitTime: 0.95f),   // Kılıç 16. karede iner = uyarının sonu
                new Clip("Hit", "Hit", false, speed: 1f, exitTime: 0.9f),
                new Clip("Death", "Death", false, speed: 1.1f, exitTime: -1f),
            },
            afterAttach = DemirShieldSetup.Attach,
        });
    }

    [MenuItem("Tamu/Model Kur/Temir Han")]
    public static void TemirHan()
    {
        Setup(new Config
        {
            name = "TemirHan",
            prefab = "Assets/_Projects/Prefabs/TemirHan.prefab",
            emission = Color.white * 5f,   // Maskenin ardındaki gözler ve körüklerin közü
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Walk", "Walk", true, locomotion: 1.5f),
                new Clip("Walk", "Charge", true, speed: 2.5f, exitTime: -1f),   // Boğa Hücumu: hızlı adımlar
                // Çekiçle yere vurma: çekiç 36. karede (1.2 sn) yere iner
                new Clip("JumpAttack", "Slam", false, speed: 1.33f, exitTime: 0.95f, travel: false),   // Yer Sarsıntısı (0.9 sn uyarı)
                new Clip("JumpAttack", "Cast", false, speed: 1.7f, exitTime: 0.95f, travel: false),    // Ateş Yelpazesi (0.7 sn uyarı)
                new Clip("Hit", "Roar", false, speed: 0.6f, exitTime: 0.95f),   // Öfkelenme: geriye sarsılıp doğrulur
                new Clip("Death", "Death", false, speed: 0.8f, exitTime: -1f),
            },
            afterAttach = TemirHanHammerSetup.Attach,
        });
    }

    [MenuItem("Tamu/Model Kur/Temirçi Bolat")]
    public static void BolatUsta()
    {
        Setup(new Config
        {
            name = "BolatUsta",
            scene = "Assets/_Projects/Scenes/ObaScene.unity",
            npcName = "Temirçi Bolat",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Talk", "Talk", true, exitTime: -1f),
            },
        });
    }

    [MenuItem("Tamu/Model Kur/Ulukay")]
    public static void Ulukay()
    {
        Setup(new Config
        {
            name = "Ulukay",
            scene = "Assets/_Projects/Scenes/ObaScene.unity",
            npcName = "Ulukay",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Talk", "Talk", true, exitTime: -1f),
            },
        });
    }

    [MenuItem("Tamu/Model Kur/Akbaş Kam")]
    public static void AkbasKam()
    {
        Setup(new Config
        {
            name = "AkbasKam",
            scene = "Assets/_Projects/Scenes/ObaScene.unity",
            npcName = "Akbaş Kam",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),   // Yaşlı adam duruşu
                new Clip("Talk", "Talk", true, exitTime: -1f),
            },
            afterAttach = KamStaffSetup.Attach,
        });
    }

    [MenuItem("Tamu/Model Kur/Kutlu")]
    public static void Kutlu()
    {
        Setup(new Config
        {
            name = "Kutlu",
            scene = "Assets/_Projects/Scenes/ObaScene.unity",
            npcName = "Kutlu",
            clips = new[]
            {
                new Clip("Idle", "Idle", true, locomotion: 0f),
                new Clip("Talk", "Talk", true, exitTime: -1f),
            },
        });
    }
}
