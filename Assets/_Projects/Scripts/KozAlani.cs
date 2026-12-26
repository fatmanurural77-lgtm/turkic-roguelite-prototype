using System.Collections.Generic;
using UnityEngine;

public class KozAlani : MonoBehaviour
{
    private float radius;
    private float lifetime;
    private float age;
    private int damage;
    private float tick;
    private float tickTimer;
    private Light glow;
    private Transform disc;
    private float baseIntensity;

    private static readonly Color KozRengi = new Color(1f, 0.38f, 0.08f);

    public static KozAlani Spawn(Vector3 at, float radius, float seconds, int damagePerTick, float tickInterval = 0.5f)
    {
        Vector3 ground = at;
        if (Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            ground = hit.point;

        GameObject go = new GameObject("KozAlani");
        go.transform.position = ground + Vector3.up * 0.03f;
        KozAlani k = go.AddComponent<KozAlani>();
        k.radius = radius;
        k.lifetime = seconds;
        k.damage = damagePerTick;
        k.tick = tickInterval;
        k.tickTimer = 0.1f;

        GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(d.GetComponent<Collider>());
        d.transform.SetParent(go.transform, false);
        d.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
        Renderer r = d.GetComponent<Renderer>();
        r.sharedMaterial = EnemyBase.GlowMaterial(KozRengi);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        k.disc = d.transform;

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = KozRengi;
        l.range = radius * 3f;
        l.intensity = 2.5f;
        l.shadows = LightShadows.None;
        k.glow = l;
        k.baseIntensity = l.intensity;
        return k;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float left = Mathf.Clamp01(1f - age / lifetime);
        float flicker = 1f + (Mathf.PerlinNoise(age * 6f, radius) - 0.5f) * 0.4f;
        if (glow != null) glow.intensity = baseIntensity * left * flicker;
        if (disc != null) disc.localScale = new Vector3(radius * 2f * (0.6f + 0.4f * left), 0.01f, radius * 2f * (0.6f + 0.4f * left));

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = tick;
            Burn();
        }
        if (age >= lifetime) Destroy(gameObject);
    }

    private void Burn()
    {
        HashSet<EnemyBase> done = new HashSet<EnemyBase>();
        foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up * 0.5f, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            EnemyBase e = c.GetComponentInParent<EnemyBase>();
            if (e == null || e.IsDead || !done.Add(e)) continue;
            BuffEffects.MarkBurned(e);
            e.TakeDot(damage);
        }
    }
}
