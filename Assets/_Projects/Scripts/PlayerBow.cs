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

    [Header("His")]
    [SerializeField] private float maxShotTrauma = 0.15f;
    [SerializeField] private float maxRecoil = 0.6f;         // derece
    [SerializeField] private float hitMarkerTime = 0.12f;

    private CameraShake shake;
    private PlayerLook look;
    private PlayerMotor motor;
    private PlayerCameraFX cameraFx;
    private BowViewModel viewModel;

    private bool isDrawing;
    private float drawTimer;
    private float nockTimer;
    private float hitMarkerTimer;

    public float Draw01 => isDrawing ? drawTimer / drawTime : 0f;

    private void Awake()
    {
        shake     = GetComponentInChildren<CameraShake>();
        cameraFx  = GetComponentInChildren<PlayerCameraFX>();
        viewModel = GetComponentInChildren<BowViewModel>();
        look      = GetComponentInParent<PlayerLook>();
        motor     = GetComponentInParent<PlayerMotor>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        nockTimer -= dt;
        hitMarkerTimer -= dt;

        Mouse mouse = Mouse.current;
        bool held = mouse != null && mouse.leftButton.isPressed;

        // Germeye başla: tuş basılı ve yeni ok takılmışsa
        if (!isDrawing && held && nockTimer <= 0f)
        {
            isDrawing = true;
            drawTimer = 0f;
        }

        if (isDrawing)
        {
            drawTimer = Mathf.Min(drawTimer + dt, drawTime);
            if (!held) Release();   // Tuş bırakıldı -> ok gitsin
        }

        // Diğer sistemlere "istek" gönder (tek yazıcı kuralı: onlar kendi değerlerine yazar)
        if (motor != null)    motor.SpeedMultiplier = isDrawing ? drawMoveSpeed : 1f;
        if (cameraFx != null) cameraFx.SetAimZoom(Draw01);
        if (viewModel != null) viewModel.SetDraw(Draw01, nockTimer <= 0f);
    }

    private void Release()
    {
        float d = drawTimer / drawTime;
        bool perfect = d >= 1f;

        float speed = Mathf.Lerp(minSpeed, maxSpeed, d);
        int damage = Mathf.RoundToInt(Mathf.Lerp(minDamage, maxDamage, d)) + (perfect ? perfectBonusDamage : 0);

        if (arrowPrefab != null)
        {
            Arrow arrow = Instantiate(arrowPrefab, transform.position, transform.rotation);
            // Lambda: C++'taki [this]() { hitMarkerTimer = hitMarkerTime; } ile aynı
            arrow.Launch(transform.forward * speed, damage, () => hitMarkerTimer = hitMarkerTime);
        }
        else
        {
            Debug.LogWarning("PlayerBow: Arrow Prefab atanmamış!", this);
        }

        if (shake != null) shake.AddTrauma(maxShotTrauma * d);
        if (look != null) look.AddRecoil(maxRecoil * d, 0f);
        if (viewModel != null) viewModel.OnRelease();

        isDrawing = false;
        drawTimer = 0f;
        nockTimer = nockTime;
    }

    // Silah kapatılırsa (ölüm, silah değiştirme) başkalarına gönderdiğimiz istekleri geri al
    private void OnDisable()
    {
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
        if (hitMarkerTimer > 0f)  GUI.color = Color.red;
        else if (d >= 1f)         GUI.color = new Color(1f, 0.8f, 0.2f);
        else                      GUI.color = Color.white;

        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(cx - w / 2, cy - gap - len, w, len), tex);
        GUI.DrawTexture(new Rect(cx - w / 2, cy + gap,       w, len), tex);
        GUI.DrawTexture(new Rect(cx - gap - len, cy - w / 2, len, w), tex);
        GUI.DrawTexture(new Rect(cx + gap,       cy - w / 2, len, w), tex);
        GUI.color = old;
    }
}
