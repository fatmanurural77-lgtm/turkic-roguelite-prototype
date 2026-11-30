using UnityEngine;

// Temir Han'ın çekici: iki eliyle tutar. Sap, sol elden sağ ele uzanan çizgide durur, baş sağ elin ötesinde.
// Kemiklerin yerel eksenlerine güvenmeden, sadece iki elin KONUMUNDAN hesaplanır
// (Mixamo'nun "Great Sword" animasyonlarında eller kabzada yan yana durur).
// Kurulumu elle yapma: Tamu > Model Kur > Temir Han.
public class HammerRig : MonoBehaviour
{
    [SerializeField] private Transform hammer;   // +Y = sap (başa doğru), +Z = vuran yüz
    [Tooltip("Çekiç ters duruyorsa (baş aşağıda) işaretle")]
    [SerializeField] private bool flip;

    private Transform leftHand, rightHand, rightForearm;
    private Vector3 lastAxis = Vector3.up;

    private void Awake()
    {
        Animator a = GetComponent<Animator>();
        if (a != null && a.isHuman)
        {
            leftHand = a.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = a.GetBoneTransform(HumanBodyBones.RightHand);
            rightForearm = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }
    }

    private void LateUpdate()
    {
        if (hammer == null || rightHand == null || leftHand == null) return;

        Vector3 axis = rightHand.position - leftHand.position;   // Sol el aşağıda, sağ el yukarıda: baş sağ elin ötesinde
        // Eller ayrılınca (darbe, ölüm) sap ön kolun yönünde kalsın
        if (axis.magnitude > 0.6f * transform.lossyScale.y && rightForearm != null)
            axis = Vector3.Cross(rightHand.position - rightForearm.position, transform.right);
        if (axis.sqrMagnitude < 0.0001f) axis = lastAxis;
        axis = axis.normalized;
        lastAxis = axis;
        if (flip) axis = -axis;

        Vector3 face = Vector3.ProjectOnPlane(transform.forward, axis);
        if (face.sqrMagnitude < 0.0001f) face = Vector3.ProjectOnPlane(transform.up, axis);
        hammer.SetPositionAndRotation(rightHand.position, Quaternion.LookRotation(face.normalized, axis));
    }

    // Ölünce çekiç elinden düşsün
    public void Drop()
    {
        if (hammer == null) return;
        Transform h = hammer;
        hammer = null;
        h.SetParent(null, true);
        MeshRenderer mr = h.GetComponentInChildren<MeshRenderer>();
        if (mr != null) mr.gameObject.AddComponent<BoxCollider>();   // Kutu, çekicin kendi boyunu alır
        Rigidbody rb = h.gameObject.AddComponent<Rigidbody>();
        rb.mass = 20f;
        Destroy(h.gameObject, 8f);
    }
}
