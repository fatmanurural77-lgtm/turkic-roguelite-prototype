using UnityEngine;

// Arena içi ışınlanma kapısı. İki portal birbirine bağlanır: birine giren oyuncu diğerinin
// önünden, o portalın baktığı yöne dönük olarak çıkar. Kaçmak, lavın üstünden geçmek,
// düşmanı arkadan yakalamak için.
//
// Kurulum: Tamu > Portal Çifti Ekle (Scene görünümünün ortasına bağlı iki portal koyar).
// Portalın pivotu ZEMİNDE olmalı; mavi oku (Z / forward) çıkış yönünü gösterir.
// Düşmanlar portal kullanmaz: oyuncunun kaçış aracı.
[RequireComponent(typeof(BoxCollider))]
public class TeleportPortal : MonoBehaviour
{
    [SerializeField] private TeleportPortal partner;
    [SerializeField] private Color color = new Color(0.55f, 0.35f, 1f);   // Gök moru
    [SerializeField] private float exitDistance = 1.6f;   // Çıkışta portalın ne kadar önüne konursun
    [SerializeField] private float cooldown = 1f;         // Hemen geri ışınlanıp gidip gelme olmasın

    public TeleportPortal Partner { get => partner; set => partner = value; }

    private static float lastTeleportTime = -10f;   // İki portal ortak kullanır (static)
    private Transform visual;
    private Light glow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { lastTeleportTime = -10f; }

    private void Reset()
    {
        // Component eklenince: ayakta duran, 1.6 x 2.6 m'lik bir giriş alanı
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.3f, 0f);
        box.size = new Vector3(1.6f, 2.6f, 0.8f);
    }

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        BuildVisual();
    }

    // Dik duran parlak bir oval (yassı silindir) + mor ışık
    private void BuildVisual()
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(disc.GetComponent<Collider>());
        disc.name = "PortalVisual";
        disc.transform.SetParent(transform, false);
        disc.transform.localPosition = new Vector3(0f, 1.3f, 0f);
        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // Silindirin ekseni öne baksın: dik bir disk
        disc.transform.localScale = new Vector3(1.6f, 0.04f, 2.5f);      // x = genişlik, z = yükseklik
        Renderer r = disc.GetComponent<Renderer>();
        r.sharedMaterial = EnemyBase.GlowMaterial(color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        visual = disc.transform;

        GameObject l = new GameObject("PortalLight");
        l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(0f, 1.3f, 0.6f);
        glow = l.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = color;
        glow.range = 6f;
        glow.intensity = 2.5f;
    }

    private void Update()
    {
        // Yavaşça "nefes alsın": canlı bir geçit gibi dursun
        float p = 1f + 0.05f * Mathf.Sin(Time.time * 3f);
        if (visual != null) visual.localScale = new Vector3(1.6f * p, 0.04f, 2.5f * p);
        if (glow != null) glow.intensity = 2.2f + 0.6f * Mathf.Sin(Time.time * 5f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (partner == null) return;
        if (Time.time - lastTeleportTime < cooldown) return;

        PlayerMotor motor = other.GetComponentInParent<PlayerMotor>();
        if (motor == null) return;
        PlayerHealth health = motor.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;

        Teleport(motor.transform);
    }

    private void Teleport(Transform player)
    {
        lastTeleportTime = Time.time;

        // Bu portala göre neredeydin (yükseklik), ona göre partnerde aynı yükseklikte çık
        float height = player.position.y - transform.position.y;
        Vector3 exit = partner.transform.position + partner.transform.forward * exitDistance + Vector3.up * height;

        // Yön: partnerin baktığı yöne bak. (Yaw gövdede; kafanın yukarı/aşağı açısı korunur)
        Vector3 f = partner.transform.forward;
        f.y = 0f;
        Quaternion facing = f.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(f) : player.rotation;

        // CharacterController açıkken transform'u elle taşımak işe yaramaz: önce kapat, taşı, aç.
        // (C++'ta fizik motorunun kendi gövdesini "teleport" ile sıfırlamak gibi.)
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.SetPositionAndRotation(exit, facing);
        if (cc != null) cc.enabled = true;

        GameAudio.Play("door_enter", 0.8f, 1.2f);
        Flash(transform);
        Flash(partner.transform);
    }

    private void Flash(Transform at)
    {
        FxPulse.Spawn(PrimitiveType.Sphere, at.position + Vector3.up * 1.3f, Quaternion.identity,
                      Vector3.one * 0.5f, Vector3.one * 3f, color, 0.3f);
    }

    // Editörde iki portal arasına çizgi: hangisinin hangisine bağlı olduğu görünsün
    private void OnDrawGizmos()
    {
        Gizmos.color = color;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 1.3f, new Vector3(1.6f, 2.6f, 0.2f));
        Gizmos.DrawRay(transform.position + Vector3.up * 0.2f, transform.forward * 1.5f);   // Çıkış yönü
        if (partner != null) Gizmos.DrawLine(transform.position + Vector3.up * 1.3f, partner.transform.position + Vector3.up * 1.3f);
    }
}
