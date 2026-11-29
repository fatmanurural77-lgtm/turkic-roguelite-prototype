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

    [Header("Rüzgâr Oku")]
    [SerializeField] private float windWindow = 2f;   // Dash'ten sonra kaç saniye içinde germeye başlanmalı

    private PlayerStats stats;
    private PlayerHealth health;
    private PlayerBow bow;
    private CameraShake shake;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        stats  = GetComponent<PlayerStats>();
        health = GetComponent<PlayerHealth>();
        bow    = GetComponentInChildren<PlayerBow>(true);
        shake  = GetComponentInChildren<CameraShake>(true);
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
    }

    private void OnPlayerDashed()
    {
        // 🌬️ Rüzgâr Oku: dash'ten sonraki ilk germe anında tam gerilir
        if (stats != null && stats.WindArrow > 0 && bow != null)
            bow.GrantInstantDraw(windWindow);
    }

    // 🩸 Kan Kokusu: her öldürmede biraz can
    private void OnEnemyKilled(EnemyBase enemy, Vector3 at)
    {
        if (stats != null && stats.KillHeal > 0 && health != null && !health.IsDead)
            health.Heal(stats.KillHeal);
    }

    private void OnRoomCleared()
    {
        // 🕊️ Umay'ın Lütfu: oda temizlenince can yenile
        if (stats != null && stats.RoomClearHeal > 0 && health != null)
            health.Heal(stats.RoomClearHeal);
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
        finally { EnemyBase.BypassGuard = false; }   // Hata olsa bile kapat (C++'ta RAII gibi)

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
