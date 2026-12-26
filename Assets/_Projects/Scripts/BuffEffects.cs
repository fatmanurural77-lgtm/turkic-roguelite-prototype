using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Player'ın köküne takılır. "Davranış değiştiren" buff'ların etkilerini uygular.
// Olaylara (GameEvents) abone olur; ilgili buff alınmışsa (PlayerStats) etkiyi tetikler.
public class BuffEffects : MonoBehaviour
{
    [Header("Börü Sürüsü (sekme)")]
    [SerializeField] private float ricochetRange = 15f;
    [SerializeField] private float ricochetSpeed = 40f;

    [Header("Tengri'nin Öfkesi (yıldırım)")]
    [SerializeField] private float lightningRadius = 3f;
    [SerializeField] private float lightningTrauma = 0.25f;
    [SerializeField] private Color lightningColor = new Color(0.6f, 0.8f, 1f);

    [Header("Yel Oku")]
    [SerializeField] private float windWindow = 2f;   // Dash'ten sonra kaç saniye içinde germeye başlanmalı

    private PlayerStats stats;
    private PlayerHealth health;
    private PlayerBow bow;
    private CameraShake shake;

    public static BuffEffects Instance { get; private set; }

    private static readonly HashSet<EnemyBase> burnedThisRoom = new HashSet<EnemyBase>();
    private readonly List<float> killTimes = new List<float>();
    private float howlTimer;
    private float dashThrustTimer;
    private int hitCount;
    private static bool striking;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        stats  = GetComponent<PlayerStats>();
        health = GetComponent<PlayerHealth>();
        bow    = GetComponentInChildren<PlayerBow>(true);
        shake  = GetComponentInChildren<CameraShake>(true);
        Instance = this;
        burnedThisRoom.Clear();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        howlTimer -= Time.deltaTime;
        dashThrustTimer -= Time.deltaTime;
    }

    public static int ModifyOutgoing(EnemyBase target, int damage)
    {
        if (Instance == null || Instance.stats == null) return damage;
        PlayerStats s = Instance.stats;
        float m = 1f;
        if (Instance.howlTimer > 0f) m += 0.25f * s.Extra(BuffDefinition.StatType.SuruUlumasi);
        if (s.Has(BuffDefinition.StatType.OcakYuregi) && Instance.health != null && Instance.health.Health < Instance.health.MaxHealth * 0.3f)
            m += 0.3f * s.Extra(BuffDefinition.StatType.OcakYuregi);
        return Mathf.Max(1, Mathf.RoundToInt(damage * m));
    }

    public static void NotifyHit(EnemyBase target, Vector3 point)
    {
        if (Instance == null || Instance.stats == null || striking) return;
        PlayerStats s = Instance.stats;
        if (!s.Has(BuffDefinition.StatType.GokHukmu)) return;
        Instance.hitCount++;
        int every = Mathf.Max(4, 10 - 2 * (Mathf.RoundToInt(s.Extra(BuffDefinition.StatType.GokHukmu)) - 1));
        if (Instance.hitCount % every == 0) Instance.Strike(point, 4);
    }

    public static void MarkBurned(EnemyBase e)
    {
        if (e != null) burnedThisRoom.Add(e);
    }

    public bool ConsumeDashThrust()
    {
        if (dashThrustTimer <= 0f || stats == null || !stats.Has(BuffDefinition.StatType.YerSilkinmesi)) return false;
        dashThrustTimer = 0f;
        return true;
    }

    // Abone ol / abonelikten çık. OnDisable'da çıkmazsak, bu obje yok olduktan sonra
    // olay hâlâ onu çağırmaya çalışır: C++'taki dangling pointer'ın C# hali.
    private void OnEnable()
    {
        GameEvents.ArrowHit += OnArrowHit;
        GameEvents.PlayerDashed += OnPlayerDashed;
        GameEvents.RoomCleared += OnRoomCleared;
        GameEvents.EnemyKilled += OnEnemyKilled;
    }

    private void OnDisable()
    {
        GameEvents.ArrowHit -= OnArrowHit;
        GameEvents.PlayerDashed -= OnPlayerDashed;
        GameEvents.RoomCleared -= OnRoomCleared;
        GameEvents.EnemyKilled -= OnEnemyKilled;
    }

    // ------------------------------------------------------------------
    private void OnArrowHit(ArrowHitInfo info)
    {
        if (stats == null) return;

        // 🐺 Börü Sürüsü: ok bir düşmanı öldürünce yakındaki düşmanlara sekip gider
        if (info.Killed && !info.IsRicochet && stats.RicochetTargets > 0)
            Ricochet(info, stats.RicochetTargets);

        // ⚡ Tengri'nin Öfkesi: tam gerilimli ok isabet edince oraya yıldırım düşer
        if (info.IsPerfect && stats.LightningDamage > 0)
            Strike(info.Point, stats.LightningDamage);

        if (info.IsPerfect && !info.IsRicochet)
        {
            if (stats.Has(BuffDefinition.StatType.KozTemren)) KozAlani.Spawn(info.Point, 1.5f, 3f, Mathf.RoundToInt(stats.Extra(BuffDefinition.StatType.KozTemren)));
            if (stats.Has(BuffDefinition.StatType.UlkerSacilimi)) Scatter(info, 5);
            if (stats.Has(BuffDefinition.StatType.GokYarigi))
            {
                int dmg = Mathf.Max(stats.LightningDamage, 3);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 off = Quaternion.Euler(0f, i * 120f + Random.Range(0f, 40f), 0f) * Vector3.forward * 1.8f;
                    Strike(info.Point + off, dmg);
                }
            }
        }

        if (info.IsRicochet && stats.Has(BuffDefinition.StatType.DisiKurt) && health != null && !health.IsDead)
            health.Heal(Mathf.RoundToInt(stats.Extra(BuffDefinition.StatType.DisiKurt)));
    }

    private void Scatter(ArrowHitInfo info, int count)
    {
        if (bow == null || bow.ArrowPrefab == null) return;
        Vector3 from = info.Point + Vector3.up * 0.3f;
        Vector3 fwd = info.Direction;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
        fwd.Normalize();
        int dmg = Mathf.Max(1, info.Damage / 3);
        for (int i = 0; i < count; i++)
        {
            float angle = Mathf.Lerp(-60f, 60f, count == 1 ? 0.5f : i / (float)(count - 1)) + Random.Range(-8f, 8f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * fwd;
            Arrow a = Instantiate(bow.ArrowPrefab, from + dir * 0.4f, Quaternion.LookRotation(dir));
            a.Launch(dir * ricochetSpeed * 0.7f, dmg, 0, null, false, true);
        }
    }

    private IEnumerator Trail()
    {
        float t = 0f;
        while (t < 0.35f)
        {
            KozAlani.Spawn(transform.position, 0.9f, 2f, 1);
            yield return new WaitForSeconds(0.07f);
            t += 0.07f;
        }
    }

    private void OnPlayerDashed()
    {
        // 🌬️ Rüzgâr Oku: dash'ten sonraki ilk germe anında tam gerilir
        if (stats != null && stats.WindArrow > 0 && bow != null)
            bow.GrantInstantDraw(windWindow);
        if (stats == null) return;
        if (stats.Has(BuffDefinition.StatType.YerSilkinmesi)) dashThrustTimer = 1.5f;
        if (stats.Has(BuffDefinition.StatType.BozkirYangini)) StartCoroutine(Trail());
    }

    // 🩸 Kan Kokusu: her öldürmede biraz can
    private void OnEnemyKilled(EnemyBase enemy, Vector3 at)
    {
        if (stats != null && stats.KillHeal > 0 && health != null && !health.IsDead)
            health.Heal(stats.KillHeal);

        if (stats != null && stats.Has(BuffDefinition.StatType.SuruUlumasi))
        {
            killTimes.Add(Time.time);
            killTimes.RemoveAll(t => Time.time - t > 3f);
            if (killTimes.Count >= 3)
            {
                howlTimer = 4f;
                killTimes.Clear();
                GameAudio.Play("dash", 0.7f, 0.6f);
            }
        }
    }

    private void OnRoomCleared()
    {
        // 🕊️ Umay'ın Lütfu: oda temizlenince can yenile
        if (stats != null && stats.RoomClearHeal > 0 && health != null)
            health.Heal(stats.RoomClearHeal);
        if (stats != null && stats.Has(BuffDefinition.StatType.OcakBasi) && health != null)
            health.Heal(burnedThisRoom.Count * Mathf.RoundToInt(stats.Extra(BuffDefinition.StatType.OcakBasi)));
        burnedThisRoom.Clear();
    }

    // ------------------------------------------------------------------
    private void Ricochet(ArrowHitInfo info, int targetCount)
    {
        if (bow == null || bow.ArrowPrefab == null) return;

        // En yakın canlı düşmanları bul (ölen düşman hariç)
        Vector3 from = info.Point + Vector3.up * 0.3f;
        List<EnemyBase> candidates = new List<EnemyBase>();
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e == null || e.IsDead || (object)e == info.Target) continue;
            if (Vector3.Distance(from, e.transform.position) <= ricochetRange) candidates.Add(e);
        }
        candidates.Sort((a, b) =>
            Vector3.Distance(from, a.transform.position).CompareTo(Vector3.Distance(from, b.transform.position)));

        for (int i = 0; i < Mathf.Min(targetCount, candidates.Count); i++)
        {
            Vector3 dir = (candidates[i].transform.position - from).normalized;
            Arrow a = Instantiate(bow.ArrowPrefab, from, Quaternion.LookRotation(dir));
            a.Launch(dir * ricochetSpeed, info.Damage, 0, null, false, true);   // sekme oku tekrar sekmez
        }
    }

    // Bir noktaya yıldırım düşür: çevresindeki herkese hasar. Yayın "Tengri'nin Öfkesi" ve
    // mızrağın "Tengri'nin Şimşeği" aynı yıldırımı kullanır.
    public void Strike(Vector3 point, int damage)
    {
        // Alandaki tüm hasar alabilenleri bul; aynı düşmanın birden fazla collider'ı olabilir -> HashSet
        HashSet<IDamageable> hit = new HashSet<IDamageable>();
        striking = true;
        EnemyBase.BypassGuard = true;   // Yıldırım gökten iner: kalkan onu durduramaz
        try
        {
            foreach (Collider c in Physics.OverlapSphere(point, lightningRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                IDamageable d = c.GetComponentInParent<IDamageable>();
                if (d == null || !hit.Add(d)) continue;   // Add false dönerse zaten vurduk
                Vector3 away = c.transform.position - point;
                away.y = 0f;
                d.TakeHit(damage, c.ClosestPoint(point), away.sqrMagnitude > 0.001f ? away.normalized : Vector3.forward);
            }
        }
        finally { EnemyBase.BypassGuard = false; striking = false; }

        if (stats != null && stats.Has(BuffDefinition.StatType.GokGurultusu))
        {
            foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (e == null || e.IsDead) continue;
                Vector3 away = e.transform.position - point;
                away.y = 0f;
                if (away.magnitude > 4.5f) continue;
                e.Shove(away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward, 2.2f, 0.5f);
            }
        }   // Hata olsa bile kapat (C++'ta RAII gibi)

        if (shake != null) shake.AddTrauma(lightningTrauma);
        SpawnLightningVisual(point);
    }

    // Greybox yıldırım: gökten inen parlak, ince bir silindir + kısa bir ışık patlaması
    private void SpawnLightningVisual(Vector3 point)
    {
        GameObject bolt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(bolt.GetComponent<Collider>());
        bolt.transform.position = point + Vector3.up * 10f;
        bolt.transform.localScale = new Vector3(0.15f, 10f, 0.15f);   // 20 m boyunda

        Material m = bolt.GetComponent<Renderer>().material;
        m.SetColor(BaseColorId, lightningColor);
        m.EnableKeyword("_EMISSION");
        m.SetColor(EmissionId, lightningColor * 6f);

        Light l = bolt.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = lightningColor;
        l.range = 10f;
        l.intensity = 8f;

        Destroy(bolt, 0.15f);
    }
}
