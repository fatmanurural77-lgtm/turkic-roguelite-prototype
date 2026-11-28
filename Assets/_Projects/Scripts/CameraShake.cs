using UnityEngine;
using UnityEngine.InputSystem;

// Main Camera'ya takılır. "Trauma" (sarsıntı enerjisi) tabanlı ekran sallama.
// Sadece kameranın localRotation'ına yazar (FOV ve pozisyon PlayerCameraFX'te).
public class CameraShake : MonoBehaviour
{
    [Header("Sarsıntı")]
    [SerializeField] private float maxPitchYaw = 4f;   // derece — yukarı/aşağı ve sağa/sola maksimum sapma
    [SerializeField] private float maxRoll = 3f;       // derece — kameranın yana yatması
    [SerializeField] private float frequency = 22f;    // Ne kadar "titrek" (yüksek = sert, düşük = sallantılı)
    [SerializeField] private float traumaDecay = 1.5f; // Saniyede ne kadar trauma söner

    [Header("Debug")]
    [SerializeField] private bool testKey = true;      // T tuşu = deneme sarsıntısı

    private float trauma;   // 0..1
    private float seed;

    // Diğer sistemler sadece bunu çağırır: "şu kadar sarsıntı ekle"
    public void AddTrauma(float amount)
    {
        trauma = Mathf.Clamp01(trauma + amount);
    }

    private void Awake()
    {
        seed = Random.value * 100f;
    }

    private void LateUpdate()
    {
        if (testKey && Application.isEditor && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
            AddTrauma(0.5f);

        // Kare alınca: küçük trauma -> çok hafif, büyük trauma -> sert. Daha doğal hissettirir.
        float shake = trauma * trauma;
        float t = Time.time * frequency;

        // Perlin noise: rastgele ama "akıcı" değer (0..1) -> (-1..1)'e çevir
        float pitch = maxPitchYaw * shake * (Mathf.PerlinNoise(seed,      t) * 2f - 1f);
        float yaw   = maxPitchYaw * shake * (Mathf.PerlinNoise(seed + 1f, t) * 2f - 1f);
        float roll  = maxRoll     * shake * (Mathf.PerlinNoise(seed + 2f, t) * 2f - 1f);

        transform.localRotation = Quaternion.Euler(pitch, yaw, roll);

        trauma = Mathf.Max(0f, trauma - traumaDecay * Time.deltaTime);
    }
}
