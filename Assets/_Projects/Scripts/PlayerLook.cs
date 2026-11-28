using UnityEngine;
using UnityEngine.InputSystem;   // C++'taki #include gibi; yeni Input System'in sınıfları

public class PlayerLook : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private Transform cameraHolder;

    [Header("Ayarlar")]
    [SerializeField] private float sensitivity = 0.1f;
    [SerializeField] private float maxPitch = 89f;

    [Header("Recoil (Tepme)")]
    [SerializeField] private float recoilRecover = 10f;  // Nişanın eski yerine dönme hızı

    private float pitch;        // Oyuncunun mouse ile verdiği yukarı/aşağı açı (derece)
    private float recoilPitch;  // Tepmenin geçici eklentisi (negatif = yukarı)
    private float recoilYaw;    // Tepmenin geçici sağ/sol eklentisi

    // Silah her atışta bunu çağırır: "nişanı şu kadar yukarı ve yana it"
    public void AddRecoil(float up, float side)
    {
        recoilPitch -= up;   // Unity'de X ekseninde negatif = yukarı
        recoilYaw += side;
    }

    // Duraklatma menüsü okur/yazar; kalıcı olarak PlayerPrefs'te saklanır
    public const string SensitivityKey = "MouseSensitivity";
    public float Sensitivity
    {
        get => sensitivity;
        set => sensitivity = value;
    }

    private void Start()
    {
        // Kayıtlı hassasiyet varsa onu kullan (oyunu kapatıp açsan da hatırlanır)
        sensitivity = PlayerPrefs.GetFloat(SensitivityKey, sensitivity);

        // İmleci ekranın ortasına kilitle ve gizle
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;   // Menü açıkken girdi okuma
        if (Mouse.current == null) return;  // Mouse yoksa (nullptr kontrolü gibi)

        Vector2 delta = Mouse.current.delta.ReadValue() * sensitivity;

        // YAW: Tüm gövdeyi Y ekseni etrafında döndür
        transform.Rotate(0f, delta.x, 0f);

        // PITCH: Sadece kafayı döndür, ve sınırla
        pitch -= delta.y;
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

        // RECOIL: Tepme ani gelir, yumuşakça söner (FPS'ten bağımsız)
        float k = 1f - Mathf.Exp(-recoilRecover * Time.deltaTime);
        recoilPitch = Mathf.Lerp(recoilPitch, 0f, k);
        recoilYaw = Mathf.Lerp(recoilYaw, 0f, k);

        float finalPitch = Mathf.Clamp(pitch + recoilPitch, -maxPitch, maxPitch);
        cameraHolder.localRotation = Quaternion.Euler(finalPitch, recoilYaw, 0f);
    }
}
