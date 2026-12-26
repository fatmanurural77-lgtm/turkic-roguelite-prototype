using System;
using System.Collections.Generic;
using UnityEngine;

// Fırlatılan mızrak prefab'ının köküne takılır.
// Uçarken: yerçekimiyle hafifçe düşer, yolundaki TÜM düşmanları deler, ilk duvarda saplanır.
// Geri çağrılınca: oyuncuya doğru uçar (duvarların içinden geçer), yolundakilere tekrar vurur, yakalanır.
public class ThrownSpear : MonoBehaviour
{
    private enum State { Flying, Stuck, Returning }

    [SerializeField] private float gravity = -6f;          // Oktan ağır ama daha düz uçar
    [SerializeField] private float maxFlightTime = 2.5f;   // Hiçbir şeye çarpmazsa havada asılı kalır
    [SerializeField] private float hitRadius = 0.25f;
    [SerializeField] private float tipOffset = 0.85f;      // Pivot ile uç arası (ne kadar gömülsün)
    [SerializeField] private float returnSpeed = 30f;
    [SerializeField] private float returnAcceleration = 40f;  // Dönüşte giderek hızlanır
    [SerializeField] private float catchDistance = 1.2f;

    private State state;
    private Vector3 velocity;
    private int flyDamage;
    private int returnDamage;
    private float timer;
    private float currentReturnSpeed;
    private Transform catcher;
    private Action onCaught;
    private Action onHit;
    private readonly HashSet<IDamageable> hitThisPass = new HashSet<IDamageable>();   // Her geçişte bir kez vur

    // Buff'lar (PlayerSpear fırlattıktan hemen sonra ayarlar)
    public float PullDistance { get; set; }        // Gök Kementi: dönüşte vurduğunu bu kadar sana çeker
    public Action<Vector3> OnStuck { get; set; }
    public bool Whirl { get; set; }   // Tengri'nin Şimşeği: duvara/zemine saplanınca çağrılır

    public void Throw(Vector3 initialVelocity, int flightDamage, int recallDamage,
                      Transform catcherTransform, Action caught, Action hit)
    {
        velocity = initialVelocity;
        flyDamage = flightDamage;
        returnDamage = recallDamage;
        catcher = catcherTransform;
        onCaught = caught;
        onHit = hit;
        state = State.Flying;
        timer = maxFlightTime;
        transform.rotation = Quaternion.LookRotation(velocity);

        // Mızrağın kendi parçalarında collider kalmışsa (Unity küp/silindire otomatik ekler)
        // kapat: yoksa uçuş ışını mızrağın KENDİ sapına çarpar ve havada "saplanır".
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
            c.enabled = false;
    }

    // Çarpılan collider bu mızrağın bir parçası mı? (Ekstra güvenlik)
    private bool IsOwnCollider(Collider c) => c.transform.IsChildOf(transform);

    public void Recall()
    {
        if (state == State.Returning) return;
        state = State.Returning;
        currentReturnSpeed = returnSpeed;
        hitThisPass.Clear();   // Dönüş yeni bir geçiş: aynı düşmana tekrar vurabilir
    }

    private void Update()
    {
        switch (state)
        {
            case State.Flying:    UpdateFlying(Time.deltaTime); break;
            case State.Stuck:     break;   // Geri çağrılmayı bekle
            case State.Returning: UpdateReturning(Time.deltaTime); break;
        }
    }

    private void UpdateFlying(float dt)
    {
        timer -= dt;
        if (timer <= 0f) { state = State.Stuck; return; }   // Havada asılı kalsın (büyülü mızrak 🙂)

        velocity.y += gravity * dt;
        Vector3 step = velocity * dt;

        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, step.normalized, step.magnitude,
                                                  ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (IsOwnCollider(hit.collider)) continue;
            if (hit.collider.GetComponentInParent<PlayerHealth>() != null) continue;

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                if (hitThisPass.Add(target)) Damage(target, hit, flyDamage, velocity.normalized);
                continue;   // Deler geçer
            }

            // Duvar/zemin: saplan
            Vector3 dir = velocity.normalized;
            Vector3 point = hit.distance > 0f ? hit.point : transform.position;
            transform.position = point - dir * tipOffset;
            state = State.Stuck;
            OnStuck?.Invoke(point);
            return;
        }

        transform.position += step;
        transform.rotation = Quaternion.LookRotation(velocity);
    }

    private void UpdateReturning(float dt)
    {
        if (catcher == null) { Destroy(gameObject); return; }

        Vector3 toCatcher = catcher.position - transform.position;
        float dist = toCatcher.magnitude;
        if (dist < catchDistance)
        {
            onCaught?.Invoke();
            Destroy(gameObject);
            return;
        }

        currentReturnSpeed += returnAcceleration * dt;
        Vector3 dir = toCatcher / dist;
        Vector3 step = dir * Mathf.Min(currentReturnSpeed * dt, dist);

        // Dönüşte duvarlar engel değil (takılıp kalmasın); sadece düşmanlara vur
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, dir, step.magnitude,
                                                  ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (IsOwnCollider(hit.collider)) continue;
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null && hitThisPass.Add(target))
            {
                Damage(target, hit, returnDamage, dir);
                // Gök Kementi: düşmanı mızrakla birlikte sana doğru sürükle (dibine kadar değil)
                if (PullDistance > 0f && target is EnemyBase enemy)
                {
                    float room = Vector3.Distance(enemy.transform.position, catcher.position) - 2f;
                    float pull = Mathf.Min(PullDistance, room);
                    if (pull > 0.2f) enemy.Shove(dir, pull, 0.6f);
                }
                if (Whirl && target is EnemyBase whirled)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    Vector3 off = whirled.transform.position - transform.position;
                    if (Vector3.Dot(off, side) < 0f) side = -side;
                    whirled.Shove(side, 2.5f, 0.5f);
                }
            }
        }

        transform.position += step;
        transform.rotation = Quaternion.LookRotation(-dir);   // Sapı önde, ucu geride döner
    }

    private void Damage(IDamageable target, RaycastHit hit, int amount, Vector3 dir)
    {
        Vector3 point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(transform.position);
        target.TakeHit(amount, point, dir);
        onHit?.Invoke();
    }
}
