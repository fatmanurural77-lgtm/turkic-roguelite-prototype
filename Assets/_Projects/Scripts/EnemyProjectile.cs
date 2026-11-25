using System;
using UnityEngine;

// Düşman mermisine takılır (parlayan küre). Düz gider, oyuncuya çarparsa hasar verir,
// başka bir şeye çarparsa yok olur. Düşmanların içinden geçer (dost ateşi yok).
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float radius = 0.2f;      // Merminin "kalınlığı": görsel boyutuyla uyumlu olsun ki isabetler adil hissettirsin
    [SerializeField] private float lifetime = 4f;

    public float Radius => radius;   // Okçu, görüş kontrolünü bu kalınlıkla yapar

    private Vector3 velocity;
    private int damage;
    private float timer;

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
            if (p != null) p.TakeDamage(damage, transform.position);

            Destroy(gameObject);   // Oyuncu ya da duvar: her durumda yok ol
            return;
        }

        transform.position += step;
    }
}
