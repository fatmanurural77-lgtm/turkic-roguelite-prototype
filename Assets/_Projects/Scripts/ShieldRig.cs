using UnityEngine;

// Demir Körmös'ün 3D kalkanı: sol ön kolun üstünde, yüzü önüne dönük durur.
// Engelleme kodu modelin önündeki görünmez kutuyu kullanır; bu sadece GÖRÜNTÜ.
// Kalkan düşürülünce (Release) koldan ayrılır, fizikle yere düşer, biraz sonra kaybolur.
// Kurulumu elle yapma: Tamu > Model Kur > Demir Körmös.
public class ShieldRig : MonoBehaviour
{
    [SerializeField] private Transform shield;          // +Z = kalkanın yüzü, +Y = yukarı
    [Tooltip("Kalkan ön kolun ne kadar önünde (m)")]
    [SerializeField] private float outward = 0.12f;
    [Tooltip("Kalkan ters duruyorsa işaretle (arkası dışarı bakıyorsa)")]
    [SerializeField] private bool flip;

    private Transform forearm, hand;

    private void Awake()
    {
        Animator a = GetComponent<Animator>();
        if (a != null && a.isHuman)
        {
            forearm = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            hand = a.GetBoneTransform(HumanBodyBones.LeftHand);
        }
    }

    private void LateUpdate()
    {
        if (shield == null || forearm == null || hand == null) return;
        Vector3 fwd = transform.forward;                         // Karakterin baktığı yön
        Vector3 mid = (forearm.position + hand.position) * 0.5f; // Ön kolun ortası
        shield.SetPositionAndRotation(mid + fwd * outward, Quaternion.LookRotation(flip ? -fwd : fwd, Vector3.up));
    }

    // Kalkanı bırak: koldan kopar, savrulur. Görüntü yoksa false döner (eski küp kalkan kullanılır).
    public bool Release(Vector3 direction)
    {
        if (shield == null) return false;
        Transform s = shield;
        shield = null;

        s.SetParent(null, true);
        Renderer r = s.GetComponentInChildren<Renderer>();
        BoxCollider box = s.gameObject.AddComponent<BoxCollider>();
        if (r != null)
        {
            box.center = s.InverseTransformPoint(r.bounds.center);
            box.size = new Vector3(0.9f, 0.9f, 0.15f);
        }
        Rigidbody rb = s.gameObject.AddComponent<Rigidbody>();
        rb.mass = 3f;
        rb.AddForce(direction.normalized * 3f + Vector3.up * 3f, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
        Destroy(s.gameObject, 6f);
        return true;
    }
}
