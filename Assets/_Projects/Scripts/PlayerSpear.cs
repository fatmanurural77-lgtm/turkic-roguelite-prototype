using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// CameraHolder'a takılır (yay gibi). Sol tık: ileri dürtme. 3 vuruşluk kombo:
// iki hızlı dürtme + üçüncüsü öne atılan güçlü bir hamle (finisher).
// Bir dürtme 3 evreden oluşur: Hazırlık (geri çekil) -> Etki (vuruş anı) -> Toparlanma.
// Hasar yalnızca "Etki" evresine girildiği an hesaplanır. Dövüş oyunlarındaki
// startup / active / recovery frame'lerinin aynısı.
// Sağ tık basılı tut -> nişan al, bırak -> FIRLAT. Mızrak elinde değilken sağ tık -> GERİ ÇAĞIR.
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

    [Header("İtme (dürtmenin gücü)")]
    [SerializeField] private float thrustShove = 1.5f;        // Normal dürtme düşmanı bu kadar metre iter
    [SerializeField] private float thrustStagger = 0.3f;      // ve bu kadar saniye sendeletir
    [SerializeField] private float finisherShove = 4.5f;      // Son vuruş: düşmanı savurur
    [SerializeField] private float finisherStagger = 0.9f;

    [Header("Fırlatma")]
    [SerializeField] private ThrownSpear thrownSpearPrefab;
    [SerializeField] private float throwSpeed = 35f;
    [SerializeField] private float throwDamageMultiplier = 2f;   // Fırlatma: güçlü ama riskli
    [SerializeField] private float recallDamageMultiplier = 1f;  // Dönüşte yolundakilere
    [SerializeField] private float aimZoom = 0.5f;               // Nişan alırken FOV daralması (0..1)
    [SerializeField] private float catchTrauma = 0.08f;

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
    private PlayerCameraFX cameraFx;

    private bool hasSpear = true;       // Mızrak elimizde mi?
    private bool isAiming;
    private ThrownSpear thrown;         // Fırlatılmış mızrak (yoksa null)

    private void Awake()
    {
        stats     = GetComponentInParent<PlayerStats>();
        motor     = GetComponentInParent<PlayerMotor>();
        shake     = GetComponentInChildren<CameraShake>(true);
        viewModel = GetComponentInChildren<SpearViewModel>(true);
        cameraFx  = GetComponentInChildren<PlayerCameraFX>(true);
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;   // Menü açıkken girdi okuma
        float dt = Time.deltaTime;
        timer -= dt;
        hitMarkerTimer -= dt;

        Mouse mouse = Mouse.current;
        bool held = mouse != null && mouse.leftButton.isPressed;
        bool rightHeld = mouse != null && mouse.rightButton.isPressed;
        bool rightPressed = mouse != null && mouse.rightButton.wasPressedThisFrame;

        // --- Mızrak elde değil: sadece geri çağırabiliriz ---
        if (!hasSpear)
        {
            if (rightPressed && thrown != null) thrown.Recall();
            if (cameraFx != null) cameraFx.SetAimZoom(0f);
            return;
        }

        // --- Nişan al / fırlat (sadece dürtme yokken) ---
        if (phase == Phase.Ready)
        {
            if (rightHeld) isAiming = true;
            else if (isAiming) { isAiming = false; Throw(); return; }   // Sağ tık bırakıldı -> fırlat
        }
        if (cameraFx != null) cameraFx.SetAimZoom(isAiming ? aimZoom : 0f);
        if (isAiming) return;   // Nişan alırken dürtme yok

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

    private int BaseDamage => damage + (stats != null ? stats.BonusArrowDamage : 0);

    private void Throw()
    {
        if (thrownSpearPrefab == null)
        {
            Debug.LogWarning("PlayerSpear: Thrown Spear Prefab atanmamış!", this);
            return;
        }

        Vector3 spawn = transform.position + transform.forward * 0.6f;
        thrown = Instantiate(thrownSpearPrefab, spawn, Quaternion.LookRotation(transform.forward));
        thrown.Throw(transform.forward * throwSpeed,
                     Mathf.RoundToInt(BaseDamage * throwDamageMultiplier),
                     Mathf.RoundToInt(BaseDamage * recallDamageMultiplier),
                     transform,              // Dönüşte hedef: CameraHolder (yani elimiz)
                     OnSpearCaught,          // Yakalanınca çağrılacak (metot da bir delegate olabilir)
                     () => hitMarkerTimer = hitMarkerTime);

        hasSpear = false;
        GameAudio.Play("spear_throw");
        if (viewModel != null) viewModel.SetVisible(false);
        if (shake != null) shake.AddTrauma(hitTrauma);
    }

    private void OnSpearCaught()
    {
        hasSpear = true;
        thrown = null;
        phase = Phase.Ready;
        comboStep = 0;
        if (viewModel != null) { viewModel.SetVisible(true); viewModel.OnCatch(); }
        GameAudio.Play("spear_catch");
        if (shake != null) shake.AddTrauma(catchTrauma);
    }

    private void StartThrust()
    {
        isFinisher = comboStep == comboLength - 1;
        phase = Phase.Windup;
        timer = windupTime;
        float recover = isFinisher ? finisherRecoverTime : recoverTime;
        if (viewModel != null) viewModel.OnThrust(windupTime, activeTime, recover, isFinisher ? 1.5f : 1f);
        GameAudio.Play("spear_swing", 1f, isFinisher ? 0.85f : 1f);   // Savurma sesi (finisher daha kalın)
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

        int baseDmg = BaseDamage;   // "Çelik Temren" mızrağa da işler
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
            // Dürtme düşmanı geri iter ve sendeletir: araya mesafe girer, hücumcunun atılması kesilir
            if (target is EnemyBase enemy)
                enemy.Shove(transform.forward, isFinisher ? finisherShove : thrustShove,
                            isFinisher ? finisherStagger : thrustStagger);
            hitSomething = true;
        }

        if (hitSomething) hitMarkerTimer = hitMarkerTime;
        if (hitSomething) GameAudio.Play(isFinisher ? "spear_finisher" : "spear_hit");
        float trauma = hitSomething ? (isFinisher ? finisherTrauma : hitTrauma) : missTrauma;
        if (shake != null) shake.AddTrauma(trauma);
    }

    private void OnDisable()
    {
        phase = Phase.Ready;
        comboStep = 0;
        isAiming = false;
        if (cameraFx != null) cameraFx.SetAimZoom(0f);

        // Silah kapanırken havadaki mızrağı temizle ve elimize geri koy
        if (thrown != null) Destroy(thrown.gameObject);
        thrown = null;
        hasSpear = true;
        if (viewModel != null) viewModel.SetVisible(true);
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

        if (!hasSpear)
        {
            GUIStyle hint = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, cy + 30, Screen.width, 30), "[Sağ Tık] Mızrağı geri çağır", hint);
        }
    }
}
