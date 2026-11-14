using UnityEngine;

// Ekranda görünen silah modeline (greybox küp) takılır. Sadece görsel:
// atışta geri tepme (kickback) ve namlu alevi (muzzle flash).
public class GunViewModel : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private GameObject muzzleFlash;    // Namlu ucundaki ışık + küre (child)

    [Header("Geri Tepme (Kickback)")]
    [SerializeField] private float kickBack = 0.06f;    // Atışta silah ne kadar geriye kaçsın (m)
    [SerializeField] private float kickUp = 4f;         // Namlu ne kadar yukarı kalksın (derece)
    [SerializeField] private float returnSharpness = 14f;

    [Header("Namlu Alevi")]
    [SerializeField] private float flashTime = 0.04f;   // ~2-3 frame

    private Vector3 restPos;
    private Quaternion restRot;
    private float kickOffset;   // 0 = dinlenme, 1 = tam tepme
    private float flashTimer;

    private void Awake()
    {
        // Inspector'da boş bırakıldıysa, "MuzzleFlash" adlı child'ı kendimiz bul
        if (muzzleFlash == null)
        {
            Transform t = transform.Find("MuzzleFlash");
            if (t != null) muzzleFlash = t.gameObject;
            else Debug.LogWarning("GunViewModel: 'MuzzleFlash' adlı child bulunamadı.", this);
        }

        restPos = transform.localPosition;
        restRot = transform.localRotation;
        if (muzzleFlash != null) muzzleFlash.SetActive(false);
    }

    // PlayerGun her atışta bunu çağırır
    public void OnFire()
    {
        kickOffset = 1f;
        flashTimer = flashTime;
        if (muzzleFlash != null)
        {
            muzzleFlash.SetActive(true);
            // Her atışta alevi biraz farklı döndür: aynı görüntü tekrar etmesin
            muzzleFlash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;

        kickOffset = Mathf.Lerp(kickOffset, 0f, 1f - Mathf.Exp(-returnSharpness * dt));
        transform.localPosition = restPos + Vector3.back * (kickBack * kickOffset);
        transform.localRotation = restRot * Quaternion.Euler(-kickUp * kickOffset, 0f, 0f);

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (flashTimer <= 0f && muzzleFlash != null) muzzleFlash.SetActive(false);
        }
    }
}
