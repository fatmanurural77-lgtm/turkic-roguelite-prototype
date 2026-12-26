using UnityEngine;

public class StaffRig : MonoBehaviour
{
    [SerializeField] private Transform staff;
    [SerializeField] private float lean = 6f;
    [SerializeField] private float side = 0.34f;
    [SerializeField] private float forward = 0.12f;
    [SerializeField] private float gripHeight = 1.02f;
    [SerializeField, Range(0f, 1f)] private float handWeight = 1f;
    [SerializeField, Range(0f, 1.5f)] private float palmReach = 0.8f;

    private Animator animator;
    private Transform hand;
    private Transform finger;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator != null && animator.isHuman)
        {
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            finger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (finger == null) finger = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            if (finger == null && hand != null)
                foreach (Transform t in hand.GetComponentsInChildren<Transform>())
                    if (t != hand && (t.name.Contains("Middle1") || t.name.Contains("Index1"))) { finger = t; break; }
        }
    }

    private Vector3 Foot => transform.position + transform.right * side + transform.forward * forward;
    private Quaternion Upright => Quaternion.AngleAxis(lean, transform.right) * Quaternion.LookRotation(transform.forward, Vector3.up);
    private Vector3 Grip => Foot + Upright * Vector3.up * gripHeight;

    private void LateUpdate()
    {
        if (staff == null) return;
        staff.SetPositionAndRotation(Foot, Upright);
    }

    private void OnAnimatorIK(int layer)
    {
        if (animator == null || staff == null) return;
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, handWeight);
        Vector3 palm = Vector3.zero;
        if (hand != null) palm = (finger != null ? finger.position - hand.position : hand.up * 0.09f) * palmReach;
        animator.SetIKPosition(AvatarIKGoal.RightHand, Grip - transform.right * 0.03f - palm);
        animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, handWeight * 0.6f);
        animator.SetIKHintPosition(AvatarIKHint.RightElbow, transform.position + transform.right * 0.55f + Vector3.up * 1.1f - transform.forward * 0.15f);
    }
}
