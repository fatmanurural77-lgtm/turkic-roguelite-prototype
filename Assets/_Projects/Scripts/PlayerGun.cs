using UnityEngine;
using UnityEngine.InputSystem;

// CameraHolder'a takılır. Hitscan (anında isabet eden) silah.
// Neden CameraHolder? Çünkü o "temiz" nişan yönüdür: ekran sarsıntısı
// Main Camera'yı döndürür ama CameraHolder'ı etkilemez, yani sarsıntı nişanı bozmaz.
public class PlayerGun : MonoBehaviour, IPlayerWeapon
{
    [Header("Silah")]
    [SerializeField] private float fireRate = 8f;       // Saniyede atış
    [SerializeField] private int damage = 1;
    [SerializeField] private float range = 100f;        // metre

    [Header("His")]
    [SerializeField] private float shotTrauma = 0.12f;  // Her atışta ekran sarsıntısı
    [SerializeField] private float impactSize = 0.15f;  // İsabet noktasındaki küre boyutu
    [SerializeField] private float impactLifetime = 0.1f;
    [SerializeField] private float hitMarkerTime = 0.1f;// Vurunca nişangah kaç saniye kırmızı kalsın

    [Header("Recoil (Tepme)")]
    [SerializeField] private float recoilUp = 1.2f;     // Her atışta nişan kaç derece yukarı kalksın
    [SerializeField] private float recoilSide = 0.4f;   // Rastgele sağa/sola sapma (± derece)

    private CameraShake shake;
    private PlayerLook look;
    private GunViewModel viewModel;
    private float cooldown;
    private float hitMarkerTimer;

    private void Awake()
    {
        // Hiyerarşide aşağı doğru ara: CameraHolder -> Main Camera -> CameraShake
        shake = GetComponentInChildren<CameraShake>();
        look = GetComponentInParent<PlayerLook>();          // Yukarı: CameraHolder -> Player
        viewModel = GetComponentInChildren<GunViewModel>(); // Aşağı: -> Main Camera -> GunModel
    }

    private void Update()
    {
        cooldown -= Time.deltaTime;
        hitMarkerTimer -= Time.deltaTime;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // Basılı tuttukça ateş et (otomatik silah)
        if (mouse.leftButton.isPressed && cooldown <= 0f)
        {
            Fire();
            cooldown = 1f / fireRate;
        }
    }

    private void Fire()
    {
        if (shake != null) shake.AddTrauma(shotTrauma);
        if (viewModel != null) viewModel.OnFire();

        // Önce ışını gönder, SONRA tepme uygula: ilk mermi her zaman tam nişangaha gider
        Ray ray = new Ray(transform.position, transform.forward);

        // Işını gönder. Bir şeye çarptıysa bilgiler 'hit' içine yazılır (out parametresi).
        if (Physics.Raycast(ray, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
        {
            SpawnImpact(hit.point);

            // Çarptığımız şey hasar alabilen bir şey mi? (Target, Enemy, ileride varil...)
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeHit(damage, hit.point, ray.direction);
                hitMarkerTimer = hitMarkerTime;
            }
        }

        if (look != null) look.AddRecoil(recoilUp, Random.Range(-recoilSide, recoilSide));
    }

    private void SpawnImpact(Vector3 point)
    {
        // Greybox isabet efekti: küçük bir küre, kısa süre sonra yok olur
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());   // Mermilerimiz kendi efektine çarpmasın
        go.transform.position = point;
        go.transform.localScale = Vector3.one * impactSize;
        Destroy(go, impactLifetime);             // Zamanlı delete
    }

    // Nişangah: ekranın ortasına 4 küçük çizgi
    private void OnGUI()
    {
        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;
        const float len = 7f, gap = 4f, w = 2f;

        Color old = GUI.color;
        GUI.color = hitMarkerTimer > 0f ? Color.red : Color.white;
        Texture2D tex = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(cx - w / 2, cy - gap - len, w, len), tex); // üst
        GUI.DrawTexture(new Rect(cx - w / 2, cy + gap,       w, len), tex); // alt
        GUI.DrawTexture(new Rect(cx - gap - len, cy - w / 2, len, w), tex); // sol
        GUI.DrawTexture(new Rect(cx + gap,       cy - w / 2, len, w), tex); // sağ
        GUI.color = old;
    }
}
