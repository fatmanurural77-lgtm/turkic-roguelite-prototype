using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// CameraHolder'a takılır (yay gibi). Sol tık: ileri dürtme.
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

    [Header("His")]
    [SerializeField] private float lungeSpeed = 4f;       // Dürterken öne atılma
    [SerializeField] private float hitTrauma = 0.12f;
    [SerializeField] private float missTrauma = 0.03f;
    [SerializeField] private float hitMarkerTime = 0.12f;

    private Phase phase = Phase.Ready;
    private float timer;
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
                if (held) StartThrust();   // Basılı tutarsan arka arkaya dürter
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
                if (timer <= 0f) { phase = Phase.Recover; timer = recoverTime; }
                break;

            case Phase.Recover:
                if (timer <= 0f) phase = Phase.Ready;
                break;
        }
    }

    private void StartThrust()
    {
        phase = Phase.Windup;
        timer = windupTime;
        if (viewModel != null) viewModel.OnThrust(windupTime, activeTime, recoverTime);
    }

    private void DoHit()
    {
        // Öne doğru küçük bir atılma (sadece yatay)
        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (motor != null && flatForward.sqrMagnitude > 0.001f)
            motor.AddKnockback(flatForward.normalized * lungeSpeed);

        // Mızrak boyunca "kalın" bir ışın: yolundaki TÜM düşmanları deler, ilk duvarda durur
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, transform.forward, reach,
                                                  ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        int dmg = damage + (stats != null ? stats.BonusArrowDamage : 0);   // "Çelik Temren" mızrağa da işler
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
        if (shake != null) shake.AddTrauma(hitSomething ? hitTrauma : missTrauma);
    }

    private void OnDisable()
    {
        phase = Phase.Ready;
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
