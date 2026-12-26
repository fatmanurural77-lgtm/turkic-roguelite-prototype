using UnityEngine;
using UnityEngine.InputSystem;

// Player'a takılır. Can, dokunulmazlık (i-frames), darbe hissi, ölüm ve Oba'ya dönüş.
public class PlayerHealth : MonoBehaviour
{
    [Header("Can")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float invulnTime = 0.6f;       // Hasar sonrası dokunulmazlık (saniye)

    [Header("Darbe Hissi")]
    [SerializeField] private float hitTrauma = 0.45f;       // Ekran sarsıntısı
    [SerializeField] private float knockbackSpeed = 8f;     // Geri savrulma (m/s)
    [SerializeField] private float hitStopTime = 0.06f;     // Oyunun bir anlığına donması (gerçek saniye)
    [SerializeField] private float hitFlashAlpha = 0.35f;   // Ekranın kırmızılaşma şiddeti
    [SerializeField] private float flashFadeSpeed = 2.5f;   // Kırmızının sönme hızı

    [Header("Ölüm")]
    [SerializeField] private float deathSlowMo = 0.25f;     // Ölünce zaman bu hızda akar
    [SerializeField] private float returnDelay = 2.5f;      // Oba'ya dönmeden önce (gerçek saniye). E ile atlanabilir

    private int health;
    private float invulnTimer;
    private float flashAlpha;
    private float hitStopTimer;
    private bool isDead;
    private float restartTimer;

    private PlayerMotor motor;
    private CameraShake shake;

    public int Health => health;
    // Taban can + buff'lardan gelen bonus
    public int MaxHealth => maxHealth + (stats != null ? stats.MaxHealthBonus : 0);

    private PlayerStats stats;

    public void Heal(int amount)
    {
        if (isDead) return;
        health = Mathf.Min(health + amount, MaxHealth);
    }
    public bool IsDead => isDead;

    private void Awake()
    {
        // timeScale sahneler arası KALICIDIR (statik bir global gibi). Yeniden başlarken sıfırla.
        Time.timeScale = 1f;

        // Koşu sürüyorsa önceki odadan kalan canla başla (Hades gibi can taşınır)
        stats = GetComponent<PlayerStats>();   // PlayerStats Awake'i önce çalıştı (execution order)
        health = Run.CarriedHealth >= 0 ? Mathf.Min(Run.CarriedHealth, MaxHealth) : MaxHealth;
        motor = GetComponent<PlayerMotor>();
        shake = GetComponentInChildren<CameraShake>();
    }

    private string lastCause = "dusman";
    private bool roomShieldUsed;
    private string buffMessage;
    private float buffMessageTimer;

    public void TakeDamage(int damage, Vector3 sourcePosition, string cause = null)
    {
        if (isDead || invulnTimer > 0f) return;

        lastCause = cause == "lava" ? "lava" : (Run.IsBossRoom ? "temir" : (cause ?? "dusman"));

        if (stats != null && stats.Has(BuffDefinition.StatType.UmayKanadi) && !roomShieldUsed)
        {
            roomShieldUsed = true;
            invulnTimer = 0.5f;
            ShowBuffMessage("Umay'ın kanadı darbeyi aldı");
            if (shake != null) shake.AddTrauma(0.15f);
            return;
        }

        if (stats != null && stats.Has(BuffDefinition.StatType.TasDeri))
            damage = Mathf.Max(1, Mathf.CeilToInt(damage * Mathf.Max(0.5f, 1f - 0.12f * stats.Extra(BuffDefinition.StatType.TasDeri))));

        health = Mathf.Max(0, health - damage);
        GameEvents.RaisePlayerDamaged(damage);
        invulnTimer = invulnTime;
        flashAlpha = hitFlashAlpha;

        if (shake != null) shake.AddTrauma(hitTrauma);

        // Darbenin geldiği yönün tersine savrul
        Vector3 away = transform.position - sourcePosition;
        away.y = 0f;
        if (motor != null && away.sqrMagnitude > 0.0001f)
            motor.AddKnockback(away.normalized * knockbackSpeed);

        if (health <= 0 && TryRevive()) return;   // Davulun Yankısı: ölüm yerine geri dön

        if (health <= 0)
        {
            Die();
        }
        else
        {
            // Hit stop: oyunu bir an dondur, darbe "ağır" hissettirsin
            Time.timeScale = 0f;
            hitStopTimer = hitStopTime;
            if (stats != null && stats.Has(BuffDefinition.StatType.KoruyanEl) && !Run.KoruyanElUsed && health < MaxHealth * 0.25f)
            {
                Run.KoruyanElUsed = true;
                invulnTimer = 3f;
                ShowBuffMessage("Koruyan El: Umay seni sardı");
            }
        }
    }

    private void Update()
    {
        // Gerçek zaman: timeScale 0 iken bile akar (donma süresini ölçmek için şart)
        float realDt = Time.unscaledDeltaTime;

        if (hitStopTimer > 0f)
        {
            hitStopTimer -= realDt;
            // Menü açıksa zamanı başlatma: menü kapanınca PauseMenu kendisi geri açar
            if (hitStopTimer <= 0f && !isDead && !PauseMenu.IsPaused) Time.timeScale = 1f;
        }

        invulnTimer -= Time.deltaTime;
        reviveMessageTimer -= realDt;
        buffMessageTimer -= realDt;
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashFadeSpeed * realDt);

        if (isDead && !PauseMenu.IsPaused)   // Menü açıkken Oba'ya dönüş sayacı durur
        {
            restartTimer -= realDt;
            bool skip = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (restartTimer <= 0f || skip)
            {
                isDead = false;          // İki kez yüklemeyi engelle
                Run.Defeat();
            }
        }
    }

    [Header("Davulun Yankısı (kut güçlendirmesi)")]
    [SerializeField] private float reviveHealthPercent = 0.4f;
    [SerializeField] private float reviveInvulnTime = 2f;
    private float reviveMessageTimer;

    // Kut sunağından "Davulun Yankısı" alındıysa, koşu başına bir kez ölüm yerine ayağa kalk
    private bool TryRevive()
    {
        if (stats == null || Run.RevivesUsed >= stats.Revives) return false;

        Run.RevivesUsed++;
        health = Mathf.CeilToInt(MaxHealth * reviveHealthPercent);
        invulnTimer = reviveInvulnTime;
        flashAlpha = 0f;
        reviveMessageTimer = 2.5f;
        if (shake != null) shake.AddTrauma(0.8f);

        Time.timeScale = 0f;      // Uzun bir donma: "bir şey oldu" hissi
        hitStopTimer = 0.35f;
        return true;
    }

    private void ShowBuffMessage(string text)
    {
        buffMessage = text;
        buffMessageTimer = 1.8f;
    }

    private void Die()
    {
        isDead = true;
        SaveSystem.Data.lastDeathCause = lastCause;
        GameEvents.RaisePlayerDied();   // Erlik'in ölüm satırı vb. dinleyenler için
        restartTimer = returnDelay;
        Time.timeScale = deathSlowMo;
        flashAlpha = 0.6f;

        // Kontrolü kapat: component.enabled = false -> Update() artık çağrılmaz
        if (motor != null) motor.enabled = false;
        // Hangi silah takılıysa (tüfek, yay, ileride mızrak...) hepsini kapat
        foreach (MonoBehaviour mb in GetComponentsInChildren<MonoBehaviour>())
            if (mb is IPlayerWeapon) mb.enabled = false;
    }

    private void OnGUI()
    {
        Texture2D tex = Texture2D.whiteTexture;
        Color old = GUI.color;

        // --- Hasar kırmızısı (tüm ekran) ---
        float lowHpPulse = 0f;
        if (!isDead && health <= MaxHealth * 0.3f)   // Can azken hafifçe nabız gibi atsın
            lowHpPulse = 0.08f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
        float a = Mathf.Max(flashAlpha, lowHpPulse);
        if (a > 0f)
        {
            GUI.color = new Color(0.8f, 0f, 0f, a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tex);
        }

        // --- Can barı (sol alt) ---
        const float w = 240f, h = 20f;
        float x = 20f, y = Screen.height - 40f;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), tex);
        float fill = (float)health / MaxHealth;
        GUI.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.3f), fill);
        GUI.DrawTexture(new Rect(x, y, w * fill, h), tex);
        // Yazı: barın sol kenarında, kesilmesin (font kutudan taşarsa da çizilsin), arkasında gölge
        GUIStyle hp = new GUIStyle(GUI.skin.label)
        {
            font = GameFonts.Heading, fontSize = 12,
            alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow,
            padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
        };
        string hpText = $"{health} / {MaxHealth}";
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(x + 9, y + 1, w, h), hpText, hp);   // Gölge
        GUI.color = Color.white;
        GUI.Label(new Rect(x + 8, y, w, h), hpText, hp);

        if (isDead)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 64, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "ÖLDÜN", style);
            GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.5f + 40, Screen.width, 30), "Oba'ya dönülüyor...  [E]", small);
            if (Run.KutEarned > 0)
                GUI.Label(new Rect(0, Screen.height * 0.5f + 75, Screen.width, 30), $"Kazanılan kut: +{Run.KutEarned}", small);
        }

        if (reviveMessageTimer > 0f && !isDead)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 34, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(0.85f, 0.75f, 0.55f);
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 50), "Davul çaldı. Kut'un seni geri çekti.", style);
        }

        if (buffMessageTimer > 0f && !isDead && !string.IsNullOrEmpty(buffMessage))
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 26, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(1f, 0.97f, 0.88f, Mathf.Clamp01(buffMessageTimer));
            GUI.Label(new Rect(0, Screen.height * 0.24f, Screen.width, 40), buffMessage, style);
        }

        GUI.color = old;
    }
}
