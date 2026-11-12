using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [Header("Hareket")]
    [SerializeField] private float moveSpeed = 5.5f;
    [SerializeField] private float acceleration = 70f;    // m/s² — hızlanma
    [SerializeField] private float deceleration = 140f;   // m/s² — durma

    [Header("Hızlı Koşma (Sprint)")]
    [SerializeField] private float sprintSpeed = 8.5f;    // Shift basılı + ileri giderken

    [Header("Yerçekimi")]
    [SerializeField] private float gravity = -25f;

    [Header("Zıplama")]
    [SerializeField] private float jumpHeight = 1.5f;      // metre
    [SerializeField] private float coyoteTime = 0.1f;      // saniye
    [SerializeField] private float jumpBufferTime = 0.12f; // saniye

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 24f;        // m/s
    [SerializeField] private float dashDuration = 0.15f;   // saniye  (mesafe = hız × süre ≈ 3.6 m)
    [SerializeField] private float dashCooldown = 0.7f;    // saniye

    [Header("Debug")]
    [SerializeField] private bool showDebug = true;

    private CharacterController controller;
    private float verticalVelocity;
    private Vector3 horizontalVelocity;
    private float currentSpeed;      // Sadece büyüklük (skaler)
    private Vector3 lastMoveDir;     // Son hareket yönü

    private float coyoteTimer;
    private float jumpBufferTimer;

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDirection;

    // Dışarıdan sadece okunabilir (C++'taki const getter gibi). İleride kamera efektleri bunu kullanacak.
    public bool IsDashing => isDashing;
    public bool IsSprinting => isSprinting;

    private bool isSprinting;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Keyboard kb = Keyboard.current;

        // --- YATAY HAREKET ---
        Vector2 input = ReadMoveInput();
        Vector3 moveDir = transform.right * input.x + transform.forward * input.y;
        bool hasInput = moveDir.sqrMagnitude > 0.01f;

        // --- SPRINT: Shift basılı VE ileri gidiyorsan (geri/yana sprint yok) ---
        bool shiftHeld = kb != null && kb.leftShiftKey.isPressed;
        isSprinting = shiftHeld && input.y > 0.1f;
        float targetSpeed = isSprinting ? sprintSpeed : moveSpeed;

        if (hasInput)
        {
            lastMoveDir = moveDir.normalized;   // Yön: anında
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed * moveDir.magnitude, acceleration * dt);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * dt);
        }
        horizontalVelocity = lastMoveDir * currentSpeed;

        // --- ZIPLAMA ZAMANLAYICILARI ---
        if (controller.isGrounded)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= dt;

        bool jumpPressed = kb != null && kb.spaceKey.wasPressedThisFrame;
        if (jumpPressed)
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= dt;

        // --- DASH BAŞLAT ---
        dashCooldownTimer -= dt;
        bool dashPressed = kb != null && kb.leftShiftKey.wasPressedThisFrame;
        if (dashPressed && !isDashing && dashCooldownTimer <= 0f)
        {
            // Tuşa basılıyorsa o yöne, basılmıyorsa baktığın yöne atıl
            dashDirection = hasInput ? moveDir.normalized : transform.forward;
            isDashing = true;
            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
        }

        if (isDashing)
        {
            // --- DASH SÜRÜYOR: normal hareketi ve yerçekimini ez ---
            horizontalVelocity = dashDirection * dashSpeed;
            verticalVelocity = 0f;            // Havada dümdüz git, düşme
            dashTimer -= dt;

            if (dashTimer <= 0f)
            {
                isDashing = false;
                // Dash bitince sıfırdan değil, koşu hızından devam et.
                // Shift hâlâ basılıysa doğrudan sprint hızına geç (dash -> sprint akışı)
                lastMoveDir = dashDirection;
                currentSpeed = isSprinting ? sprintSpeed : moveSpeed;
            }
        }
        else
        {
            // --- YERÇEKİMİ ---
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            // --- ZIPLAMA ---
            if (coyoteTimer > 0f && jumpBufferTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);  // v = √(2gh)
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
            }

            verticalVelocity += gravity * dt;
        }

        // --- UYGULA ---
        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        controller.Move(velocity * dt);
    }

    private Vector2 ReadMoveInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;

        return Vector2.ClampMagnitude(input, 1f);
    }

    // Debug: Ekrana anlık durum yazdır (Dear ImGui mantığı)
    private void OnGUI()
    {
        if (!showDebug) return;
        GUI.Label(new Rect(10, 10, 300, 25), $"Hız: {horizontalVelocity.magnitude:F2} m/s");
        GUI.Label(new Rect(10, 30, 300, 25), $"Yerde: {controller.isGrounded}  |  Y hızı: {verticalVelocity:F2}");
        string dashState = isDashing ? "DASH!" : (dashCooldownTimer > 0f ? $"bekle {dashCooldownTimer:F2}s" : "hazır");
        GUI.Label(new Rect(10, 50, 300, 25), $"Dash: {dashState}");
        GUI.Label(new Rect(10, 70, 300, 25), $"Sprint: {(isSprinting ? "EVET" : "hayır")}");
    }
}
