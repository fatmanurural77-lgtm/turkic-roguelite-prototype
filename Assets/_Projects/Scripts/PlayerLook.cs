using UnityEngine;
using UnityEngine.InputSystem;   // C++'taki #include gibi; yeni Input System'in sınıfları

public class PlayerLook : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Transform cameraHolder;

    [Header("Ayarlar")]
    [SerializeField] private float sensitivity = 0.1f;
    [SerializeField] private float maxPitch = 89f;

    private float pitch;  // Şu anki yukarı/aşağı açı (derece)

    private void Start()
    {
        // İmleci ekranın ortasına kilitle ve gizle
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (Mouse.current == null) return;  // Mouse yoksa (nullptr kontrolü gibi)

        Vector2 delta = Mouse.current.delta.ReadValue() * sensitivity;

        // YAW: Tüm gövdeyi Y ekseni etrafında döndür
        transform.Rotate(0f, delta.x, 0f);

        // PITCH: Sadece kafayı döndür, ve sınırla
        pitch -= delta.y;
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }
}