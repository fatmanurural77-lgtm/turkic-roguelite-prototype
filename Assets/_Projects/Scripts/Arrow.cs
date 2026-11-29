using System;
using System.Collections.Generic;
using UnityEngine;

// Ok prefab'ının kök objesine takılır. Fizik motoru kullanmadan kendi balistiğini hesaplar:
// her frame hız += yerçekimi, sonra bu frame'de gideceği yolu ışınlarla tarar.
public class Arrow : MonoBehaviour
{
    [SerializeField] private float gravity = -9.81f;     // Okun düşüşü (m/s²)
    [SerializeField] private float maxFlightTime = 4f;   // Hiçbir şeye çarpmazsa silinir
    [SerializeField] private float stuckLifetime = 5f;   // Saplandıktan sonra kaç saniye kalsın
    [SerializeField] private float tipOffset = 0.35f;    // Pivot ile uç arası mesafe (ne kadar gömülsün)

    [Header("Kafadan Vuruş")]
    [SerializeField] private float headshotMultiplier = 2f;
    [SerializeField, Range(0f, 1f)] private float headZone = 0.3f;   // Gövdenin üst %30'u "kafa" sayılır

    private Vector3 velocity;
    private int damage;
    private int pierceLeft;      // Kaç düşmanı daha delip geçebilir
    private bool flying;
    private float flightTimer;
    private Action onHitTarget;
    private bool isPerfect;      // Tam gerilimle atıldı mı (Tengri'nin Öfkesi için)
    private bool isRicochet;     // Sekmiş bir ok mu (tekrar sekmesin)
    private readonly List<Collider> alreadyHit = new List<Collider>();   // Aynı düşmana iki kez vurmasın

    public void Launch(Vector3 initialVelocity, int arrowDamage, int pierce, Action onHit,
                       bool perfect = false, bool ricochet = false)
    {
        isPerfect = perfect;
        isRicochet = ricochet;
        velocity = initialVelocity;
        damage = arrowDamage;
        pierceLeft = pierce;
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
        // RaycastAll: yol üzerindeki TÜM çarpışmalar (delme için gerekli). Mesafeye göre sırala.
        RaycastHit[] hits = Physics.RaycastAll(transform.position, step.normalized, step.magnitude,
                                               ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (alreadyHit.Contains(hit.collider)) continue;

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();

            // Kalkana geldi: delip geçemez, kalkana saplanır
            if (target is EnemyBase guarded && guarded.WouldBlock(hit.point, velocity.normalized))
            {
                Impact(hit, target);
                return;
            }

            if (target != null && pierceLeft > 0)
            {
                // Delip geç: hasar ver, bu collider'ı unut, uçmaya devam et
                HitTarget(target, hit.collider, hit.point, velocity.normalized);
                alreadyHit.Add(hit.collider);
                pierceLeft--;
                continue;
            }

            Impact(hit, target);
            return;
        }

        transform.position += step;
        transform.rotation = Quaternion.LookRotation(velocity);   // Ucu hep gidiş yönüne baksın
    }

    // Hasar ver + isabeti duyur (dinleyenler: buff efektleri, ileride görevler)
    private void HitTarget(IDamageable target, Collider col, Vector3 point, Vector3 dir)
    {
        // Kafadan mı? Düşmanın collider kutusunun üst kısmına isabet = kafa (okun ustalık ödülü)
        bool headshot = false;
        int dealt = damage;
        if (target is EnemyBase)
        {
            Bounds b = col.bounds;
            headshot = point.y >= b.max.y - b.size.y * headZone;
            if (headshot) dealt = Mathf.RoundToInt(damage * headshotMultiplier);
        }

        target.TakeHit(dealt, point, dir);
        if (target is EnemyBase blocker && blocker.LastHitBlocked) return;   // Kalkan: isabet sayılmaz (buff tetiklenmez)
        onHitTarget?.Invoke();

        // "is" ile tür kontrolü + değişken: C++'taki dynamic_cast<EnemyBase*>(target) gibi
        bool killed = target is EnemyBase enemy && enemy.IsDead;

        GameEvents.RaiseArrowHit(new ArrowHitInfo
        {
            Target = target, Collider = col, Point = point, Direction = dir,
            Damage = dealt, IsPerfect = isPerfect, IsRicochet = isRicochet, Killed = killed,
            IsHeadshot = headshot
        });
    }

    private void Impact(RaycastHit hit, IDamageable target)
    {
        flying = false;
        Vector3 dir = velocity.normalized;
        transform.position = hit.point - dir * tipOffset;   // Ucu yüzeye gömülü dursun

        if (target != null)
        {
            HitTarget(target, hit.collider, hit.point, dir);
            // Hedefe saplan, onunla birlikte hareket et. (Duvarlara parent'lamıyoruz:
            // ölçeklenmiş bir duvarın child'ı olursa ok da o ölçekle çarpılıp bozulur.)
            transform.SetParent(hit.collider.transform, true);
        }
        else
        {
            GameAudio.PlayAt("arrow_wall", hit.point);   // Taşa/duvara saplanma (hafif)
        }

        Destroy(gameObject, stuckLifetime);
    }
}
