using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// Twist knob (jack release valve): a fixed part that turns with the wrist around its axis, between closed and
// fully open. Reports how far open it is (0..1). Runs as an XRI grab transformer, so only while held.
public class Knob : XRBaseGrabTransformer
{
    [SerializeField] Vector3 m_LocalAxis = Vector3.up;
    [SerializeField, Tooltip("Degrees from closed to fully open.")] float m_Range = 360f;
    [SerializeField, Tooltip("Turn assist (trigger held): opening speed, degrees per second.")] float m_AssistSpeed = 40f;
    [SerializeField, Range(0f, 1f), Tooltip("Turn assist opens no further than this (keep it below the jack's too-fast opening).")] float m_AssistMaxValue = 0.4f;
    [SerializeField, Tooltip("Opens anticlockwise when looking at the knob face (the local axis points at you).")] bool m_OpenAnticlockwise = true;

    public UnityEvent<float> onValueChanged = new UnityEvent<float>();

    Transform m_Hinge;
    Quaternion m_RestLocalRotation;
    Vector3 m_RestLocalPosition;
    Quaternion m_LastHand;
    bool m_HasHand;
    float m_Angle;

    public float Value => m_Angle / m_Range;

    void Awake()
    {
        m_Hinge = transform.parent;
        m_RestLocalRotation = transform.localRotation;
        m_RestLocalPosition = transform.localPosition;
    }

    Vector3 WorldAxis => m_Hinge.rotation * (m_RestLocalRotation * m_LocalAxis);

    public override void OnGrab(XRGrabInteractable grabInteractable) => m_HasHand = false;

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        // the wrist is sampled once per frame (Dynamic phase) so no motion falls between phases
        if (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
        {
            var hand = grabInteractable.interactorsSelecting[0].transform.rotation;
            if (m_HasHand)
            {
                var twist = TwistAngle(hand * Quaternion.Inverse(m_LastHand), WorldAxis);
                var opening = m_OpenAnticlockwise ? -twist : twist;
                // turn assist: the trigger opens the knob slowly without twisting the wrist
                if (TrainingSession.Settings.TurnAssist && Value < m_AssistMaxValue && grabInteractable.interactorsSelecting[0] is XRBaseInputInteractor input && input.activateInput.ReadIsPerformed())
                    opening += Mathf.Min(m_AssistSpeed * Time.deltaTime, (m_AssistMaxValue - Value) * m_Range);
                var before = m_Angle;
                m_Angle = Mathf.Clamp(m_Angle + opening, 0f, m_Range);
                if (!Mathf.Approximately(before, m_Angle))
                    onValueChanged.Invoke(Value);
            }
            m_LastHand = hand;
            m_HasHand = true;
        }
        targetPose.position = m_Hinge.TransformPoint(m_RestLocalPosition);
        targetPose.rotation = m_Hinge.rotation * m_RestLocalRotation * Quaternion.AngleAxis(m_OpenAnticlockwise ? -m_Angle : m_Angle, m_LocalAxis);
        localScale = transform.localScale;
    }

    // Signed rotation of q around axis (swing-twist decomposition), in degrees.
    static float TwistAngle(Quaternion q, Vector3 axis)
    {
        var v = new Vector3(q.x, q.y, q.z);
        var p = Vector3.Project(v, axis);
        var twist = new Quaternion(p.x, p.y, p.z, q.w);
        if (twist.w < 0f)
            twist = new Quaternion(-twist.x, -twist.y, -twist.z, -twist.w);
        twist.ToAngleAxis(out var angle, out var a);
        if (angle > 180f)
            angle -= 360f;
        return Vector3.Dot(a, axis) < 0f ? -angle : angle;
    }

    // Used to start a scene with the valve already in a given position.
    public void SetValue(float value)
    {
        m_Angle = Mathf.Clamp01(value) * m_Range;
        transform.localRotation = m_RestLocalRotation * Quaternion.AngleAxis(m_OpenAnticlockwise ? -m_Angle : m_Angle, m_LocalAxis);
        onValueChanged.Invoke(Value);
    }
}
