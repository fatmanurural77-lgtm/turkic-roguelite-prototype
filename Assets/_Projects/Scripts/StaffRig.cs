using UnityEngine;

// Akbaş Kam'ın asası: sağ elinin hemen altında, ucu yere değecek şekilde dimdik durur.
// Her frame elin konumunu alır, asayı oraya "diker" (C++: her karede asanın matrisini elden yeniden kurmak).
// Kurulumu elle yapma: Tamu > Model Kur > Akbaş Kam.
public class StaffRig : MonoBehaviour
{
    [SerializeField] private Transform staff;    // Pivot: asanın alt ucu, +Y yukarı
    [Tooltip("Asa hafif öne eğik dursun (derece)")]
    [SerializeField] private float lean = 6f;

    private Transform hand;

    private void Awake()
    {
        Animator a = GetComponent<Animator>();
        if (a != null && a.isHuman) hand = a.GetBoneTransform(HumanBodyBones.RightHand);
    }

    private void LateUpdate()
    {
        if (staff == null || hand == null) return;
        Vector3 foot = new Vector3(hand.position.x, transform.position.y, hand.position.z);   // Elin tam altı, yer seviyesi
        Quaternion upright = Quaternion.AngleAxis(lean, transform.right) * Quaternion.LookRotation(transform.forward, Vector3.up);
        staff.SetPositionAndRotation(foot, upright);
    }
}
