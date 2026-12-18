using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Hinged lever (handbrake, jack pump handle): a fixed part that only pivots around its hinge toward the hand or
// ray point, within limits. It stays where it is let go. Runs as an XRI grab transformer, so only while held.
public class Lever : XRBaseGrabTransformer
{
    [SerializeField] Vector3 m_LocalAxis = Vector3.right;
    [SerializeField] float m_MinAngle;
    [SerializeField] float m_MaxAngle = 45f;
    [SerializeField, Range(0.5f, 1f)] float m_EndThreshold = 0.9f;

    public UnityEvent onReachedMax = new UnityEvent();
    public UnityEvent onReachedMin = new UnityEvent();

    Transform m_Hinge;
    Quaternion m_RestLocalRotation;
    Vector3 m_RestLocalPosition;
    Vector3 m_GrabDirection;
    float m_GrabAngle;
    bool m_AtMax;
    bool m_AtMin = true;

    public float Angle { get; private set; }
    public float Normalized => Mathf.InverseLerp(m_MinAngle, m_MaxAngle, Angle);

    // XRI unparents grabbed objects, so the hinge parent and rest pose are cached here.
    void Awake()
    {
        m_Hinge = transform.parent;
        m_RestLocalRotation = transform.localRotation;
        m_RestLocalPosition = transform.localPosition;
    }

    Vector3 WorldAxis => m_Hinge.rotation * (m_RestLocalRotation * m_LocalAxis);
    Vector3 Pivot => m_Hinge.TransformPoint(m_RestLocalPosition);

    // Near: the hand. Far: the ray's attach point, which follows the ray and gives leverage.
    static Vector3 HandPosition(XRGrabInteractable grab) => grab.interactorsSelecting[0].GetAttachTransform(grab).position;

    public override void OnGrab(XRGrabInteractable grabInteractable)
    {
        m_GrabDirection = Vector3.zero;
        m_GrabAngle = Angle;
    }

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        var axis = WorldAxis;
        targetPose.position = Pivot;
        var direction = Vector3.ProjectOnPlane(HandPosition(grabInteractable) - Pivot, axis);
        // the attach point is placed after OnGrab, so the reference direction is taken on the first processed frame
        if (m_GrabDirection.sqrMagnitude < 1e-6f)
            m_GrabDirection = direction;
        if (direction.sqrMagnitude > 1e-6f && m_GrabDirection.sqrMagnitude > 1e-6f)
            Angle = Mathf.Clamp(m_GrabAngle + Vector3.SignedAngle(m_GrabDirection, direction, axis), m_MinAngle, m_MaxAngle);
        targetPose.rotation = m_Hinge.rotation * m_RestLocalRotation * Quaternion.AngleAxis(Angle, m_LocalAxis);
        localScale = transform.localScale;
        CheckEnds();
    }

    void CheckEnds()
    {
        var t = Normalized;
        if (!m_AtMax && t >= m_EndThreshold)
        {
            m_AtMax = true; m_AtMin = false;
            onReachedMax.Invoke();
        }
        else if (!m_AtMin && t <= 1f - m_EndThreshold)
        {
            m_AtMin = true; m_AtMax = false;
            onReachedMin.Invoke();
        }
    }
}
