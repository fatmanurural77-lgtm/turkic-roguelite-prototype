using UnityEngine;

// Hücumcu düşman. Kovalar; yeterince yaklaşınca durur, KIRMIZI parlar (uyarı),
// sonra dümdüz bir çizgide üstüne atılır. Atılma bitince bir süre yorgun kalır (gri):
// bu, oyuncunun saldırı penceresi. Duvara çarparsa daha uzun sersemler.
// "Zırhlı": uyarı başladıktan sonra okla durdurulamaz -> oyuncu vurarak değil, KAÇARAK cevap vermeli.
public class EnemyCharger : EnemyBase
{
    private enum State { Chase, Windup, Charge, Recover }   // C++: enum class State { ... }

    [Header("Hücum")]
    [SerializeField] private float chargeTriggerRange = 10f;  // Bu mesafeye girince hücuma hazırlanır
    [SerializeField] private float minChargeRange = 3f;       // Çok yakındaysa hücum etmez (kovalamaya devam)
    [SerializeField] private float windupTime = 0.7f;         // Kırmızı uyarı süresi
    [SerializeField] private float chargeSpeed = 16f;         // m/s
    [SerializeField] private float chargeDuration = 0.6f;     // ~10 m'lik atılma
    [SerializeField] private int chargeDamage = 18;
    [SerializeField] private float hitRadius = 1.3f;          // Oyuncuya bu kadar yaklaşırsa çarpmış sayılır

    [Header("Sonrası")]
    [SerializeField] private float recoverTime = 1f;          // Atılmadan sonra yorgunluk
    [SerializeField] private float wallStunTime = 1.8f;       // Duvara çarparsa sersemleme
    [SerializeField] private float wallHitTrauma = 0.15f;

    [Header("Renkler")]
    [SerializeField] private Color windupColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] private Color tiredColor = new Color(0.45f, 0.45f, 0.5f);

    private State state = State.Chase;
    private const float ChargeLeapStart = 0.116f;   // Sıçrama klibinde (112 kare) ayakların yerden kesildiği an: 13. kare
    private float stateTimer;
    private Vector3 chargeDir;
    private bool hitPlayerThisCharge;

    protected override bool UpdateBehavior(float dt)
    {
        // Durum makinesi: her durum kendi fonksiyonunda, geçişler açık ve tek yerde
        switch (state)
        {
            case State.Chase:   return UpdateChase(dt);
            case State.Windup:  return UpdateWindup(dt);
            case State.Charge:  return UpdateCharge(dt);
            case State.Recover: return UpdateRecover(dt);
        }
        return false;
    }

    private bool UpdateChase(float dt)
    {
        repathTimer -= dt;
        if (player != null && repathTimer <= 0f)
        {
            agent.SetDestination(player.position);
            repathTimer = repathInterval;
        }

        if (!PlayerAlive || IsStunned) return false;

        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        float dist = flat.magnitude;

        if (dist <= chargeTriggerRange && dist >= minChargeRange && HasClearPath())
        {
            state = State.Windup;
            GameAudio.PlayAt("charger_windup", transform.position);   // Hücum öncesi derin "tump": uyarı
            stateTimer = windupTime;
            PlayAnim("Windup");   // Sıçrama saldırısının çömelme kısmı
            return true;
        }
        return false;
    }

    private bool UpdateWindup(float dt)
    {
        FacePlayer(dt, 720f);   // Uyarı sırasında oyuncuyu takip eder...
        stateTimer -= dt;
        if (stateTimer <= 0f)
        {
            // ...ama yön, atılma BAŞLARKEN kilitlenir. Son anda yana kaçan oyuncu kurtulur.
            Vector3 flat = player != null ? player.position - transform.position : transform.forward;
            flat.y = 0f;
            chargeDir = flat.sqrMagnitude > 0.001f ? flat.normalized : transform.forward;

            state = State.Charge;
            stateTimer = chargeDuration;
            PlayAnim("Charge", ChargeLeapStart);   // Aynı klibin sıçrama kısmı
            hitPlayerThisCharge = false;
        }
        return true;
    }

    private bool UpdateCharge(float dt)
    {
        Vector3 before = transform.position;
        Vector3 step = chargeDir * chargeSpeed * dt;
        agent.Move(step);   // NavMesh içinde kalır: duvar ve lav kenarında durur
        transform.rotation = Quaternion.LookRotation(chargeDir);

        // Oyuncuya çarptı mı? (bir atılmada en fazla bir kez)
        if (!hitPlayerThisCharge && PlayerAlive)
        {
            Vector3 flat = player.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude < hitRadius)
            {
                // Kaynağı arkamıza koyuyoruz: oyuncu atılma yönünde savrulsun
                playerHealth.TakeDamage(chargeDamage, transform.position - chargeDir);
                hitPlayerThisCharge = true;
            }
        }

        // Duvara çarptı mı? Gitmesi gerekenin %30'undan azını gidebildiyse önü kapalıdır.
        float moved = (transform.position - before).magnitude;
        bool blocked = moved < step.magnitude * 0.3f;

        stateTimer -= dt;
        if (blocked)
        {
            if (shake != null) shake.AddTrauma(wallHitTrauma);
            EnterRecover(wallStunTime);
        }
        else if (stateTimer <= 0f)
        {
            EnterRecover(recoverTime);
        }
        return true;
    }

    private bool UpdateRecover(float dt)
    {
        stateTimer -= dt;
        if (stateTimer <= 0f) state = State.Chase;
        return true;   // Yorgunken yerinde durur
    }

    private void EnterRecover(float duration)
    {
        state = State.Recover;
        stateTimer = duration;
    }

    // Aramızda engel var mı? (Başka düşmanlar engel sayılmaz)
    private bool HasClearPath()
    {
        Vector3 from = transform.position + Vector3.up * 0.5f;
        Vector3 to = player.position;
        if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<PlayerHealth>() != null) return true;
            if (hit.collider.GetComponentInParent<EnemyBase>() != null) return true;
            return false;
        }
        return true;
    }

    // Kara Buğa: kor gibi turuncu gözler
    protected override Color EyeColor => new Color(1f, 0.5f, 0.05f);

    protected override bool TryGetStateColor(out Color color)
    {
        switch (state)
        {
            case State.Windup:
            case State.Charge:  color = windupColor; return true;
            case State.Recover: color = tiredColor;  return true;
            default:            color = default;     return false;
        }
    }

    // OnHit'i override etmiyoruz: okla vurulunca uyarısı/atılması bozulmaz ("zırhlı").
    // AMA mızrak darbesi (Shove) onu sendeletir: uyarıyı ya da atılmayı keser, yorgun düşürür.
    protected override void OnStagger()
    {
        if (state == State.Windup || state == State.Charge)
        {
            EnterRecover(recoverTime);
            PlayAnim("Hit");   // Mızrakla durdurulunca sendeler
        }
    }

    protected override bool PlaysHitAnim => state == State.Chase;   // Hücumdayken ok onu sarsmaz

    // Yorgunken (gri) savunmasız: iki kat hasar alır. Kaçıp arkasından vurmanın ödülü.
    protected override float DamageTakenMultiplier => state == State.Recover ? 2f : 1f;
}
