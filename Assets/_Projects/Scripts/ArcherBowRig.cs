using UnityEngine;

// Yek Okçu'nun yayı ve elindeki ok. Modelin üstünde (Animator ile aynı objede) durur.
//  - Yay SOL elde: ön kolun gösterdiği yöne bakar (kol hedefe uzanınca yay da hedefe döner), dik durur.
//  - Ok SAĞ elde: sadece germe sırasında görünür, sağ elden sol ele doğru uzanır (ipe takılı gibi).
// Kemikleri Humanoid iskeletten bulur: Animator.GetBoneTransform(HumanBodyBones.LeftHand)
// C++ benzetmesi: her frame, iskeletin hesapladığı el matrislerinden yay/ok matrisini kuruyoruz.
// Kurulumu elle yapma: Tamu > Model Kur > Yek Okçu.
public class ArcherBowRig : MonoBehaviour
{
    [SerializeField] private Transform bow;          // Yayın kökü: +Z = okun gideceği yön, +Y = yay kolları
    [SerializeField] private Transform handArrow;    // Eldeki ok: +Z yönünde uzanır
    [Tooltip("Yay avucun ne kadar önünde (m)")]
    [SerializeField] private float gripForward = 0.04f;
    [Tooltip("Yay ters duruyorsa işaretle (ip dışarı bakıyorsa)")]
    [SerializeField] private bool flipBow;
    [Tooltip("Yayı biraz yana yatır (derece): okçular yayı hafif eğik tutar")]
    [SerializeField] private float cant = 10f;

    private Transform leftHand, leftForearm, rightHand;

    private void Awake()
    {
        Animator a = GetComponent<Animator>();
        if (a != null && a.isHuman)
        {
            leftHand = a.GetBoneTransform(HumanBodyBones.LeftHand);
            leftForearm = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightHand = a.GetBoneTransform(HumanBodyBones.RightHand);
        }
        SetArrowVisible(false);
    }

    public void SetArrowVisible(bool visible)
    {
        if (handArrow != null) handArrow.gameObject.SetActive(visible);
    }

    // Animator kemikleri Update'ten sonra hareket ettirir: LateUpdate'te son pozu okuyoruz
    private void LateUpdate()
    {
        if (leftHand == null || leftForearm == null) return;

        Vector3 aim = (leftHand.position - leftForearm.position).normalized;   // Ön kolun yönü
        Vector3 up = Vector3.ProjectOnPlane(Vector3.up, aim);
        if (up.sqrMagnitude < 0.01f) up = Vector3.ProjectOnPlane(transform.forward, aim);
        Quaternion rot = Quaternion.LookRotation(flipBow ? -aim : aim, up.normalized);
        rot = rot * Quaternion.Euler(0f, 0f, -cant);

        if (bow != null) bow.SetPositionAndRotation(leftHand.position + aim * gripForward, rot);

        if (handArrow != null && handArrow.gameObject.activeSelf && rightHand != null)
        {
            Vector3 toGrip = leftHand.position - rightHand.position;
            if (toGrip.sqrMagnitude > 0.0001f)
                handArrow.SetPositionAndRotation(rightHand.position, Quaternion.LookRotation(toGrip, up.normalized));
        }
    }
}
