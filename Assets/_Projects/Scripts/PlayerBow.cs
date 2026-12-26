using UnityEngine;
using UnityEngine.InputSystem;

// CameraHolder'a takılır (PlayerGun gibi: sarsıntıdan etkilenmeyen temiz nişan yönü).
// Sol tık basılı = ger, bırak = at. Ne kadar gerdiysen ok o kadar hızlı ve güçlü.
public class PlayerBow : MonoBehaviour, IPlayerWeapon
{
    [Header("Referanslar")]
    [SerializeField] private Arrow arrowPrefab;

    [Header("Germe")]
    [SerializeField] private float drawTime = 0.6f;          // Tam gerilime kaç saniyede ulaşır
    [SerializeField] private float nockTime = 0.25f;         // Atıştan sonra yeni ok takma süresi
    [SerializeField] private float drawMoveSpeed = 0.6f;     // Gerilirken hareket hızı çarpanı

    [Header("Ok")]
    [SerializeField] private float minSpeed = 20f;           // m/s — hafif gerilimde
    [SerializeField] private float maxSpeed = 60f;           // m/s — tam gerilimde
    [SerializeField] private int minDamage = 1;
    [SerializeField] private int maxDamage = 4;
    [SerializeField] private int perfectBonusDamage = 1;     // Tam gerilimde bırakma ödülü
    [SerializeField] private int perfectPierce = 1;          // Tam gerilmiş ok bir düşmanı delip arkasındakine de gider

    [Header("Çoklu Ok (buff)")]
    [SerializeField] private float extraArrowSpread = 3f;    // Ek oklar arası açı (derece)

    [Header("His")]
    [SerializeField] private float maxShotTrauma = 0.15f;
    [SerializeField] private float maxRecoil = 0.6f;         // derece
    [SerializeField] private float hitMarkerTime = 0.12f;

    private CameraShake shake;
    private PlayerLook look;
    private PlayerMotor motor;
    private PlayerStats stats;

    private CharacterController body;
    private float EffectiveDrawTime => drawTime * (stats != null ? stats.DrawTimeMultiplier : 1f) * AmbushFactor;
    private float AmbushFactor
    {
        get
        {
            if (stats == null || body == null || !stats.Has(BuffDefinition.StatType.Pusu)) return 1f;
            Vector3 v = body.velocity;
            v.y = 0f;
            return v.magnitude < 0.4f ? Mathf.Pow(0.65f, stats.Extra(BuffDefinition.StatType.Pusu)) : 1f;
        }
    }
    private PlayerCameraFX cameraFx;
    private BowViewModel viewModel;

    private bool isDrawing;
    private float drawTimer;
    private float nockTimer;
    private float hitMarkerTimer;
    private float instantDrawTimer;   // Rüzgâr Oku: bu süre içinde germeye başlarsan anında tam gerilir
    private float headshotTimer;      // "KAFA!" yazısı

    public Arrow ArrowPrefab => arrowPrefab;   // Börü Sürüsü sekme oklarını aynı prefab'tan üretir

    // Rüzgâr Oku buff'ı dash'ten sonra çağırır
    public void GrantInstantDraw(float window)
    {
        instantDrawTimer = window;
        if (isDrawing) drawTimer = EffectiveDrawTime;   // Zaten geriyorsan hemen tamamla
    }

    public float Draw01 => isDrawing ? drawTimer / EffectiveDrawTime : 0f;

    private void Awake()
    {
        shake     = GetComponentInChildren<CameraShake>();
        cameraFx  = GetComponentInChildren<PlayerCameraFX>();
        viewModel = GetComponentInChildren<BowViewModel>();
        look      = GetComponentInParent<PlayerLook>();
        motor     = GetComponentInParent<PlayerMotor>();
        stats     = GetComponentInParent<PlayerStats>();
        body      = GetComponentInParent<CharacterController>();
    }

    private void OnEnable()  { GameEvents.ArrowHit += OnArrowHit; }

    private void OnArrowHit(ArrowHitInfo info)
    {
        if (info.IsHeadshot) headshotTimer = 0.5f;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;   // Menü açıkken girdi okuma
        float dt = Time.deltaTime;
        headshotTimer -= dt;
        nockTimer -= dt;
        hitMarkerTimer -= dt;
        instantDrawTimer -= dt;

        Mouse mouse = Mouse.current;
        bool held = mouse != null && mouse.leftButton.isPressed;

        // Germeye başla: tuş basılı ve yeni ok takılmışsa
        if (!isDrawing && held && nockTimer <= 0f)
        {
            isDrawing = true;
            drawTimer = 0f;
            if (instantDrawTimer > 0f)          // Rüzgâr Oku hazır: anında tam gerilim
            {
                drawTimer = EffectiveDrawTime;
                instantDrawTimer = 0f;
            }
        }

        if (isDrawing)
        {
            drawTimer = Mathf.Min(drawTimer + dt, EffectiveDrawTime);
            if (stats != null && body != null && !body.isGrounded && stats.Has(BuffDefinition.StatType.KanatliOk)) drawTimer = EffectiveDrawTime;
            if (!held) Release();   // Tuş bırakıldı -> ok gitsin
        }

        // Diğer sistemlere "istek" gönder (tek yazıcı kuralı: onlar kendi değerlerine yazar)
        if (motor != null)    motor.SpeedMultiplier = isDrawing ? drawMoveSpeed : 1f;
        if (cameraFx != null) cameraFx.SetAimZoom(Draw01);
        if (viewModel != null) viewModel.SetDraw(Draw01, nockTimer <= 0f);
    }

    private void Release()
    {
        float d = drawTimer / EffectiveDrawTime;
        bool perfect = d >= 1f;

        float speed = Mathf.Lerp(minSpeed, maxSpeed, d);
        int bonus = stats != null ? stats.BonusArrowDamage : 0;
        int damage = Mathf.RoundToInt(Mathf.Lerp(minDamage, maxDamage, d)) + (perfect ? perfectBonusDamage : 0) + bonus;
        int pierce = (stats != null ? stats.Pierce : 0) + (perfect ? perfectPierce : 0);

        if (arrowPrefab != null)
        {
            // Ek oklar sadece tam gerilimde: 0, +1, -1, +2, -2 ... şeklinde yelpaze
            int extra = perfect && stats != null ? stats.ExtraArrows : 0;
            for (int i = 0; i <= extra; i++)
            {
                int side = (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);   // 0, 1, -1, 2, -2...
                Quaternion spread = Quaternion.AngleAxis(side * extraArrowSpread, transform.up);
                Vector3 dir = spread * transform.forward;

                Arrow arrow = Instantiate(arrowPrefab, transform.position, Quaternion.LookRotation(dir));
                // Lambda: C++'taki [this]() { hitMarkerTimer = hitMarkerTime; } ile aynı
                arrow.Launch(dir * speed, damage, pierce, () => hitMarkerTimer = hitMarkerTime, perfect);
            }
        }
        else
        {
            Debug.LogWarning("PlayerBow: Arrow Prefab atanmamış!", this);
        }

        if (shake != null) shake.AddTrauma(maxShotTrauma * d);
        if (look != null) look.AddRecoil(maxRecoil * d, 0f);
        if (viewModel != null) viewModel.OnRelease();
        GameAudio.Play("bow_release", 0.5f + 0.5f * d);          // Okun havayı yarması (gerdikçe güçlü)

        isDrawing = false;
        drawTimer = 0f;
        nockTimer = nockTime;
    }

    // Silah kapatılırsa (ölüm, silah değiştirme) başkalarına gönderdiğimiz istekleri geri al
    private void OnDisable()
    {
        GameEvents.ArrowHit -= OnArrowHit;
        isDrawing = false;
        if (motor != null) motor.SpeedMultiplier = 1f;
        if (cameraFx != null) cameraFx.SetAimZoom(0f);
    }

    // Nişangah: gerdikçe daralır, tam gerilimde altın rengi, isabette kırmızı
    private void OnGUI()
    {
        float d = Draw01;
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        float gap = Mathf.Lerp(12f, 3f, d);
        const float len = 7f, w = 2f;

        Color old = GUI.color;
        if (headshotTimer > 0f)   GUI.color = new Color(1f, 0.85f, 0.2f);   // Kafa: altın isabet
        else if (hitMarkerTimer > 0f)  GUI.color = Color.red;
        else if (d >= 1f)         GUI.color = new Color(1f, 0.8f, 0.2f);
        else if (instantDrawTimer > 0f) GUI.color = new Color(0.5f, 0.9f, 1f);   // Rüzgâr Oku hazır
        else                      GUI.color = Color.white;

        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(cx - w / 2, cy - gap - len, w, len), tex);
        GUI.DrawTexture(new Rect(cx - w / 2, cy + gap,       w, len), tex);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - w / 2, len, w), tex);
        GUI.DrawTexture(new Rect(cx + gap,       cy - w / 2, len, w), tex);
        GUI.color = old;

        if (headshotTimer > 0f)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(cx - 60, cy + 22, 120, 26), "KAFA!", style);
        }
    }
}
