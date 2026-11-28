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

    public void TakeDamage(int damage, Vector3 sourcePosition)
    {
        if (isDead || invulnTimer > 0f) return;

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

        if (health <= 0)
        {
            Die();
        }
        else
        {
            // Hit stop: oyunu bir an dondur, darbe "ağır" hissettirsin
            Time.timeScale = 0f;
            hitStopTimer = hitStopTime;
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

    private void Die()
    {
        isDead = true;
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
        const float w = 220f, h = 18f;
        float x = 20f, y = Screen.height - 40f;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), tex);
        float fill = (float)health / MaxHealth;
        GUI.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.3f), fill);
        GUI.DrawTexture(new Rect(x, y, w * fill, h), tex);
        GUI.color = Color.white;
        GUI.Label(new Rect(x + 6, y, w, h), $"{health} / {MaxHealth}");

        if (isDead)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "ÖLDÜN", style);
            GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.5f + 40, Screen.width, 30), "Oba'ya dönülüyor...  [E]", small);
        }

        GUI.color = old;
    }
}
