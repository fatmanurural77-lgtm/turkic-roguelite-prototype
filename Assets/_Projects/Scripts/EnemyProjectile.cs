using System;
using UnityEngine;

// Düşman mermisine takılır (parlayan küre). Düz gider, oyuncuya çarparsa hasar verir,
// başka bir şeye çarparsa yok olur. Düşmanların içinden geçer (dost ateşi yok).
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float radius = 0.2f;      // Merminin "kalınlığı": görsel boyutuyla uyumlu olsun ki isabetler adil hissettirsin
    [SerializeField] private float lifetime = 4f;

    [Header("Parlama (karanlıkta görünsün)")]
    [SerializeField] private Color glowColor = new Color(1f, 0.55f, 0.15f);
    [SerializeField] private float lightRange = 3f;

    public float Radius => radius;   // Okçu, görüş kontrolünü bu kalınlıkla yapar

    private Vector3 velocity;
    private int damage;
    private float timer;

    private void Awake()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        if (r != null) r.sharedMaterial = EnemyBase.GlowMaterial(glowColor);

        // Küçük bir ışık: mermi geldiği yolu ve çevresini aydınlatsın
        Light l = new GameObject("ProjectileGlow").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.type = LightType.Point;
        l.color = glowColor;
        l.range = lightRange;
        l.intensity = 2f;
    }

    public void Launch(Vector3 initialVelocity, int projectileDamage)
    {
        velocity = initialVelocity;
        damage = projectileDamage;
        timer = lifetime;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        timer -= dt;
        if (timer <= 0f) { Destroy(gameObject); return; }

        Vector3 step = velocity * dt;

        // SphereCast: ışın yerine "kalın" bir ışın (kapsül şeklinde bir hacmi tarar)
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, step.normalized, step.magnitude,
                                                  ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<EnemyBase>() != null) continue;   // Düşmanlara çarpma

            PlayerHealth p = hit.collider.GetComponentInParent<PlayerHealth>();
            if (p != null) p.TakeDamage(damage, transform.position, "okcu");

            Destroy(gameObject);   // Oyuncu ya da duvar: her durumda yok ol
            return;
        }

        transform.position += step;
    }
}
