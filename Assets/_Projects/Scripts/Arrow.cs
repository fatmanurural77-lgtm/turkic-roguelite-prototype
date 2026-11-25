using System;
using UnityEngine;

// Ok prefab'ının kök objesine takılır. Fizik motoru kullanmadan kendi balistiğini hesaplar:
// her frame hız += yerçekimi, sonra bu frame'de gideceği yolu bir ışınla tarar.
public class Arrow : MonoBehaviour
{
    [SerializeField] private float gravity = -9.81f;     // Okun düşüşü (m/s²)
    [SerializeField] private float maxFlightTime = 4f;   // Hiçbir şeye çarpmazsa silinir
    [SerializeField] private float stuckLifetime = 5f;   // Saplandıktan sonra kaç saniye kalsın
    [SerializeField] private float tipOffset = 0.3f;     // Pivot ile uç arası mesafe (ne kadar gömülsün)

    private Vector3 velocity;
    private int damage;
    private bool flying;
    private float flightTimer;
    private Action onHitTarget;   // İsabette çağrılacak geri bildirim (nişangah kırmızı olsun)

    public void Launch(Vector3 initialVelocity, int arrowDamage, Action onHit)
    {
        velocity = initialVelocity;
        damage = arrowDamage;
        onHitTarget = onHit;
        flying = true;
        flightTimer = maxFlightTime;
        transform.rotation = Quaternion.LookRotation(velocity);
    }

    private void Update()
    {
        if (!flying) return;

        float dt = Time.deltaTime;
        flightTimer -= dt;
        if (flightTimer <= 0f) { Destroy(gameObject); return; }

        velocity.y += gravity * dt;
        Vector3 step = velocity * dt;

        // Sürekli çarpışma tespiti: bu frame'de gideceğimiz yolu tara.
        // Sadece yeni pozisyona ışınlansaydık, hızlı ok ince bir düşmanın İÇİNDEN geçebilirdi (tunneling).
        if (Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, step.magnitude,
                            ~0, QueryTriggerInteraction.Ignore))
        {
            Impact(hit);
            return;
        }

        transform.position += step;
        transform.rotation = Quaternion.LookRotation(velocity);   // Ucu hep gidiş yönüne baksın
    }

    private void Impact(RaycastHit hit)
    {
        flying = false;
        Vector3 dir = velocity.normalized;
        transform.position = hit.point - dir * tipOffset;   // Ucu yüzeye gömülü dursun

        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeHit(damage, hit.point, dir);
            onHitTarget?.Invoke();
            // Hedefe saplan, onunla birlikte hareket et. (Duvarlara parent'lamıyoruz:
            // ölçeklenmiş bir duvarın child'ı olursa ok da o ölçekle çarpılıp bozulur.)
            transform.SetParent(hit.collider.transform, true);
        }

        Destroy(gameObject, stuckLifetime);
    }
}
