using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;

// A road wheel on the hub. While its holes are on the studs it can only slide along the hub axis, and a nut still
// on a stud holds it on. Pulled clear of the studs it is a free, heavy rigid body (two hands, please). Brought
// square to the hub with the holes lined up, it slides back on; pushed home it is seated.
public class WheelMount : XRBaseGrabTransformer
{
    [SerializeField] XRGrabInteractable m_Interactable;
    [SerializeField] Rigidbody m_Body;
    [SerializeField, Tooltip("The wheel's own collider (a wrench on a nut must not collide with it).")] Collider m_Hull;
    [SerializeField] WheelHub m_Hub;
    [SerializeField] WheelNuts m_Nuts;
    [SerializeField] ChapterFlow m_Flow;
    [SerializeField, Tooltip("Pose of a seated wheel; child of the hub.")] Transform m_Seat;
    [SerializeField] bool m_StartSeated;
    [SerializeField] float m_StudLength = 0.045f;
    [SerializeField] float m_HoleSpacing = 72f;
    [SerializeField, Tooltip("Hard-mode tolerances; easier modes widen them.")] float m_HoleTolerance = 6f;
    [SerializeField] float m_AxisTolerance = 8f;
    [SerializeField] float m_CentreTolerance = 0.02f;

    public UnityEvent onSeated = new UnityEvent();
    public UnityEvent onRemoved = new UnityEvent();

    float m_Depth;
    float m_HoleAngle;
    bool m_Warned;

    // Wheels are carried with one hand or two.
    protected override RegistrationMode registrationMode => RegistrationMode.SingleAndMultiple;

    public bool OnStuds { get; private set; }
    public Collider Hull => m_Hull;
    public bool Seated => OnStuds && m_Depth < 0.003f;

    Vector3 Out => m_Seat.TransformDirection(Vector3.left);
    float Assist => Mathf.Max(1f, TrainingSession.Settings.CaptureDistance / 0.012f);
    // easier modes snap like a socket: from further out along the studs, and it stays on until clearly pulled away
    float Reach => (Assist - 1f) * 0.03f;

    void Awake()
    {
        if (!m_StartSeated)
            return;
        OnStuds = true;
        m_Depth = 0f;
        m_Body.isKinematic = true;
        transform.SetParent(m_Seat, true);
        transform.SetPositionAndRotation(m_Seat.position, m_Seat.rotation);
    }

    protected void OnEnable() => m_Interactable.selectExited.AddListener(OnReleased);
    protected void OnDisable() => m_Interactable.selectExited.RemoveListener(OnReleased);

    public override void Process(XRGrabInteractable grabInteractable, XRInteractionUpdateOrder.UpdatePhase updatePhase, ref Pose targetPose, ref Vector3 localScale)
    {
        if (!OnStuds && !TryCapture(targetPose, ref targetPose))
            return;

        var wasSeated = Seated;
        var depth = Vector3.Dot(targetPose.position - m_Seat.position, Out);
        if (m_Nuts.AnyOnStuds())
            depth = Mathf.Min(depth, m_Depth);
        if (depth > m_StudLength + 0.015f + Reach)
        {
            Leave(grabInteractable);
            return;
        }
        m_Depth = Mathf.Clamp(depth, 0f, m_StudLength);
        // the studs run through the holes: the wheel cannot turn on them
        targetPose = new Pose(m_Seat.position + Out * m_Depth, OnStudsRotation);
        if (Seated && !wasSeated)
        {
            Debug.Log($"[Wheel] {name} seated on the hub");
            onSeated.Invoke();
        }
    }

    bool TryCapture(Pose held, ref Pose targetPose)
    {
        var wheelOut = held.rotation * Vector3.left;
        var offset = held.position - m_Seat.position;
        var axial = Vector3.Dot(offset, Out);
        var radial = (offset - Out * axial).magnitude;
        if (Vector3.Angle(wheelOut, Out) > m_AxisTolerance * Assist || radial > m_CentreTolerance * Assist || axial < -0.01f || axial > m_StudLength + 0.01f + Reach)
            return false;
        // Hard: the holes must really line up; easier modes turn the wheel to the nearest hole position
        if (TrainingSession.Settings.Mode == TrainingMode.Hard && Mathf.Abs(HoleError(held.rotation)) > m_HoleTolerance)
            return false;
        OnStuds = true;
        m_Depth = Mathf.Clamp(axial, 0f, m_StudLength);
        m_HoleAngle = SnappedHoleAngle(held.rotation);
        return true;
    }

    // Twist of the wheel about the hub axis relative to the nearest hole-to-stud position.
    float HoleError(Quaternion rotation)
    {
        var a = Vector3.SignedAngle(m_Seat.up, Vector3.ProjectOnPlane(rotation * Vector3.up, Out), Out);
        return Mathf.DeltaAngle(0f, Mathf.Repeat(a + m_HoleSpacing * 0.5f, m_HoleSpacing) - m_HoleSpacing * 0.5f);
    }

    // Which hole sits on the top stud, fixed when the wheel goes onto the studs.
    float SnappedHoleAngle(Quaternion rotation)
    {
        var a = Vector3.SignedAngle(m_Seat.up, Vector3.ProjectOnPlane(rotation * Vector3.up, Out), Out);
        return Mathf.Round(a / m_HoleSpacing) * m_HoleSpacing;
    }

    Quaternion OnStudsRotation => Quaternion.AngleAxis(m_HoleAngle, Out) * m_Seat.rotation;

    void Leave(XRGrabInteractable grab)
    {
        OnStuds = false;
        Debug.Log($"[Wheel] {name} off the studs");
        if (grab.interactorsSelecting.Count < 2 && !m_Warned && TrainingSession.Settings.Mode != TrainingMode.Easy)
        {
            m_Warned = true;
            m_Flow.Mistake(m_Flow.Current != null ? m_Flow.Current.step : TrainingStep.RemoveWheel, MistakeType.OneHandWheel);
        }
        onRemoved.Invoke();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (m_Interactable.isSelected)
            return;
        if (OnStuds)
        {
            m_Body.isKinematic = true;
            transform.SetParent(m_Seat, true);
            transform.SetPositionAndRotation(m_Seat.position + Out * m_Depth, OnStudsRotation);
        }
        else
        {
            transform.SetParent(null, true);
            m_Body.isKinematic = false;
        }
    }
}
