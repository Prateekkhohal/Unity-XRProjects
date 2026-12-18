using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Puts a loose part back where the scene started it (FallCatcher calls this when it falls below the floor or leaves the bay).
[RequireComponent(typeof(Rigidbody))]
public class ReturnToStart : MonoBehaviour
{
    [SerializeField] Rigidbody m_Body;
    [SerializeField] XRGrabInteractable m_Grab;
    [SerializeField, Tooltip("Lifted a little so it settles onto whatever it started on.")] float m_Lift = 0.02f;

    Vector3 m_Position;
    Quaternion m_Rotation;
    Transform m_Parent;

    void Awake()
    {
        m_Position = transform.position;
        m_Rotation = transform.rotation;
        m_Parent = transform.parent;
    }

    public void Return()
    {
        if (m_Grab != null && m_Grab.isSelected)
            m_Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)m_Grab);
        transform.SetParent(m_Parent, true);
        var position = m_Position + Vector3.up * m_Lift;
        transform.SetPositionAndRotation(position, m_Rotation);
        m_Body.position = position;
        m_Body.rotation = m_Rotation;
        if (!m_Body.isKinematic)
        {
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
        }
        Debug.Log($"[ReturnToStart] {name} fell out of the bay, put back");
    }
}
