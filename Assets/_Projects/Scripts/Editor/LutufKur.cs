using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using S = BuffDefinition.StatType;
using G = BuffDefinition.God;
using W = BuffDefinition.WeaponRequirement;

public static class LutufKur
{
    private const string BuffFolder = "Assets/_Projects/Buffs";

    private struct Yeni
    {
        public string asset, title, desc;
        public S stat;
        public float value;
        public int stacks;
        public W weapon;
        public G god, duo;
        public float weight;
        public string requires;
    }

    private static Yeni Y(string asset, string title, string desc, S stat, int stacks, W weapon, G god,
                          G duo = G.None, float weight = 1f, string requires = null, float value = 1f) =>
        new Yeni { asset = asset, title = title, desc = desc, stat = stat, value = value, stacks = stacks,
                   weapon = weapon, god = god, duo = duo, weight = weight, requires = requires };

    private static readonly Yeni[] Kartlar =
    {
        Y("Buff_SuruUlumasi", "Sürü Uluması", "3 saniyede 3 düşman öldürürsen 4 saniye +%25 hasar", S.SuruUlumasi, 2, W.Any, G.KokBoru),
        Y("Buff_Pusu", "Pusu", "Dururken germe %35 daha hızlı", S.Pusu, 1, W.Bow, G.KokBoru),
        Y("Buff_BoruPencesi", "Börü Pençesi", "Kombonun 3. vuruşu 3 saniye kanatır", S.BoruPencesi, 2, W.Spear, G.KokBoru),
        Y("Buff_KozTemren", "Köz Temren", "Tam gerilimli ok düştüğü yere 3 saniyelik köz bırakır", S.KozTemren, 2, W.Bow, G.OdAna),
        Y("Buff_KizginDemir", "Kızgın Demir", "Saplanan mızrak çevresini 4 saniye yakar", S.KizginDemir, 2, W.Spear, G.OdAna),
        Y("Buff_OcakYuregi", "Ocak Yüreği", "Canın %30'un altındayken +%30 hasar", S.OcakYuregi, 1, W.Any, G.OdAna),
        Y("Buff_KanatliOk", "Kanatlı Ok", "Havadayken germe anında tamamlanır", S.KanatliOk, 1, W.Bow, G.YelAna),
        Y("Buff_YelGirdabi", "Yel Girdabı", "Geri çağrılan mızrak dönerek gelir, yoldakileri yana savurur", S.YelGirdabi, 1, W.Spear, G.YelAna),
        Y("Buff_UmayKanadi", "Umay'ın Kanadı", "Her odada aldığın ilk darbe engellenir", S.UmayKanadi, 1, W.Any, G.Umay),
        Y("Buff_AnaSutu", "Ana Sütü", "Kımız odaları %50 fazla iyileştirir", S.AnaSutu, 2, W.Any, G.Umay),
        Y("Buff_KoruyanEl", "Koruyan El", "Canın %25'in altına düşünce bir kez 3 saniye dokunulmazsın", S.KoruyanEl, 1, W.Any, G.Umay),
        Y("Buff_GokHukmu", "Gök Hükmü", "Her 10. isabette yıldırım düşer", S.GokHukmu, 2, W.Any, G.Tengri, weight: 0.35f),
        Y("Buff_GokYarigi", "Gök Yarığı", "Tam gerilimli isabet 3 yıldırım daha çağırır", S.GokYarigi, 1, W.Bow, G.Tengri, weight: 0.35f, requires: "Buff_Tengri"),
        Y("Buff_YerSilkinmesi", "Yer Silkinmesi", "Dash'ten sonraki ilk dürtme şok dalgası yayar", S.YerSilkinmesi, 1, W.Spear, G.YerSub),
        Y("Buff_TasDeri", "Taş Deri", "Alınan hasar -%12", S.TasDeri, 2, W.Any, G.YerSub),
        Y("Buff_SerinKaynak", "Serin Kaynak", "Ocak Odası'nda lav %25 daha yavaş yükselir", S.SerinKaynak, 1, W.Any, G.YerSub),
        Y("Buff_UlkerSacilimi", "Ülker Saçılımı", "Tam gerilimli ok çarpınca 5 kıvılcıma bölünür", S.UlkerSacilimi, 1, W.Bow, G.Ulgen),
        Y("Buff_BozkirYangini", "Bozkır Yangını", "Dash arkasında 2 saniye yanan bir iz bırakır", S.BozkirYangini, 1, W.Any, G.OdAna, G.YelAna),
        Y("Buff_DisiKurt", "Dişi Kurt", "Seken her ok 1 can verir", S.DisiKurt, 1, W.Bow, G.KokBoru, G.Umay),
        Y("Buff_GokGurultusu", "Gök Gürültüsü", "Yıldırım düşen yerde şok dalgası düşmanları savurur", S.GokGurultusu, 1, W.Any, G.Tengri, G.YerSub),
        Y("Buff_OcakBasi", "Ocak Başı", "Oda temizlenince yanan her düşman için 1 can", S.OcakBasi, 1, W.Any, G.OdAna, G.Umay),
    };

    private static readonly (string asset, G god, float weight)[] Eskiler =
    {
        ("Buff_Boru", G.KokBoru, 1f), ("Buff_BoruDisi", G.KokBoru, 1f), ("Buff_KanKokusu", G.KokBoru, 1f),
        ("Buff_KurtYuregi", G.KokBoru, 1f), ("Buff_UstaOkcu", G.KokBoru, 1f),
        ("Buff_CelikTemren", G.OdAna, 1f), ("Buff_Delici", G.OdAna, 1f),
        ("Buff_Bozkir", G.YelAna, 1f), ("Buff_Ruzgar", G.YelAna, 1f), ("Buff_Tulpar", G.YelAna, 1f),
        ("Buff_Umay", G.Umay, 1f), ("Buff_IkizOk", G.Ulgen, 1f),
        ("Buff_Tengri", G.Tengri, 0.5f), ("Buff_TengriSimsek", G.Tengri, 0.5f), ("Buff_GokKementi", G.Tengri, 1f),
        ("Buff_KaraToprak", G.YerSub, 1f),
    };

    [MenuItem("Tamu/Yeni Lütufları ve Bars-Ezgi'yi Kur")]
    public static void Kur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach ((string asset, G god, float weight) in Eskiler)
        {
            BuffDefinition b = AssetDatabase.LoadAssetAtPath<BuffDefinition>($"{BuffFolder}/{asset}.asset");
            if (b == null) continue;
            b.god = god;
            b.duoGod = G.None;
            b.weight = weight;
            b.color = BuffDefinition.GodColor(god);
            EditorUtility.SetDirty(b);
        }

        List<BuffDefinition> yeniler = new List<BuffDefinition>();
        foreach (Yeni y in Kartlar)
        {
            string path = $"{BuffFolder}/{y.asset}.asset";
            BuffDefinition b = AssetDatabase.LoadAssetAtPath<BuffDefinition>(path);
            if (b == null)
            {
                b = ScriptableObject.CreateInstance<BuffDefinition>();
                AssetDatabase.CreateAsset(b, path);
            }
            b.title = y.title;
            b.description = y.desc;
            b.stat = y.stat;
            b.value = y.value;
            b.maxStacks = y.stacks;
            b.requiredWeapon = y.weapon;
            b.god = y.god;
            b.duoGod = y.duo;
            b.weight = y.weight;
            b.color = y.duo != G.None
                ? Color.Lerp(BuffDefinition.GodColor(y.god), BuffDefinition.GodColor(y.duo), 0.5f)
                : BuffDefinition.GodColor(y.god);
            b.requiresBuff = string.IsNullOrEmpty(y.requires) ? null
                : AssetDatabase.LoadAssetAtPath<BuffDefinition>($"{BuffFolder}/{y.requires}.asset");
            EditorUtility.SetDirty(b);
            yeniler.Add(b);
        }

        int havuz = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:BuffPool"))
        {
            BuffPool pool = AssetDatabase.LoadAssetAtPath<BuffPool>(AssetDatabase.GUIDToAssetPath(guid));
            if (pool == null) continue;
            foreach (BuffDefinition b in yeniler)
                if (!pool.buffs.Contains(b)) pool.buffs.Add(b);
            EditorUtility.SetDirty(pool);
            havuz++;
        }

        MethodInfo yukle = typeof(StoryDatabase).GetMethod("LoadDefaults", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        foreach (string guid in AssetDatabase.FindAssets("t:StoryDatabase"))
        {
            StoryDatabase db = AssetDatabase.LoadAssetAtPath<StoryDatabase>(AssetDatabase.GUIDToAssetPath(guid));
            if (db != null && yukle != null) { yukle.Invoke(db, null); EditorUtility.SetDirty(db); }
        }
        AssetDatabase.SaveAssets();

        int npc = BarsEzgi();
        Debug.Log($"Lütuflar: {yeniler.Count} yeni kart, {Eskiler.Length} eski karta tanrı, {havuz} havuz. Konuşabilen yeni NPC: {npc}.");
    }

    private static int BarsEzgi()
    {
        string path = "Assets/_Projects/Scenes/ObaScene.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return 0;
        string start = SceneManager.GetActiveScene().path;
        Scene s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        int n = 0;
        foreach (string ad in new[] { "Bars", "Ezgi" })
        {
            GameObject go = null;
            foreach (GameObject root in s.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == ad && t.GetComponentInChildren<Animator>(true) != null) { go = t.gameObject; break; }
                if (go != null) break;
            }
            if (go == null) { Debug.LogWarning($"Oba'da {ad} bulunamadı. Önce Tamu → Oba Köylülerini Yerleştir."); continue; }

            SphereCollider alan = null;
            foreach (SphereCollider c in go.GetComponents<SphereCollider>()) if (c.isTrigger) alan = c;
            if (alan == null) alan = go.AddComponent<SphereCollider>();
            alan.isTrigger = true;
            alan.radius = 2.2f;
            alan.center = new Vector3(0f, 1f, 0f);

            NpcTalk talk = go.GetComponent<NpcTalk>();
            if (talk == null) talk = go.AddComponent<NpcTalk>();
            SerializedObject so = new SerializedObject(talk);
            so.FindProperty("npcName").stringValue = ad;
            so.ApplyModifiedProperties();

            if (ad == "Ezgi" && go.GetComponent<EzgiSoru>() == null) go.AddComponent<EzgiSoru>();
            n++;
        }

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        if (!string.IsNullOrEmpty(start) && start != path) EditorSceneManager.OpenScene(start, OpenSceneMode.Single);
        return n;
    }
}
