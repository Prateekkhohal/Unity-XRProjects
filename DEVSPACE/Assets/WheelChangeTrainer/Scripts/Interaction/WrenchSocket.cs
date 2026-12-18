using UnityEngine;

// A socket end of a wrench (trigger collider, direct child of the wrench). Local +Y points from the opening back
// into the tool. Nuts entering the trigger become engagement candidates; the wrench decides if it slides on.
public class WrenchSocket : MonoBehaviour
{
    [SerializeField] NutWrench m_Wrench;
    [SerializeField] int m_SizeMm = 19;

    public int SizeMm => m_SizeMm;
    public Vector3 LocalPosition => transform.localPosition;
    public Quaternion LocalRotation => transform.localRotation;

    void OnTriggerEnter(Collider other)
    {
        if (LugNut.TryGet(other, out var nut))
            m_Wrench.AddCandidate(this, nut);
    }

    void OnTriggerExit(Collider other)
    {
        if (LugNut.TryGet(other, out var nut))
            m_Wrench.RemoveCandidate(this, nut);
    }
}
