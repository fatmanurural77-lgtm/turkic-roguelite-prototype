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

    [Header("Mızrak buff'ları")]
    [SerializeField] private float shockwaveRange = 7f;      // Börü Dişi: dalganın erişimi
    [SerializeField] private float shockwaveAngle = 40f;     // Koninin yarı açısı (derece)
    [SerializeField] private Color shockwaveColor = new Color(1f, 0.75f, 0.35f);
    [SerializeField] private float wallSlamStagger = 1.3f;   // Kara Toprak: duvara çarpınca sersemleme
    [SerializeField] private float wallSlamDamageMultiplier = 2f;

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
    private BuffEffects buffs;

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
        buffs     = GetComponentInParent<BuffEffects>();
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

        if (stats != null)
        {
            thrown.PullDistance = stats.SpearPull;   // Gök Kementi
            if (stats.SpearLightningDamage > 0 && buffs != null)
            {
                int dmg = stats.SpearLightningDamage;
                thrown.OnStuck = point => buffs.Strike(point, dmg);   // Tengri'nin Şimşeği
            }
            if (stats.Has(BuffDefinition.StatType.KizginDemir))
            {
                int burn = Mathf.RoundToInt(stats.Extra(BuffDefinition.StatType.KizginDemir));
                thrown.OnStuck += point => KozAlani.Spawn(point, 2f, 4f, burn);
            }
            thrown.Whirl = stats.Has(BuffDefinition.StatType.YelGirdabi);
        }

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
            {
                ShoveEnemy(enemy);
                if (isFinisher && stats != null && stats.Has(BuffDefinition.StatType.BoruPencesi))
                    Kanama.Apply(enemy, 3f, Mathf.RoundToInt(stats.Extra(BuffDefinition.StatType.BoruPencesi)));
            }
            hitSomething = true;
        }

        // 🐺 Börü Dişi: kombonun son vuruşu önündeki koniye bir şok dalgası yollar
        if (isFinisher && stats != null && stats.SpearShockwave > 0f)
        {
            Shockwave(Mathf.RoundToInt(baseDmg * stats.SpearShockwave), alreadyHit);
            hitSomething = true;
        }
        else if (buffs != null && buffs.ConsumeDashThrust())
        {
            Shockwave(baseDmg, alreadyHit);
            hitSomething = true;
        }

        if (hitSomething) hitMarkerTimer = hitMarkerTime;
        if (hitSomething) GameAudio.Play(isFinisher ? "spear_finisher" : "spear_hit");
        float trauma = hitSomething ? (isFinisher ? finisherTrauma : hitTrauma) : missTrauma;
        if (shake != null) shake.AddTrauma(trauma);
    }

    // Dürtmenin itmesi. Kara Toprak varsa daha uzağa iter; arkada duvar varsa düşman çarpar,
    // ekstra hasar alır ve uzun süre sersemler.
    private void ShoveEnemy(EnemyBase enemy)
    {
        if (enemy == null || enemy.IsDead) return;
        float bonus = stats != null ? stats.SpearShoveBonus : 0f;
        float distance = (isFinisher ? finisherShove : thrustShove) * (1f + bonus);
        float stagger = isFinisher ? finisherStagger : thrustStagger;

        bool slam = bonus > 0f && WallBehind(enemy, transform.forward, distance);
        if (slam)
        {
            // Önce hasar, SONRA itme: TakeHit sersemlemeyi kısa "vurulma" süresine çekiyor,
            // itme ise onu uzun duvar sersemlemesine geri çıkarır.
            stagger = Mathf.Max(stagger, wallSlamStagger);
            enemy.TakeHit(Mathf.RoundToInt(BaseDamage * wallSlamDamageMultiplier), enemy.transform.position, transform.forward);
            GameAudio.PlayAt("land", enemy.transform.position, 1f, 0.8f);
            if (shake != null) shake.AddTrauma(finisherTrauma);
        }
        enemy.Shove(transform.forward, distance, stagger);
    }

    // Düşmanın itileceği yönde, itme mesafesi içinde bir duvar var mı?
    private static bool WallBehind(EnemyBase enemy, Vector3 direction, float distance)
    {
        Vector3 flat = new Vector3(direction.x, 0f, direction.z);
        if (flat.sqrMagnitude < 0.0001f) return false;
        flat.Normalize();
        Vector3 origin = enemy.transform.position + Vector3.up * 0.3f;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, flat, distance + 0.7f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(enemy.transform)) continue;          // Kendisi
            if (hit.collider.GetComponentInParent<IDamageable>() != null) continue;   // Başka düşman: duvar sayılmaz
            if (hit.collider.GetComponentInParent<PlayerHealth>() != null) continue;
            return true;
        }
        return false;
    }

    private void Shockwave(int shockDamage, HashSet<IDamageable> alreadyHit)
    {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) return;
        fwd.Normalize();

        foreach (Collider c in Physics.OverlapSphere(transform.position + fwd * (shockwaveRange * 0.5f), shockwaveRange * 0.6f,
                                                     ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.GetComponentInParent<PlayerHealth>() != null) continue;
            IDamageable d = c.GetComponentInParent<IDamageable>();
            if (d == null) continue;

            Vector3 to = c.transform.position - transform.position;
            to.y = 0f;
            if (to.magnitude > shockwaveRange || Vector3.Angle(fwd, to) > shockwaveAngle) continue;   // Koninin dışında
            if (!alreadyHit.Add(d)) continue;

            d.TakeHit(shockDamage, c.ClosestPoint(transform.position), fwd);
            if (d is EnemyBase e) e.Shove(fwd, 2.5f, 0.5f);
        }

        // Görsel: ayağının önünden yayılan parlak bir halka
        Vector3 ground = transform.position - Vector3.up * 1.5f;
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit g, 3f, ~0, QueryTriggerInteraction.Ignore))
            ground = g.point;
        FxPulse.Spawn(PrimitiveType.Cylinder, ground + fwd * 2.5f + Vector3.up * 0.05f, Quaternion.identity,
                      new Vector3(1f, 0.02f, 1f), new Vector3(shockwaveRange * 1.4f, 0.02f, shockwaveRange * 1.4f),
                      shockwaveColor, 0.25f);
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
