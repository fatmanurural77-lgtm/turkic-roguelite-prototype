using UnityEngine;

// Main Camera'ya takılır. Görsel efektlerden sorumlu:
// FOV, head bob, iniş çökmesi (landing dip). Sarsıntıyı CameraShake'e "sipariş eder".
[RequireComponent(typeof(Camera))]
public class PlayerCameraFX : MonoBehaviour
{
    [Header("Referanslar (boş bırakılırsa otomatik bulunur)")]
    [SerializeField] private PlayerMotor motor;
    [SerializeField] private CharacterController controller;
    [SerializeField] private CameraShake shake;

    [Header("FOV")]
    [SerializeField] private float baseFov = 80f;          // Dururken
    [SerializeField] private float runFovBonus = 4f;       // Tam hızda koşarken eklenen
    [SerializeField] private float dashFovBonus = 14f;     // Dash sırasında eklenen
    [SerializeField] private float sprintFovBonus = 6f;    // Sprint sırasında ekstra
    [SerializeField] private float fovKickSharpness = 25f; // Genişlerken: hızlı
    [SerializeField] private float fovReturnSharpness = 6f;// Geri dönerken: yavaş
    [SerializeField] private float fullSpeed = 5.5f;       // "Tam hız" sayılan değer (moveSpeed ile aynı olsun)

    [Header("Head Bob")]
    [SerializeField] private float bobFrequency = 1.2f;    // Metre başına radyan (adım sıklığı)
    [SerializeField] private float bobAmplitudeY = 0.05f;  // Yukarı-aşağı (metre)
    [SerializeField] private float bobAmplitudeX = 0.03f;  // Sağa-sola (metre)
    [SerializeField] private float bobSharpness = 10f;     // Durunca merkeze dönüş hızı

    [Header("Nişan Zoom'u (yay germe)")]
    [SerializeField] private float aimFovReduction = 12f;  // Tam gerilimde FOV bu kadar daralır

    private float aimZoom01;   // 0 = normal, 1 = tam zoom

    // Silah her frame çağırır: "şu kadar zoom istiyorum". FOV'a yine sadece bu script yazar.
    public void SetAimZoom(float amount01)
    {
        aimZoom01 = Mathf.Clamp01(amount01);
    }

    [Header("İniş (Landing)")]
    [SerializeField] private float minLandSpeed = 4f;      // Bu hızın altındaki inişler yok sayılır (m/s)
    [SerializeField] private float dipPerSpeed = 0.012f;   // Düşüş hızı başına kamera çökmesi (m)
    [SerializeField] private float maxDip = 0.3f;          // En fazla bu kadar çöker (m)
    [SerializeField] private float dipRecover = 9f;        // Geri kalkma hızı
    [SerializeField] private float shakeStartSpeed = 11f;  // Bu hızdan sonra ekran sallanmaya başlar
    [SerializeField] private float shakeFullSpeed = 25f;   // Bu hızda maksimum sarsıntı
    [SerializeField] private float maxLandTrauma = 0.7f;

    [Header("Dash")]
    [SerializeField] private float dashTrauma = 0.3f;      // Dash başlarken küçük sarsıntı

    private Camera cam;
    private float bobPhase;
    private Vector3 bobOffset;

    private float landOffset;      // Şu anki çökme (negatif = aşağı)
    private bool wasGrounded;
    private bool wasDashing;
    private float lastVelY;        // Önceki frame'in dikey hızı (inişte "ne kadar sert düştüm?")

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (motor == null) motor = GetComponentInParent<PlayerMotor>();
        if (controller == null) controller = GetComponentInParent<CharacterController>();
        if (shake == null) shake = GetComponent<CameraShake>();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        Vector3 v = controller.velocity;
        float speed = new Vector2(v.x, v.z).magnitude;
        float speed01 = Mathf.Clamp01(speed / fullSpeed);
        bool grounded = controller.isGrounded;
        bool dashing = motor != null && motor.IsDashing;
        bool sprinting = motor != null && motor.IsSprinting && speed > 0.1f;

        // ---------- OLAYLAR (event tespiti: önceki frame ile karşılaştır) ----------
        // Yere iniş: önceki frame havadaydık, şimdi yerdeyiz
        if (grounded && !wasGrounded)
        {
            float impact = -lastVelY;   // Düşüş hızı (pozitif sayı)
            if (impact > minLandSpeed)
            {
                landOffset = -Mathf.Min(impact * dipPerSpeed, maxDip);
                float t = Mathf.InverseLerp(shakeStartSpeed, shakeFullSpeed, impact);
                if (shake != null && t > 0f) shake.AddTrauma(t * maxLandTrauma);
            }
        }
        // Dash başlangıcı
        if (dashing && !wasDashing && shake != null)
            shake.AddTrauma(dashTrauma);

        wasGrounded = grounded;
        wasDashing = dashing;
        lastVelY = v.y;

        // ---------- FOV ----------
        float targetFov = baseFov - aimFovReduction * aimZoom01
                        + runFovBonus * speed01 + (dashing ? dashFovBonus : 0f)
                        + (sprinting ? sprintFovBonus : 0f);
        float sharp = targetFov > cam.fieldOfView ? fovKickSharpness : fovReturnSharpness;
        cam.fieldOfView = Damp(cam.fieldOfView, targetFov, sharp, dt);

        // ---------- HEAD BOB ----------
        Vector3 targetOffset = Vector3.zero;
        if (grounded && !dashing && speed > 0.1f)
        {
            bobPhase += speed * bobFrequency * dt;
            float x = Mathf.Cos(bobPhase) * bobAmplitudeX;
            float y = Mathf.Sin(bobPhase * 2f) * bobAmplitudeY;
            targetOffset = new Vector3(x, y, 0f) * speed01;
        }
        bobOffset = Vector3.Lerp(bobOffset, targetOffset, 1f - Mathf.Exp(-bobSharpness * dt));

        // ---------- İNİŞ ÇÖKMESİ: yavaşça geri kalk ----------
        landOffset = Damp(landOffset, 0f, dipRecover, dt);

        transform.localPosition = bobOffset + Vector3.up * landOffset;
    }

    // FPS'ten bağımsız yumuşatma (exponential decay)
    private static float Damp(float current, float target, float sharpness, float dt)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
    }
}
