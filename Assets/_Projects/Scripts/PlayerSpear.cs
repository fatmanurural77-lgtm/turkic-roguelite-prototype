using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// CameraHolder'a takılır (yay gibi). Sol tık: ileri dürtme. 3 vuruşluk kombo:
// iki hızlı dürtme + üçüncüsü öne atılan güçlü bir hamle (finisher).
// Bir dürtme 3 evreden oluşur: Hazırlık (geri çekil) -> Etki (vuruş anı) -> Toparlanma.
// Hasar yalnızca "Etki" evresine girildiği an hesaplanır. Dövüş oyunlarındaki
// startup / active / recovery frame'lerinin aynısı.
public class PlayerSpear : MonoBehaviour, IPlayerWeapon
{
    private enum Phase { Ready, Windup, Active, Recover }

    [Header("Dürtme")]
    [SerializeField] private float windupTime = 0.08f;    // Kısa hazırlık: ağırlık hissi verir
    [SerializeField] private float activeTime = 0.1f;
    [SerializeField] private float recoverTime = 0.25f;
    [SerializeField] private float reach = 2.6f;          // Menzil (m)
    [SerializeField] private float hitRadius = 0.4f;      // Vuruş "kalınlığı" (affedici nişan)
    [SerializeField] private int damage = 3;

    [Header("Kombo")]
    [SerializeField] private int comboLength = 3;
    [SerializeField] private float comboWindow = 0.35f;        // Bu süre içinde tekrar basmazsan kombo sıfırlanır
    [SerializeField] private float finisherDamageMultiplier = 2f;
    [SerializeField] private float finisherReach = 3.2f;
    [SerializeField] private float finisherLunge = 10f;        // Son vuruşta öne atılma hızı
    [SerializeField] private float finisherRecoverTime = 0.45f; // Güçlü vuruşun bedeli: daha uzun toparlanma
    [SerializeField] private float finisherTrauma = 0.2f;

    [Header("His")]
    [SerializeField] private float lungeSpeed = 4f;       // Dürterken öne atılma
    [SerializeField] private float hitTrauma = 0.12f;
    [SerializeField] private float missTrauma = 0.03f;
    [SerializeField] private float hitMarkerTime = 0.12f;

    private Phase phase = Phase.Ready;
    private float timer;
    private int comboStep;          // 0, 1, 2 ... (son adım = finisher)
    private float readyTimer;       // Ready durumunda geçen süre (kombo penceresi için)
    private bool isFinisher;        // Şu anki dürtme kombonun son vuruşu mu?
    private float hitMarkerTimer;

    private PlayerStats stats;
    private PlayerMotor motor;
    private CameraShake shake;
    private SpearViewModel viewModel;

    private void Awake()
    {
        stats     = GetComponentInParent<PlayerStats>();
        motor     = GetComponentInParent<PlayerMotor>();
        shake     = GetComponentInChildren<CameraShake>(true);
        viewModel = GetComponentInChildren<SpearViewModel>(true);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        timer -= dt;
        hitMarkerTimer -= dt;

        bool held = Mouse.current != null && Mouse.current.leftButton.isPressed;

        switch (phase)
        {
            case Phase.Ready:
                readyTimer += dt;
                if (readyTimer > comboWindow) comboStep = 0;   // Çok bekledin: kombo baştan
                if (held) StartThrust();   // Basılı tutarsan arka arkaya dürter (kombo kendiliğinden ilerler)
                break;

            case Phase.Windup:
                if (timer <= 0f)
                {
                    phase = Phase.Active;
                    timer = activeTime;
                    DoHit();               // Vuruş tam bu anda
                }
                break;

            case Phase.Active:
                if (timer <= 0f) { phase = Phase.Recover; timer = isFinisher ? finisherRecoverTime : recoverTime; }
                break;

            case Phase.Recover:
                if (timer <= 0f)
                {
                    phase = Phase.Ready;
                    readyTimer = 0f;
                    comboStep = (comboStep + 1) % comboLength;   // Sonraki vuruşa geç (sondan sonra başa)
                }
                break;
        }
    }

    private void StartThrust()
    {
        isFinisher = comboStep == comboLength - 1;
        phase = Phase.Windup;
        timer = windupTime;
        float recover = isFinisher ? finisherRecoverTime : recoverTime;
        if (viewModel != null) viewModel.OnThrust(windupTime, activeTime, recover, isFinisher ? 1.5f : 1f);
    }

    private void DoHit()
    {
        // Öne doğru küçük bir atılma (sadece yatay)
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (motor != null && flatForward.sqrMagnitude > 0.001f)
            motor.AddKnockback(flatForward.normalized * (isFinisher ? finisherLunge : lungeSpeed));

        // Mızrak boyunca "kalın" bir ışın: yolundaki TÜM düşmanları deler, ilk duvarda durur
        float range = isFinisher ? finisherReach : reach;
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, transform.forward, range,
                                                  ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        int baseDmg = damage + (stats != null ? stats.BonusArrowDamage : 0);   // "Çelik Temren" mızrağa da işler
        int dmg = isFinisher ? Mathf.RoundToInt(baseDmg * finisherDamageMultiplier) : baseDmg;
        HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
        bool hitSomething = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<PlayerHealth>() != null) continue;   // Kendimiz

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null) break;                    // Duvar/zemin: mızrak burada durur
            if (!alreadyHit.Add(target)) continue;        // Aynı düşmana iki kez vurma

            // SphereCast başlangıçta zaten içinde olduğu collider'lar için point = (0,0,0) döner
            Vector3 point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(transform.position);
            target.TakeHit(dmg, point, transform.forward);
            hitSomething = true;
        }

        if (hitSomething) hitMarkerTimer = hitMarkerTime;
        float trauma = hitSomething ? (isFinisher ? finisherTrauma : hitTrauma) : missTrauma;
        if (shake != null) shake.AddTrauma(trauma);
    }

    private void OnDisable()
    {
        phase = Phase.Ready;
        comboStep = 0;
    }

    private void OnGUI()
    {
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        const float len = 7f, gap = 6f, w = 2f;

        Color old = GUI.color;
        GUI.color = hitMarkerTimer > 0f ? Color.red : Color.white;
        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(cx - w / 2, cy - gap - len, w, len), tex);
        GUI.DrawTexture(new Rect(cx - w / 2, cy + gap,       w, len), tex);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - w / 2, len, w), tex);
        GUI.DrawTexture(new Rect(cx + gap,       cy - w / 2, len, w), tex);
        GUI.color = old;
    }
}
